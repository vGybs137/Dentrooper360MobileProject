import { setItem } from "../vault/setItem";

const DEVICE_ID_KEY = "device_id";

export async function clearDeviceId(): Promise<void> {
  await setItem(DEVICE_ID_KEY, null);
}
