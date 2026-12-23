/**
 * Photo transfer is separate from the clinical pull. A timeout here must not
 * make the clinic sync retry the change set that already succeeded.
 */
export async function backfillPhotosWithoutFailingSync(
  backfill: () => Promise<void>,
): Promise<void> {
  try {
    await backfill();
  } catch (error) {
    console.error("[ClinicSync] Profile photo backfill stopped", error);
  }
}
