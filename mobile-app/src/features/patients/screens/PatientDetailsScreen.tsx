import { useRouter, type Href } from "expo-router";
import { useCallback, useMemo, useState } from "react";
import { useTranslation } from "react-i18next";
import { View } from "react-native";
import Animated, { FadeIn } from "react-native-reanimated";

import { DeleteConfirmationDialog, FeedbackOverlayModal, ThemedView, AUTH_SLIDE_EASING, getAuthSlideDuration, semantic } from "@/design-system";
import { formatPatientName } from "../utils/formatPatientName";
import { usePatientAppointments } from "../hooks/usePatientAppointments";
import { findNextPatientVisit } from "../utils/findNextPatientVisit";
import { useDeletePatient } from "../hooks/useDeletePatient";
import { usePatientDetails } from "../hooks/usePatientDetails";
import { usePatientPayments } from "../hooks/usePatientPayments";
import { usePatientServices } from "../hooks/usePatientServices";
import { patientScheduleBinding } from "../services/patientScheduleBinding";
import { useAddPatientStore } from "../state/addPatientStore";
import { patientAppointmentDraft } from "../utils/patientAppointmentDraft";
import { patientInformationFields } from "../utils/patientInformationFields";
import { patientTimelineFields } from "../utils/patientTimelineFields";
import { useAuthUser } from "@/core/security";

import { PatientDetailsActionBar } from "../components/patient-details/PatientDetailsActionBar";
import { PatientDetailsHero } from "../components/patient-details/PatientDetailsHero";
import { PatientDetailsLoading } from "../components/patient-details/PatientDetailsLoading";
import { PatientDetailsTabContent } from "../components/patient-details/PatientDetailsTabContent";
import {
  PatientDetailsTabs,
  type PatientDetailsTab,
} from "../components/patient-details/PatientDetailsTabs";
import { PatientDetailsUnavailable } from "../components/patient-details/PatientDetailsUnavailable";

export type PatientDetailsScreenProps = {
  patientId: string | undefined;
};

export function PatientDetailsScreen({ patientId }: PatientDetailsScreenProps) {
  const { t } = useTranslation([
    "patients",
    "common",
    "errors",
  ]);
  const router = useRouter();
  const user = useAuthUser();
  const slideDuration = getAuthSlideDuration();
  const openForEdit = useAddPatientStore((state) => state.openForEdit);
  const { openAddAppointment: openWithPatient } = patientScheduleBinding.require();
  const { patient, isLoading, error } = usePatientDetails(patientId);
  const [activeTab, setActiveTab] = useState<PatientDetailsTab>("overview");
  const {
    appointments,
    isLoading: appointmentsLoading,
    error: appointmentsError,
  } = usePatientAppointments(patientId);
  const {
    services,
    isLoading: servicesLoading,
    error: servicesError,
  } = usePatientServices(patientId, {
    enabled: activeTab === "services",
  });
  const {
    payments,
    isLoading: paymentsLoading,
    error: paymentsError,
  } = usePatientPayments(patientId, {
    enabled: activeTab === "payments",
  });

  const nextAppointment = useMemo(
    () => findNextPatientVisit(appointments),
    [appointments],
  );

  const informationFields = useMemo(
    () =>
      patient
        ? patientInformationFields(patient, user?.currencySymbol, t)
        : [],
    [patient, t, user?.currencySymbol],
  );

  const timelineFields = useMemo(
    () =>
      patient ? patientTimelineFields(patient, nextAppointment, t) : [],
    [nextAppointment, patient, t],
  );

  const goBack = useCallback(() => {
    if (router.canGoBack()) {
      router.back();
      return;
    }

    router.replace("/(tabs)/patients" as Href);
  }, [router]);

  const deletion = useDeletePatient(patient, goBack);

  const handleAddAppointment = useCallback(() => {
    if (!patient) {
      return;
    }

    const displayName =
      formatPatientName(patient) || t("common:patient.unnamed");
    openWithPatient(patientAppointmentDraft(patient, displayName));
  }, [openWithPatient, patient, t]);

  const handleEdit = useCallback(() => {
    if (!patient) {
      return;
    }

    openForEdit(patient.id);
  }, [openForEdit, patient]);

  const tabContent = useMemo(
    () => (
      <PatientDetailsTabContent
        activeTab={activeTab}
        appointments={{
          appointments,
          error: appointmentsError,
          isLoading: appointmentsLoading,
          onAddAppointment: handleAddAppointment,
        }}
        overview={{ information: informationFields, timeline: timelineFields }}
        payments={{ error: paymentsError, isLoading: paymentsLoading, payments }}
        services={{ error: servicesError, isLoading: servicesLoading, services }}
      />
    ),
    [
      activeTab,
      appointments,
      appointmentsError,
      appointmentsLoading,
      handleAddAppointment,
      informationFields,
      payments,
      paymentsError,
      paymentsLoading,
      services,
      servicesError,
      servicesLoading,
      timelineFields,
    ],
  );

  if (isLoading) {
    return <PatientDetailsLoading />;
  }

  if (error || !patient || !patient.isActive) {
    return <PatientDetailsUnavailable failed={Boolean(error)} onBack={goBack} />;
  }

  return (
    <ThemedView
      edges={["bottom", "left", "right"]}
      inset="none"
      padBottom={false}
      scroll={false}
      variant="screen"
    >
      <PatientDetailsHero patient={patient} />
      <PatientDetailsTabs activeTab={activeTab} onSelectTab={setActiveTab} />

      <View
        className="min-h-0 flex-1 pt-stack"
        style={{
          paddingBottom: semantic.space.stack.compact,
        }}
      >
        <Animated.View
          className="min-h-0 flex-1"
          entering={FadeIn.duration(slideDuration).easing(AUTH_SLIDE_EASING)}
        >
          {tabContent}
        </Animated.View>
      </View>

      <PatientDetailsActionBar
        onBack={goBack}
        onDelete={deletion.requestDelete}
        onEdit={handleEdit}
      />

      <DeleteConfirmationDialog
        confirming={deletion.isDeleting}
        message={t("patients:details.deleteMessage", {
          name:
            formatPatientName(patient) || t("common:patient.thisPatient"),
        })}
        onCancel={deletion.cancelDelete}
        onConfirm={deletion.confirmDelete}
        title={t("patients:details.deleteTitle")}
        visible={deletion.deleteVisible}
      />

      <FeedbackOverlayModal feedback={deletion.deleteFeedback} />
    </ThemedView>
  );
}
