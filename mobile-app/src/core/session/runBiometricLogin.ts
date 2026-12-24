import type { AuthSession } from "@/core/security";

export type BiometricLoginResult =
  | { status: "signed_in"; session: AuthSession }
  | { status: "cancelled" }
  | { status: "unavailable" }
  | { status: "no_session" };

export type BiometricLoginSteps = {
  canOffer: () => Promise<boolean>;
  hasStoredProvider: () => boolean;
  authenticate: () => Promise<boolean>;
  restore: () => Promise<AuthSession | null>;
  hasActiveProviderSession: () => boolean;
  markUnlocked: () => void;
};

/**
 * Local verification only unlocks the provider already stored on this device.
 * It never signs in a provider: without a restorable provider session the result
 * is `no_session` and the caller shows the password login.
 */
export async function runBiometricLogin(
  steps: BiometricLoginSteps,
): Promise<BiometricLoginResult> {
  if (!(await steps.canOffer())) {
    return { status: "unavailable" };
  }
  if (!steps.hasStoredProvider()) {
    return { status: "no_session" };
  }
  if (!(await steps.authenticate())) {
    return { status: "cancelled" };
  }

  const session = await steps.restore();
  if (!session || !steps.hasActiveProviderSession()) {
    return { status: "no_session" };
  }

  steps.markUnlocked();
  return { status: "signed_in", session };
}
