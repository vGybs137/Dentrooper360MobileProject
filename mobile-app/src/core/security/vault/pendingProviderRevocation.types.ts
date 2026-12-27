/** Revocation-only record. It is never restored as a live provider session. */
export type PendingProviderRevocation = {
  customerId: string;
  providerId: string;
  token: string;
};
