import { Q } from "@nozbe/watermelondb";
import type { Database } from "@nozbe/watermelondb";

import type Appointment from "@/core/database/models/Appointment";
import type Patient from "@/core/database/models/Patient";
import {
  computePatientListKpis,
  EMPTY_PATIENT_LIST_KPIS,
  type PatientListKpis,
} from "@/helpers/patients/patientKpis";
import type { PatientCardData } from "@/helpers/patients/patientDisplay";

import {
  buildNextVisitByPatient,
  mapPatientsWithNextVisit,
} from "./patientListSnapshot";

const PATIENT_LIST_COLUMNS = [
  "first_name",
  "father_name",
  "last_name",
  "country_code",
  "phone_number",
  "is_vip",
  "balance",
  "currency",
  "profile_photo",
  "file_date",
  "is_active",
] as const;

const UPCOMING_APPOINTMENT_COLUMNS = ["patient_id", "start_time"] as const;

/** Collapse observer bursts (sync apply) into one list remap. */
const PUBLISH_DEBOUNCE_MS = 32;

export type ActivePatientsSnapshot = {
  patients: PatientCardData[];
  kpis: PatientListKpis;
  isLoading: boolean;
  error: Error | null;
};

const EMPTY_PATIENTS: PatientCardData[] = [];

export const EMPTY_ACTIVE_PATIENTS_SNAPSHOT: ActivePatientsSnapshot = {
  patients: EMPTY_PATIENTS,
  kpis: EMPTY_PATIENT_LIST_KPIS,
  isLoading: true,
  error: null,
};

type SubscriptionLike = { unsubscribe: () => void };

type Session = {
  refs: number;
  snapshot: ActivePatientsSnapshot;
  listeners: Set<() => void>;
  setProviderId: (providerId: string | null) => void;
  stop: () => void;
};

const sessions = new Map<Database, Session>();
const pendingListeners = new Map<Database, Set<() => void>>();

function toError(err: unknown): Error {
  return err instanceof Error ? err : new Error(String(err));
}

function startSession(
  database: Database,
  initialProviderId: string | null,
): Session {
  let providerId = initialProviderId;
  let patientRecords: Patient[] = [];
  let nextByPatient = new Map<string, Date>();
  let upcomingAppointmentCount = 0;
  let patientsReady = false;
  let appointmentsReady = false;
  let patientsSub: SubscriptionLike | null = null;
  let appointmentsSub: SubscriptionLike | null = null;
  let publishTimer: ReturnType<typeof setTimeout> | null = null;
  let stopped = false;

  const listeners = new Set<() => void>();
  let snapshot: ActivePatientsSnapshot = EMPTY_ACTIVE_PATIENTS_SNAPSHOT;

  const emit = () => {
    for (const listener of listeners) {
      listener();
    }
  };

  const publishNow = () => {
    if (stopped || !patientsReady || !appointmentsReady) {
      return;
    }

    snapshot = {
      patients: mapPatientsWithNextVisit(patientRecords, nextByPatient, "name"),
      kpis: computePatientListKpis(patientRecords, upcomingAppointmentCount),
      isLoading: false,
      error: null,
    };
    emit();
  };

  const schedulePublish = () => {
    if (stopped) {
      return;
    }

    if (publishTimer) {
      clearTimeout(publishTimer);
    }

    publishTimer = setTimeout(() => {
      publishTimer = null;
      publishNow();
    }, PUBLISH_DEBOUNCE_MS);
  };

  const fail = (err: unknown) => {
    if (stopped) {
      return;
    }

    snapshot = {
      patients: EMPTY_PATIENTS,
      kpis: EMPTY_PATIENT_LIST_KPIS,
      isLoading: false,
      error: toError(err),
    };
    emit();
  };

  const subscribeAppointments = () => {
    appointmentsSub?.unsubscribe();
    appointmentsSub = null;
    appointmentsReady = false;

    if (!providerId) {
      nextByPatient = new Map();
      upcomingAppointmentCount = 0;
      appointmentsReady = true;
      schedulePublish();
      return;
    }

    const activeProviderId = providerId;
    appointmentsSub = database
      .get<Appointment>("appointments")
      .query(
        Q.where("provider_id", activeProviderId),
        Q.where("start_time", Q.gte(Date.now())),
      )
      .observeWithColumns([...UPCOMING_APPOINTMENT_COLUMNS])
      .subscribe({
        next: (records) => {
          if (providerId !== activeProviderId) {
            return;
          }

          nextByPatient = buildNextVisitByPatient(records);
          upcomingAppointmentCount = records.length;
          appointmentsReady = true;
          schedulePublish();
        },
        error: fail,
      });
  };

  patientsSub = database
    .get<Patient>("patients")
    .query(Q.where("is_active", true))
    .observeWithColumns([...PATIENT_LIST_COLUMNS])
    .subscribe({
      next: (records) => {
        patientRecords = records;
        patientsReady = true;
        schedulePublish();
      },
      error: fail,
    });

  subscribeAppointments();

  return {
    refs: 0,
    get snapshot() {
      return snapshot;
    },
    listeners,
    setProviderId(nextProviderId) {
      if (nextProviderId === providerId) {
        return;
      }

      providerId = nextProviderId;
      subscribeAppointments();
    },
    stop() {
      stopped = true;
      if (publishTimer) {
        clearTimeout(publishTimer);
        publishTimer = null;
      }
      patientsSub?.unsubscribe();
      appointmentsSub?.unsubscribe();
      patientsSub = null;
      appointmentsSub = null;
    },
  };
}

function adoptPendingListeners(database: Database, session: Session): void {
  const pending = pendingListeners.get(database);
  if (!pending) {
    return;
  }

  for (const listener of pending) {
    session.listeners.add(listener);
  }
  pendingListeners.delete(database);
}

/** One live patient-list query per clinic database, shared by every screen. */
export function retainActivePatients(
  database: Database,
  providerId: string | null,
): () => void {
  let session = sessions.get(database);
  if (!session) {
    session = startSession(database, providerId);
    sessions.set(database, session);
    adoptPendingListeners(database, session);
  } else {
    session.setProviderId(providerId);
  }

  session.refs += 1;

  return () => {
    const current = sessions.get(database);
    if (!current) {
      return;
    }

    current.refs -= 1;
    if (current.refs <= 0) {
      current.stop();
      sessions.delete(database);
    }
  };
}

export function subscribeActivePatients(
  database: Database,
  listener: () => void,
): () => void {
  const session = sessions.get(database);
  if (session) {
    session.listeners.add(listener);
  } else {
    let pending = pendingListeners.get(database);
    if (!pending) {
      pending = new Set();
      pendingListeners.set(database, pending);
    }
    pending.add(listener);
  }

  return () => {
    pendingListeners.get(database)?.delete(listener);
    sessions.get(database)?.listeners.delete(listener);
  };
}

export function getActivePatientsSnapshot(
  database: Database,
): ActivePatientsSnapshot {
  return sessions.get(database)?.snapshot ?? EMPTY_ACTIVE_PATIENTS_SNAPSHOT;
}
