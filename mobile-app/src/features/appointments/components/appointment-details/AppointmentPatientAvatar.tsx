import { Image, Text, View } from "react-native";

const AVATAR_SIZE = 80;

type AppointmentPatientAvatarProps = {
  initials: string;
  initialsColors: { background: string; foreground: string };
  profilePhoto: string | null;
};

export function AppointmentPatientAvatar({
  initials,
  initialsColors,
  profilePhoto,
}: AppointmentPatientAvatarProps) {
  if (profilePhoto) {
    return (
      <Image
        accessibilityIgnoresInvertColors
        source={{ uri: profilePhoto }}
        style={{
          width: AVATAR_SIZE,
          height: AVATAR_SIZE,
          borderRadius: AVATAR_SIZE / 2,
        }}
      />
    );
  }

  return (
    <View
      className="items-center justify-center rounded-full"
      style={{
        width: AVATAR_SIZE,
        height: AVATAR_SIZE,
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
