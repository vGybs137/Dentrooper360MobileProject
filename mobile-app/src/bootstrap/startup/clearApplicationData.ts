import {
  clearClinicRegistry,
  clinicDatabaseManager,
  loadClinicRegistry,
  waitForAllClinicSyncsIdle,
} from "@/core/database";
import {
  clearAllSecurityState,
  clearClinicCredentials,
  clearDeviceId,
  DEFAULT_APP_LOCK_TIMEOUT_MS,
  useAppLockStore,
  useAuthStore,
} from "@/core/security";
import {
  cancelRequestSync,
  stopConnectivitySync,
  stopPeriodicSync,
  useSyncStatusStore,
} from "@/core/sync";
import {
  applyThemeColorScheme,
  useThemePreferencesStore,
} from "@/design-system";
import {
  toDayKey,
  todayCalendarDate,
  useAddAppointmentStore,
  useCalendarSelectionStore,
  useSchedulePreferencesStore,
  useScheduleViewModeStore,
} from "@/features/appointments";
import {
  DEFAULT_PATIENT_COUNTRY_CODE,
  useAddPatientStore,
  usePatientPreferencesStore,
} from "@/features/patients";
import { usePrivacyPreferencesStore } from "@/features/settings";
import {
  applyRtlForLocale,
  changeAppLanguage,
  DEFAULT_LOCALE,
  useLocalePreferencesStore,
} from "@/localization";

/**
 * Local wipe for development / support / recovery.
 * Drains in-flight syncs, deletes every known clinic DB + registry, clears
 * pairing secrets, auth / preference stores, and device id.
 * Caller should clear React Query and navigate to onboarding after this resolves.
 */
function stopAllSyncDrivers(): void {
  stopPeriodicSync();
  stopConnectivitySync();
  cancelRequestSync();
}

export async function clearApplicationData(): Promise<void> {
  stopAllSyncDrivers();
  await waitForAllClinicSyncsIdle();

  const registry = await loadClinicRegistry();
  const customerIds = new Set<string>();
  for (const id of Object.keys(registry.clinics)) {
    customerIds.add(id);
  }
  const activeCustomerId = useAuthStore.getState().customerId;
  if (activeCustomerId) {
    customerIds.add(activeCustomerId);
  }

  for (const customerId of customerIds) {
    await clearClinicCredentials(customerId);
  }

  // Stop ClinicSessionProvider from reopening SQLite while we unlink files.
  clinicDatabaseManager.beginExclusiveWipe();
  try {
    useAuthStore.getState().setCustomerId(null);
    await new Promise((resolve) => setTimeout(resolve, 50));

    await clinicDatabaseManager.resetAll();
    await clearClinicRegistry();

    await clearAllSecurityState();
    await useAuthStore.persist.clearStorage();
  } finally {
    clinicDatabaseManager.endExclusiveWipe();
  }

  useSyncStatusStore.setState({
    lastSuccessfulSyncAt: null,
    syncWifiOnly: false,
    isOfflineMode: false,
  });
  await useSyncStatusStore.persist.clearStorage();

  useSchedulePreferencesStore.setState({
    defaultCalendarView: "last",
    hourFormat: "12h",
    weekStartsOn: 1,
    lastViewMode: "month",
    defaultLocationId: null,
    defaultLocationIdByCustomer: {},
    legacyDefaultLocationId: null,
    defaultAppointmentDurationMinutes: 60,
  });
  await useSchedulePreferencesStore.persist.clearStorage();

  usePatientPreferencesStore.setState({
    defaultCountryCode: DEFAULT_PATIENT_COUNTRY_CODE,
  });
  await usePatientPreferencesStore.persist.clearStorage();

  usePrivacyPreferencesStore.setState({
    hideInAppSwitcher: true,
  });
  await usePrivacyPreferencesStore.persist.clearStorage();

  useThemePreferencesStore.setState({
    mode: "system",
    appliedMode: "system",
    isSwitching: false,
  });
  applyThemeColorScheme("system");
  await useThemePreferencesStore.persist.clearStorage();

  useLocalePreferencesStore.setState({
    mode: "system",
    resolvedLocale: DEFAULT_LOCALE,
  });
  await changeAppLanguage(DEFAULT_LOCALE);
  applyRtlForLocale(DEFAULT_LOCALE);
  await useLocalePreferencesStore.persist.clearStorage();

  useAppLockStore.setState({
    enabled: false,
    timeoutMs: DEFAULT_APP_LOCK_TIMEOUT_MS,
    biometricLoginEnabled: false,
    biometricLoginDeclined: false,
    isLocked: false,
    lastUnlockedAt: null,
    backgroundedAt: null,
    passwordFallback: false,
  });
  await useAppLockStore.persist.clearStorage();

  useAddAppointmentStore.getState().dismissImmediately();
  useAddPatientStore.setState({
    isPresented: false,
    step: "essentials",
    editingPatientId: null,
  });
  useCalendarSelectionStore.setState({
    selectedDayKey: toDayKey(todayCalendarDate()),
  });
  useScheduleViewModeStore.setState({ viewMode: "month" });

  await clearDeviceId();
}
