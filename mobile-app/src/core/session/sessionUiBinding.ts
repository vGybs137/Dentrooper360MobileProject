import type { QueryClient } from "@tanstack/react-query";

export type SessionUiPort = {
  /** Drops in-memory UI and server caches from the signed-in provider. */
  clearUserRuntimeState: () => void;
  /** Closes clinic-scoped sheets, selection and caches before a clinic handoff. */
  tearDownClinicUi: (queryClient?: QueryClient) => void;
};

let boundPort: SessionUiPort | null = null;

/**
 * Feature UI teardown for session transitions. Bootstrap binds it before the
 * first render, so core/session never imports feature state.
 */
export const sessionUiBinding = {
  bind(port: SessionUiPort): void {
    boundPort = port;
  },
  require(): SessionUiPort {
    if (!boundPort) {
      throw new Error(
        "Session UI teardown is not bound. Bootstrap must bind it before session changes.",
      );
    }
    return boundPort;
  },
};
