import { useDatabase } from "@nozbe/watermelondb/react";
import { useEffect, useState } from "react";

import type { AppointmentType, Location } from "@/core/database";
import {
  useActivePatients,
  type PatientCardData,
} from "@/features/patients";
import { pickLocalizedName, useResolvedLocale } from "@/localization";

export type AppointmentPatientOption = PatientCardData;

export type AppointmentTypeOption = {
  id: string;
  name: string;
  color: string | null;
};

export type AppointmentLocationOption = {
  id: string;
  name: string;
};

type UseAppointmentFormOptionsArgs = {
  patientSearch?: string;
  /** Load patients (search list). Types/locations load whenever `enabled`. */
  loadPatients?: boolean;
  enabled?: boolean;
};

function mapTypeOptions(records: AppointmentType[], locale: ReturnType<typeof useResolvedLocale>): AppointmentTypeOption[] {
  return records
    .map((type) => ({ id: type.id, name: pickLocalizedName(type, locale), color: type.color }))
    .sort((a, b) => a.name.localeCompare(b.name));
}

function mapLocationOptions(records: Location[], locale: ReturnType<typeof useResolvedLocale>): AppointmentLocationOption[] {
  return records
    .map((location) => ({ id: location.id, name: pickLocalizedName(location, locale) }))
    .sort((a, b) => a.name.localeCompare(b.name));
}

export function useAppointmentFormOptions({
  patientSearch = "",
  loadPatients = true,
  enabled = true,
}: UseAppointmentFormOptionsArgs = {}) {
  const database = useDatabase();
  const locale = useResolvedLocale();
  const { patients, allPatients, isLoading: patientsLoading, error: patientsError } = useActivePatients(patientSearch, {
    enabled: enabled && loadPatients,
  });

  const [types, setTypes] = useState<AppointmentTypeOption[]>([]);
  const [locations, setLocations] = useState<AppointmentLocationOption[]>([]);
  const [typesLoading, setTypesLoading] = useState(enabled);
  const [locationsLoading, setLocationsLoading] = useState(enabled);
  const [optionsError, setOptionsError] = useState<Error | null>(null);
  const [prevScope, setPrevScope] = useState({ database, enabled, locale });
  if (prevScope.database !== database || prevScope.enabled !== enabled || prevScope.locale !== locale) {
    setPrevScope({ database, enabled, locale });
    setTypesLoading(enabled);
    setLocationsLoading(enabled);
    if (enabled) {
      setTypes([]);
      setLocations([]);
      setOptionsError(null);
    }
  }

  useEffect(() => {
    if (!enabled) {
      return;
    }

    const typesSub = database.get<AppointmentType>("appointment_types").query().observe().subscribe({
      next: (records) => {
        setTypes(mapTypeOptions(records, locale));
        setTypesLoading(false);
        setOptionsError(null);
      },
      error: (err) => {
        setOptionsError(err instanceof Error ? err : new Error(String(err)));
        setTypesLoading(false);
      },
    });

    const locationsSub = database.get<Location>("locations").query().observe().subscribe({
      next: (records) => {
        setLocations(mapLocationOptions(records, locale));
        setLocationsLoading(false);
        setOptionsError(null);
      },
      error: (err) => {
        setOptionsError(err instanceof Error ? err : new Error(String(err)));
        setLocationsLoading(false);
      },
    });

    return () => {
      typesSub.unsubscribe();
      locationsSub.unsubscribe();
    };
  }, [database, enabled, locale]);

  return {
    patients,
    allPatients,
    types,
    locations,
    isLoading: (loadPatients && patientsLoading) || typesLoading || locationsLoading,
    patientsLoading,
    error: patientsError ?? optionsError,
  };
}
