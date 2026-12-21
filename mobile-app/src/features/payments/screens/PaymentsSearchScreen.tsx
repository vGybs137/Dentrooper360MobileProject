import { useRouter, type Href } from "expo-router";
import { useCallback, useDeferredValue, useMemo, useState } from "react";
import { View } from "react-native";
import { useTranslation } from "react-i18next";

import { EntitySearchScreen } from "@/design-system";

import { PaymentListItem } from "../components/PaymentListItem";
import {
  useProviderPayments,
  type ProviderPaymentItem,
} from "../hooks/useProviderPayments";
import { filterProviderPayments } from "../utils/filterProviderPayments";

export function PaymentsSearchScreen() {
  const { t } = useTranslation(["payments", "a11y"]);
  const router = useRouter();
  const [query, setQuery] = useState("");
  const deferredQuery = useDeferredValue(query);
  const hasQuery = query.trim().length > 0;
  const filterQuery = deferredQuery.trim() ? deferredQuery : query;
  const { payments, isLoading, error } = useProviderPayments({
    enabled: hasQuery,
  });
  const visiblePayments = useMemo(
    () => (hasQuery ? filterProviderPayments(payments, filterQuery) : []),
    [filterQuery, hasQuery, payments],
  );

  const handlePaymentPress = useCallback(
    (payment: ProviderPaymentItem) => {
      if (!payment.patientId) {
        return;
      }

      router.push(`/patients/${payment.patientId}` as Href);
    },
    [router],
  );

  const renderItem = useCallback(
    ({ item }: { item: ProviderPaymentItem }) => (
      <View className="px-page pb-stack-compact">
        <PaymentListItem
          item={item}
          onPress={() => handlePaymentPress(item)}
          searchQuery={query}
        />
      </View>
    ),
    [handlePaymentPress, query],
  );

  const keyExtractor = useCallback((item: ProviderPaymentItem) => item.id, []);

  return (
    <EntitySearchScreen
      data={visiblePayments}
      entityLabel={t("payments:search.entityLabel")}
      error={error}
      fallbackHref={"/(tabs)/payments" as Href}
      hasQuery={hasQuery}
      isLoading={isLoading}
      keyExtractor={keyExtractor}
      onChangeQuery={setQuery}
      query={query}
      renderItem={renderItem}
      searchAccessibilityLabel={t("a11y:searchPayments")}
      searchPlaceholder={t("payments:search.placeholder")}
    />
  );
}
