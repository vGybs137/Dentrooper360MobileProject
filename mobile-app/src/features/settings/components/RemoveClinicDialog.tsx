import { useTranslation } from "react-i18next";

import { DeleteConfirmationDialog } from "@/design-system";

type RemoveClinicDialogProps = {
  visible: boolean;
  clinicLabel: string | null;
  removing: boolean;
  onCancel: () => void;
  onConfirm: () => void;
};

export function RemoveClinicDialog({
  visible,
  clinicLabel,
  removing,
  onCancel,
  onConfirm,
}: RemoveClinicDialogProps) {
  const { t } = useTranslation(["settings", "common"]);

  return (
    <DeleteConfirmationDialog
      confirming={removing}
      confirmingLabel={t("settings:account.removing")}
      confirmLabel={t("settings:clinics.removeConfirm")}
      message={
        clinicLabel
          ? t("settings:clinics.removeMessage", { clinic: clinicLabel })
          : t("settings:clinics.removeMessageFallback")
      }
      onCancel={onCancel}
      onConfirm={onConfirm}
      title={t("settings:clinics.removeTitle")}
      visible={visible}
    />
  );
}
