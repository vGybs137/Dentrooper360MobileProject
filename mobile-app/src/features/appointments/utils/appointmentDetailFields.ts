import dayjs from "dayjs";

import type { DetailsField } from "@/design-system";

import type { AppointmentDetails } from "../hooks/useAppointmentDetails";

type AppointmentDetailLabels = {
  subject: string;
  typeName: string | null;
  locationName: string | null;
  timePattern: string;
};

export function appointmentDetailFields(
  details: AppointmentDetails,
  { subject, typeName, locationName, timePattern }: AppointmentDetailLabels,
  t: (key: string) => string,
): DetailsField[] {
  const dateLabel = dayjs(details.appointment.startTime).format("D MMM, YYYY");
  const startLabel = dayjs(details.appointment.startTime).format(timePattern);
  const endLabel = dayjs(details.appointment.endTime).format(timePattern);

  return [
    { label: t("schedule:details.subject"), value: subject },
    { label: t("common:labels.date"), value: dateLabel },
    { label: t("common:labels.time"), value: `${startLabel} – ${endLabel}` },
    {
      label: t("common:labels.type"),
      value: typeName ?? t("schedule:details.noType"),
      empty: !typeName,
    },
    {
      label: t("schedule:details.location"),
      value: locationName ?? t("schedule:details.noLocation"),
      empty: !locationName,
    },
  ];
}
