import { create } from "zustand";

import type { ProviderSession } from "../types";

type ProviderSessionState = {
  /** Memory copy of the active clinic's provider session. The vault holds the durable copy. */
  session: ProviderSession | null;
  /**
   * Incremented whenever the provider session is replaced, cleared or logged out.
   * Work that captured an older value must not store or reuse a provider credential.
   */
  generation: number;
  /** Memory-only. Blocks provider session writes until provider logout finishes. */
  logoutInProgress: boolean;
  setSession: (session: ProviderSession) => void;
  clearSession: () => void;
  beginLogout: () => void;
  endLogout: () => void;
};

/** Provider session state. Independent of the device session in `authStore`. */
export const useProviderSessionStore = create<ProviderSessionState>()((set) => ({
  session: null,
  generation: 0,
  logoutInProgress: false,
  setSession: (session) =>
    set((state) => ({ session, generation: state.generation + 1 })),
  clearSession: () =>
    set((state) => ({ session: null, generation: state.generation + 1 })),
  beginLogout: () =>
    set((state) => ({
      logoutInProgress: true,
      generation: state.generation + 1,
    })),
  endLogout: () => set({ logoutInProgress: false }),
}));
