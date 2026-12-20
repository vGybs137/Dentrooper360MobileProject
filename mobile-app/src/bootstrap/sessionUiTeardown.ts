import type { SessionUiPort } from "@/core/session";
import { clearScheduleAppointmentsPrefetch } from "@/helpers/schedule/prefetchScheduleAppointments";
import { getQueryClient } from "@/providers/QueryProvider";
import {
  useAddAppointmentStore,
  useAddPatientStore,
  useCalendarSelectionStore,
  useClinicSwitchStore,
} from "@/stores";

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
