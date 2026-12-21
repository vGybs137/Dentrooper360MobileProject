import { BlurView } from "expo-blur";
import * as ScreenCapture from "expo-screen-capture";
import { useEffect, useState } from "react";
import {
  AppState,
  Modal,
  Platform,
  StyleSheet,
  View,
} from "react-native";

import {
  semantic,
  useNativeColors,
  useResolvedTheme,
} from "@/design-system";
import { useHideInAppSwitcher } from "@/features/settings";

const ANDROID_CAPTURE_KEY = "privacy-shield";

async function enableNativeScreenCaptureProtection(isCancelled: () => boolean): Promise<void> {
  try {
    if (!(await ScreenCapture.isAvailableAsync()) || isCancelled()) {
      return;
    }
    if (Platform.OS === "ios") {
      await ScreenCapture.enableAppSwitcherProtectionAsync(0.85);
      return;
    }
    if (Platform.OS === "android") {
      await ScreenCapture.preventScreenCaptureAsync(ANDROID_CAPTURE_KEY);
    }
  } catch {
    // Web / unsupported builds skip native protection.
  }
}

function disableNativeScreenCaptureProtection(): void {
  if (Platform.OS === "ios") {
    void ScreenCapture.disableAppSwitcherProtectionAsync();
  } else if (Platform.OS === "android") {
    void ScreenCapture.allowScreenCaptureAsync(ANDROID_CAPTURE_KEY);
  }
}

/**
 * Hides app content in the app switcher and while backgrounded.
 * Native ScreenCapture handles the OS snapshot; the Modal covers every route
 * for the in-app transition. No patient data is rendered here.
 * Gated by privacy preference `hideInAppSwitcher` (default on).
 */
export function PrivacyShield() {
  const native = useNativeColors();
  const resolved = useResolvedTheme();
  const hideInAppSwitcher = useHideInAppSwitcher();
  const [isBackgrounded, setIsBackgrounded] = useState(
    () => AppState.currentState === "background",
  );

  useEffect(() => {
    if (!hideInAppSwitcher) {
      return;
    }
    let cancelled = false;
    void enableNativeScreenCaptureProtection(() => cancelled);
    return () => {
      cancelled = true;
      disableNativeScreenCaptureProtection();
    };
  }, [hideInAppSwitcher]);

  useEffect(() => {
    const subscription = AppState.addEventListener("change", (nextState) => {
      setIsBackgrounded(nextState === "background");
    });
    return () => {
      subscription.remove();
    };
  }, []);

  if (!hideInAppSwitcher) {
    return null;
  }

  const obscured = isBackgrounded;

  return (
    <Modal
      animationType="none"
      statusBarTranslucent
      transparent
      visible={obscured}
    >
      <View
        accessibilityElementsHidden
        importantForAccessibility="no-hide-descendants"
        pointerEvents="none"
        style={[
          StyleSheet.absoluteFill,
          {
            backgroundColor: native.surface.default,
            zIndex: semantic.zIndex.critical,
          },
        ]}
      >
        <BlurView
          intensity={90}
          style={StyleSheet.absoluteFill}
          tint={resolved === "dark" ? "dark" : "light"}
        />
        <View
          style={[
            StyleSheet.absoluteFill,
            { backgroundColor: native.surface.default, opacity: 0.88 },
          ]}
        />
      </View>
    </Modal>
  );
}
