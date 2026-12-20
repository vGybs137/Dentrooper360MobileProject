import type { Database } from "@nozbe/watermelondb";

const PERFORMANCE_INDEX_SQL = `
CREATE INDEX IF NOT EXISTS appointments_provider_start
  ON appointments (provider_id, start_time);
CREATE INDEX IF NOT EXISTS services_provider_patient_date
  ON services (provider_id, patient_id, date);
`;

/**
 * Composite indexes Watermelon schema cannot declare.
 * Idempotent and local-only: schema version stays put so pull does not
 * send a migration payload.
 */
export async function ensurePerformanceIndexes(
  database: Database,
): Promise<void> {
  try {
    await database.adapter.unsafeExecute({ sqlString: PERFORMANCE_INDEX_SQL });
  } catch (error) {
    console.error(
      "[ClinicDatabase] Performance indexes were not created",
      error,
    );
  }
}
