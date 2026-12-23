import type { ReactNode } from "react";

import { ThemedText, ThemedView, semantic } from "@/design-system";

export type {
  SettingsSelectOption,
  SettingsSymbolName,
} from "./settingsRow.types";

export function SettingsSection({
  label,
  children,
}: {
  label: string;
  children: ReactNode;
}) {
  return (
    <ThemedView space="compact" variant="stack">
      <ThemedText
        style={{ paddingHorizontal: semantic.space.inline.compact }}
        tone="muted"
        variant="label"
      >
        {label}
      </ThemedText>
      <ThemedView
        className="overflow-hidden"
        inset="none"
        surface="sunken"
        variant="card"
      >
        {children}
      </ThemedView>
    </ThemedView>
  );
}
