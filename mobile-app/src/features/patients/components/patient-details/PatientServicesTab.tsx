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
  notesIcon,
  useNativeColors,
  semantic,
} from "@/design-system";
import { groupByDayKey } from "@/helpers/ui/dayGroups";
import type { PatientServiceItem } from "../../hooks/usePatientServices";
import { useScrollToClosestDay } from "@/hooks/ui/useScrollToClosestDay";
import { useAuthUser } from "@/stores";
import { patientScheduleBinding } from "../../services/patientScheduleBinding";

import { PatientServiceResultItem } from "./PatientServiceResultItem";

type PatientServicesTabProps = {
  services: readonly PatientServiceItem[];
  isLoading: boolean;
  error?: Error | null;
};

type PatientServiceDayGroup = {
  dayKey: string;
  items: PatientServiceItem[];
};

export function PatientServicesTab({
  services,
  isLoading,
  error = null,
}: PatientServicesTabProps) {
  const { t } = useTranslation("patients");
  const native = useNativeColors();
  const currency = useAuthUser()?.currencySymbol;
  const listRef = useRef<FlatListType<PatientServiceDayGroup>>(null);
  const { DayGroup, toDayKey } = patientScheduleBinding.require();

  const dayGroups = useMemo(
    () => groupByDayKey(services, (service) => toDayKey(service.date)),
    [services, toDayKey],
  );

  const { onScrollToIndexFailed } = useScrollToClosestDay(
    listRef,
    dayGroups,
    isLoading,
  );

  const renderItem = useCallback(
    ({ item }: { item: PatientServiceDayGroup }) => (
      <DayGroup
        dayKey={item.dayKey}
        items={item.items}
        renderItem={(service) => (
          <PatientServiceResultItem currency={currency} item={service} />
        )}
      />
    ),
    [DayGroup, currency],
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
        {t("patients:tabs.servicesError")}
      </ThemedText>
    );
  }

  if (services.length === 0) {
    return <EmptyState icon={notesIcon} title={t("patients:tabs.noServices")} />;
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
