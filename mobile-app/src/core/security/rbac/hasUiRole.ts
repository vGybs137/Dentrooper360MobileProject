import { useAuthStore } from "../state/authStore";

import { matchUiRole } from "./matchUiRole";

/** Soft UI hint — never authorize PHI or sync from this alone. */
export function hasUiRole(...roles: string[]): boolean {
  return matchUiRole(useAuthStore.getState().user?.roleName, ...roles);
}
