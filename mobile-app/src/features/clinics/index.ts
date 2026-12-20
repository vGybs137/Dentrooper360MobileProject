/**
 * Public clinics feature surface: paired clinic list, clinic switching and
 * clinic removal for the signed-in device.
 */

export { useClinicsList } from "./hooks/useClinicsList";
export {
  removeClinicErrorMessage,
  useRemoveClinicMutation,
} from "./hooks/useRemoveClinicMutation";
export {
  switchClinicErrorMessage,
  useSwitchClinicMutation,
} from "./hooks/useSwitchClinicMutation";
export type { ClinicMembership } from "./types/clinics";
export {
  mergeClinicSwitcherRows,
  type MergedClinicRow,
} from "./utils/mergeClinicSwitcher";
