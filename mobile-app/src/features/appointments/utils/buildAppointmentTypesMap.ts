import type { AppointmentType } from "@/core/database";
import {
  getResolvedLocale,
  pickLocalizedName,
  type AppLocale,
} from "@/localization";

import type { AppointmentTypeLookup } from "./scheduleAppointmentPreview.types";

export function buildAppointmentTypesMap(
  types: AppointmentType[],
  locale: AppLocale = getResolvedLocale(),
): AppointmentTypeLookup {
  const next = new Map<string, { color: string | null; name: string }>();
  for (const type of types) {
    next.set(type.id, {
      color: type.color || null,
      name: pickLocalizedName(type, locale),
    });
  }
  return next;
}
