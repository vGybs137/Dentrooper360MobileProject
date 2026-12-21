import { useTranslation } from "react-i18next";

import { DetailsActionBar, navBackChevronIcon } from "@/design-system";
import { isAppRtl } from "@/localization";

type RecallDetailsActionBarProps = {
  onBack: () => void;
};

export function RecallDetailsActionBar({ onBack }: RecallDetailsActionBarProps) {
  const { t } = useTranslation("common");

  return (
    <DetailsActionBar
      items={[
        {
          icon: navBackChevronIcon(isAppRtl()),
          label: t("actions.back"),
          onPress: onBack,
        },
      ]}
    />
  );
}
