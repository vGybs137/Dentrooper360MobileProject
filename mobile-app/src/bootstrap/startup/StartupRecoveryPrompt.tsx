import type { ReactNode } from "react";

import { ThemedText, ThemedView } from "@/design-system";

type StartupRecoveryPromptProps = {
  message: string;
  children: ReactNode;
};

/** Message and recovery actions shown on the branded splash when startup stalls. */
export function StartupRecoveryPrompt({ message, children }: StartupRecoveryPromptProps) {
  return (
    <ThemedView align="center" space="compact" variant="stack">
      <ThemedText align="center" tone="muted">
        {message}
      </ThemedText>
      {children}
    </ThemedView>
  );
}
