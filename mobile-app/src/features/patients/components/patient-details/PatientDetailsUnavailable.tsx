import { useTranslation } from "react-i18next";

import { EmptyState, ThemedView, personIcon } from "@/design-system";

type PatientDetailsUnavailableProps = {
  /** True when loading failed; false when the patient is missing or inactive. */
  failed: boolean;
  onBack: () => void;
};

export function PatientDetailsUnavailable({ failed, onBack }: PatientDetailsUnavailableProps) {
  const { t } = useTranslation(["patients", "common", "errors"]);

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
          label: t("patients:details.backToPatients"),
          onPress: onBack,
        }}
        description={
          failed
            ? t("patients:details.loadError")
            : t("patients:details.notFound")
        }
        icon={personIcon}
        title={t("patients:details.emptyTitle")}
      />
    </ThemedView>
  );
}
