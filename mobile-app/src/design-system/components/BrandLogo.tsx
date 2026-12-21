import { Image } from "expo-image";
import { useTranslation } from "react-i18next";
import type { StyleProp, ViewStyle } from "react-native";
import Animated, { type AnimatedStyle } from "react-native-reanimated";

import { ThemedView } from "./ThemedView";
import {
  BRAND_MARK_SIZE,
  BRAND_WORDMARK_HEIGHT,
  BRAND_WORDMARK_WIDTH,
} from "./brandLogo.constants";

const markLogo = require("../../../assets/brand/no-text-logo.svg");
const wordmarkLogo = require("../../../assets/brand/text-logo.svg");

type BrandLogoProps = {
  showWordmark?: boolean;
  wordmarkStyle?: StyleProp<ViewStyle> | AnimatedStyle<ViewStyle>;
};

export function BrandLogo({
  showWordmark = true,
  wordmarkStyle,
}: BrandLogoProps) {
  const { t } = useTranslation(["common", "a11y"]);

  return (
    <ThemedView align="center" space="default" variant="stack">
      <Image
        accessibilityLabel={t("a11y:brandMark")}
        contentFit="contain"
        source={markLogo}
        style={{ width: BRAND_MARK_SIZE, height: BRAND_MARK_SIZE }}
      />
      {showWordmark ? (
        <Animated.View style={wordmarkStyle}>
          <Image
            accessibilityLabel={t("a11y:brandWordmark")}
            contentFit="contain"
            source={wordmarkLogo}
            style={{
              width: BRAND_WORDMARK_WIDTH,
              height: BRAND_WORDMARK_HEIGHT,
            }}
          />
        </Animated.View>
      ) : null}
    </ThemedView>
  );
}
