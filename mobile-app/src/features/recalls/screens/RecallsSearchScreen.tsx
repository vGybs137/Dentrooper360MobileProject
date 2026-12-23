import { useRouter, type Href } from "expo-router";
import { useCallback, useDeferredValue, useMemo, useState } from "react";
import { View } from "react-native";
import { useTranslation } from "react-i18next";

import { EntitySearchScreen } from "@/design-system";

import { RecallListItem } from "../components/RecallListItem";
import {
  useProviderRecalls,
  type ProviderRecallItem,
} from "../hooks/useProviderRecalls";
import { filterProviderRecalls } from "../utils/filterProviderRecalls";

export function RecallsSearchScreen() {
  const { t } = useTranslation(["recalls", "a11y"]);
  const router = useRouter();
  const [query, setQuery] = useState("");
  const deferredQuery = useDeferredValue(query);
  const hasQuery = query.trim().length > 0;
  const filterQuery = deferredQuery.trim() ? deferredQuery : query;
  const { recalls, isLoading, error } = useProviderRecalls({
    enabled: hasQuery,
  });
  const visibleRecalls = useMemo(
    () => (hasQuery ? filterProviderRecalls(recalls, filterQuery) : []),
    [filterQuery, hasQuery, recalls],
  );

  const handleRecallPress = useCallback(
    (recall: ProviderRecallItem) => {
      router.push(`/recalls/${recall.id}` as Href);
    },
    [router],
  );

  const renderItem = useCallback(
    ({ item }: { item: ProviderRecallItem }) => (
      <View className="px-page pb-stack-compact">
        <RecallListItem
          item={item}
          onPress={() => handleRecallPress(item)}
          searchQuery={deferredQuery}
        />
      </View>
    ),
    [deferredQuery, handleRecallPress],
  );

  const keyExtractor = useCallback((item: ProviderRecallItem) => item.id, []);

  return (
    <EntitySearchScreen
      data={visibleRecalls}
      entityLabel={t("recalls:search.entityLabel")}
      error={error}
      fallbackHref={"/(tabs)/recalls" as Href}
      hasQuery={hasQuery}
      isLoading={isLoading}
      keyExtractor={keyExtractor}
      onChangeQuery={setQuery}
      query={query}
      renderItem={renderItem}
      searchAccessibilityLabel={t("a11y:searchRecalls")}
      searchPlaceholder={t("recalls:search.placeholder")}
    />
  );
}
