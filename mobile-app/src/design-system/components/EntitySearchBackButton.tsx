import { memo, useMemo, type ReactNode } from "react";
import { useTranslation } from "react-i18next";
import Animated, {
  Extrapolation,
  interpolate,
  useAnimatedStyle,
  type SharedValue,
} from "react-native-reanimated";

import { chevronLeftIcon } from "../icons";
import { semantic } from "../tokens";

import { Button } from "./Button";
import { ThemedIcon } from "./ThemedIcon";

export type EntitySearchBackButtonProps = {
  scrollY: SharedValue<number>;
  initialTop: number;
  pinnedTop: number;
  collapseScrollDistance: number;
  safeAreaTop: number;
  safeAreaLeft: number;
  safeAreaRight: number;
  onPress: () => void;
  children?: ReactNode;
};

function EntitySearchBackButtonComponent({
  scrollY, initialTop, pinnedTop, collapseScrollDistance,
  safeAreaTop, safeAreaLeft, safeAreaRight, onPress, children,
}: EntitySearchBackButtonProps) {
  const { t } = useTranslation("common");
  const touchSize = semantic.size.touch;
  const pageInset = semantic.space.page;

  const containerAnimatedStyle = useAnimatedStyle(() => ({
    top: Math.max(safeAreaTop + pinnedTop, safeAreaTop + initialTop - scrollY.value),
  }));

  const circleAnimatedStyle = useAnimatedStyle(() => ({
    opacity: interpolate(scrollY.value, [collapseScrollDistance, collapseScrollDistance + 1], [0, 1], Extrapolation.CLAMP),
  }));

  const hitStyle = useMemo(
    () => ({ width: touchSize, height: touchSize, alignItems: "center" as const, justifyContent: "center" as const }),
    [touchSize],
  );
  const circleStyle = useMemo(
    () => ({ ...hitStyle, position: "absolute" as const, borderRadius: touchSize / 2 }),
    [hitStyle, touchSize],
  );
  const slotStyle = useMemo(
    () => ({
      position: "absolute" as const,
      left: safeAreaLeft + pageInset,
      right: safeAreaRight + pageInset,
      zIndex: semantic.zIndex.sticky,
      flexDirection: "row" as const,
      alignItems: "center" as const,
      justifyContent: "space-between" as const,
      gap: semantic.space.gap.compact,
    }),
    [pageInset, safeAreaLeft, safeAreaRight],
  );

  return (
    <Animated.View pointerEvents="box-none" style={[slotStyle, containerAnimatedStyle]}>
      <Button accessibilityLabel={t("actions.back")} hitSlop={8} onPress={onPress} size="none" style={hitStyle} tone="neutral" variant="ghost">
        <Animated.View
          className="absolute rounded-full border-subtle border-border-strong bg-surface-raised"
          pointerEvents="none"
          style={[circleStyle, circleAnimatedStyle]}
        />
        <ThemedIcon name={chevronLeftIcon} />
      </Button>
      {children}
    </Animated.View>
  );
}

export const EntitySearchBackButton = memo(EntitySearchBackButtonComponent);
