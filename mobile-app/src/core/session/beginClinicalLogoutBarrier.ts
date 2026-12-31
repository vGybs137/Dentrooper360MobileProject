import { clinicDatabaseManager } from "@/core/database";
import { useProviderSessionStore } from "@/core/security";

/** Immediate in-memory clinical-access barrier. Does not wait for storage or network. */
export function beginClinicalLogoutBarrier(): void {
  const provider = useProviderSessionStore.getState();
  if (!provider.logoutInProgress) {
    provider.beginLogout();
  }
  clinicDatabaseManager.sealActiveAccess();
}
