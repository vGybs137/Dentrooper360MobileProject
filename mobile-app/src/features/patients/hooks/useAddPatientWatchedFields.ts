import { useWatch, type Control } from "react-hook-form";

import type { AddPatientFields } from "../utils/addPatientForm.types";

/** Add-patient values that drive duplicate detection, the draft card and submit gating. */
export function useAddPatientWatchedFields(control: Control<AddPatientFields>) {
  const firstName = useWatch({ control, name: "firstName" });
  const fatherName = useWatch({ control, name: "fatherName" });
  const lastName = useWatch({ control, name: "lastName" });
  const countryCode = useWatch({ control, name: "countryCode" });
  const phoneNumber = useWatch({ control, name: "phoneNumber" });
  const isVip = useWatch({ control, name: "isVip" });
  const addAppointment = useWatch({ control, name: "addAppointment" });
  const locationId = useWatch({ control, name: "locationId" });
  const startTime = useWatch({ control, name: "startTime" });
  const endTime = useWatch({ control, name: "endTime" });
  const subject = useWatch({ control, name: "subject" });

  return {
    firstName,
    fatherName,
    lastName,
    countryCode,
    phoneNumber,
    isVip,
    addAppointment,
    locationId,
    startTime,
    endTime,
    subject,
  };
}
