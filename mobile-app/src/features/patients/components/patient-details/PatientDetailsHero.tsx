import { useCallback } from "react";
import { useTranslation } from "react-i18next";
import { View } from "react-native";
import { useSafeAreaInsets } from "react-native-safe-area-context";

import {
  addAppointmentIcon,
  DetailsHeroAvatar,
  DetailsHeroCta,
  messageIcon,
  phoneIcon,
  semantic,
  starIcon,
  ThemedIcon,
  ThemedText,
} from "@/design-system";
import { formatPatientName } from "../../utils/formatPatientName";
import { openPatientPhoneCall } from "../../utils/openPatientPhoneCall";
import { openPatientWhatsApp } from "../../utils/openPatientWhatsApp";
import type { PatientCardData } from "../../utils/patientCardData.types";
import { patientPhoneDigits } from "../../utils/patientPhoneDigits";
import type { PatientDetailsData } from "../../hooks/usePatientDetails";
import { patientScheduleBinding } from "../../services/patientScheduleBinding";

type PatientDetailsHeroProps = {
  patient: PatientDetailsData;
};

function toAppointmentPatientDraft(
  patient: PatientDetailsData,
  displayName: string,
): PatientCardData {
  return {
    id: patient.id,
    displayName,
    countryCode: patient.countryCode?.trim() || null,
    phoneNumber: patient.phoneNumber?.trim() || null,
    isVip: patient.isVip,
    balance: patient.balance,
    currency: patient.currency,
    profilePhoto: patient.profilePhoto,
    fileDate: patient.fileDate,
    nextVisit: null,
  };
}

export function PatientDetailsHero({ patient }: PatientDetailsHeroProps) {
  const { t } = useTranslation(["patients", "common", "a11y"]);
  const insets = useSafeAreaInsets();
  const { openAddAppointment: openWithPatient } = patientScheduleBinding.require();
  const displayName = formatPatientName(patient) || t("common:patient.unnamed");
  const hasPhone = Boolean(
    patientPhoneDigits(patient.countryCode, patient.phoneNumber),
  );

  const handleMessage = useCallback(() => {
    void openPatientWhatsApp(patient.countryCode, patient.phoneNumber);
  }, [patient.countryCode, patient.phoneNumber]);

  const handleCall = useCallback(() => {
    void openPatientPhoneCall(patient.countryCode, patient.phoneNumber);
  }, [patient.countryCode, patient.phoneNumber]);

  const handleAddAppointment = useCallback(() => {
    openWithPatient(toAppointmentPatientDraft(patient, displayName));
  }, [displayName, openWithPatient, patient]);

  return (
    <View
      className="w-full items-center gap-stack bg-surface-sunken"
      style={{
        borderBottomLeftRadius: semantic.radius.dialog,
        borderBottomRightRadius: semantic.radius.dialog,
        paddingTop: insets.top + semantic.space.section,
        paddingBottom: semantic.space.section,
        paddingHorizontal: semantic.space.inline.default,
      }}
    >
      <DetailsHeroAvatar
        displayName={displayName}
        profilePhoto={patient.profilePhoto}
      />

      <View className="w-full flex-row items-center justify-center gap-1.5 px-inline">
        <ThemedText
          align="center"
          className="min-w-0 flex-1 font-semibold"
          numberOfLines={2}
          variant="title"
        >
          {displayName}
        </ThemedText>
        {patient.isVip ? (
          <ThemedIcon dimension={18} name={starIcon} tone="brand" />
        ) : null}
      </View>

      <View className="w-full flex-row items-start justify-between gap-1 px-inline">
        <DetailsHeroCta
          accessibilityLabel={t("a11y:messagePatient")}
          disabled={!hasPhone}
          icon={messageIcon}
          label={t("patients:details.cta.message")}
          onPress={handleMessage}
        />
        <DetailsHeroCta
          accessibilityLabel={t("a11y:callPatient")}
          disabled={!hasPhone}
          icon={phoneIcon}
          label={t("patients:details.cta.call")}
          onPress={handleCall}
        />
        <DetailsHeroCta
          accessibilityLabel={t("a11y:addAppointment")}
          icon={addAppointmentIcon}
          label={t("patients:details.cta.appointment")}
          onPress={handleAddAppointment}
        />
      </View>
    </View>
  );
}
