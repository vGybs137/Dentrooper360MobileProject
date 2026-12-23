import type { QueryClient } from "@tanstack/react-query";

export type SwitchClinicOptions = {
  targetCustomerId: string;
  queryClient?: QueryClient;
  /** Skip post-switch sync (e.g. offline warm clinic). */
  skipSync?: boolean;
};
