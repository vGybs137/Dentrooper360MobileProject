import { getItem } from "@/core/security";
import { canonicalCustomerId } from "@/shared";

import { CLINIC_REGISTRY_KEY } from "../clinicRegistry.constants";
import {
  mergeClinicRegistryEntry,
  type ClinicRegistryEntry,
} from "../clinicRegistryMerge";
import type { ClinicRegistryState } from "./clinicRegistry.types";

const EMPTY_REGISTRY: ClinicRegistryState = {
  version: 1,
  legacyClaimed: false,
  activeCustomerId: null,
  clinics: {},
};

function isRegistryState(value: unknown): value is ClinicRegistryState {
  if (!value || typeof value !== "object") {
    return false;
  }

  const candidate = value as ClinicRegistryState;
  return (
    candidate.version === 1 &&
    typeof candidate.legacyClaimed === "boolean" &&
    typeof candidate.clinics === "object" &&
    candidate.clinics !== null
  );
}

/** Collapses QR uppercase and server lowercase ids onto one registry row. */
function canonicalizeClinicRegistry(
  state: ClinicRegistryState,
): ClinicRegistryState {
  const clinics: Record<string, ClinicRegistryEntry> = {};

  for (const [key, entry] of Object.entries(state.clinics)) {
    const id =
      canonicalCustomerId(entry.customerId) ?? canonicalCustomerId(key);
    if (!id) {
      continue;
    }

    const next = {
      ...entry,
      customerId: id,
      lastUserFullName: entry.lastUserFullName ?? null,
      lastUserEmail: entry.lastUserEmail ?? null,
    };
    const existing = clinics[id];
    clinics[id] = existing ? mergeClinicRegistryEntry(existing, next) : next;
  }

  return {
    ...state,
    activeCustomerId: canonicalCustomerId(state.activeCustomerId),
    clinics,
  };
}

export async function loadClinicRegistry(): Promise<ClinicRegistryState> {
  const raw = await getItem(CLINIC_REGISTRY_KEY);
  if (!raw) {
    return { ...EMPTY_REGISTRY, clinics: {} };
  }

  try {
    const parsed: unknown = JSON.parse(raw);
    if (!isRegistryState(parsed)) {
      return { ...EMPTY_REGISTRY, clinics: {} };
    }

    return canonicalizeClinicRegistry({
      version: 1,
      legacyClaimed: parsed.legacyClaimed,
      activeCustomerId: parsed.activeCustomerId ?? null,
      clinics: { ...parsed.clinics },
    });
  } catch {
    return { ...EMPTY_REGISTRY, clinics: {} };
  }
}
