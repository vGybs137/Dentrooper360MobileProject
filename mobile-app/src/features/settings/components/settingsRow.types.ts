import type { ComponentProps } from "react";

import type { ThemedIcon } from "@/design-system";

export type SettingsSymbolName = NonNullable<
  ComponentProps<typeof ThemedIcon>["name"]
>;

export type SettingsSelectOption<T extends string | number> = {
  value: T;
  label: string;
};
