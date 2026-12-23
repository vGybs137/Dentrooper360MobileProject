import { View } from "react-native";

import { cn } from "@/shared";

export function FormDivider({ className }: { className?: string }) {
  return <View className={cn("h-px w-full bg-border-subtle", className)} />;
}
