import { useTranslation } from "react-i18next";

import {
  deleteIcon,
  DetailsActionBar,
  editIcon,
  navBackChevronIcon,
} from "@/design-system";
import { isAppRtl } from "@/localization";

type PatientDetailsActionBarProps = {
  onBack: () => void;
  onEdit: () => void;
  onDelete: () => void;
};

export function PatientDetailsActionBar({
  onBack,
  onEdit,
  onDelete,
}: PatientDetailsActionBarProps) {
  const { t } = useTranslation("common");

  return (
    <DetailsActionBar
      items={[
        {
          icon: navBackChevronIcon(isAppRtl()),
          label: t("actions.back"),
          onPress: onBack,
        },
        { icon: editIcon, label: t("actions.edit"), onPress: onEdit },
        {
          icon: deleteIcon,
          label: t("actions.delete"),
          onPress: onDelete,
          tone: "alert",
        },
      ]}
    />
  );
}
