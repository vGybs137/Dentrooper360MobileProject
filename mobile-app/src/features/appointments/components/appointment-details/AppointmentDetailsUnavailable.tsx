import { useTranslation } from "react-i18next";

import { EmptyState, ThemedView, calendarIcon } from "@/design-system";

type AppointmentDetailsUnavailableProps = {
  /** True when loading failed; false when the appointment no longer exists. */
  failed: boolean;
  onBack: () => void;
};

export function AppointmentDetailsUnavailable({
  failed,
  onBack,
}: AppointmentDetailsUnavailableProps) {
  const { t } = useTranslation(["schedule", "common", "errors", "a11y"]);

  return (
    <ThemedView
      contentClassName="items-center justify-center"
      inset="none"
      padBottom={false}
      scroll={false}
      variant="screen"
    >
      <EmptyState
        action={{
          label: t("schedule:details.backToSchedule"),
          onPress: onBack,
        }}
        description={
          failed
            ? t("schedule:details.loadError")
            : t("schedule:details.notFound")
        }
        icon={calendarIcon}
        title={t("schedule:details.emptyTitle")}
      />
    </ThemedView>
  );
}
