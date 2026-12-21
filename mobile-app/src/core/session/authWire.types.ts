export type WireAuthUser = {
  id: string;
  customer_id?: string | null;
  full_name: string;
  email: string | null;
  currency_symbol: string | null;
  color: number | null;
  sync_scope?: string | null;
  scope_version?: number | null;
  role_name?: string | null;
};

export type WireAuthSession = {
  access_token: string;
  refresh_token: string;
  expires_at: string;
  user?: WireAuthUser | null;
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
