import { getFreeDiskStorageAsync } from "expo-file-system/legacy";

/** Free disk bytes, or null when unavailable (web / unsupported). */
export async function getFreeDiskBytes(): Promise<number | null> {
  try {
    const bytes = await getFreeDiskStorageAsync();
    return typeof bytes === "number" && Number.isFinite(bytes) ? bytes : null;
  } catch {
    return null;
  }
}
