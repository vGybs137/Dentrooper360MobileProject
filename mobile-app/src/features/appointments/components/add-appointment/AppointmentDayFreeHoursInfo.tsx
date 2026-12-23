import dayjs from "dayjs";
import { memo, useMemo, useState } from "react";
import { useTranslation } from "react-i18next";
import { View } from "react-native";

import { ActionMenu, ThemedIcon, infoIcon } from "@/design-system";
import { useDayFreeHours } from "../../hooks/useDayFreeHours";
import { useAddAppointmentStore } from "../../state/addAppointmentStore";

type AppointmentDayFreeHoursInfoProps = {
  date: Date;
  startTime: Date;
  endTime: Date;
};

function buildFreeHourItems(labels: readonly string[], outsideWorkingHours: boolean) {
  const tone = (outsideWorkingHours ? "alert" : "default") as "alert" | "default";
  return labels.map((label, index) => ({ key: String(index), label, tone, onPress: () => {} }));
}

function AppointmentDayFreeHoursInfoComponent({
  date,
  startTime,
  endTime,
}: AppointmentDayFreeHoursInfoProps) {
  const { t } = useTranslation(["schedule", "a11y"]);
  const editingAppointmentId = useAddAppointmentStore((state) => state.editingAppointmentId);
  const { labels, overlapsSelection, outsideWorkingHours } = useDayFreeHours(date, {
    excludeAppointmentId: editingAppointmentId,
    selectionStart: startTime,
    selectionEnd: endTime,
  });
  const [menuOpen, setMenuOpen] = useState(outsideWorkingHours || overlapsSelection);
  const triggerKey = `${outsideWorkingHours}:${overlapsSelection}:${startTime.getTime()}:${endTime.getTime()}`;
  const [prevTriggerKey, setPrevTriggerKey] = useState(triggerKey);
  if (prevTriggerKey !== triggerKey) {
    setPrevTriggerKey(triggerKey);
    if (outsideWorkingHours || overlapsSelection) {
      setMenuOpen(true);
    }
  }

  const title = useMemo(() => {
    if (outsideWorkingHours) return t("schedule:freeHours.outsideTitle");
    if (overlapsSelection) return t("schedule:freeHours.overlapTitle");
    return t("schedule:freeHours.title", { date: dayjs(date).format("D MMM, YYYY") });
  }, [date, overlapsSelection, outsideWorkingHours, t]);

  const titleTone = outsideWorkingHours ? "alert" : overlapsSelection ? "warning" : "muted";
  const iconTone = outsideWorkingHours ? "alert" : overlapsSelection ? "warning" : "brand";
  const items = useMemo(() => buildFreeHourItems(labels, outsideWorkingHours), [labels, outsideWorkingHours]);

  return (
    <ActionMenu
      accessibilityLabel={
        outsideWorkingHours
          ? t("a11y:freeHours.outsideWarning")
          : overlapsSelection
            ? t("a11y:freeHours.overlapWarning")
            : t("a11y:freeHours.info")
      }
      align="left"
      itemVariant="message"
      items={items}
      onOpenChange={setMenuOpen}
      open={menuOpen}
      title={title}
      titleTone={titleTone}
      trigger={
        <View className="size-5 items-center justify-center">
          <ThemedIcon dimension={20} name={infoIcon} tone={iconTone} />
        </View>
      }
    />
  );
}

export const AppointmentDayFreeHoursInfo = memo(
  AppointmentDayFreeHoursInfoComponent,
);
