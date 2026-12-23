export type AppTabName =
  | "schedule"
  | "patients"
  | "payments"
  | "recalls"
  | "settings";

export type AppTabDefinition = {
  name: AppTabName;
  labelKey: `navigation:tabs.${AppTabName}`;
  href: `/(tabs)/${string}`;
  sf: { default: string; selected: string };
  md: string;
};
