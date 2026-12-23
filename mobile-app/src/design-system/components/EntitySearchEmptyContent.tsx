import { ActivityIndicator, View } from "react-native";

import { useNativeColors } from "../theme";

import { ThemedText } from "./ThemedText";
import type { EntitySearchEmptyCopy } from "./entitySearch.types";

export type EntitySearchEmptyContentProps = {
  copy: EntitySearchEmptyCopy;
  error: Error | null;
  hasQuery: boolean;
  isLoading: boolean;
  query: string;
};

export function EntitySearchEmptyContent({
  copy,
  error,
  hasQuery,
  isLoading,
  query,
}: EntitySearchEmptyContentProps) {
  const native = useNativeColors();
  const trimmed = query.trim();

  return (
    <View>
      {isLoading ? (
        <View className="items-center pt-stack-default">
          <ActivityIndicator color={native.brand.default} />
        </View>
      ) : null}

      {error ? (
        <View className="px-page pt-stack-default">
          <ThemedText align="center" tone="alert" variant="body">
            {copy.error}
          </ThemedText>
        </View>
      ) : null}

      {!isLoading && !error && hasQuery ? (
        <View className="px-page pt-stack-default">
          <ThemedText align="center" tone="muted" variant="body">
            {trimmed.length > 0 ? copy.noMatch(trimmed) : copy.noMatchFallback}
          </ThemedText>
        </View>
      ) : null}
    </View>
  );
}
