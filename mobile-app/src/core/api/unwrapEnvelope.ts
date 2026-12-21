import type { AxiosResponse } from "axios";

import { apiMessagesBinding } from "./apiMessagesBinding";
import { toApiError } from "./toApiError";
import type { ApiResponse } from "./types";

function isApiResponse(value: unknown): value is ApiResponse<unknown> {
  return typeof value === "object" && value !== null && "success" in value;
}

export function unwrapEnvelope(response: AxiosResponse): AxiosResponse {
  if (response.status === 204 || response.data == null || response.data === "") {
    return response;
  }

  const payload = response.data;

  if (!isApiResponse(payload)) {
    return response;
  }

  if (!payload.success) {
    throw toApiError(
      response.status,
      payload,
      apiMessagesBinding.get().requestFailed(),
    );
  }

  response.data = payload.data;
  return response;
}
