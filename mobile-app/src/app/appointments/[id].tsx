/**
 * Route: `/appointments/[id]`
 * Screen UI: `features/appointments` (`AppointmentDetailsScreen`).
 */
import { useLocalSearchParams } from "expo-router";

import { AppointmentDetailsScreen } from "@/features/appointments";

export default function AppointmentDetailsRoute() {
  const { id } = useLocalSearchParams<{ id: string | string[] }>();
  const appointmentId = Array.isArray(id) ? id[0] : id;

  return <AppointmentDetailsScreen appointmentId={appointmentId} />;
}
