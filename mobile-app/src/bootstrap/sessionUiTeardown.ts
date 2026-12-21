import { useClinicSwitchStore, type SessionUiPort } from "@/core/session";
import {
  clearScheduleAppointmentsPrefetch,
  useAddAppointmentStore,
  useCalendarSelectionStore,
} from "@/features/appointments";
import { useAddPatientStore } from "@/features/patients";

import { getQueryClient } from "./providers/queryClient";

/** Feature UI state that core/session resets on logout and clinic switch. */
export const sessionUiTeardown: SessionUiPort = {
  clearUserRuntimeState() {
    clearScheduleAppointmentsPrefetch();
    useAddAppointmentStore.getState().dismissImmediately();
    useAddPatientStore.setState({
      isPresented: false,
      step: "essentials",
      editingPatientId: null,
      presentKey: 0,
    });
    useClinicSwitchStore.setState({ isSwitching: false, error: null });
    getQueryClient().clear();
  },
  tearDownClinicUi(queryClient) {
    useAddAppointmentStore.getState().dismissImmediately();
    useAddPatientStore.setState({
      isPresented: false,
      step: "essentials",
      editingPatientId: null,
    });
    useCalendarSelectionStore.getState().resetToToday();
    clearScheduleAppointmentsPrefetch();
    queryClient?.clear();
  },
};
