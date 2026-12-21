import { View } from "react-native";

import { ThemedIcon, ThemedText, semantic } from "@/design-system";

import type { SettingsSymbolName } from "./settingsRow.types";

export function SettingsRowLabel({
  title,
  icon,
  description,
}: {
  title: string;
  icon: SettingsSymbolName;
  description?: string;
}) {
  return (
    <View
      style={{
        flex: 1,
        minWidth: 0,
        flexDirection: "row",
        alignItems: description ? "flex-start" : "center",
        gap: semantic.space.gap.default,
      }}
    >
      <View
        style={{
          width: semantic.size.icon,
          height: semantic.size.icon,
          alignItems: "center",
          justifyContent: "center",
        }}
      >
        <ThemedIcon name={icon} size="sm" />
      </View>
      <View style={{ flex: 1, minWidth: 0, gap: semantic.space.gap.compact }}>
        <ThemedText
          className="font-semibold"
          numberOfLines={1}
          variant="body"
        >
          {title}
        </ThemedText>
        {description ? (
          <ThemedText numberOfLines={1} tone="muted" variant="label">
            {description}
          </ThemedText>
        ) : null}
      </View>
    </View>
  );
}
