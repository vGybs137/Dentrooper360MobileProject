import { canonicalCustomerId } from "@/shared";

import { PROVIDER_SESSION_PREFIX } from "./credentialVault.constants";

/**
 * SecureStore keys allow only alphanumerics, `.`, `-` and `_`. Provider ids are
 * hex-encoded per code point so every provider gets its own key on each clinic.
 */
export function toProviderSessionKey(
  customerId: string,
  providerId: string,
): string | null {
  const id = canonicalCustomerId(customerId);
  const provider = providerId.trim();
  if (!id || !provider) {
    return null;
  }

  const encoded = Array.from(provider, (char) =>
    (char.codePointAt(0) ?? 0).toString(16).padStart(4, "0"),
  ).join("");
  return `${PROVIDER_SESSION_PREFIX}${id}.${encoded}`;
}
