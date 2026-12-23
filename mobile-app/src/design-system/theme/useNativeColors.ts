import { useResolvedTheme } from "./themePreferencesStore";
import { getNativeColors, type ThemePalette } from "../tokens";

export function useNativeColors(): ThemePalette {
  return getNativeColors(useResolvedTheme());
}
