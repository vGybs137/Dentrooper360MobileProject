import { ApiError } from "@/core/api";
import {
  readActiveOperatorScope,
  sameOperatorScope,
  type ActiveOperatorScope,
} from "@/core/database";

export type CapturedOperatorScope = ActiveOperatorScope;

/** Revalidates that the originating clinical session is still active. */
export function assertCapturedOperatorScope(
  captured: CapturedOperatorScope,
): void {
  if (!sameOperatorScope(captured, readActiveOperatorScope())) {
    throw new ApiError(
      "Synchronization scope changed before the clinical write completed.",
      409,
    );
  }
}
