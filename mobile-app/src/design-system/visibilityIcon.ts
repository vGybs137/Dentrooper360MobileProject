export function visibilityIcon(isVisible: boolean) {
  return isVisible
    ? ({
        ios: "eye.slash",
        android: "visibility_off",
        web: "visibility_off",
      } as const)
    : ({
        ios: "eye",
        android: "visibility",
        web: "visibility",
      } as const);
}
