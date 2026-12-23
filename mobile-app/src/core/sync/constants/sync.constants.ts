export const SYNC_MOBILE_PULL_PATH = "/api/sync/mobile/pull";
export const SYNC_MOBILE_PUSH_PATH = "/api/sync/mobile/push";
export const SYNC_MOBILE_PATIENT_PHOTOS_PATH = "/api/sync/mobile/patient-photos";

/** Patients per clinical pull page. Photos are fetched on a separate cursor. */
export const CLINICAL_PULL_PAGE_SIZE = 200;

/** Profile photos applied after a successful clinical pull, then resumed on the next tick. */
export const PHOTO_SYNC_BUDGET_MS = 15_000;

export const PATIENT_PHOTO_PAGE_SIZE = 10;

export const MIGRATIONS_ENABLED_AT_VERSION = 1;

export const SYNC_INTERVAL_MS = 5 * 60 * 1000;

/** Debounce for sync triggered after local appointment writes. */
export const SYNC_AFTER_WRITE_DEBOUNCE_MS = 2500;

export const SYNC_TABLE_NAMES = [
  "appointment_types",
  "locations",
  "provider_working_hours",
  "patients",
  "appointments",
  "services",
  "payments",
  "recalls",
] as const;

export const SYNC_WIFI_ONLY_MESSAGE =
  "Sync is limited to Wi-Fi. Connect to Wi-Fi or allow mobile data in Settings.";
