export type WirePairResponse = {
  device_id: string;
  customer_id: string;
  paired_at: string;
  pair_kind: "first" | "additional";
  device_api_key?: string;
  access_token: string;
  refresh_token: string;
  expires_at: string;
  registration_recovery_token?: string | null;
  registration_recovery_expires_at?: string | null;
};
