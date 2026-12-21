import { useTranslation } from "react-i18next";
import { View } from "react-native";

import { ThemedText } from "./ThemedText";

export type EntitySearchTitleHeaderProps = {
  chevronRowHeight: number;
  titleBottomPadding: number;
  titleTopPadding: number;
};

export function EntitySearchTitleHeader({
  chevronRowHeight,
  titleBottomPadding,
  titleTopPadding,
}: EntitySearchTitleHeaderProps) {
  const { t } = useTranslation("common");

  return (
    <View>
      <View
        style={{
          paddingTop: titleTopPadding,
          paddingBottom: titleBottomPadding,
        }}
      >
        <ThemedText align="center" variant="display">
          {t("search.title")}
        </ThemedText>
      </View>
      <View style={{ height: chevronRowHeight }} />
    </View>
  );
}
