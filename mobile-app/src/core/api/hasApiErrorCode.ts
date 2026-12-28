import { ApiError } from "./types";

/** True when the error is an `ApiError` carrying at least one of the given backend codes. */
export function hasApiErrorCode(
  error: unknown,
  codes: readonly string[],
): boolean {
  if (!(error instanceof ApiError)) {
    return false;
  }

  return error.errors.some((entry) => codes.includes(entry.code));
}
