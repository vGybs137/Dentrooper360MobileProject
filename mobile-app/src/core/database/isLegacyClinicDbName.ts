import { LEGACY_CLINIC_DB_NAME } from "./clinicDbNames.constants";

/**
 * Clinic-wide files from before operator isolation. They stay inaccessible
 * until a separately authorized migration or development reset.
 */
export function isLegacyClinicDbName(dbName: string | null | undefined): boolean {
  const name = dbName?.trim().toLowerCase();
  if (!name) {
    return false;
  }

  if (name === LEGACY_CLINIC_DB_NAME) {
    return true;
  }

  return /^clinic_[a-z0-9]+$/.test(name);
}
