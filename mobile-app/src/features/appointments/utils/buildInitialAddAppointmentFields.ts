import type { PatientCardData } from "@/features/patients";

import type {
  AppointmentSlot,
  EditAppointmentDraft,
} from "../state/addAppointmentStore";
import { getDefaultLocationId } from "../state/schedulePreferencesStore";
import { buildAppointmentSubjectFromPatient } from "./buildAppointmentSubjectFromPatient";

export type AddAppointmentFields = {
  patientId: string | null;
  subject: string;
  typeId: string;
  locationId: string;
  startTime: Date;
  endTime: Date;
  description: string;
};

export function buildInitialAddAppointmentFields(params: {
  slot: AppointmentSlot;
  editingAppointmentId: string | null;
  editDraft: EditAppointmentDraft | null;
  createPatientDraft: PatientCardData | null;
}): AddAppointmentFields {
  const { slot, editingAppointmentId, editDraft, createPatientDraft } = params;

  if (editDraft && editingAppointmentId) {
    return {
      patientId: editDraft.patientId,
      subject: editDraft.patient
        ? buildAppointmentSubjectFromPatient(editDraft.patient)
        : editDraft.subject,
      typeId: editDraft.typeId,
      locationId: editDraft.locationId,
      startTime: editDraft.start,
      endTime: editDraft.end,
      description: editDraft.description,
    };
  }

  if (createPatientDraft) {
    return {
      patientId: createPatientDraft.id,
      subject: buildAppointmentSubjectFromPatient(createPatientDraft),
      typeId: "",
      locationId: getDefaultLocationId() ?? "",
      startTime: slot.start,
      endTime: slot.end,
      description: "",
    };
  }

  return {
    patientId: null,
    subject: "",
    typeId: "",
    locationId: getDefaultLocationId() ?? "",
    startTime: slot.start,
    endTime: slot.end,
    description: "",
  };
}
