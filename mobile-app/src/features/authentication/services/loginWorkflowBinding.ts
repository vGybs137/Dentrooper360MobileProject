export type LoginWorkflowPort = {
  /** Wipes all local data when the forced-wipe recovery flag is set. Resolves true when it wiped. */
  clearForcedApplicationData: () => Promise<boolean>;
  /** Warms the schedule cache before the first schedule screen renders. */
  prepareScheduleEntry: () => Promise<void>;
};

let boundPort: LoginWorkflowPort | null = null;

/**
 * Application workflows the login screen triggers. Bootstrap binds it before
 * the first render, so authentication never imports bootstrap or other features.
 */
export const loginWorkflowBinding = {
  bind(port: LoginWorkflowPort): void {
    boundPort = port;
  },
  require(): LoginWorkflowPort {
    if (!boundPort) {
      throw new Error(
        "Login workflow is not bound. Bootstrap must bind it before the login screen mounts.",
      );
    }
    return boundPort;
  },
};
