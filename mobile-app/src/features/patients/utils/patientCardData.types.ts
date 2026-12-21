export type PatientCardData = {
  id: string;
  displayName: string;
  countryCode: string | null;
  phoneNumber: string | null;
  isVip: boolean;
  balance: number | null;
  currency: string | null;
  profilePhoto: string | null;
  fileDate: Date | null;
  nextVisit: string | null;
};
