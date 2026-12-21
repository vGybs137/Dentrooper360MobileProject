import { useCallback, useEffect, useRef, useState } from "react";

import { hideNativeSplash } from "./hideNativeSplash";
import { restoreStartupSession } from "./restoreStartupSession";

/** Tracks the one-shot saved-session restore attempted during startup. */
export function useSessionRestore(biometricLoginEnabled: boolean) {
  const restoreAttemptedRef = useRef(false);
  const isMountedRef = useRef(true);
  const [isRestoring, setIsRestoring] = useState(false);
  const [restoreFailed, setRestoreFailed] = useState(false);
  const [offlineEntryReady, setOfflineEntryReady] = useState(false);

  useEffect(() => {
    isMountedRef.current = true;
    return () => {
      isMountedRef.current = false;
    };
  }, []);

  const startRestore = useCallback((customerId: string) => {
    restoreAttemptedRef.current = true;
    setIsRestoring(true);
    if (biometricLoginEnabled) {
      void hideNativeSplash();
    }
    void restoreStartupSession({
      customerId,
      biometricLoginEnabled,
      isMounted: () => isMountedRef.current,
      onOfflineEntryReady: () => setOfflineEntryReady(true),
      onRestoreFailed: () => setRestoreFailed(true),
    }).finally(() => {
      if (isMountedRef.current) {
        setIsRestoring(false);
      }
    });
  }, [biometricLoginEnabled]);

  const retryRestore = useCallback(() => {
    restoreAttemptedRef.current = false;
    setRestoreFailed(false);
  }, []);

  return {
    isRestoring,
    restoreFailed,
    offlineEntryReady,
    restoreAttemptedRef,
    startRestore,
    retryRestore,
  };
}
