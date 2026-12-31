import { ApiError } from "@/core/api";
import { readActiveOperatorScope } from "@/core/database";

export type CapturedOperatorScope = {
  customerId: string;
  operatorId: string;
};

/** Revalidates that the originating customer/operator pair is still active. */
export function assertCapturedOperatorScope(
  captured: CapturedOperatorScope,
): void {
  const current = readActiveOperatorScope();
  if (
    !current ||
    current.customerId !== captured.customerId ||
    current.operatorId !== captured.operatorId
  ) {
    throw new ApiError(
      "Synchronization scope changed before the clinical write completed.",
      409,
    );
  }
}
