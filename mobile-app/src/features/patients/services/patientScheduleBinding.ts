import type { ComponentType, ReactNode } from "react";

import type { PatientCardData } from "../utils/patientCardData.types";

export type PatientScheduleDayGroupProps<T extends { id: string }> = {
  dayKey: string;
  items: readonly T[];
  renderItem: (item: T) => ReactNode;
};

export type PatientScheduleAppointmentPreview = {
  id: string;
  title: string;
  color: string | null;
  typeName: string | null;
  /** Epoch ms */
  startTime: number;
  /** Epoch ms */
  endTime: number;
};

export type PatientSchedulePort = {
  openAddAppointment: (patient: PatientCardData) => void;
  toDayKey: (date: Date) => string;
  dayjsDateTimePattern: (hourFormat?: "12h" | "24h") => string;
  DayGroup: <T extends { id: string }>(
    props: PatientScheduleDayGroupProps<T>,
  ) => ReactNode;
  AppointmentListItem: ComponentType<{
    event: PatientScheduleAppointmentPreview;
  }>;
};

let boundPort: PatientSchedulePort | null = null;

/**
 * Schedule capabilities patient screens present. Bootstrap binds them before
 * the first render, so patients never imports the appointments feature.
 */
export const patientScheduleBinding = {
  bind(port: PatientSchedulePort): void {
    boundPort = port;
  },
  require(): PatientSchedulePort {
    if (!boundPort) {
      throw new Error(
        "Patient schedule capabilities are not bound. Bootstrap must bind them before patient screens mount.",
      );
    }
    return boundPort;
  },
};
