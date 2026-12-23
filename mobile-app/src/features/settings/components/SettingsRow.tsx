import type { ReactNode } from "react";
import { View } from "react-native";

import { cn } from "@/shared";

import { SETTINGS_ROW_CONTENT_STYLE } from "./settingsRow.constants";
import type { SettingsSymbolName } from "./settingsRow.types";
import { SettingsRowLabel } from "./SettingsRowLabel";

export function SettingsRow({
  title,
  icon,
  description,
  trailing,
  last = false,
}: {
  title: string;
  icon: SettingsSymbolName;
  description?: string;
  trailing: ReactNode;
  last?: boolean;
}) {
  return (
    <View className={cn(!last && "border-b border-border-subtle")}>
      <View style={SETTINGS_ROW_CONTENT_STYLE}>
        <SettingsRowLabel
          description={description}
          icon={icon}
          title={title}
        />
        <View style={{ flexShrink: 0, justifyContent: "center" }}>
          {trailing}
        </View>
      </View>
    </View>
  );
}
