export type WireAuthUser = {
  id: string;
  /** Internal operator UUID. Required for a clinical login or `/me` user. */
  operator_id?: string | null;
  customer_id?: string | null;
  full_name: string;
  email: string | null;
  currency_symbol: string | null;
  color: number | null;
  sync_scope?: string | null;
  scope_version?: number | null;
  role_name?: string | null;
  provider_session_id?: string | null;
  /** Returned by login only. */
  provider_session_token?: string | null;
  provider_session_expires_at?: string | null;
  provider_session_absolute_expires_at?: string | null;
};

export type WireAuthSession = {
  access_token: string;
  refresh_token: string;
  expires_at: string;
  user?: WireAuthUser | null;
};

export type WireRecoverRegistrationResponse = WireAuthSession & {
  registration_recovery_token: string;
  registration_recovery_expires_at: string;
};

export type WireClinicMembership = {
  customer_id: string;
  provider_id: string;
  clinic_display_name: string | null;
  sync_scope: string;
  scope_version: number;
  role_name?: string | null;
  is_active: boolean;
};

export type WireClinicsResponse = {
  active_customer_id: string;
  clinics: WireClinicMembership[];
};
