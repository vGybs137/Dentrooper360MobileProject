import { Text, View } from "react-native";

import { semantic } from "@/design-system";

type InitialsAvatarProps = {
  initials: string;
  colors: { background: string; foreground: string };
};

export function InitialsAvatar({ initials, colors }: InitialsAvatarProps) {
  return (
    <View
      className="items-center justify-center rounded-pill"
      style={{
        width: semantic.size.touch,
        height: semantic.size.touch,
        backgroundColor: colors.background,
      }}
    >
      <Text
        className="text-body font-semibold"
        style={{ color: colors.foreground }}
      >
        {initials}
      </Text>
    </View>
  );
}
