import dayjs from "dayjs";
import { useCallback } from "react";
import type { UseFormReturn } from "react-hook-form";

import { addPatientAppointmentBinding } from "../services/addPatientAppointmentBinding";
import type { AddPatientFields } from "../utils/addPatientForm.types";

/** Appointment date and time setters; a new start re-applies the default duration. */
export function useAddPatientAppointmentTimes(form: UseFormReturn<AddPatientFields>) {
  const setStartTime = useCallback(
    (time: Date) => {
      form.setValue("startTime", time, {
        shouldDirty: true,
        shouldValidate: true,
      });
      form.setValue(
        "endTime",
        dayjs(time)
          .add(addPatientAppointmentBinding.require().getDefaultAppointmentDurationMinutes(), "minute")
          .toDate(),
        {
          shouldDirty: true,
          shouldValidate: true,
        },
      );
    },
    [form],
  );

  const setEndTime = useCallback(
    (time: Date) => {
      form.setValue("endTime", time, {
        shouldDirty: true,
        shouldValidate: true,
      });
    },
    [form],
  );

  const setAppointmentDate = useCallback(
    (date: Date) => {
      const { combineDateAndTime } = addPatientAppointmentBinding.require();
      const currentStart = form.getValues("startTime");
      const currentEnd = form.getValues("endTime");
      const nextStart = combineDateAndTime(date, currentStart);
      const nextEnd = combineDateAndTime(date, currentEnd);
      form.setValue("startTime", nextStart, {
        shouldDirty: true,
        shouldTouch: true,
        shouldValidate: true,
      });
      form.setValue("endTime", nextEnd, {
        shouldDirty: true,
        shouldTouch: true,
        shouldValidate: true,
      });
    },
    [form],
  );

  return { setStartTime, setEndTime, setAppointmentDate };
}
