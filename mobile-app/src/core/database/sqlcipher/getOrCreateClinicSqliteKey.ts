import * as Crypto from "expo-crypto";
import * as SecureStore from "expo-secure-store";

import { setItem } from "@/core/security";

import { CLINIC_SQLITE_KEY_STORAGE_KEY } from "./clinicSqliteKeyStorage.constants";
import { clinicSqliteKeyStorageOptions } from "./clinicSqliteKeyStorageOptions";
import { readClinicSqliteKey } from "./readClinicSqliteKey";

function bytesToHex(bytes: Uint8Array): string {
  let hex = "";
  for (const byte of bytes) {
    hex += byte.toString(16).padStart(2, "0");
  }
  return hex;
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
