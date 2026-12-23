import { useDatabase } from "@nozbe/watermelondb/react";
import dayjs from "dayjs";
import {
  useCallback,
  useDeferredValue,
  useEffect,
  useMemo,
  useState,
} from "react";
import { Alert } from "react-native";
import { useForm, useWatch } from "react-hook-form";

import type { Appointment } from "@/core/database";
import { useAuthUser } from "@/core/security";
import { requestSync } from "@/core/sync";
import { t } from "@/localization";

import { applyNewAppointmentFields } from "../services/createAppointment";
import {
  useAddAppointmentIsPresented,
  useAddAppointmentSlot,
  useAddAppointmentStep,
  useAddAppointmentStore,
} from "../state/addAppointmentStore";
import {
  getDefaultAppointmentDurationMinutes,
  resolveDefaultLocationId,
} from "../state/schedulePreferencesStore";
import { combineDateAndTime } from "../utils/combineDateAndTime";
import { buildAppointmentSubjectFromPatient } from "../utils/buildAppointmentSubjectFromPatient";
import {
  buildInitialAddAppointmentFields,
  type AddAppointmentFields,
} from "../utils/buildInitialAddAppointmentFields";

import {
  useAppointmentFormOptions,
  type AppointmentPatientOption,
} from "./useAppointmentFormOptions";
import { useDayFreeHours } from "./useDayFreeHours";

const EMPTY_VALUES: AddAppointmentFields = {
  patientId: null,
  subject: "",
  typeId: "",
  locationId: "",
  startTime: new Date(0),
  endTime: new Date(0),
  description: "",
};

function resolveInitialPatientCache(
  editingAppointmentId: string | null,
  editDraft: { patient: AppointmentPatientOption | null } | null,
  createPatientDraft: AppointmentPatientOption | null,
): AppointmentPatientOption | null {
  if (editDraft && editingAppointmentId) return editDraft.patient;
  return createPatientDraft ?? null;
}

function showAppointmentSaveError(isEditing: boolean, error: unknown): void {
  Alert.alert(
    t(isEditing ? "schedule:form.error.unableUpdate" : "schedule:form.error.unableAdd"),
    error instanceof Error ? error.message : t("errors:generic.pleaseTryAgain"),
  );
}

export function useAddAppointmentForm() {
  const database = useDatabase();
  const user = useAuthUser();
  const slot = useAddAppointmentSlot();
  const isPresented = useAddAppointmentIsPresented();
  const step = useAddAppointmentStep();
  const editingAppointmentId = useAddAppointmentStore(
    (state) => state.editingAppointmentId,
  );
  const editDraft = useAddAppointmentStore((state) => state.editDraft);
  const createPatientDraft = useAddAppointmentStore(
    (state) => state.createPatientDraft,
  );
  const storeGoNext = useAddAppointmentStore((state) => state.goNext);
  const storeGoBack = useAddAppointmentStore((state) => state.goBack);
  const requestClose = useAddAppointmentStore((state) => state.requestClose);
  const isEditing = Boolean(editingAppointmentId);

  const [patientSearch, setPatientSearch] = useState("");
  const deferredPatientSearch = useDeferredValue(patientSearch);
  const [isSubmitting, setIsSubmitting] = useState(false);
  const [submitError, setSubmitError] = useState<string | null>(null);
  const [detailsValidationAttempted, setDetailsValidationAttempted] =
    useState(false);
  const [selectedPatientCache, setSelectedPatientCache] =
    useState<AppointmentPatientOption | null>(null);

  const options = useAppointmentFormOptions({
    patientSearch: deferredPatientSearch,
    loadPatients: isPresented && step === "patient",
    enabled: isPresented,
  });

  const form = useForm<AddAppointmentFields>({
    defaultValues: EMPTY_VALUES,
    mode: "onTouched",
  });

  const { control } = form;
  const patientId = useWatch({ control, name: "patientId" });
  const startTime = useWatch({ control, name: "startTime" });
  const endTime = useWatch({ control, name: "endTime" });
  const slotStartMs = slot?.start.getTime() ?? null;
  const slotEndMs = slot?.end.getTime() ?? null;

  const initScope = [isPresented, slotStartMs, slotEndMs, editingAppointmentId, editDraft, createPatientDraft];
  const [prevScope, setPrevScope] = useState(initScope);
  if (initScope.some((val, idx) => !Object.is(val, prevScope[idx]))) {
    setPrevScope(initScope);
    if (isPresented && slot) {
      setPatientSearch("");
      setSubmitError(null);
      setDetailsValidationAttempted(false);
      setSelectedPatientCache(resolveInitialPatientCache(editingAppointmentId, editDraft, createPatientDraft));
    }
  }

  useEffect(() => {
    if (!isPresented || !slot) return;
    form.reset(buildInitialAddAppointmentFields({ slot, editingAppointmentId, editDraft, createPatientDraft }));
  }, [createPatientDraft, editDraft, editingAppointmentId, form, isPresented, slot, slotEndMs, slotStartMs]);

  useEffect(() => {
    if (!isPresented || !slot || editingAppointmentId || options.locations.length === 0) return;
    const availableIds = options.locations.map((item) => item.id);
    const current = form.getValues("locationId");
    if (current && availableIds.includes(current)) return;
    const resolved = resolveDefaultLocationId(availableIds);
    if (resolved) form.setValue("locationId", resolved);
  }, [editingAppointmentId, form, isPresented, options.locations, slot]);

  const selectedPatient: AppointmentPatientOption | null = useMemo(() => {
    if (!patientId) {
      return null;
    }

    return (
      options.allPatients.find((patient) => patient.id === patientId) ??
      selectedPatientCache
    );
  }, [options.allPatients, patientId, selectedPatientCache]);

  const { outsideWorkingHours } = useDayFreeHours(startTime, {
    enabled: isPresented && Boolean(startTime?.getTime()),
    excludeAppointmentId: editingAppointmentId,
    selectionStart: startTime,
    selectionEnd: endTime,
  });

  const canSubmit = !isSubmitting && !outsideWorkingHours;

  const selectPatient = useCallback(
    (id: string | null, patient?: AppointmentPatientOption | null) => {
      form.setValue("patientId", id, {
        shouldDirty: true,
        shouldTouch: true,
        shouldValidate: true,
      });

      if (id && patient) {
        setSelectedPatientCache(patient);
        form.setValue("subject", buildAppointmentSubjectFromPatient(patient), {
          shouldDirty: true,
          shouldValidate: true,
        });
      } else if (!id) {
        setSelectedPatientCache(null);
        form.setValue("subject", "", {
          shouldDirty: true,
          shouldValidate: true,
        });
      }
    },
    [form],
  );

  const goNext = useCallback(() => {
    if (selectedPatient) {
      form.setValue("subject", buildAppointmentSubjectFromPatient(selectedPatient), {
        shouldDirty: true,
        shouldValidate: true,
      });
    }

    storeGoNext();
  }, [form, selectedPatient, storeGoNext]);

  const goBack = useCallback(() => {
    storeGoBack();
  }, [storeGoBack]);

  const setStartTime = useCallback(
    (time: Date) => {
      form.setValue("startTime", time, {
        shouldDirty: true,
        shouldValidate: true,
      });
      form.setValue(
        "endTime",
        dayjs(time)
          .add(getDefaultAppointmentDurationMinutes(), "minute")
          .toDate(),
        {
          shouldDirty: true,
          shouldValidate: true,
        },
      );
    },
    [form],
  );

  const setEndTime = useCallback(
    (time: Date) => {
      form.setValue("endTime", time, {
        shouldDirty: true,
        shouldValidate: true,
      });
    },
    [form],
  );

  const setAppointmentDate = useCallback(
    (date: Date) => {
      const currentStart = form.getValues("startTime");
      const currentEnd = form.getValues("endTime");
      const nextStart = combineDateAndTime(date, currentStart);
      const nextEnd = combineDateAndTime(date, currentEnd);

      form.setValue("startTime", nextStart, {
        shouldDirty: true,
        shouldTouch: true,
        shouldValidate: true,
      });
      form.setValue("endTime", nextEnd, {
        shouldDirty: true,
        shouldTouch: true,
        shouldValidate: true,
      });
    },
    [form],
  );

  const userId = user?.id ?? null;

  const submit = useCallback(async () => {
    if (isSubmitting) {
      return;
    }

    // Mark validation attempted before RHF runs so section errors show even when
    // required fields fail and the success callback never fires.
    setDetailsValidationAttempted(true);
    setSubmitError(null);

    await form.handleSubmit(async (data) => {
      if (!userId) {
        setSubmitError(
          isEditing
            ? t("schedule:form.error.signInUpdate")
            : t("schedule:form.error.signInCreate"),
        );
        return;
      }

      if (!dayjs(data.endTime).isAfter(dayjs(data.startTime))) {
        setSubmitError(t("errors:form.endAfterStart"));
        return;
      }

      const hasSubject =
        Boolean(selectedPatient) || data.subject.trim().length > 0;
      if (!hasSubject) {
        await form.trigger("subject");
        return;
      }

      if (outsideWorkingHours) {
        setSubmitError(t("schedule:form.error.outsideHours"));
        return;
      }

      if (!data.locationId) {
        setSubmitError(t("schedule:form.error.selectLocation"));
        return;
      }

      const nextSubject = selectedPatient
        ? buildAppointmentSubjectFromPatient(selectedPatient)
        : data.subject.trim() || t("schedule:add.defaultSubject");

      setIsSubmitting(true);
      setSubmitError(null);

      try {
        await database.write(async () => {
          if (editingAppointmentId) {
            const appointment = await database
              .get<Appointment>("appointments")
              .find(editingAppointmentId);
            if (appointment.providerId !== userId) {
              throw new Error(t("schedule:form.error.ownOnly"));
            }
            await appointment.update((record) => {
              record.patientId = data.patientId || null;
              record.typeId = data.typeId || null;
              record.locationId = data.locationId;
              record.subject = nextSubject;
              record.description = data.description.trim() || null;
              record.startTime = data.startTime;
              record.endTime = data.endTime;
            });
            return;
          }

          await database.get<Appointment>("appointments").create((record) => {
            applyNewAppointmentFields(record, {
              providerId: userId,
              patientId: data.patientId || null,
              typeId: data.typeId || null,
              locationId: data.locationId,
              subject: nextSubject,
              description: data.description.trim() || null,
              startTime: data.startTime,
              endTime: data.endTime,
            });
          });
        });
        requestSync();
        requestClose();
      } catch (error) {
        showAppointmentSaveError(isEditing, error);
      } finally {
        setIsSubmitting(false);
      }
    })();
  }, [database, editingAppointmentId, form, isEditing, isSubmitting, outsideWorkingHours, requestClose, selectedPatient, userId]);
  return {
    form,
    control: form.control,
    setValue: form.setValue,
    options,
    step,
    isEditing,
    patientSearch,
    setPatientSearch,
    selectedPatient,
    canSubmit,
    isSubmitting,
    submitError,
    detailsValidationAttempted,
    outsideWorkingHours,
    goNext,
    goBack,
    selectPatient,
    setAppointmentDate,
    setStartTime,
    setEndTime,
    submit,
    requestClose,
  };
}

export type AddAppointmentFormState = ReturnType<typeof useAddAppointmentForm>;
