import type { ComponentProps } from "react";

import { Button } from "@/design-system";

import { SettingsProfileRow } from "./SettingsProfileRow";

type SettingsProfileHeaderProps = ComponentProps<typeof SettingsProfileRow> & {
  /** When true the row toggles the clinic switcher and shows its chevron. */
  switchable: boolean;
  expanded: boolean;
  onToggle: () => void;
};

export function SettingsProfileHeader({
  switchable,
  expanded,
  onToggle,
  chevronStyle,
  ...rowProps
}: SettingsProfileHeaderProps) {
  const row = (
    <SettingsProfileRow {...rowProps} chevronStyle={switchable ? chevronStyle : undefined} />
  );

  if (!switchable) {
    return row;
  }

  return (
    <Button
      accessibilityState={{ expanded }}
      className="w-full"
      onPress={onToggle}
      ripple={false}
      size="none"
      tone="neutral"
      variant="ghost"
    >
      {row}
    </Button>
  );
}
