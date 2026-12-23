import { useEffect } from "react";
import type { UseFormReturn } from "react-hook-form";

import { addPatientAppointmentBinding } from "../services/addPatientAppointmentBinding";
import type { AddPatientFields } from "../utils/addPatientForm.types";

type AddPatientDefaultLocationInput = {
  form: UseFormReturn<AddPatientFields>;
  enabled: boolean;
  locations: readonly { id: string }[];
};

/** Keeps the appointment location valid for the locations the clinic offers. */
export function useAddPatientDefaultLocation({
  form,
  enabled,
  locations,
}: AddPatientDefaultLocationInput) {
  useEffect(() => {
    if (!enabled) {
      return;
    }
    if (locations.length === 0) {
      return;
    }

    const availableIds = locations.map((item) => item.id);
    const current = form.getValues("locationId");
    if (current && availableIds.includes(current)) {
      return;
    }

    const resolved = addPatientAppointmentBinding.require().resolveDefaultLocationId(availableIds);
    if (resolved) {
      form.setValue("locationId", resolved);
    }
  }, [enabled, form, locations]);
}
