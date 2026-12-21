import { useMemo, useRef } from "react";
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
  calendarIcon,
  useNativeColors,
  semantic,
} from "@/design-system";
import type { PatientAppointmentItem } from "../../hooks/usePatientAppointments";
import { useScrollToClosestDay } from "../../hooks/useScrollToClosestDay";
import {
  patientScheduleBinding,
  type PatientScheduleAppointmentPreview,
  type PatientSchedulePort,
} from "../../services/patientScheduleBinding";

type PatientAppointmentsTabProps = {
  appointments: readonly PatientAppointmentItem[];
  isLoading: boolean;
  error?: Error | null;
  onAddAppointment?: () => void;
};

type PatientAppointmentDayGroup = {
  dayKey: string;
  events: PatientScheduleAppointmentPreview[];
};

function toSearchPreview(
  item: PatientAppointmentItem,
): PatientScheduleAppointmentPreview {
  return {
    id: item.id,
    title: item.subject,
    color: item.typeColor,
    typeName: item.typeName,
    startTime: item.startTime.getTime(),
    endTime: item.endTime.getTime(),
  };
}

function groupAppointmentsByDay(
  appointments: readonly PatientAppointmentItem[],
  toDayKey: PatientSchedulePort["toDayKey"],
): PatientAppointmentDayGroup[] {
  const groups = new Map<string, PatientScheduleAppointmentPreview[]>();

  for (const appointment of appointments) {
    const dayKey = toDayKey(appointment.startTime);
    const preview = toSearchPreview(appointment);
    const existing = groups.get(dayKey);

    if (existing) {
      existing.push(preview);
    } else {
      groups.set(dayKey, [preview]);
    }
  }

  return [...groups.entries()].map(([dayKey, events]) => ({
    dayKey,
    events,
  }));
}

function renderDayGroup({ item }: { item: PatientAppointmentDayGroup }) {
  const { AppointmentListItem, DayGroup } = patientScheduleBinding.require();
  return (
    <DayGroup
      dayKey={item.dayKey}
      items={item.events}
      renderItem={(event) => <AppointmentListItem event={event} />}
    />
  );
}

export function PatientAppointmentsTab({
  appointments,
  isLoading,
  error = null,
  onAddAppointment,
}: PatientAppointmentsTabProps) {
  const { t } = useTranslation(["patients", "schedule"]);
  const native = useNativeColors();
  const listRef = useRef<FlatListType<PatientAppointmentDayGroup>>(null);
  const { toDayKey } = patientScheduleBinding.require();

  const dayGroups = useMemo(
    () => groupAppointmentsByDay(appointments, toDayKey),
    [appointments, toDayKey],
  );

  const { onScrollToIndexFailed } = useScrollToClosestDay(
    listRef,
    dayGroups,
    isLoading,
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
        {t("patients:tabs.appointmentsError")}
      </ThemedText>
    );
  }

  if (appointments.length === 0) {
    return (
      <EmptyState
        action={
          onAddAppointment
            ? { label: t("patients:menu.addAppointment"), onPress: onAddAppointment }
            : null
        }
        icon={calendarIcon}
        title={t("patients:tabs.noAppointments")}
      />
    );
  }

  return (
    <FlatList
      ref={listRef}
      className="flex-1"
      contentContainerStyle={{ paddingBottom: semantic.space.stack.default }}
      data={dayGroups}
      keyExtractor={(item) => item.dayKey}
      onScrollToIndexFailed={onScrollToIndexFailed}
      renderItem={renderDayGroup}
      showsVerticalScrollIndicator={false}
    />
  );
}
