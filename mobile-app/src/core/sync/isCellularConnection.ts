import type { NetInfoState } from "@react-native-community/netinfo";

export function isCellularConnection(state: NetInfoState): boolean {
  return state.type === "cellular";
}
