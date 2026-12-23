import type { FeedbackOverlayProps } from "@/design-system";

type Translate = (key: string) => string;

export type AppointmentDeleteOutcome =
  | { stage: "loading" }
  | { stage: "success"; onDone: () => void }
  | { stage: "error"; error: unknown; onDismiss: () => void };

export function appointmentDeleteFeedback(
  outcome: AppointmentDeleteOutcome,
  t: Translate,
): FeedbackOverlayProps {
  if (outcome.stage === "loading") {
    return {
      stage: "loading",
      title: t("schedule:details.deletingTitle"),
      message: t("schedule:details.deletingMessage"),
    };
  }

  if (outcome.stage === "success") {
    return {
      stage: "success",
      title: t("schedule:details.deletedTitle"),
      message: t("schedule:details.deletedMessage"),
      continueLabel: t("common:actions.done"),
      onContinue: outcome.onDone,
    };
  }

  return {
    stage: "error",
    title: t("errors:delete.unable"),
    message:
      outcome.error instanceof Error
        ? outcome.error.message
        : t("errors:generic.pleaseTryAgain"),
    retryLabel: t("common:actions.ok"),
    onRetry: outcome.onDismiss,
    onDismiss: outcome.onDismiss,
  };
}
