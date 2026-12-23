import { useMemo, type ComponentProps } from "react";
import { useTranslation } from "react-i18next";
import { View } from "react-native";
import Animated from "react-native-reanimated";

import { ThemedText, useNativeColors } from "@/design-system";

import { monthQuickAddPillStyle } from "../../utils/monthQuickAddPillStyle";
import { MonthQuickAddSubmitButton } from "./MonthQuickAddSubmitButton";

const INPUT_CHROME_STYLE = { flex: 1 };

type MonthQuickAddPillProps = {
  chromeStyle: ComponentProps<typeof Animated.View>["style"];
  text: string;
  placeholder: string;
  editable: boolean;
  canSubmit: boolean;
  onFocus: () => void;
  onBlur: () => void;
  onChangeText: (next: string) => void;
  onSubmit: () => void;
};

export function MonthQuickAddPill({
  chromeStyle,
  text,
  placeholder,
  editable,
  canSubmit,
  onFocus,
  onBlur,
  onChangeText,
  onSubmit,
}: MonthQuickAddPillProps) {
  const { t } = useTranslation(["schedule", "common", "a11y"]);
  const native = useNativeColors();
  const pillStaticStyle = useMemo(() => monthQuickAddPillStyle(native), [native]);

  return (
    <Animated.View style={chromeStyle}>
      <View style={pillStaticStyle}>
        <ThemedText
          as="input"
          accessibilityLabel={t("a11y:quickAddAppointment")}
          blurOnSubmit
          className="py-0"
          containerClassName="min-h-0 flex-1 gap-0"
          editable={editable}
          fieldVariant="bare"
          onBlur={onBlur}
          onChangeText={onChangeText}
          onFocus={onFocus}
          onSubmitEditing={onSubmit}
          placeholder={placeholder}
          returnKeyType="done"
          style={INPUT_CHROME_STYLE}
          value={text}
        />
        <MonthQuickAddSubmitButton canSubmit={canSubmit} onPress={onSubmit} />
      </View>
    </Animated.View>
  );
}
