import { assertReleaseApiUrl } from "./assertReleaseApiUrl";
import { ReleaseApiUrlError } from "./ReleaseApiUrlError";

export function isReleaseSafeApiUrl(url: string): boolean {
  try {
    assertReleaseApiUrl(url);
    return true;
  } catch (error) {
    if (error instanceof ReleaseApiUrlError) {
      return false;
    }

    throw error;
  }
}
