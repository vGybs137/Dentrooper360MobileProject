declare module "@nozbe/watermelondb/adapters/sqlite/encodeQuery" {
  export default function encodeQuery(
    query: { table: string },
    countMode?: boolean,
  ): [string, Array<string | number | boolean | null>];
}

declare module "@nozbe/watermelondb/adapters/sqlite/encodeBatch" {
  export default function encodeBatch(
    operations: unknown[],
    schema: unknown,
  ): Array<
    [
      number,
      string | null,
      string,
      Array<Array<string | number | boolean | null>>,
    ]
  >;
}

declare module "@nozbe/watermelondb/adapters/sqlite/encodeSchema" {
  export function encodeSchema(schema: unknown): string;
  export function encodeMigrationSteps(steps: unknown[]): string;
}

declare module "@nozbe/watermelondb/Schema/migrations/stepsForMigration" {
  export function stepsForMigration(args: {
    migrations: unknown;
    fromVersion: number;
    toVersion: number;
  }): unknown[] | null;
}

declare module "@nozbe/watermelondb/adapters/common" {
  export function validateTable(table: string, schema: unknown): void;
  export function sanitizeFindResult(
    record: unknown,
    tableSchema: unknown,
  ): unknown;
  export function sanitizeQueryResult(
    records: unknown[],
    tableSchema: unknown,
  ): unknown[];
  export function devSetupCallback(
    result: { error?: Error },
    onSetUpError?: (error: Error) => void,
  ): void;
  export function validateAdapter(adapter: {
    schema: unknown;
    migrations?: unknown;
  }): void;
}
