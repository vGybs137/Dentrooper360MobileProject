import { DatabaseProvider } from "@nozbe/watermelondb/react";
import type { Database } from "@nozbe/watermelondb";
import {
  createContext,
  useContext,
  useEffect,
  useLayoutEffect,
  useMemo,
  useState,
  type ReactNode,
} from "react";

import { clinicDatabaseManager } from "@/core/database/ClinicDatabaseManager";
import { flushPendingClinicSqliteDeletes } from "@/core/database/clinicSqliteFiles";
import { sameCustomerId } from "@/helpers/auth/customerId";
import { clearScheduleAppointmentsPrefetch } from "@/features/appointments/services/prefetchScheduleAppointments";
import { selectClinicSessionDatabase } from "./clinicSessionDatabase";
import {
  hydrateActiveClinicSyncStatus,
  useAccessToken,
  useAuthStore,
  useAuthUser,
  useCustomerId,
  useHasHydrated,
  useOfflineAccessGranted,
} from "@/stores";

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

function resolveManagerDatabase(customerId: string | null): Database | null {
  if (!customerId) {
    return null;
  }
  if (
    !sameCustomerId(clinicDatabaseManager.getActiveCustomerId(), customerId)
  ) {
    return null;
  }
  return clinicDatabaseManager.tryGetActive();
}

function sessionCanOpenDatabase(): boolean {
  const latest = useAuthStore.getState();
  return Boolean(
    latest.customerId &&
      latest.user &&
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
  const sessionMayOpenDatabase = Boolean(
    customerId && user && (accessToken || offlineAccessGranted),
  );
  const [database, setDatabase] = useState<Database | null>(null);
  const [readyCustomerId, setReadyCustomerId] = useState<string | null>(null);
  const [openFailed, setOpenFailed] = useState(false);
  const [openAttempt, setOpenAttempt] = useState(0);
  const [managerVersion, setManagerVersion] = useState(0);

  const managerCustomerId = hasHydrated
    ? clinicDatabaseManager.getActiveCustomerId()
    : null;
  const managerDatabase = hasHydrated
    ? clinicDatabaseManager.tryGetActive()
    : null;
  const resolvedDatabase = selectClinicSessionDatabase({
    customerId,
    hasHydrated,
    readyCustomerId,
    stateDatabase: database,
    managerCustomerId,
    managerDatabase,
  });
  const isDatabaseReady = Boolean(customerId && resolvedDatabase);

  useEffect(
    () =>
      clinicDatabaseManager.subscribe(() => {
        setManagerVersion((version) => version + 1);
      }),
    [],
  );

  useLayoutEffect(() => {
    if (!customerId || !resolvedDatabase) {
      return;
    }
    if (
      !sameCustomerId(readyCustomerId, customerId) ||
      database !== resolvedDatabase
    ) {
      setDatabase(resolvedDatabase);
      setReadyCustomerId(customerId);
      setOpenFailed(false);
    }
  }, [customerId, database, readyCustomerId, resolvedDatabase]);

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
        if (!customerId || !useAuthStore.getState().user) {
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

      const existing = resolveManagerDatabase(customerId);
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
  }, [customerId, hasHydrated, openAttempt, sessionMayOpenDatabase, user]);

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
      managerVersion,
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
