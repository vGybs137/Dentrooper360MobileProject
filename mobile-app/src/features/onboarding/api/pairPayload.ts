import type { AuthSession } from "@/core/security/types/authSession";
import type { PairRequest } from "../types/pairRequest";
import type { PairResponse } from "../types/pairResponse";
import { canonicalCustomerId } from "@/helpers/auth/customerId";

export type WirePairResponse = {
  device_id: string;
  customer_id: string;
  paired_at: string;
  pair_kind: "first" | "additional";
  device_api_key?: string;
  access_token: string;
  refresh_token: string;
  expires_at: string;
};

export function mapPairResponse(response: WirePairResponse): PairResponse {
  return {
    deviceId: response.device_id,
    customerId:
      canonicalCustomerId(response.customer_id) ?? response.customer_id,
    pairedAt: new Date(response.paired_at),
    pairKind: response.pair_kind,
  };
}

/** Device JWT from pairing. The provider is stored later, by login. */
export function mapPairSession(response: WirePairResponse): AuthSession {
  return {
    accessToken: response.access_token,
    refreshToken: response.refresh_token,
    expiresAt: new Date(response.expires_at),
    user: null,
  };
}

export function toPairPayload(request: PairRequest) {
  return {
    customer_id: request.customerId,
    product_id: request.productId,
    device_id: request.deviceId,
    device_name: request.deviceName,
    platform: request.platform,
    version: request.version,
  };
}
