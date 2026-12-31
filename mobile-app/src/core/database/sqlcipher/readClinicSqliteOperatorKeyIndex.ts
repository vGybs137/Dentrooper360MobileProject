import * as SecureStore from "expo-secure-store";

import { getItem } from "@/core/security";

import { CLINIC_SQLITE_OPERATOR_KEY_INDEX } from "./clinicSqliteKeyStorage.constants";
import { clinicSqliteKeyStorageOptions } from "./clinicSqliteKeyStorageOptions";

export async function readClinicSqliteOperatorKeyIndex(): Promise<string[]> {
  const raw = await getItem(
    CLINIC_SQLITE_OPERATOR_KEY_INDEX,
    clinicSqliteKeyStorageOptions(SecureStore),
  );
  if (!raw) {
    return [];
  }

  try {
    const parsed: unknown = JSON.parse(raw);
    if (!Array.isArray(parsed)) {
      throw new Error("malformed");
    }
    const names = parsed.filter(
      (value): value is string =>
        typeof value === "string" && value.trim().length > 0,
    );
    if (names.length !== parsed.length) {
      throw new Error("malformed");
    }
    return names;
  } catch {
    throw new Error(
      "Stored clinic database key index is malformed. Key material was left in place.",
    );
  }
}
