import type { PatientCardData } from "../utils/patientCardData.types";

export type PatientSort = "name" | "fileDate";

function comparePatients(a: PatientCardData, b: PatientCardData): number {
  const aTime = a.fileDate?.getTime() ?? Number.NEGATIVE_INFINITY;
  const bTime = b.fileDate?.getTime() ?? Number.NEGATIVE_INFINITY;

  if (aTime !== bTime) {
    return bTime - aTime;
  }

  return a.displayName.localeCompare(b.displayName);
}

export function sortPatients(
  patients: readonly PatientCardData[],
  sortBy: PatientSort,
): PatientCardData[] {
  if (sortBy === "fileDate") {
    return [...patients].sort(comparePatients);
  }

  return [...patients].sort((a, b) =>
    a.displayName.localeCompare(b.displayName),
  );
}
