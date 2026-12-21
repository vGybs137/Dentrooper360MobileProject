import { Platform } from "react-native";
import * as SQLite from "expo-sqlite";
import type { SQLiteBindValue } from "expo-sqlite";
import type { ResultCallback } from "@nozbe/watermelondb/utils/fp/Result";

import { RecordIdCache } from "./RecordIdCache";
import { rememberBatchCache } from "./rememberBatchCache";
import { toSqlcipherRawKeyPragma } from "./toSqlcipherRawKeyPragma";

type SqlArg = string | number | boolean | null;

export type SqliteCipherLocation = {
  directory: string;
  databaseName: string;
  keyHex: string;
};

/**
 * Watermelon dispatcher backed by expo-sqlite's synchronous SQLCipher API.
 * Callbacks run before `call` returns, matching the JSI adapter the rest of
 * Watermelon expects during construction.
 */
export class SqliteCipherDispatcher {
  private database: SQLite.SQLiteDatabase | null = null;
  private initialized = false;
  private readonly recordCache = new RecordIdCache();

  constructor(private readonly location: SqliteCipherLocation) {}

  call<T>(
    methodName: string,
    args: unknown[],
    callback: ResultCallback<T>,
  ): void {
    try {
      callback({ value: this.dispatch(methodName, args) as T });
    } catch (error) {
      callback({
        error: error instanceof Error ? error : new Error(String(error)),
      });
    }
  }

  private dispatch(methodName: string, args: unknown[]): unknown {
    switch (methodName) {
      case "initialize":
        return this.initialize(args[1] as number);
      case "setUpWithSchema":
        this.setUpWithSchema(args[1] as string, args[2] as number);
        return undefined;
      case "setUpWithMigrations":
        this.setUpWithMigrations(
          args[1] as string,
          args[2] as number,
          args[3] as number,
        );
        return undefined;
      case "find":
        return this.find(args[0] as string, args[1] as string);
      case "query":
        return this.cachedQuery(
          args[0] as string,
          args[1] as string,
          args[2] as SqlArg[],
        );
      case "queryIds":
        return this.queryIds(args[0] as string, args[1] as SqlArg[]);
      case "unsafeQueryRaw":
        return this.queryRows(args[0] as string, args[1] as SqlArg[]);
      case "count":
        return this.count(args[0] as string, args[1] as SqlArg[]);
      case "batch":
        this.batch(args[0] as SqlOperation[]);
        return undefined;
      case "getLocal":
        return this.getLocal(args[0] as string);
      case "unsafeExecuteMultiple":
        this.requireDatabase().execSync(args[0] as string);
        return undefined;
      case "unsafeResetDatabase":
        this.resetWithSchema(args[0] as string, args[1] as number);
        return undefined;
      case "unsafeClose":
        this.close();
        return undefined;
      case "unsafeLoadFromSync":
      case "provideSyncJson":
        throw new Error(
          `${methodName} is unavailable. Clinic sync does not use Watermelon turbo mode.`,
        );
      default:
        throw new Error(`Unknown clinic SQLite method: ${methodName}`);
    }
  }

  private initialize(expectedVersion: number): {
    code: string;
    databaseVersion?: number;
  } {
    const database = this.openEncrypted();
    const databaseVersion = readUserVersion(database);
    if (databaseVersion === expectedVersion) {
      this.initialized = true;
      return { code: "ok" };
    }

    if (databaseVersion === 0 || databaseVersion > expectedVersion) {
      return { code: "schema_needed" };
    }

    return { code: "migrations_needed", databaseVersion };
  }

  private setUpWithSchema(schemaSql: string, schemaVersion: number): void {
    this.resetWithSchema(schemaSql, schemaVersion);
    this.initialized = true;
  }

  private setUpWithMigrations(
    migrationSql: string,
    fromVersion: number,
    toVersion: number,
  ): void {
    const database = this.requireDatabase();
    if (readUserVersion(database) !== fromVersion) {
      throw new Error(
        `Clinic database migration expected version ${fromVersion}.`,
      );
    }

    this.transaction(() => {
      database.execSync(migrationSql);
      setUserVersion(database, toVersion);
    });
    this.initialized = true;
  }

  private find(
    table: string,
    id: string,
  ): Record<string, unknown> | string | null {
    if (this.recordCache.isCached(table, id)) {
      return id;
    }

    this.assertReady();
    const row =
      this.requireDatabase().getFirstSync<Record<string, unknown>>(
        `select * from \`${table}\` where id == ? limit 1`,
        id,
      ) ?? null;
    if (row && typeof row.id === "string") {
      this.recordCache.mark(table, row.id);
    }
    return row;
  }

  private cachedQuery(table: string, sql: string, args: SqlArg[]): (Record<string, unknown> | string)[] {
    return this.recordCache.compact(table, this.queryRows(sql, args));
  }

  private queryRows(sql: string, args: SqlArg[]): Record<string, unknown>[] {
    this.assertReady();
    return this.requireDatabase().getAllSync<Record<string, unknown>>(
      sql,
      bindArgs(args),
    );
  }

  private queryIds(sql: string, args: SqlArg[]): string[] {
    return this.queryRows(sql, args).map((row) => {
      const id = Object.values(row)[0];
      if (typeof id !== "string") {
        throw new Error("Clinic query did not return a string id.");
      }
      return id;
    });
  }

  private count(sql: string, args: SqlArg[]): number {
    this.assertReady();
    const row = this.requireDatabase().getFirstSync<Record<string, unknown>>(
      sql,
      bindArgs(args),
    );
    if (!row) {
      throw new Error("Clinic count query returned no row.");
    }

    const value = Object.values(row)[0];
    const count = typeof value === "number" ? value : Number(value);
    if (!Number.isFinite(count)) {
      throw new Error("Clinic count query returned a non-numeric value.");
    }
    return count;
  }

  private getLocal(key: string): string | null {
    this.assertReady();
    const row = this.requireDatabase().getFirstSync<{ value: string | null }>(
      "select value from local_storage where key = ?",
      key,
    );
    return row?.value ?? null;
  }

  private batch(operations: SqlOperation[]): void {
    this.assertReady();
    const database = this.requireDatabase();
    this.transaction(() => {
      for (const operation of operations) {
        const sql = operation[2];
        const argBatches = operation[3] ?? [];
        if (!sql) {
          continue;
        }

        for (const args of argBatches) {
          database.runSync(sql, bindArgs(args));
        }
      }
    });
    rememberBatchCache(this.recordCache, operations);
  }

  clearCachedRecords(): void {
    this.recordCache.clear();
  }

  private resetWithSchema(schemaSql: string, schemaVersion: number): void {
    this.recordCache.clear();
    const database = this.requireDatabase();
    database.execSync("PRAGMA foreign_keys = OFF");
    const tables = database.getAllSync<{ name: string }>(
      "select name from sqlite_master where type = 'table' and name not like 'sqlite_%'",
    );
    this.transaction(() => {
      for (const table of tables) {
        database.execSync(`drop table if exists "${table.name.replaceAll('"', '""')}"`);
      }
      database.execSync(schemaSql);
      setUserVersion(database, schemaVersion);
    });
  }

  private openEncrypted(): SQLite.SQLiteDatabase {
    if (this.database) {
      return this.database;
    }

    const database = SQLite.openDatabaseSync(
      this.location.databaseName,
      undefined,
      this.location.directory,
    );
    try {
      const cipher = database.getFirstSync<{ cipher_version: string | null }>(
        "PRAGMA cipher_version",
      );
      if (cipher?.cipher_version == null) {
        throw new Error(
          "SQLCipher is not available in this build, so the clinic database would not be encrypted. Set useSQLCipher in the expo-sqlite config plugin and rebuild the app.",
        );
      }

      database.execSync(toSqlcipherRawKeyPragma(this.location.keyHex));
      applyConnectionPragmas(database);
      this.database = database;
      return database;
    } catch (error) {
      database.closeSync();
      throw error;
    }
  }

  private transaction(work: () => void): void {
    const database = this.requireDatabase();
    database.execSync("begin exclusive transaction");
    try {
      work();
      database.execSync("commit");
    } catch (error) {
      try {
        database.execSync("rollback");
      } catch {
        // The original error is the one the caller needs.
      }
      throw error;
    }
  }

  private assertReady(): void {
    if (!this.initialized || !this.database) {
      throw new Error("Clinic database is not initialized.");
    }
  }

  private requireDatabase(): SQLite.SQLiteDatabase {
    if (!this.database) {
      throw new Error("Clinic database is not open.");
    }
    return this.database;
  }

  private close(): void {
    const database = this.database;
    this.database = null;
    this.initialized = false;
    database?.closeSync();
  }
}

type SqlOperation = [
  number,
  string | null,
  string,
  SqlArg[][]?,
];

function bindArgs(args: SqlArg[] | undefined): SQLiteBindValue[] {
  if (!args) {
    return [];
  }

  return args.map((value) => {
    if (typeof value === "boolean") {
      return value ? 1 : 0;
    }
    return value;
  });
}

function readUserVersion(database: SQLite.SQLiteDatabase): number {
  const row = database.getFirstSync<Record<string, unknown>>("PRAGMA user_version");
  const value = row ? Object.values(row)[0] : 0;
  const version = typeof value === "number" ? value : Number(value);
  if (!Number.isInteger(version) || version < 0) {
    throw new Error("Clinic database schema version is unreadable.");
  }
  return version;
}

function setUserVersion(database: SQLite.SQLiteDatabase, version: number): void {
  if (!Number.isInteger(version) || version < 0) {
    throw new Error("Clinic database schema version is invalid.");
  }
  database.execSync(`PRAGMA user_version = ${version}`);
}

function applyConnectionPragmas(database: SQLite.SQLiteDatabase): void {
  if (Platform.OS === "android") {
    database.execSync("PRAGMA temp_store = memory");
    database.execSync("PRAGMA synchronous = FULL");
  }
  database.execSync("PRAGMA journal_mode = WAL");
  database.execSync("PRAGMA busy_timeout = 5000");
}
