import type { Database } from "@nozbe/watermelondb";

import {
  enterClinicDatabaseWrite,
  leaveClinicDatabaseWrite,
} from "./clinicDatabaseWriteGate";

const bound = new WeakSet<Database>();

/**
 * Makes previously obtained WatermelonDB handles fail closed once the store
 * write gate is blocked for inspection or destructive removal.
 */
export function bindClinicDatabaseWriteBoundary(
  database: Database,
  storeKey: string,
): void {
  if (bound.has(database) || typeof database.write !== "function") {
    return;
  }

  const originalWrite = database.write.bind(database);
  database.write = (async (
    work: Parameters<Database["write"]>[0],
    description?: string,
  ) => {
    enterClinicDatabaseWrite(storeKey);
    try {
      return await originalWrite(work as never, description);
    } finally {
      leaveClinicDatabaseWrite(storeKey);
    }
  }) as Database["write"];

  if (typeof database.batch === "function") {
    const originalBatch = database.batch.bind(database);
    database.batch = (async (...args: Parameters<Database["batch"]>) => {
      enterClinicDatabaseWrite(storeKey);
      try {
        return await originalBatch(...args);
      } finally {
        leaveClinicDatabaseWrite(storeKey);
      }
    }) as Database["batch"];
  }

  bound.add(database);
}
