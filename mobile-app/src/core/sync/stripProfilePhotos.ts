import type { MobilePullResponse } from "./types";

export function stripProfilePhotos(
  changes: MobilePullResponse["changes"],
): MobilePullResponse["changes"] {
  const patients = changes.patients;
  if (!patients) {
    return changes;
  }

  for (const record of [...patients.created, ...patients.updated]) {
    delete record.profile_photo;
  }

  return changes;
}
