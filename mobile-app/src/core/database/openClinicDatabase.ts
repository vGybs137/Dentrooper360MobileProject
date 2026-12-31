import { Database } from "@nozbe/watermelondb";
import SQLiteAdapter from "@nozbe/watermelondb/adapters/sqlite";
import { Platform } from "react-native";

import { clinicSqliteFileUri } from "./clinicSqliteFileUri";
import migrations from "./migrations";
import {
  Appointment,
  AppointmentType,
  Location,
  Patient,
  Payment,
  ProviderWorkingHours,
  Recall,
  Service,
} from "./models";
import { ensurePerformanceIndexes } from "./performanceIndexes";
import schema from "./schema";
import type { ActiveOperatorScope } from "./readActiveOperatorScope";
import { confirmClinicSqliteEncryptionBindingAfterOpen } from "./sqlcipher/confirmClinicSqliteEncryptionBindingAfterOpen";
import { prepareClinicSqliteKey } from "./sqlcipher/prepareClinicSqliteKey";
import type { OperatorClinicLifecycleLease } from "./withOperatorClinicLifecycleLock";
import { protectClinicSqliteFiles } from "./sqlcipher/protectClinicSqliteFiles";
import { SqlcipherAdapter } from "./sqlcipher/SqlcipherAdapter";
import { SqliteCipherDispatcher } from "./sqlcipher/SqliteCipherDispatcher";
import { sqliteOpenLocation } from "./sqlcipher/sqliteOpenLocation";

const MODEL_CLASSES = [
  AppointmentType,
  Location,
  ProviderWorkingHours,
  Patient,
  Appointment,
  Service,
  Payment,
  Recall,
];

function onSetUpError(dbName: string, error: Error): void {
  console.error(`[ClinicDatabase] Failed to set up "${dbName}"`, error);
}

/** Web only. Native clinic files are opened through SQLCipher. */
function createClinicDatabase(dbName: string): Database {
  const adapter = new SQLiteAdapter({
    schema,
    migrations,
    dbName,
    jsi: true,
    onSetUpError: (error) => onSetUpError(dbName, error),
  });

  return new Database({
    adapter,
    modelClasses: MODEL_CLASSES,
  });
}

/**
 * Opens one clinic database.
 * iOS and Android encrypt the operator file with that operator's SQLCipher key.
 * Web keeps the unencrypted adapter; production secrets are native-only.
 */
export async function openClinicDatabase(
  dbName: string,
  scope: ActiveOperatorScope,
  lease?: OperatorClinicLifecycleLease,
): Promise<Database> {
  if (Platform.OS === "web") {
    const database = createClinicDatabase(dbName);
    await ensurePerformanceIndexes(database);
    return database;
  }

  const keyHex = await prepareClinicSqliteKey(dbName, scope, lease);
  const { directory, databaseName } = sqliteOpenLocation(
    clinicSqliteFileUri(dbName),
  );
  const dispatcher = new SqliteCipherDispatcher({
    directory,
    databaseName,
    keyHex,
  });
  const adapter = new SqlcipherAdapter({
    schema,
    migrations,
    dbName,
    dispatcher,
    onSetUpError: (error) => onSetUpError(dbName, error),
  });

  protectClinicSqliteFiles(dbName);
  if (adapter.setupError) {
    dispatcher.call("unsafeClose", [], () => undefined);
    throw adapter.setupError;
  }

  const database = new Database({
    adapter,
    modelClasses: MODEL_CLASSES,
  });
  await ensurePerformanceIndexes(database);
  await confirmClinicSqliteEncryptionBindingAfterOpen(dbName, scope);
  return database;
}
