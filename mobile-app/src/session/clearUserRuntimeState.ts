import { clearScheduleAppointmentsPrefetch } from "@/helpers/schedule/prefetchScheduleAppointments";
import { getQueryClient } from "@/providers/QueryProvider";
import {
  useAddAppointmentStore,
  useAddPatientStore,
  useClinicSwitchStore,
} from "@/stores";

/** Drops in-memory UI and server caches from the signed-in provider. */
export function clearUserRuntimeState(): void {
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
}
