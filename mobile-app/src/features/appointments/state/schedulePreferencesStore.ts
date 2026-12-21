import { create } from "zustand";
import {
  createJSONStorage,
  persist,
  type PersistStorage,
} from "zustand/middleware";

import { getItem, setItem, useAuthStore } from "@/core/security";
import { canonicalCustomerId } from "@/shared";

import { SCHEDULE_PREFERENCES_STORE_KEY } from "../constants/scheduleStorage.constants";
import type { WeekdayIndex } from "../utils/calendar";
import { readScopedDefaultLocationId } from "../utils/readScopedDefaultLocationId";
import type { LocationByCustomer } from "../utils/scopeDefaultLocation.types";
import { scopeDefaultLocationId } from "../utils/scopeDefaultLocationId";

export type ScheduleViewMode = "month" | "week" | "day";

/** Fixed default view, or remember the last view the user opened. */
export type DefaultCalendarView = "last" | ScheduleViewMode;

export type HourFormat = "12h" | "24h";

export const DEFAULT_APPOINTMENT_DURATION_OPTIONS = [
  15, 30, 45, 60, 90,
] as const;

export type DefaultAppointmentDurationMinutes =
  (typeof DEFAULT_APPOINTMENT_DURATION_OPTIONS)[number];

type PersistedSchedulePreferences = {
  defaultCalendarView: DefaultCalendarView;
  hourFormat: HourFormat;
  weekStartsOn: WeekdayIndex;
  /** Last view the user selected in the schedule drawer. */
  lastViewMode: ScheduleViewMode;
  /**
   * Legacy single location. Kept only until it can be assigned to a clinic.
   * Readers use {@link defaultLocationIdByCustomer}.
   */
  defaultLocationId: string | null;
  /** Preferred location for new appointments, keyed by customer id. */
  defaultLocationIdByCustomer: LocationByCustomer;
  /** Default length for new appointment slots. */
  defaultAppointmentDurationMinutes: DefaultAppointmentDurationMinutes;
};

type SchedulePreferencesState = PersistedSchedulePreferences & {
  hasHydrated: boolean;
  setHasHydrated: (value: boolean) => void;
  setDefaultCalendarView: (value: DefaultCalendarView) => void;
  setHourFormat: (value: HourFormat) => void;
  setWeekStartsOn: (value: WeekdayIndex) => void;
  setLastViewMode: (value: ScheduleViewMode) => void;
  legacyDefaultLocationId: string | null;
  setDefaultLocationId: (value: string | null) => void;
  setDefaultAppointmentDurationMinutes: (
    value: DefaultAppointmentDurationMinutes,
  ) => void;
};

const securePersistStorage: PersistStorage<PersistedSchedulePreferences> =
  createJSONStorage<PersistedSchedulePreferences>(() => ({
    getItem: (name) => getItem(name),
    setItem: (name, value) => setItem(name, value),
    removeItem: (name) => setItem(name, null),
  }))!;

function isDurationOption(
  value: number,
): value is DefaultAppointmentDurationMinutes {
  return (DEFAULT_APPOINTMENT_DURATION_OPTIONS as readonly number[]).includes(
    value,
  );
}

export const useSchedulePreferencesStore = create<SchedulePreferencesState>()(
  persist(
    (set, get) => ({
      defaultCalendarView: "last",
      hourFormat: "12h",
      weekStartsOn: 1,
      lastViewMode: "month",
      defaultLocationId: null,
      defaultLocationIdByCustomer: {},
      legacyDefaultLocationId: null,
      defaultAppointmentDurationMinutes: 60,
      hasHydrated: false,
      setHasHydrated: (value) => set({ hasHydrated: value }),
      setDefaultCalendarView: (defaultCalendarView) => {
        if (get().defaultCalendarView === defaultCalendarView) return;
        set({ defaultCalendarView });
      },
      setHourFormat: (hourFormat) => {
        if (get().hourFormat === hourFormat) return;
        set({ hourFormat });
      },
      setWeekStartsOn: (weekStartsOn) => {
        if (get().weekStartsOn === weekStartsOn) return;
        set({ weekStartsOn });
      },
      setLastViewMode: (lastViewMode) => {
        if (get().lastViewMode === lastViewMode) return;
        set({ lastViewMode });
      },
      setDefaultLocationId: (defaultLocationId) => {
        const key = canonicalCustomerId(useAuthStore.getState().customerId);
        if (!key) {
          return;
        }
        const current = get().defaultLocationIdByCustomer;
        if (
          current[key] === defaultLocationId &&
          get().legacyDefaultLocationId == null
        ) {
          return;
        }
        set({
          defaultLocationIdByCustomer: {
            ...current,
            [key]: defaultLocationId,
          },
          legacyDefaultLocationId: null,
          defaultLocationId: null,
        });
      },
      setDefaultAppointmentDurationMinutes: (
        defaultAppointmentDurationMinutes,
      ) => {
        if (
          get().defaultAppointmentDurationMinutes ===
          defaultAppointmentDurationMinutes
        ) {
          return;
        }
        set({ defaultAppointmentDurationMinutes });
      },
    }),
    {
      name: SCHEDULE_PREFERENCES_STORE_KEY,
      storage: securePersistStorage,
      partialize: ({
        defaultCalendarView,
        hourFormat,
        weekStartsOn,
        lastViewMode,
        defaultLocationId,
        defaultLocationIdByCustomer,
        legacyDefaultLocationId,
        defaultAppointmentDurationMinutes,
      }) => ({
        defaultCalendarView,
        hourFormat,
        weekStartsOn,
        lastViewMode,
        defaultLocationId: legacyDefaultLocationId ?? defaultLocationId,
        defaultLocationIdByCustomer,
        defaultAppointmentDurationMinutes,
      }),
      merge: (persisted, current) => {
        const stored =
          (persisted as Partial<PersistedSchedulePreferences> | undefined) ??
          {};
        const duration = stored.defaultAppointmentDurationMinutes ?? 60;
        const activeCustomerId = useAuthStore.persist.hasHydrated()
          ? useAuthStore.getState().customerId
          : undefined;
        const scoped = scopeDefaultLocationId({
          storedLocationId: stored.defaultLocationId,
          storedByCustomer: stored.defaultLocationIdByCustomer,
          activeCustomerId,
        });
        return {
          ...current,
          defaultCalendarView:
            stored.defaultCalendarView ?? current.defaultCalendarView,
          hourFormat: stored.hourFormat ?? current.hourFormat,
          weekStartsOn: stored.weekStartsOn ?? current.weekStartsOn,
          lastViewMode: stored.lastViewMode ?? current.lastViewMode,
          defaultLocationId: scoped.legacyLocationId,
          defaultLocationIdByCustomer: scoped.byCustomer,
          legacyDefaultLocationId: scoped.legacyLocationId,
          defaultAppointmentDurationMinutes: isDurationOption(duration)
            ? duration
            : 60,
        };
      },
      onRehydrateStorage: () => (state) => {
        state?.setHasHydrated(true);
        if (useAuthStore.persist.hasHydrated()) {
          finalizeLegacyDefaultLocation();
        }
      },
    },
  ),
);

export function useDefaultCalendarView() {
  return useSchedulePreferencesStore((state) => state.defaultCalendarView);
}

export function useHourFormat() {
  return useSchedulePreferencesStore((state) => state.hourFormat);
}

export function useWeekStartsOn() {
  return useSchedulePreferencesStore((state) => state.weekStartsOn);
}

export function getDefaultLocationId(): string | null {
  return readScopedDefaultLocationId(
    useSchedulePreferencesStore.getState().defaultLocationIdByCustomer,
    useAuthStore.getState().customerId,
  );
}

export function useDefaultLocationId() {
  const customerId = useAuthStore((state) => state.customerId);
  const byCustomer = useSchedulePreferencesStore(
    (state) => state.defaultLocationIdByCustomer,
  );
  return readScopedDefaultLocationId(byCustomer, customerId);
}

/** Assign or drop a legacy location once the signed-in clinic is known. */
export function finalizeLegacyDefaultLocation(): void {
  if (!useAuthStore.persist.hasHydrated()) {
    return;
  }

  const state = useSchedulePreferencesStore.getState();
  const legacy = state.legacyDefaultLocationId ?? state.defaultLocationId;
  if (!legacy) {
    return;
  }

  const scoped = scopeDefaultLocationId({
    storedLocationId: legacy,
    storedByCustomer: state.defaultLocationIdByCustomer,
    activeCustomerId: useAuthStore.getState().customerId,
  });
  useSchedulePreferencesStore.setState({
    defaultLocationIdByCustomer: scoped.byCustomer,
    legacyDefaultLocationId: scoped.legacyLocationId,
    defaultLocationId: scoped.legacyLocationId,
  });
}

useAuthStore.persist.onFinishHydration(() => {
  finalizeLegacyDefaultLocation();
});

export function useDefaultAppointmentDurationMinutes() {
  return useSchedulePreferencesStore(
    (state) => state.defaultAppointmentDurationMinutes,
  );
}

export function getDefaultAppointmentDurationMinutes(): DefaultAppointmentDurationMinutes {
  return useSchedulePreferencesStore.getState()
    .defaultAppointmentDurationMinutes;
}

export function useSchedulePreferencesHasHydrated() {
  return useSchedulePreferencesStore((state) => state.hasHydrated);
}

/** Prefer the saved default when it still exists; otherwise the first available. */
export function resolveDefaultLocationId(
  availableIds: readonly string[],
  preferredId: string | null = getDefaultLocationId(),
): string | null {
  if (preferredId && availableIds.includes(preferredId)) {
    return preferredId;
  }
  return availableIds[0] ?? null;
}

/** Resolved view to open: fixed preference, or last used when set to "last". */
export function resolveInitialScheduleViewMode(
  state: Pick<
    PersistedSchedulePreferences,
    "defaultCalendarView" | "lastViewMode"
  > = useSchedulePreferencesStore.getState(),
): ScheduleViewMode {
  if (state.defaultCalendarView === "last") {
    return state.lastViewMode;
  }
  return state.defaultCalendarView;
}
