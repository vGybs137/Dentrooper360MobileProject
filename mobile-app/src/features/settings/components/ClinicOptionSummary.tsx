import { View } from "react-native";

import { ThemedText, semantic } from "@/design-system";

import { InitialsAvatar } from "./InitialsAvatar";

type ClinicOptionSummaryProps = {
  label: string;
  clinicName: string;
  initials: string;
  initialsColors: { background: string; foreground: string };
  dimmed: boolean;
};

export function ClinicOptionSummary({
  label,
  clinicName,
  initials,
  initialsColors,
  dimmed,
}: ClinicOptionSummaryProps) {
  return (
    <View
      style={{
        width: "100%",
        flexDirection: "row",
        alignItems: "center",
        gap: semantic.space.gap.default,
        paddingHorizontal: semantic.space.inline.comfortable,
        paddingVertical: semantic.space.stack.compact,
        opacity: dimmed ? 0.5 : 1,
      }}
    >
      <InitialsAvatar colors={initialsColors} initials={initials} />
      <View
        style={{
          flex: 1,
          minWidth: 0,
          gap: semantic.space.gap.compact,
        }}
      >
        <ThemedText className="font-semibold" numberOfLines={1} variant="body">
          {label}
        </ThemedText>
        <ThemedText numberOfLines={1} tone="muted" variant="label">
          {clinicName}
        </ThemedText>
      </View>
    </View>
  );
}
