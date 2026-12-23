import { sessionUiBinding } from "./sessionUiBinding";

/** Drops in-memory UI and server caches from the signed-in provider. */
export function clearUserRuntimeState(): void {
  sessionUiBinding.require().clearUserRuntimeState();
}
