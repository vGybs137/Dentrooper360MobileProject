import * as Crypto from "expo-crypto";
import * as SecureStore from "expo-secure-store";

import { getItem, setItem } from "@/core/security/vault/secureStorage";

import {
  clinicSqliteKeyStorageOptions,
  CLINIC_SQLITE_KEY_STORAGE_KEY,
  isClinicSqliteKeyHex,
} from "./sqliteKeyFormat";

function bytesToHex(bytes: Uint8Array): string {
  let hex = "";
  for (const byte of bytes) {
    hex += byte.toString(16).padStart(2, "0");
  }
  return hex;
}

export async function readClinicSqliteKey(): Promise<string | null> {
  const stored = await getItem(
    CLINIC_SQLITE_KEY_STORAGE_KEY,
    clinicSqliteKeyStorageOptions(SecureStore),
  );
  if (!stored || !isClinicSqliteKeyHex(stored)) {
    return null;
  }

  return stored;
}

export async function getOrCreateClinicSqliteKey(): Promise<string> {
  const existing = await readClinicSqliteKey();
  if (existing) {
    return existing;
  }

  const hex = bytesToHex(await Crypto.getRandomBytesAsync(32));
  await setItem(
    CLINIC_SQLITE_KEY_STORAGE_KEY,
    hex,
    clinicSqliteKeyStorageOptions(SecureStore),
  );
  return hex;
}

/** Full device wipe only. Removing one clinic leaves the key in place. */
export async function deleteClinicSqliteKey(): Promise<void> {
  await setItem(
    CLINIC_SQLITE_KEY_STORAGE_KEY,
    null,
    clinicSqliteKeyStorageOptions(SecureStore),
  );
}
