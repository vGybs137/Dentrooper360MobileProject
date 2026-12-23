import { RemoveClinicError } from "@/core/session";

export function removeClinicErrorMessage(error: unknown): string {
  if (error instanceof RemoveClinicError) {
    return error.message;
  }
  if (error instanceof Error && error.message) {
    return error.message;
  }
  return "Unable to remove this clinic from the device.";
}
