import { View, type StyleProp, type ViewStyle } from "react-native";

import { primitives } from "../tokens";

import { EVENT_RAIL_WIDTH } from "./eventRail.constants";

export type EventRailProps = {
  color: string;
  style?: StyleProp<ViewStyle>;
};

/** Colored vertical rail used on list / search result rows. */
export function EventRail({ color, style }: EventRailProps) {
  return (
    <View
      style={[
        {
          width: EVENT_RAIL_WIDTH,
          borderRadius: primitives.radius.xs,
          backgroundColor: color,
        },
        style,
      ]}
    />
  );
}
