import type { QueryClient } from "@tanstack/react-query";

import { clinicDatabaseManager } from "@/core/database";
import type { AuthSession } from "@/core/security";
import { hydrateActiveClinicSyncStatus } from "@/core/sync";

import { ClinicSwitchError } from "./ClinicSwitchError";
import { persistSession } from "./persistSession";
import {
  isRecyclingTokens,
  recycleTokens,
} from "./refresh/sessionRefresh";
import { restoreClinicProviderSession } from "./restoreClinicProviderSession";
import { sessionMessagesBinding } from "./sessionMessagesBinding";
import { sessionUiBinding } from "./sessionUiBinding";

async function waitForInFlightRefresh(): Promise<void> {
  if (!isRecyclingTokens()) {
    return;
  }

  try {
    await recycleTokens();
  } catch {
    // The handoff commits the target clinic. A failed refresh must not block it.
  }
}

export async function finishClinicHandoff(
  targetId: string,
  session: AuthSession,
  queryClient: QueryClient | undefined,
  skipSync: boolean,
  capturedEpoch: number,
): Promise<{ shouldSync: boolean }> {
  sessionUiBinding.require().tearDownClinicUi(queryClient);
  await waitForInFlightRefresh();
  await persistSession(session, targetId, { capturedEpoch });
  await clinicDatabaseManager.releaseOpenDatabases();
  const providerRestored = await restoreClinicProviderSession(targetId);
  const wasCold = providerRestored
    ? await clinicDatabaseManager.wasColdBeforeOpen(targetId)
    : false;
  if (wasCold && skipSync) {
    throw new ClinicSwitchError(
      sessionMessagesBinding.get().clinicColdNeedsOnline(),
    );
  }
  if (providerRestored) {
    await clinicDatabaseManager.setActive(targetId);
    await hydrateActiveClinicSyncStatus(targetId);
  } else {
    await hydrateActiveClinicSyncStatus(null);
  }

  return { shouldSync: providerRestored && (wasCold || !skipSync) };
}
