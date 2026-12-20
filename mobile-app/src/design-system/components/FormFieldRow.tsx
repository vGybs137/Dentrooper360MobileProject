import type { ReactNode } from "react";
import { View } from "react-native";

import { cn } from "@/shared";

import { ThemedIcon, type ThemedIconProps } from "./ThemedIcon";

type FormFieldRowProps = {
  icon: NonNullable<ThemedIconProps["name"]>;
  children: ReactNode;
  /** `center` for single-line rows; `start` for multiline fields. */
  align?: "center" | "start";
};

export function FormFieldRow({
  icon,
  children,
  align = "start",
}: FormFieldRowProps) {
  return (
    <View
      className={cn(
        "w-full flex-row gap-3",
        align === "center" ? "items-center" : "items-start",
      )}
    >
      <View
        className={cn(
          "size-5 shrink-0 items-center justify-center",
          align === "start" && "mt-stack-compact",
        )}
      >
        <ThemedIcon dimension={20} name={icon} tone="muted" />
      </View>
      <View className="min-w-0 flex-1">{children}</View>
    </View>
  );
}
