import { Alert, Linking } from "react-native";

import { t } from "@/localization";

import { patientPhoneDigits } from "./patientPhoneDigits";

export async function openPatientPhoneCall(
  countryCode: string | null | undefined,
  phoneNumber: string | null | undefined,
): Promise<void> {
  const digits = patientPhoneDigits(countryCode, phoneNumber);
  if (!digits) {
    Alert.alert(
      t("patients:contact.noPhoneTitle"),
      t("patients:contact.noPhoneMessage"),
    );
    return;
  }

  try {
    await Linking.openURL(`tel:+${digits}`);
  } catch {
    Alert.alert(
      t("patients:contact.callError"),
      t("errors:generic.pleaseTryAgain"),
    );
  }
}
