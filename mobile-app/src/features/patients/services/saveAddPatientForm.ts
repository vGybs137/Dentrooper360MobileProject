import type { Database } from "@nozbe/watermelondb";

import type { Patient } from "@/core/database";
import { generateGuid } from "@/shared";

import type { AddPatientFields } from "../utils/addPatientForm.types";
import type { AddPatientAppointmentSubjectPatient } from "./addPatientAppointmentBinding";
import { addPatientAppointmentBinding } from "./addPatientAppointmentBinding";

type SaveAddPatientFormInput = {
  data: AddPatientFields;
  birthDate: Date | null;
  editingPatientId: string | null;
  providerId: string | undefined;
  subjectPatient: AddPatientAppointmentSubjectPatient;
};

function applyPatientFormFields(
  entry: Patient,
  data: AddPatientFields,
  birthDate: Date | null,
): void {
  entry.firstName = data.firstName.trim();
  entry.fatherName = data.fatherName.trim() || null;
  entry.lastName = data.lastName.trim();
  entry.birthDate = birthDate;
  entry.gender = data.gender.trim() || null;
  entry.countryCode = data.countryCode.trim();
  entry.phoneNumber = data.phoneNumber.trim();
  entry.emailAddress = data.emailAddress.trim() || null;
  entry.address = data.address.trim() || null;
  entry.referralSource = data.referralSource.trim() || null;
  entry.isVip = data.isVip;
}

/**
 * Creates or updates the patient and, when requested, its first appointment in one
 * write so the details screen observes the new values before the sheet dismisses.
 */
export async function saveAddPatientForm(
  database: Database,
  { data, birthDate, editingPatientId, providerId, subjectPatient }: SaveAddPatientFormInput,
): Promise<void> {
  await database.write(async () => {
    let patientId = editingPatientId;
    if (editingPatientId) {
      const record = await database.get<Patient>("patients").find(editingPatientId);
      await record.update((entry) => {
        applyPatientFormFields(entry, data, birthDate);
      });
    } else {
      const created = await database.get<Patient>("patients").create((record) => {
        record._raw.id = generateGuid();
        applyPatientFormFields(record, data, birthDate);
        record.fileDate = new Date();
        record.isActive = true;
        record.balance = 0;
      });
      patientId = created.id;
    }

    if (data.addAppointment && providerId && patientId) {
      const appointment = addPatientAppointmentBinding.require();
      await appointment.createAppointment(database, {
        providerId,
        patientId,
        typeId: data.typeId || null,
        locationId: data.locationId,
        subject: appointment.buildAppointmentSubject(subjectPatient),
        description: data.description.trim() || null,
        startTime: data.startTime,
        endTime: data.endTime,
      });
    }
  });
}
