import { makeMutable } from "react-native-reanimated";

const loginLogoHeight = makeMutable(0);
export const loginLogoRestY = makeMutable(0);

export function registerLoginLogoRest(height: number, y: number) {
  if (height <= 0) {
    return;
  }

  loginLogoHeight.value = height;
  loginLogoRestY.value = y;
}

export function getLoginLogoRestTranslateY(
  windowHeight: number,
  logoHeight: number,
): number | null {
  "worklet";

  if (
    logoHeight <= 0 ||
    loginLogoRestY.value <= 0 ||
    loginLogoHeight.value <= 0
  ) {
    return null;
  }

  const centeredTop = (windowHeight - logoHeight) / 2;
  return loginLogoRestY.value - centeredTop;
}
