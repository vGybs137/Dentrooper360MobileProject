/**
 * Public clinics feature surface: paired clinic list, clinic switching and
 * clinic removal for the signed-in device.
 */

export { useClinicsList } from "./hooks/useClinicsList";
export { useRemoveClinicMutation } from "./hooks/useRemoveClinicMutation";
export { useSwitchClinicMutation } from "./hooks/useSwitchClinicMutation";
export {
  mergeClinicSwitcherRows,
  type MergedClinicRow,
} from "./utils/mergeClinicSwitcher";
export { removeClinicErrorMessage } from "./utils/removeClinicErrorMessage";
export { switchClinicErrorMessage } from "./utils/switchClinicErrorMessage";
