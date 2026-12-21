import NetInfo from "@react-native-community/netinfo";

import { isCellularConnection } from "./isCellularConnection";
import { isNetInfoOnline } from "./isNetInfoOnline";

/**
 * Whether sync is allowed on the current network.
 * When `wifiOnly` is true, cellular connections are blocked.
 */
export async function canSyncOnCurrentNetwork(
  wifiOnly: boolean,
): Promise<{ allowed: boolean; reason?: "offline" | "cellular" }> {
  const state = await NetInfo.fetch();

  if (!isNetInfoOnline(state)) {
    return { allowed: false, reason: "offline" };
  }

  if (wifiOnly && isCellularConnection(state)) {
    return { allowed: false, reason: "cellular" };
  }

  return { allowed: true };
}
