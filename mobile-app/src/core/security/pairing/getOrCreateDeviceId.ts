import { generateGuid } from "@/shared";

import { getItem } from "../vault/getItem";
import { setItem } from "../vault/setItem";

const DEVICE_ID_KEY = "device_id";

export async function getOrCreateDeviceId(): Promise<string> {
  const existing = await getItem(DEVICE_ID_KEY);
  if (existing) {
    return existing;
  }

  const next = generateGuid();
  await setItem(DEVICE_ID_KEY, next);
  return next;
}
