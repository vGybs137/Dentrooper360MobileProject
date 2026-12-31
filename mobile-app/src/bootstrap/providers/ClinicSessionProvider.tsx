import type { Database } from "@nozbe/watermelondb";
import {
  createContext,
  useContext,
  useEffect,
  useMemo,
  useState,
  type ReactNode,
} from "react";

import {
  clinicDatabaseManager,
  flushPendingClinicSqliteDeletes,
} from "@/core/database";
import {
  useAccessToken,
  useAuthStore,
  useAuthUser,
  useCustomerId,
  useHasActiveProviderSession,
  useHasHydrated,
  useOfflineAccessGranted,
  useProviderSessionStore,
} from "@/core/security";
import { hydrateActiveClinicSyncStatus } from "@/core/sync";
import { clearScheduleAppointmentsPrefetch } from "@/features/appointments";
import { sameCustomerId } from "@/shared";

import { selectClinicSessionDatabase } from "./clinicSessionDatabase";

type ClinicSessionValue = {
  customerId: string | null;
  database: Database | null;
  isDatabaseReady: boolean;
  openFailed: boolean;
  retryOpen: () => void;
};

const ClinicSessionContext = createContext<ClinicSessionValue>({
  customerId: null,
  database: null,
  isDatabaseReady: false,
  openFailed: false,
  retryOpen: () => undefined,
});

export function useClinicSession(): ClinicSessionValue {
  return useContext(ClinicSessionContext);
}

type ClinicSessionProviderProps = {
  children: ReactNode;
};

function resolveManagerDatabase(
  customerId: string | null,
  operatorId: string | null,
): Database | null {
  if (!customerId || !operatorId) {
    return null;
  }
  if (
    !sameCustomerId(clinicDatabaseManager.getActiveCustomerId(), customerId) ||
    clinicDatabaseManager.getActiveOperatorId() !== operatorId
  ) {
    return null;
  }
  return clinicDatabaseManager.tryGetActive();
}

function sessionCanOpenDatabase(): boolean {
  const latest = useAuthStore.getState();
  const provider = useProviderSessionStore.getState();
  return Boolean(
    latest.customerId &&
      latest.user?.operatorId &&
      !latest.logoutInProgress &&
      !provider.logoutInProgress &&
      (latest.accessToken || latest.offlineAccessGranted),
  );
}

/**
 * Opens the active clinic SQLite and publishes it on context.
 * Does not wrap children in DatabaseProvider — that belongs in
 * {@link ClinicDatabaseBoundary} on clinic routes only, so auth pairing/login
 * are not remounted when customerId or auth state changes.
 */
export function ClinicSessionProvider({ children }: ClinicSessionProviderProps) {
  const hasHydrated = useHasHydrated();
  const customerId = useCustomerId();
  const user = useAuthUser();
  const accessToken = useAccessToken();
  const offlineAccessGranted = useOfflineAccessGranted();
  const hasProviderSession = useHasActiveProviderSession();
  const operatorId = user?.operatorId ?? null;
  const sessionMayOpenDatabase = Boolean(
    customerId &&
      user?.operatorId &&
      hasProviderSession &&
      (accessToken || offlineAccessGranted),
  );
  const [database, setDatabase] = useState<Database | null>(null);
  const [readyCustomerId, setReadyCustomerId] = useState<string | null>(null);
  const [openFailed, setOpenFailed] = useState(false);
  const [openAttempt, setOpenAttempt] = useState(0);
  const [, forceManagerRefresh] = useState(0);

  const managerCustomerId = hasHydrated
    ? clinicDatabaseManager.getActiveCustomerId()
    : null;
  const managerOperatorId = hasHydrated
    ? clinicDatabaseManager.getActiveOperatorId()
    : null;
  const managerDatabase = hasHydrated
    ? clinicDatabaseManager.tryGetActive()
    : null;
  const resolvedDatabase = selectClinicSessionDatabase({
    customerId,
    operatorId,
    hasHydrated,
    readyCustomerId,
    readyOperatorId: operatorId,
    stateDatabase: database,
    managerCustomerId,
    managerOperatorId,
    managerDatabase,
  });
  const isDatabaseReady = Boolean(customerId && resolvedDatabase);

  if (
    customerId &&
    resolvedDatabase &&
    (!sameCustomerId(readyCustomerId, customerId) ||
      database !== resolvedDatabase)
  ) {
    setDatabase(resolvedDatabase);
    setReadyCustomerId(customerId);
    setOpenFailed(false);
  }

  useEffect(
    () =>
      clinicDatabaseManager.subscribe(() => {
        forceManagerRefresh((version) => version + 1);
      }),
    [],
  );

  useEffect(() => {
    let cancelled = false;

    async function openClinicDatabase() {
      if (!hasHydrated) {
        return;
      }

      // Unlink SQLite files left locked by a previous wipe/remove before opening.
      await flushPendingClinicSqliteDeletes();
      if (cancelled) {
        return;
      }

      if (!sessionMayOpenDatabase) {
        if (cancelled || sessionCanOpenDatabase()) {
          return;
        }

        await clinicDatabaseManager.releaseOpenDatabases(
          () => cancelled || sessionCanOpenDatabase(),
        );
        if (cancelled || sessionCanOpenDatabase()) {
          return;
        }
        setDatabase(null);
        setReadyCustomerId(null);
        setOpenFailed(false);
        if (!customerId || !useAuthStore.getState().user?.operatorId) {
          clearScheduleAppointmentsPrefetch();
          void hydrateActiveClinicSyncStatus(null);
        }
        return;
      }

      if (clinicDatabaseManager.isExclusiveWipe()) {
        return;
      }

      if (!customerId) {
        return;
      }

      const existing = resolveManagerDatabase(customerId, operatorId);
      if (existing) {
        if (!cancelled) {
          setDatabase(existing);
          setReadyCustomerId(customerId);
          setOpenFailed(false);
        }
        return;
      }

      try {
        clearScheduleAppointmentsPrefetch();
        const nextDatabase =
          await clinicDatabaseManager.ensureActive(customerId);
        await hydrateActiveClinicSyncStatus(customerId);
        if (!cancelled) {
          setDatabase(nextDatabase);
          setReadyCustomerId(customerId);
          setOpenFailed(false);
        }
      } catch (error) {
        console.error("[ClinicSession] Failed to open clinic database", error);
        if (!cancelled) {
          setDatabase(null);
          setReadyCustomerId(null);
          setOpenFailed(true);
        }
      }
    }

    void openClinicDatabase();

    return () => {
      cancelled = true;
    };
  }, [
    customerId,
    hasHydrated,
    hasProviderSession,
    openAttempt,
    operatorId,
    sessionMayOpenDatabase,
    user,
  ]);

  const retryOpen = useMemo(
    () => () => {
      setOpenFailed(false);
      setOpenAttempt((attempt) => attempt + 1);
    },
    [],
  );

  const value = useMemo<ClinicSessionValue>(
    () => ({
      customerId,
      database: isDatabaseReady ? resolvedDatabase : null,
      isDatabaseReady,
      openFailed,
      retryOpen,
    }),
    [
      customerId,
      isDatabaseReady,
      openFailed,
      resolvedDatabase,
      retryOpen,
    ],
  );

  return (
    <ClinicSessionContext.Provider value={value}>
      {children}
    </ClinicSessionContext.Provider>
  );
}
