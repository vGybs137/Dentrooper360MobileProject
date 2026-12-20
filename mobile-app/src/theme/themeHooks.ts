import { useResolvedTheme } from "@/stores/themePreferencesStore";
import { getNativeColors, type ThemePalette } from "../design-system/tokens";

export function useNativeColors(): ThemePalette {
  return getNativeColors(useResolvedTheme());
}
