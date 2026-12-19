export type PatientIdentityFields = {
  firstName: string;
  fatherName: string;
  lastName: string;
  countryCode: string;
  phoneNumber: string;
};

export type PatientIdentityRecord = {
  firstName: string | null;
  fatherName: string | null;
  lastName: string | null;
  countryCode: string | null;
  phoneNumber: string | null;
};

export function normalizePatientName(value: string): string {
  return value.trim().toLowerCase();
}

export function normalizePatientPhone(
  countryCode: string,
  phoneNumber: string,
): string {
  return `${countryCode}${phoneNumber}`.replace(/\D/g, "");
}

export function patientIdentityPhoneDigits(
  identity: PatientIdentityFields,
): string {
  return normalizePatientPhone(identity.countryCode, identity.phoneNumber);
}

export function patientMatchesIdentity(
  patient: PatientIdentityRecord,
  identity: PatientIdentityFields,
): boolean {
  const targetPhone = patientIdentityPhoneDigits(identity);

  return (
    normalizePatientName(patient.firstName ?? "") ===
      normalizePatientName(identity.firstName) &&
    normalizePatientName(patient.fatherName ?? "") ===
      normalizePatientName(identity.fatherName) &&
    normalizePatientName(patient.lastName ?? "") ===
      normalizePatientName(identity.lastName) &&
    normalizePatientPhone(patient.countryCode ?? "", patient.phoneNumber ?? "") ===
      targetPhone
  );
}
