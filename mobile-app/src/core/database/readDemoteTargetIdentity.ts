import { canonicalCustomerId, canonicalOperatorId } from "@/shared";

import { operatorStoreKey } from "./operatorStoreKey";
import {
  readActiveOperatorScope,
  type ActiveOperatorScope,
} from "./readActiveOperatorScope";

export type DemoteTargetIdentity = {
  captured: ActiveOperatorScope;
  customerId: string;
  operatorId: string;
  targetKey: string;
};

/** Canonical customer/operator identity for a demotion request. */
export function readDemoteTargetIdentity(
  customerId: string,
  operatorId: string,
): DemoteTargetIdentity | null {
  const captured = readActiveOperatorScope();
  const normalized = canonicalCustomerId(customerId);
  const targetOperatorId = canonicalOperatorId(operatorId);
  if (!normalized || !targetOperatorId || !captured) {
    return null;
  }
  if (captured.operatorId !== targetOperatorId) {
    return null;
  }
  const targetKey = operatorStoreKey(normalized, targetOperatorId);
  if (!targetKey) {
    return null;
  }
  return {
    captured,
    customerId: normalized,
    operatorId: targetOperatorId,
    targetKey,
  };
}
