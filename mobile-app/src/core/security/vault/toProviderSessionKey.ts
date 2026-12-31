import { canonicalCustomerId, canonicalOperatorId } from "@/shared";

import { PROVIDER_SESSION_PREFIX } from "./credentialVault.constants";

/**
 * SecureStore keys allow only alphanumerics, `.`, `-` and `_`. Operator ids are
 * hex-encoded per code point so every operator gets its own key on each clinic.
 */
export function toProviderSessionKey(
  customerId: string,
  operatorId: string,
): string | null {
  const id = canonicalCustomerId(customerId);
  const operator = canonicalOperatorId(operatorId);
  if (!id || !operator) {
    return null;
  }

  const encoded = Array.from(operator, (char) =>
    (char.codePointAt(0) ?? 0).toString(16).padStart(4, "0"),
  ).join("");
  return `${PROVIDER_SESSION_PREFIX}${id}.${encoded}`;
}
