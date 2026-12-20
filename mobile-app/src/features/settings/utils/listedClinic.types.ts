import type { ClinicMembership } from "@/features/clinics";

export type ListedClinic = ClinicMembership & {
  /** True when GET /clinics includes this membership (switchClinic works). */
  canMembershipSwitch: boolean;
  profileName: string | null;
};

export type ClinicLabelTranslate = (key: string, options?: Record<string, unknown>) => string;
