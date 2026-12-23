import { useLocalSearchParams } from "expo-router";
import { useEffect } from "react";
import { useWindowDimensions } from "react-native";
import Animated, {
  Extrapolation,
  interpolate,
  useAnimatedStyle,
  useSharedValue,
} from "react-native-reanimated";

import { BrandLogo, SplashFooter, ThemedView } from "@/design-system";
import { isIntroFromSplash } from "@/shared";

import { LoginForm } from "../components/LoginForm";
import { useLoginLogoIntroStyle } from "../hooks/useLoginLogoIntroStyle";
import { useLoginLogoRestLayout } from "../hooks/useLoginLogoRestLayout";
import { useSplashIntro } from "../hooks/useSplashIntro";

type LoginScreenProps = {
  /** Runs once the screen is shown, before the splash intro starts. */
  onShown: () => unknown;
};

export function LoginScreen({ onShown }: LoginScreenProps) {
  const { intro, customerId: customerIdParam } = useLocalSearchParams<{
    intro?: string | string[];
    customerId?: string | string[];
  }>();
  const animateFromSplash = isIntroFromSplash(intro);
  const loginCustomerId = Array.isArray(customerIdParam)
    ? customerIdParam[0]
    : customerIdParam;
  const { height: windowHeight } = useWindowDimensions();
  const splashIntro = useSplashIntro(animateFromSplash);
  const logoHeight = useSharedValue(0);
  const onLogoLayout = useLoginLogoRestLayout();
  const logoStyle = useLoginLogoIntroStyle(
    animateFromSplash,
    windowHeight,
    splashIntro.progress,
    logoHeight,
  );

  useEffect(() => void onShown(), [onShown]);

  useEffect(() => {
    if (animateFromSplash) {
      splashIntro.start();
    }
    // start() is guarded by a shared value, so it is safe across renders.
    // eslint-disable-next-line react-hooks/exhaustive-deps -- only run for the splash intro
  }, [animateFromSplash]);

  const incomingStyle = useAnimatedStyle(() => {
    if (!animateFromSplash) {
      return { opacity: 1, transform: [{ translateY: 0 }] };
    }

    return {
      opacity: interpolate(
        splashIntro.progress.value,
        [0, 0.2],
        [0, 1],
        Extrapolation.CLAMP,
      ),
      transform: [
        {
          translateY: (1 - splashIntro.progress.value) * windowHeight,
        },
      ],
    };
  });

  return (
    <ThemedView
      edges={[]}
      inset="none"
      keyboardAvoiding
      padBottom={false}
      scroll={false}
      surface="default"
      variant="screen"
    >
      <SplashFooter />
      <LoginForm
        contentStyle={incomingStyle}
        customerId={loginCustomerId?.trim() ? loginCustomerId.trim() : undefined}
        logo={
          <Animated.View
            className="items-center"
            onLayout={(event) => {
              logoHeight.set(event.nativeEvent.layout.height);
              onLogoLayout(event);
            }}
            style={logoStyle}
          >
            <BrandLogo
              showWordmark={animateFromSplash}
              wordmarkStyle={splashIntro.wordmarkStyle}
            />
          </Animated.View>
        }
        onFieldsLayout={splashIntro.onContentLayout}
      />
    </ThemedView>
  );
}
