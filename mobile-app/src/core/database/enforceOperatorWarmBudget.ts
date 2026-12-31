import { isWarmLruDemoteEnabled } from "@/shared";

import { getFreeDiskBytes } from "./getFreeDiskBytes";
import {
  operatorIdFromOperatorStoreKey,
  operatorStoreKey,
} from "./operatorStoreKey";
import { listWarmClinicsByLru } from "./registry/listWarmClinicsByLru";
import { recordWarmCount } from "./warmClinicMetrics";
import { resolveWarmClinicPolicy } from "./warmClinicPolicy";
import type { DemoteClinicResult } from "./demoteOperatorClinicDatabase";

type WarmBudgetContext = {
  demoteClinic: (
    customerId: string,
    operatorId: string,
  ) => Promise<DemoteClinicResult>;
};

/** Evicts non-active warm operator stores until the warm-clinic budget is met. */
export async function enforceOperatorWarmBudget(
  context: WarmBudgetContext,
  activeStoreKey: string | null,
): Promise<void> {
  if (!isWarmLruDemoteEnabled()) {
    const warm = await listWarmClinicsByLru();
    recordWarmCount(warm.length);
    return;
  }

  const policy = resolveWarmClinicPolicy();
  const maxAttempts = 8;
  const liveOperatorId = operatorIdFromOperatorStoreKey(activeStoreKey);
  if (!activeStoreKey || !liveOperatorId) {
    const warm = await listWarmClinicsByLru();
    recordWarmCount(warm.length);
    return;
  }

  for (let attempt = 0; attempt < maxAttempts; attempt += 1) {
    const warm = await listWarmClinicsByLru();
    recordWarmCount(warm.length);

    const freeDisk = await getFreeDiskBytes();
    const overCount = warm.length > policy.maxWarmClinics;
    const lowDisk =
      freeDisk != null && freeDisk < policy.minFreeDiskBytes && warm.length > 1;

    if (!overCount && !lowDisk) {
      return;
    }

    const victim = warm.find((entry) => {
      if (entry.operatorId !== liveOperatorId) {
        return false;
      }
      const key = operatorStoreKey(entry.customerId, entry.operatorId);
      return key !== activeStoreKey;
    });
    if (!victim?.operatorId) {
      return;
    }

    const result = await context.demoteClinic(
      victim.customerId,
      victim.operatorId,
    );
    if (result !== "demoted") {
      return;
    }
  }
}
