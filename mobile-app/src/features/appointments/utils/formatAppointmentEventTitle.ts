import { t } from "@/localization";

/**
 * Day view + month day-events sheet title: `subject - type`.
 * Type omitted when missing/blank.
 */
export function formatAppointmentEventTitle(
  subject: string,
  typeName?: string | null,
): string {
  const trimmedSubject = subject.trim() || t("schedule:add.defaultSubject");
  const trimmedType = typeName?.trim();
  if (!trimmedType) return trimmedSubject;
  return `${trimmedSubject} - ${trimmedType}`;
}
