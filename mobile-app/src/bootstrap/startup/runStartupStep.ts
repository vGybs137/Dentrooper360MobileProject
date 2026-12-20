import type { StartupHref, StartupStep } from "./resolveStartupStep";

export type StartupActions = {
  navigate: (href: StartupHref) => void;
  hideSplash: () => Promise<void>;
  lockApp: () => void;
  enterSchedule: (offline: boolean) => Promise<void>;
  startRestore: (customerId: string) => void;
  clearSession: () => Promise<void>;
};

/** Mutable flag set by the effect cleanup; async steps check it before navigating. */
export type StartupCancellation = { cancelled: boolean };

export function runStartupStep(
  step: StartupStep,
  actions: StartupActions,
  cancellation: StartupCancellation,
): void {
  switch (step.kind) {
    case "wait":
      return;
    case "navigate":
      actions.navigate(step.href);
      return;
    case "hideSplash":
      void actions.hideSplash();
      return;
    case "lock":
      if (!step.isLocked) {
        actions.lockApp();
      }
      void actions.hideSplash();
      return;
    case "enterSchedule":
      void actions.enterSchedule(step.offline);
      return;
    case "restore":
      actions.startRestore(step.customerId);
      return;
    case "clearSessionThenNavigate":
      void (async () => {
        await actions.clearSession();
        if (!cancellation.cancelled) {
          actions.navigate(step.href);
        }
      })();
      return;
  }
}
