import NetInfo from "@react-native-community/netinfo";

import { isCellularConnection } from "./isCellularConnection";

export async function isDeviceOnCellular(): Promise<boolean> {
  const state = await NetInfo.fetch();
  return isCellularConnection(state);
}
