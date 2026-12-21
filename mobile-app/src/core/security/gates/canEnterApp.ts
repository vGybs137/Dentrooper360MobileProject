import { isDevicePaired } from "./isDevicePaired";
import { isSessionAuthenticated } from "./isSessionAuthenticated";

export function canEnterApp(): boolean {
  return isDevicePaired() && isSessionAuthenticated();
}
