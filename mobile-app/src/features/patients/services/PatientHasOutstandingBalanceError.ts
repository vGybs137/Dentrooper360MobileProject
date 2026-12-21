import { t } from "@/localization";

export class PatientHasOutstandingBalanceError extends Error {
  constructor() {
    super(t("patients:delete.outstandingBalance"));
    this.name = "PatientHasOutstandingBalanceError";
  }
}
