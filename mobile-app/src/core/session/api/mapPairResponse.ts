import { canonicalCustomerId } from "@/shared";

import type { PairResponse } from "../types/pairResponse";
import type { WirePairResponse } from "./wirePairResponse.types";

export function mapPairResponse(response: WirePairResponse): PairResponse {
  return {
    deviceId: response.device_id,
    customerId:
      canonicalCustomerId(response.customer_id) ?? response.customer_id,
    pairedAt: new Date(response.paired_at),
    pairKind: response.pair_kind,
  };
}
