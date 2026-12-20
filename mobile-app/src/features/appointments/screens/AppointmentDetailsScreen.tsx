import { useRouter, type Href } from "expo-router";
import { useCallback, useMemo } from "react";
import { ScrollView, View } from "react-native";
import Animated, { FadeIn } from "react-native-reanimated";
import { useTranslation } from "react-i18next";

import { DeleteConfirmationDialog, DetailsActionBar, FeedbackOverlayModal, DETAILS_ACTION_BAR_HEIGHT, DetailsSection, ThemedView, deleteIcon, editIcon, AUTH_SLIDE_EASING, getAuthSlideDuration, useResolvedTheme, semantic } from "@/design-system";
import { navBackChevronIcon, navForwardChevronIcon } from "@/helpers/i18n/navBackChevron";
import { pickLocalizedName } from "@/localization";
import { formatPatientName } from "@/features/patients";
import {
  initialsFromPatientName,
  patientInitialsColorsFromName,
} from "@/helpers/patients/patientInitials";
import { dayjsTimePattern } from "@/helpers/ui/timeFormat";
import { AppointmentDetailsLoading } from "../components/appointment-details/AppointmentDetailsLoading";
import { AppointmentDetailsUnavailable } from "../components/appointment-details/AppointmentDetailsUnavailable";
import { AppointmentPatientAvatar } from "../components/appointment-details/AppointmentPatientAvatar";
import { AppointmentPatientHero } from "../components/appointment-details/AppointmentPatientHero";
import { useAppointmentDetails } from "../hooks/useAppointmentDetails";
import { useDeleteAppointment } from "../hooks/useDeleteAppointment";
import { appointmentDetailFields } from "../utils/appointmentDetailFields";
import { appointmentEditDraft } from "../utils/appointmentEditDraft";
import { useAddAppointmentStore, useResolvedLocale } from "@/stores";
import { useHourFormat } from "../state/schedulePreferencesStore";

export type AppointmentDetailsScreenProps = {
  appointmentId: string | undefined;
};

export function AppointmentDetailsScreen({
  appointmentId,
}: AppointmentDetailsScreenProps) {
  const { t } = useTranslation(["schedule", "common", "errors", "a11y"]);
  const router = useRouter();
  const resolvedTheme = useResolvedTheme();
  const hourFormat = useHourFormat();
  const locale = useResolvedLocale();
  const { details, isLoading, error } = useAppointmentDetails(appointmentId);
  const openForEdit = useAddAppointmentStore((state) => state.openForEdit);
  const slideDuration = getAuthSlideDuration();

  const goBack = useCallback(() => {
    if (router.canGoBack()) {
      router.back();
      return;
    }

    router.replace("/(tabs)/schedule" as Href);
  }, [router]);

  const deletion = useDeleteAppointment(details, goBack);

  const handleEdit = useCallback(() => {
    if (!details) {
      return;
    }

    openForEdit(appointmentEditDraft(details));
  }, [details, openForEdit]);

  const subject =
    details?.appointment.subject?.trim() || t("schedule:add.defaultSubject");
  const typeName = details?.type
    ? pickLocalizedName(details.type, locale) || null
    : null;
  const locationName = details?.location
    ? pickLocalizedName(details.location, locale) || null
    : null;
  const notes = details?.appointment.description?.trim() || null;

  const patientName = details?.patient
    ? formatPatientName(details.patient) || t("common:patient.unnamed")
    : t("schedule:details.noPatientLinked");
  const profilePhoto = details?.patient?.profilePhoto ?? null;
  const patientId = details?.patient?.id;
  const initials = useMemo(
    () => initialsFromPatientName(patientName),
    [patientName],
  );
  const initialsColors = useMemo(
    () =>
      patientInitialsColorsFromName(patientName, {
        isDark: resolvedTheme === "dark",
      }),
    [patientName, resolvedTheme],
  );

  const appointmentFields = useMemo(
    () =>
      details
        ? appointmentDetailFields(
            details,
            { subject, typeName, locationName, timePattern: dayjsTimePattern(hourFormat) },
            t,
          )
        : [],
    [details, hourFormat, locationName, subject, t, typeName],
  );

  if (isLoading) {
    return <AppointmentDetailsLoading />;
  }

  if (error || !details) {
    return <AppointmentDetailsUnavailable failed={Boolean(error)} onBack={goBack} />;
  }

  return (
    <ThemedView
      edges={["bottom", "left", "right"]}
      inset="none"
      padBottom={false}
      scroll={false}
      variant="screen"
    >
      <ScrollView
        className="flex-1"
        contentContainerStyle={{
          paddingBottom:
            semantic.space.section +
            DETAILS_ACTION_BAR_HEIGHT +
            semantic.space.stack.compact,
        }}
        keyboardShouldPersistTaps="handled"
        showsVerticalScrollIndicator={false}
      >
        <Animated.View
          entering={FadeIn.duration(slideDuration).easing(AUTH_SLIDE_EASING)}
        >
          <AppointmentPatientHero
            avatar={
              patientId ? (
                <AppointmentPatientAvatar
                  initials={initials}
                  initialsColors={initialsColors}
                  profilePhoto={profilePhoto}
                />
              ) : null
            }
            displayName={patientName}
            forwardIcon={navForwardChevronIcon()}
            onPress={
              patientId
                ? () => router.push(`/patients/${patientId}` as Href)
                : undefined
            }
          />

          <View className="px-page pt-section">
            <DetailsSection
              fields={appointmentFields}
              note={{
                value: notes ?? t("common:empty.noNotes"),
                empty: !notes,
              }}
              title={t("schedule:details.title")}
            />
          </View>
        </Animated.View>
      </ScrollView>

      <DetailsActionBar
        items={[
          {
            icon: navBackChevronIcon(),
            label: t("common:actions.back"),
            onPress: goBack,
          },
          {
            icon: editIcon,
            label: t("common:actions.edit"),
            onPress: handleEdit,
          },
          {
            icon: deleteIcon,
            label: t("common:actions.delete"),
            onPress: deletion.requestDelete,
            tone: "alert",
          },
        ]}
      />

      <DeleteConfirmationDialog
        confirming={deletion.isDeleting}
        onCancel={deletion.cancelDelete}
        onConfirm={deletion.confirmDelete}
        visible={deletion.deleteVisible}
      />

      <FeedbackOverlayModal feedback={deletion.deleteFeedback} />
    </ThemedView>
  );
}
