import type { AppSchema, SchemaMigrations, TableSchema } from "@nozbe/watermelondb";
import type {
  BatchOperation,
  CachedFindResult,
  CachedQueryResult,
  DatabaseAdapter,
  UnsafeExecuteOperations,
} from "@nozbe/watermelondb/adapters/type";
import type { SerializedQuery } from "@nozbe/watermelondb/Query";
import type { Result, ResultCallback } from "@nozbe/watermelondb/utils/fp/Result";
import {
  devSetupCallback,
  sanitizeFindResult,
  sanitizeQueryResult,
  validateAdapter,
  validateTable,
} from "@nozbe/watermelondb/adapters/common";
import encodeBatch from "@nozbe/watermelondb/adapters/sqlite/encodeBatch";
import encodeQuery from "@nozbe/watermelondb/adapters/sqlite/encodeQuery";
import {
  encodeMigrationSteps,
  encodeSchema,
} from "@nozbe/watermelondb/adapters/sqlite/encodeSchema";
import { stepsForMigration } from "@nozbe/watermelondb/Schema/migrations/stepsForMigration";

import type { SqliteCipherDispatcher } from "./SqliteCipherDispatcher";

type Query = SerializedQuery;

const IGNORE_CACHE = 0;

function isErrorResult<T>(
  result: Result<T>,
): result is { error: Error } {
  return "error" in result;
}

function setupReport(result: Result<void>): { error?: Error } {
  return isErrorResult(result) ? { error: result.error } : {};
}

/**
 * Watermelon SQLite adapter that executes through {@link SqliteCipherDispatcher}.
 * Query SQL still comes from WatermelonDB 0.28. Turbo sync is not implemented.
 */
export class SqlcipherAdapter implements DatabaseAdapter {
  schema: AppSchema;
  migrations?: SchemaMigrations;
  dbName: string;
  readonly _dispatcher: SqliteCipherDispatcher;
  readonly _dispatcherType = "sqlcipher";
  setupError: Error | undefined;

  constructor(options: {
    schema: AppSchema;
    migrations?: SchemaMigrations;
    dbName: string;
    dispatcher: SqliteCipherDispatcher;
    onSetUpError?: (error: Error) => void;
  }) {
    this.schema = options.schema;
    this.migrations = options.migrations;
    this.dbName = options.dbName;
    this._dispatcher = options.dispatcher;
    if (process.env.NODE_ENV !== "production") {
      validateAdapter(this);
    }

    this._init((result) => {
      if (isErrorResult(result)) {
        this.setupError = result.error;
      }
      devSetupCallback(setupReport(result), options.onSetUpError);
    });
  }

  private _init(callback: ResultCallback<void>): void {
    this._dispatcher.call(
      "initialize",
      [this.dbName, this.schema.version],
      (result) => {
        if (isErrorResult(result)) {
          callback(result);
          return;
        }

        const status = result.value as {
          code: string;
          databaseVersion?: number;
        };
        if (status.code === "schema_needed") {
          this._setUpWithSchema(callback);
          return;
        }
        if (status.code === "migrations_needed") {
          this._setUpWithMigrations(status.databaseVersion ?? 0, callback);
          return;
        }
        if (status.code !== "ok") {
          callback({ error: new Error("Invalid database initialization status") });
          return;
        }
        callback({ value: undefined as void });
      },
    );
  }

  private _setUpWithSchema(callback: ResultCallback<void>): void {
    this._dispatcher.call(
      "setUpWithSchema",
      [this.dbName, encodeSchema(this.schema), this.schema.version],
      callback,
    );
  }

  private _setUpWithMigrations(
    databaseVersion: number,
    callback: ResultCallback<void>,
  ): void {
    const steps = this._migrationSteps(databaseVersion);
    if (!steps) {
      console.warn(
        "[ClinicDatabase] Migrations not available for this version range, resetting database instead",
      );
      this._setUpWithSchema(callback);
      return;
    }

    this._dispatcher.call(
      "setUpWithMigrations",
      [
        this.dbName,
        encodeMigrationSteps(steps),
        databaseVersion,
        this.schema.version,
      ],
      callback,
    );
  }

  private _migrationSteps(fromVersion: number): unknown[] | null {
    if (!this.migrations) {
      return null;
    }

    return stepsForMigration({
      migrations: this.migrations,
      fromVersion,
      toVersion: this.schema.version,
    });
  }

  private tableSchema(table: string): TableSchema {
    return this.schema.tables[table];
  }

  find(
    table: string,
    id: string,
    callback: ResultCallback<CachedFindResult>,
  ): void {
    validateTable(table, this.schema);
    this._dispatcher.call<Record<string, unknown> | null>(
      "find",
      [table, id],
      (result) => {
        if (isErrorResult(result)) {
          callback(result);
          return;
        }
        callback({
          value: sanitizeFindResult(
            result.value,
            this.tableSchema(table),
          ) as CachedFindResult,
        });
      },
    );
  }

  query(query: Query, callback: ResultCallback<CachedQueryResult>): void {
    validateTable(query.table, this.schema);
    const [sql, args] = encodeQuery(query);
    this._dispatcher.call<unknown[]>("query", [query.table, sql, args], (result) => {
      if (isErrorResult(result)) {
        callback(result);
        return;
      }
      callback({
        value: sanitizeQueryResult(
          result.value,
          this.tableSchema(query.table),
        ) as CachedQueryResult,
      });
    });
  }

  queryIds(query: Query, callback: ResultCallback<string[]>): void {
    validateTable(query.table, this.schema);
    const [sql, args] = encodeQuery(query);
    this._dispatcher.call("queryIds", [sql, args], callback);
  }

  unsafeQueryRaw(query: Query, callback: ResultCallback<any[]>): void {
    validateTable(query.table, this.schema);
    const [sql, args] = encodeQuery(query);
    this._dispatcher.call("unsafeQueryRaw", [sql, args], callback);
  }

  count(query: Query, callback: ResultCallback<number>): void {
    validateTable(query.table, this.schema);
    const [sql, args] = encodeQuery(query, true);
    this._dispatcher.call("count", [sql, args], callback);
  }

  batch(operations: BatchOperation[], callback: ResultCallback<void>): void {
    this._dispatcher.call(
      "batch",
      [encodeBatch(operations, this.schema)],
      callback,
    );
  }

  getDeletedRecords(table: string, callback: ResultCallback<string[]>): void {
    validateTable(table, this.schema);
    this._dispatcher.call(
      "queryIds",
      [`select id from "${table}" where _status='deleted'`, []],
      callback,
    );
  }

  destroyDeletedRecords(
    table: string,
    recordIds: string[],
    callback: ResultCallback<void>,
  ): void {
    validateTable(table, this.schema);
    const operation = [
      IGNORE_CACHE,
      null,
      `delete from "${table}" where "id" == ?`,
      recordIds.map((id) => [id]),
    ];
    this._dispatcher.call("batch", [[operation]], callback);
  }

  unsafeLoadFromSync(_jsonId: number, callback: ResultCallback<any>): void {
    callback({
      error: new Error(
        "unsafeLoadFromSync unavailable. Clinic sync does not use Watermelon turbo mode.",
      ),
    });
  }

  provideSyncJson(
    _id: number,
    _syncPullResultJson: string,
    callback: ResultCallback<void>,
  ): void {
    callback({
      error: new Error(
        "provideSyncJson unavailable. Clinic sync does not use Watermelon turbo mode.",
      ),
    });
  }

  /** Drops adapter-side ids after the JS record cache is reset. */
  _clearCachedRecords(): void {
    this._dispatcher.clearCachedRecords();
  }

  unsafeResetDatabase(callback: ResultCallback<void>): void {
    this._dispatcher.call(
      "unsafeResetDatabase",
      [encodeSchema(this.schema), this.schema.version],
      callback,
    );
  }

  unsafeExecute(
    operations: UnsafeExecuteOperations,
    callback: ResultCallback<void>,
  ): void {
    if ("sqls" in operations && operations.sqls) {
      const batchOperations = operations.sqls.map(([sql, args]) => [
        IGNORE_CACHE,
        null,
        sql,
        [args],
      ]);
      this._dispatcher.call("batch", [batchOperations], callback);
      return;
    }

    if ("sqlString" in operations && typeof operations.sqlString === "string") {
      this._dispatcher.call(
        "unsafeExecuteMultiple",
        [operations.sqlString],
        callback,
      );
      return;
    }

    callback({
      error: new Error(
        "unsafeExecute expects { sqls } or { sqlString } for the clinic database.",
      ),
    });
  }

  getLocal(key: string, callback: ResultCallback<string | undefined>): void {
    this._dispatcher.call<string | null>("getLocal", [key], (result) => {
      if (isErrorResult(result)) {
        callback(result);
        return;
      }
      callback({ value: result.value ?? undefined });
    });
  }

  setLocal(key: string, value: string, callback: ResultCallback<void>): void {
    if (typeof value !== "string") {
      callback({ error: new Error("adapter.setLocal() value must be a string") });
      return;
    }

    this._dispatcher.call(
      "batch",
      [
        [
          [
            IGNORE_CACHE,
            null,
            'insert or replace into "local_storage" ("key", "value") values (?, ?)',
            [[key, value]],
          ],
        ],
      ],
      callback,
    );
  }

  removeLocal(key: string, callback: ResultCallback<void>): void {
    this._dispatcher.call(
      "batch",
      [
        [
          [
            IGNORE_CACHE,
            null,
            'delete from "local_storage" where "key" == ?',
            [[key]],
          ],
        ],
      ],
      callback,
    );
  }
}
