import { type Href, useRouter } from "expo-router";
import { useForm } from "react-hook-form";
import { useEffect, useState } from "react";
import { useQueryClient } from "@tanstack/react-query";

import { queryKeys } from "@/constants/queryKeys";
import { canonicalCustomerId, sameCustomerId } from "@/helpers/auth/customerId";
import { isTerminalRefreshFailure } from "@/core/session/refresh/refreshFailure";
import { prepareScheduleAppointments } from "@/helpers/schedule/prefetchScheduleAppointments";
import { useIsOnline } from "@/core/sync/hooks/useIsOnline";
import { useLoginMutation } from "@/hooks/auth/useLoginMutation";
import { useStartupSync } from "@/core/sync/hooks/useStartupSync";
import { t } from "@/localization";
import { loginWithBiometrics, offerBiometricLogin } from "@/core/session";
import {
  markAppUnlocked,
  useAppLockStore,
  useAuthStore,
  useCustomerId,
} from "@/stores";
import { ApiError } from "@/core/api/types";

type LoginFields = {
  username: string;
  password: string;
};

export function useLoginForm(options?: { customerId?: string | null }) {
  const router = useRouter();
  const queryClient = useQueryClient();
  const storeCustomerId = useCustomerId();
  const customerId =
    canonicalCustomerId(options?.customerId) ?? storeCustomerId;
  const isOnline = useIsOnline();
  const [isPasswordVisible, setIsPasswordVisible] = useState(false);
  const [hasSignedIn, setHasSignedIn] = useState(false);
  const [isBiometricSigningIn, setIsBiometricSigningIn] = useState(false);
  const [biometricError, setBiometricError] = useState<string | undefined>();
  const hasRefreshCredential = useAuthStore(
    (state) => state.hasRefreshCredential,
  );
  const hasHydrated = useAuthStore((state) => state.hasHydrated);
  const canUseBiometricLogin =
    hasHydrated &&
    hasRefreshCredential &&
    Boolean(customerId) &&
    sameCustomerId(customerId, storeCustomerId);

  const form = useForm<LoginFields>({
    defaultValues: { username: "", password: "" },
    mode: "onChange",
  });

  const loginMutation = useLoginMutation(customerId);

  const {
    isPending: isSyncing,
    isSuccess: isSyncComplete,
    isError: isSyncFailed,
    isFetchedAfterMount: hasSyncedThisVisit,
    refetch: retrySync,
    isFetching: isRetryingSync,
  } = useStartupSync(hasSignedIn);

  const isSigningIn = loginMutation.isPending;
  const isSyncingNow =
    hasSignedIn && (isSyncing || isRetryingSync || !hasSyncedThisVisit);
  const isAppReady =
    hasSignedIn && hasSyncedThisVisit && isSyncComplete && !isSyncFailed;
  const loginError =
    biometricError ??
    (loginMutation.error instanceof ApiError
      ? loginMutation.error.message
      : loginMutation.isError
        ? t("auth:login.error.generic")
        : undefined);

  useEffect(() => {
    if (!hasHydrated) {
      return;
    }
    void (async () => {
      const {
        FORCE_CLEAR_APPLICATION_DATA_ON_LAUNCH,
        clearApplicationData,
      } = await import("@/helpers/sync/clearApplicationData");

      if (FORCE_CLEAR_APPLICATION_DATA_ON_LAUNCH) {
        console.warn("[wipe] Clearing all local application data…");
        await clearApplicationData();
        router.replace("/(auth)/onboarding" as Href);
        return;
      }

      const { reconcilePairedClinicBinding } = await import(
        "@/core/session/reconcilePairedClinicBinding"
      );
      await reconcilePairedClinicBinding();
    })();
  }, [hasHydrated, router]);

  useEffect(() => {
    if (!isAppReady) return;
    void prepareScheduleAppointments();
  }, [isAppReady]);

  return {
    customerId,
    form,
    isOnline,
    isPasswordVisible,
    hasSignedIn,
    isSigningIn,
    isSyncingNow,
    isAppReady,
    isSyncFailed,
    isRetryingSync,
    loginError,
    isBiometricSigningIn,
    canUseBiometricLogin,
    togglePasswordVisibility: () => {
      setIsPasswordVisible((visible) => !visible);
    },
    submit: form.handleSubmit((data) => {
      if (!isOnline) {
        return;
      }

      loginMutation.mutate(
        { username: data.username.trim(), password: data.password },
        {
          onSuccess: () => {
            void queryClient.invalidateQueries({
              queryKey: queryKeys.auth.clinics,
            });
            void queryClient.invalidateQueries({
              queryKey: queryKeys.auth.clinicRegistry,
            });
            void offerBiometricLogin().finally(() => {
              setHasSignedIn(true);
            });
          },
        },
      );
    }),
    signInWithBiometrics: () => {
      if (
        !canUseBiometricLogin ||
        isBiometricSigningIn ||
        hasSignedIn ||
        isSigningIn
      ) {
        return;
      }

      setBiometricError(undefined);
      setIsBiometricSigningIn(true);
      void loginWithBiometrics()
        .then((result) => {
          if (result.status === "signed_in") {
            useAppLockStore.getState().setBiometricLoginEnabled(true);
            void queryClient.invalidateQueries({
              queryKey: queryKeys.auth.clinics,
            });
            void queryClient.invalidateQueries({
              queryKey: queryKeys.auth.clinicRegistry,
            });
            setHasSignedIn(true);
            return;
          }

          if (result.status === "unavailable") {
            setBiometricError(t("auth:login.error.biometricUnavailable"));
            return;
          }

          if (result.status === "no_session") {
            setBiometricError(t("auth:login.error.biometricNoSession"));
          }
        })
        .catch((error: unknown) => {
          if (isTerminalRefreshFailure(error)) {
            setBiometricError(t("auth:login.error.biometricNoSession"));
            return;
          }

          setBiometricError(
            error instanceof ApiError
              ? error.message
              : t("sync:network.unableReach"),
          );
        })
        .finally(() => {
          setIsBiometricSigningIn(false);
        });
    },
    dismissLoginError: () => {
      setBiometricError(undefined);
      loginMutation.reset();
    },
    retrySync: () => {
      const current = useAuthStore.getState().customerId;
      const aligned = canonicalCustomerId(current);
      if (aligned && current !== aligned) {
        useAuthStore.getState().setCustomerId(aligned);
      }
      void retrySync();
    },
    backToSignIn: () => {
      setHasSignedIn(false);
    },
    continueToApp: () => {
      void (async () => {
        markAppUnlocked();
        await queryClient.invalidateQueries({
          queryKey: queryKeys.auth.clinics,
        });
        await queryClient.invalidateQueries({
          queryKey: queryKeys.auth.clinicRegistry,
        });
        await prepareScheduleAppointments();
        router.replace("/(tabs)/schedule" as Href);
      })();
    },
    goToQrScanner: () => {
      router.replace("/(auth)/qr-scanner" as Href);
    },
  };
}

export type LoginFormState = ReturnType<typeof useLoginForm>;
