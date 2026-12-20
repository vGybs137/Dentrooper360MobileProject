import { memo } from "react";
import { useTranslation } from "react-i18next";
import { useWatch } from "react-hook-form";
import { Switch, View } from "react-native";

import {
  ThemedText,
  ThemedView,
  calendarIcon,
  useNativeColors,
} from "@/design-system";
import type { AddPatientFormState } from "../../hooks/useAddPatientForm";
import { addPatientAppointmentBinding } from "../../services/addPatientAppointmentBinding";

import { PatientFormDivider } from "@/components/patients/addPatient/PatientFormFieldSection";
import { PatientFormFieldRow } from "@/components/patients/addPatient/PatientFormField";

type AddPatientAppointmentStepProps = {
  formState: AddPatientFormState;
  onInputFocus?: () => void;
  onInputBlur?: () => void;
};

function AddPatientAppointmentStepComponent({
  formState,
  onInputFocus,
  onInputBlur,
}: AddPatientAppointmentStepProps) {
  const { t } = useTranslation(["patients", "a11y"]);
  const native = useNativeColors();
  const { AppointmentDetailsStep } = addPatientAppointmentBinding.require();
  const { control, setValue, appointmentFormState } = formState;
  const addAppointment = useWatch({ control, name: "addAppointment" });

  return (
    <ThemedView space="default" variant="stack">
      <PatientFormFieldRow align="center" icon={calendarIcon}>
        <View className="w-full flex-row items-center justify-between gap-inline px-inline">
          <ThemedText
            tone={addAppointment ? "default" : "muted"}
            variant="body"
          >
            {t("patients:form.addAppointment")}
          </ThemedText>
          <Switch
            accessibilityLabel={t("a11y:addAppointment")}
            onValueChange={(value) =>
              setValue("addAppointment", value, {
                shouldDirty: true,
                shouldValidate: true,
              })
            }
            trackColor={{
              false: native.border.subtle,
              true: native.brand.default,
            }}
            thumbColor={native.surface.raised}
            value={addAppointment}
          />
        </View>
      </PatientFormFieldRow>

      {addAppointment ? (
        <>
          <PatientFormDivider className="mt-2" />
          <AppointmentDetailsStep
            formState={appointmentFormState}
            onInputBlur={onInputBlur}
            onInputFocus={onInputFocus}
          />
        </>
      ) : null}
    </ThemedView>
  );
}

export const AddPatientAppointmentStep = memo(
  AddPatientAppointmentStepComponent,
);
