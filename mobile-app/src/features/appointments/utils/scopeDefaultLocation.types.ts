export type LocationByCustomer = Record<string, string | null>;

export type ScopedDefaultLocation = {
  byCustomer: LocationByCustomer;
  /**
   * Legacy single location still waiting for a known customer id.
   * Null means the legacy value was assigned or dropped.
   */
  legacyLocationId: string | null;
};
