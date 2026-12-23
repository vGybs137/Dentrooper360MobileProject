import { useCallback, useEffect, useRef, type RefObject } from "react";
import type { FlatList as FlatListType } from "react-native";

import { findClosestDayGroupIndex, useLatestRef, type DayKeyedGroup } from "@/shared";

import { patientScheduleBinding } from "../services/patientScheduleBinding";

/**
 * Scroll a day-grouped FlatList to today (or the closest day) once after load.
 */
export function useScrollToClosestDay<T extends DayKeyedGroup<string>>(
  listRef: RefObject<FlatListType<T> | null>,
  dayGroups: readonly T[],
  isLoading: boolean,
): {
  onScrollToIndexFailed: (info: {
    index: number;
    highestMeasuredFrameIndex: number;
    averageItemLength: number;
  }) => void;
} {
  const hasScrolledToToday = useRef(false);
  const dayGroupsRef = useLatestRef(dayGroups);
  const dayGroupKeys = dayGroups.map((group) => group.dayKey).join("|");

  useEffect(() => {
    const currentGroups = dayGroupsRef.current;
    if (isLoading || currentGroups.length === 0 || hasScrolledToToday.current) {
      return;
    }

    const todayKey = patientScheduleBinding.require().toDayKey(new Date());
    const index = findClosestDayGroupIndex(currentGroups, todayKey);
    if (index < 0) {
      return;
    }

    const timer = setTimeout(() => {
      requestAnimationFrame(() => {
        listRef.current?.scrollToIndex({
          index,
          animated: true,
          viewPosition: 0.5,
        });
        hasScrolledToToday.current = true;
      });
    }, 120);

    return () => clearTimeout(timer);
  }, [dayGroupKeys, dayGroupsRef, isLoading, listRef]);

  const onScrollToIndexFailed = useCallback(
    (info: {
      index: number;
      highestMeasuredFrameIndex: number;
      averageItemLength: number;
    }) => {
      listRef.current?.scrollToOffset({
        offset: Math.max(0, info.averageItemLength * info.index),
        animated: false,
      });
      requestAnimationFrame(() => {
        listRef.current?.scrollToIndex({
          index: info.index,
          animated: true,
          viewPosition: 0.5,
        });
      });
    },
    [listRef],
  );

  return { onScrollToIndexFailed };
}
