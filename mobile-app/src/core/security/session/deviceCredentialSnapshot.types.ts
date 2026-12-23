export type DeviceCredentialSnapshot = {
  customerIds: string[];
  clinicTokens: Record<string, string | null>;
  activeToken: string | null;
  storedActiveToken: string | null;
};
