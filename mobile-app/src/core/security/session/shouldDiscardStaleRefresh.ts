import { sameCustomerId } from "@/shared";

/**
 * A refresh captured its clinic before the request. If a handoff has since
 * committed a different customer id, the refresh must not write or clear.
 */
export function shouldDiscardStaleRefresh(
  committedCustomerId: string | null | undefined,
  capturedCustomerId: string | null | undefined,
): boolean {
  return Boolean(
    committedCustomerId &&
      capturedCustomerId &&
      !sameCustomerId(committedCustomerId, capturedCustomerId),
  );
}
