import type { ClinicSqliteEncryptionBinding } from "./clinicSqliteEncryption.types";

export function isClinicSqliteEncryptionBinding(
  value: unknown,
): value is ClinicSqliteEncryptionBinding {
  if (!value || typeof value !== "object") {
    return false;
  }

  const binding = value as ClinicSqliteEncryptionBinding;
  return (
    (binding.version === "v1" || binding.version === "v2") &&
    typeof binding.dbName === "string" &&
    binding.dbName.trim().length > 0 &&
    typeof binding.incarnation === "string" &&
    binding.incarnation.trim().length > 0
  );
}
