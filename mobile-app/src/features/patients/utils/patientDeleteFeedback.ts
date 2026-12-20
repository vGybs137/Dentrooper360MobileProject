import type { FeedbackOverlayProps } from "@/design-system";

export type PatientDeleteOutcome =
  | { stage: "loading" }
  | { stage: "success"; onDone: () => void }
  | { stage: "error"; error: unknown; onDismiss: () => void };

export function patientDeleteFeedback(
  outcome: PatientDeleteOutcome,
  t: (key: string) => string,
): FeedbackOverlayProps {
  if (outcome.stage === "loading") {
    return {
      stage: "loading",
      title: t("patients:details.deletingTitle"),
      message: t("patients:details.deletingMessage"),
    };
  }

  if (outcome.stage === "success") {
    return {
      stage: "success",
      title: t("patients:details.deletedTitle"),
      message: t("patients:details.deletedMessage"),
      continueLabel: t("common:actions.done"),
      onContinue: outcome.onDone,
    };
  }

  return {
    stage: "error",
    title: t("patients:details.unableDelete"),
    message:
      outcome.error instanceof Error
        ? outcome.error.message
        : t("errors:generic.pleaseTryAgain"),
    retryLabel: t("common:actions.ok"),
    onRetry: outcome.onDismiss,
    onDismiss: outcome.onDismiss,
  };
}
