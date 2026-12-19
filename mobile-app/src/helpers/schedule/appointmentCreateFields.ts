export const DEFAULT_APPOINTMENT_STATUS = "New";

export type NewAppointmentFields = {
  providerId: string;
  patientId: string | null;
  typeId: string | null;
  locationId: string;
  subject: string;
  description?: string | null;
  startTime: Date;
  endTime: Date;
};

export type NewAppointmentRecordFields = {
  providerId: string;
  patientId: string | null;
  typeId: string | null;
  locationId: string | null;
  subject: string;
  status: string;
  description: string | null;
  startTime: Date;
  endTime: Date;
};

/** Apply create fields except the generated record id. */
export function applyNewAppointmentCreateFields(
  record: NewAppointmentRecordFields,
  fields: NewAppointmentFields,
): void {
  record.providerId = fields.providerId;
  record.patientId = fields.patientId;
  record.typeId = fields.typeId;
  record.locationId = fields.locationId;
  record.subject = fields.subject;
  record.status = DEFAULT_APPOINTMENT_STATUS;
  record.description = fields.description?.trim() || null;
  record.startTime = fields.startTime;
  record.endTime = fields.endTime;
}
