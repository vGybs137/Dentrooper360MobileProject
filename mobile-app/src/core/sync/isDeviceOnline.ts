import NetInfo from "@react-native-community/netinfo";

import { isNetInfoOnline } from "./isNetInfoOnline";

export async function isDeviceOnline(): Promise<boolean> {
  const state = await NetInfo.fetch();
  return isNetInfoOnline(state);
}
