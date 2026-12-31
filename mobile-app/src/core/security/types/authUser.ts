export type AuthUser = {
  /** Linked clinical provider id. Clinical ownership stays on this identifier. */
  id: string;
  /** Internal operator UUID. Authentication and local-storage identity. */
  operatorId: string;
  customerId: string | null;
  fullName: string;
  email: string | null;
  currencySymbol: string | null;
  color: number | null;
  syncScope: string | null;
  scopeVersion: number | null;
  /** Normalized role name from API (e.g. RECEPTION, PROVIDER). */
  roleName: string | null;
};
