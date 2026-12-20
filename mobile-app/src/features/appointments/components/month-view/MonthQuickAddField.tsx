import {
  semantic,
  FeedbackOverlayModal,
  type FeedbackOverlayProps,
} from "@/design-system";

import {
  memo,
  useCallback,
  useDeferredValue,
  useMemo,
  useRef,
  useState,
} from "react";
import { useTranslation } from "react-i18next";
import {
  Keyboard,
  View,
  type View as RNView,
} from "react-native";
import Animated from "react-native-reanimated";
import {
  MONTH_QUICK_ADD_COLLAPSED_HEIGHT,
  MONTH_QUICK_ADD_EXPANDED_HEIGHT,
} from "../../constants/schedule";
import { createMonthQuickAddAppointment } from "../../quick-add/createMonthQuickAddAppointment";
import {
  applyPatientNameToQuickAdd,
  derivePatientSuggestionQuery,
  patientStillSelectedInText,
  usePatientSuggestions,
  type PatientCardData,
} from "@/features/patients";
import { useMonthQuickAddFocus } from "../../hooks/useMonthQuickAddFocus";
import { useMonthQuickAddMotion } from "../../hooks/useMonthQuickAddMotion";
import { useUserScheduleHours } from "../../hooks/useUserScheduleHours";
import { useAuthUser } from "@/stores";
import type { MonthDayEventPreview } from "../../types";
import type { DayKey } from "../../utils/calendar";
import { monthQuickAddLayoutStyles } from "../../utils/monthQuickAddLayoutStyles";

import { MonthQuickAddPatientSuggestions } from "./MonthQuickAddPatientSuggestions";
import { MonthQuickAddPill } from "./MonthQuickAddPill";

export { MONTH_QUICK_ADD_COLLAPSED_HEIGHT, MONTH_QUICK_ADD_EXPANDED_HEIGHT };

const MAX_SUGGESTIONS = 8;

export type MonthQuickAddFieldProps = {
  dayKey: DayKey;
  events: MonthDayEventPreview[];
  /** Optional controlled placeholder override. */
  placeholder?: string;
};

function MonthQuickAddFieldComponent({
  dayKey,
  events,
  placeholder: placeholderProp,
}: MonthQuickAddFieldProps) {
  const { t } = useTranslation(["schedule", "common", "a11y"]);
  const placeholder =
    placeholderProp ?? t("schedule:quickAdd.placeholder");
  const user = useAuthUser();
  const { hoursForDayKey, envelope } = useUserScheduleHours();
  const dayHours = useMemo(
    () => hoursForDayKey(dayKey),
    [dayKey, hoursForDayKey],
  );
  const reservedRef = useRef<RNView>(null);
  const verticalPadRef = useRef(0);
  const submittingRef = useRef(false);
  const [text, setText] = useState("");
  const { focused, setFocused, clearBlurTimeout, handleFocus, handleBlur } =
    useMonthQuickAddFocus();
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [selectedPatient, setSelectedPatient] =
    useState<PatientCardData | null>(null);
  const [feedback, setFeedback] = useState<FeedbackOverlayProps | null>(null);

  const suggestionQuery = useMemo(
    () => derivePatientSuggestionQuery(text),
    [text],
  );
  const deferredSuggestionQuery = useDeferredValue(suggestionQuery);
  const suggestionsEnabled =
    focused && !selectedPatient && deferredSuggestionQuery.length >= 2;
  const { patients: suggestionPatients } = usePatientSuggestions(
    deferredSuggestionQuery,
    { enabled: suggestionsEnabled, limit: MAX_SUGGESTIONS },
  );
  const showSuggestions = suggestionsEnabled && suggestionPatients.length > 0;

  const dismissFeedback = useCallback(() => {
    setFeedback(null);
  }, []);

  const showErrorFeedback = useCallback(
    (title: string, message: string) => {
      setFeedback({
        stage: "error",
        title,
        message,
        retryLabel: t("common:actions.dismiss"),
        onRetry: dismissFeedback,
        onDismiss: dismissFeedback,
      });
    },
    [dismissFeedback],
  );

  const handleChangeText = useCallback((next: string) => {
    setText(next);
    setSelectedPatient((current) => {
      if (!current) {
        return null;
      }
      return patientStillSelectedInText(next, current) ? current : null;
    });
  }, []);

  const handleSelectPatient = useCallback(
    (patient: PatientCardData) => {
      clearBlurTimeout();
      setText((current) =>
        applyPatientNameToQuickAdd(
          current,
          suggestionQuery,
          patient.displayName,
        ),
      );
      setSelectedPatient(patient);
      setFocused(true);
    },
    [clearBlurTimeout, setFocused, suggestionQuery],
  );

  // Equal inset above/below the pill. Do not use safe-area bottom — NativeTabs
  // already sit under this screen, so insets.bottom would leave a large empty gap.
  const verticalPad = semantic.space.stack.compact;
  verticalPadRef.current = verticalPad;
  const sideInset = semantic.space.page;
  const canSubmit = text.trim().length > 0 && !isSubmitting;
  const { liftStyle, pillChromeStyle } = useMonthQuickAddMotion({
    focused,
    sideInset,
    reservedRef,
    verticalPadRef,
  });

  const handleSubmit = useCallback(async () => {
    const trimmed = text.trim();
    if (!trimmed || submittingRef.current) return;

    if (!user?.id) {
      showErrorFeedback(
        t("schedule:quickAdd.error.unableAdd"),
        t("schedule:form.error.signInCreate"),
      );
      return;
    }

    submittingRef.current = true;
    setIsSubmitting(true);
    Keyboard.dismiss();

    try {
      const result = await createMonthQuickAddAppointment({
        text: trimmed,
        dayKey,
        events,
        providerId: user.id,
        parseStartHour: dayHours?.startHour ?? envelope.startHour,
        parseEndHour: dayHours?.endHour ?? envelope.endHour,
        hoursForDayKey,
        patientId: selectedPatient?.id ?? null,
      });
      if (result.ok) {
        setText("");
        setSelectedPatient(null);
        return;
      }

      showErrorFeedback(result.title, result.message);
    } finally {
      submittingRef.current = false;
      setIsSubmitting(false);
    }
  }, [
    dayHours?.endHour,
    dayHours?.startHour,
    dayKey,
    envelope.endHour,
    envelope.startHour,
    events,
    hoursForDayKey,
    selectedPatient?.id,
    showErrorFeedback,
    text,
    user?.id,
  ]);

  const { reservedStyle, slotStyle, suggestionsStyle } = useMemo(
    () => monthQuickAddLayoutStyles(verticalPad, sideInset),
    [sideInset, verticalPad],
  );

  return (
    <>
      <View ref={reservedRef} pointerEvents="box-none" style={reservedStyle}>
        <Animated.View pointerEvents="box-none" style={[slotStyle, liftStyle]}>
          {showSuggestions ? (
            <View pointerEvents="box-none" style={suggestionsStyle}>
              <MonthQuickAddPatientSuggestions
                onSelect={handleSelectPatient}
                patients={suggestionPatients}
                searchQuery={deferredSuggestionQuery}
              />
            </View>
          ) : null}

          <MonthQuickAddPill
            canSubmit={canSubmit}
            chromeStyle={pillChromeStyle}
            editable={!isSubmitting}
            onBlur={handleBlur}
            onChangeText={handleChangeText}
            onFocus={handleFocus}
            onSubmit={() => {
              void handleSubmit();
            }}
            placeholder={placeholder}
            text={text}
          />
        </Animated.View>
      </View>

      <FeedbackOverlayModal feedback={feedback} />
    </>
  );
}

export const MonthQuickAddField = memo(MonthQuickAddFieldComponent);
