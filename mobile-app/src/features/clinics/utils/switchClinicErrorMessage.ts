import { ApiError } from "@/core/api";
import { ClinicSwitchError } from "@/core/session";
import { t } from "@/localization";

export function switchClinicErrorMessage(error: unknown): string {
  if (error instanceof ClinicSwitchError) {
    return error.message;
  }
  if (error instanceof ApiError) {
    return error.message;
  }
  if (error instanceof Error && error.message.trim()) {
    return error.message;
  }
  return t("settings:clinics.switchErrorGeneric");
}
