import { useCallback, useMemo, useRef } from "react";
import { useTranslation } from "react-i18next";
import {
  ActivityIndicator,
  FlatList,
  View,
  type FlatList as FlatListType,
} from "react-native";

import {
  EmptyState,
  ThemedText,
  balanceIcon,
  useNativeColors,
  semantic,
} from "@/design-system";
import { groupByDayKey } from "@/helpers/ui/dayGroups";
import type { PatientPaymentItem } from "../../hooks/usePatientPayments";
import { useScrollToClosestDay } from "@/hooks/ui/useScrollToClosestDay";
import { patientScheduleBinding } from "../../services/patientScheduleBinding";

import { PatientPaymentResultItem } from "./PatientPaymentResultItem";

type PatientPaymentsTabProps = {
  payments: readonly PatientPaymentItem[];
  isLoading: boolean;
  error?: Error | null;
};

type PatientPaymentDayGroup = {
  dayKey: string;
  items: PatientPaymentItem[];
};

export function PatientPaymentsTab({
  payments,
  isLoading,
  error = null,
}: PatientPaymentsTabProps) {
  const { t } = useTranslation("patients");
  const native = useNativeColors();
  const listRef = useRef<FlatListType<PatientPaymentDayGroup>>(null);
  const { DayGroup, toDayKey } = patientScheduleBinding.require();

  const dayGroups = useMemo(
    () => groupByDayKey(payments, (payment) => toDayKey(payment.date)),
    [payments, toDayKey],
  );

  const { onScrollToIndexFailed } = useScrollToClosestDay(
    listRef,
    dayGroups,
    isLoading,
  );

  const renderItem = useCallback(
    ({ item }: { item: PatientPaymentDayGroup }) => (
      <DayGroup
        dayKey={item.dayKey}
        items={item.items}
        renderItem={(payment) => <PatientPaymentResultItem item={payment} />}
      />
    ),
    [DayGroup],
  );

  if (isLoading) {
    return (
      <View className="items-center py-section">
        <ActivityIndicator color={native.brand.default} />
      </View>
    );
  }

  if (error) {
    return (
      <ThemedText className="px-page py-stack" tone="alert" variant="body">
        {t("patients:tabs.paymentsError")}
      </ThemedText>
    );
  }

  if (payments.length === 0) {
    return <EmptyState icon={balanceIcon} title={t("patients:tabs.noPayments")} />;
  }

  return (
    <FlatList
      ref={listRef}
      className="flex-1"
      contentContainerStyle={{ paddingBottom: semantic.space.stack.default }}
      data={dayGroups}
      keyExtractor={(item) => item.dayKey}
      onScrollToIndexFailed={onScrollToIndexFailed}
      renderItem={renderItem}
      showsVerticalScrollIndicator={false}
    />
  );
}
