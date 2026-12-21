import { useDatabase } from "@nozbe/watermelondb/react";
import { useEffect, type ReactNode } from "react";

import { useAuthUser } from "@/core/security";

import { retainActivePatients } from "./activePatientsStore";

/**
 * Starts the single clinic patient-list observer.
 * Mount under each Watermelon provider (clinic shell and sheet portal).
 * Nested mounts share one subscription via refcount.
 */
export function ActivePatientsProvider({ children }: { children: ReactNode }) {
  const database = useDatabase();
  const providerId = useAuthUser()?.id ?? null;

  useEffect(
    () => retainActivePatients(database, providerId),
    [database, providerId],
  );

  return children;
}
