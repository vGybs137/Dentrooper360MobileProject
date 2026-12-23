import { useMemo } from "react";
import { Image, Text, View } from "react-native";

import {
  initialsFromPatientName,
  patientInitialsColorsFromName,
} from "@/shared";
import { DETAILS_HERO_AVATAR_SIZE } from "../layout.constants";
import { useResolvedTheme } from "../theme";

export type DetailsHeroAvatarProps = {
  displayName: string;
  profilePhoto: string | null;
  size?: number;
};

export function DetailsHeroAvatar({
  displayName,
  profilePhoto,
  size = DETAILS_HERO_AVATAR_SIZE,
}: DetailsHeroAvatarProps) {
  const resolvedTheme = useResolvedTheme();
  const initials = useMemo(
    () => initialsFromPatientName(displayName),
    [displayName],
  );
  const initialsColors = useMemo(
    () =>
      patientInitialsColorsFromName(displayName, {
        isDark: resolvedTheme === "dark",
      }),
    [displayName, resolvedTheme],
  );

  if (profilePhoto) {
    return (
      <Image
        accessibilityIgnoresInvertColors
        source={{ uri: profilePhoto }}
        style={{
          width: size,
          height: size,
          borderRadius: size / 2,
        }}
      />
    );
  }

  return (
    <View
      className="items-center justify-center rounded-full"
      style={{
        width: size,
        height: size,
        backgroundColor: initialsColors.background,
      }}
    >
      <Text
        className="text-xl font-semibold"
        style={{ color: initialsColors.foreground }}
      >
        {initials}
      </Text>
    </View>
  );
}
