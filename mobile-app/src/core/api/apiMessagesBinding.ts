export type ApiMessagesPort = {
  requestFailed: () => string;
  unableToReachServer: () => string;
};

const fallbackMessages: ApiMessagesPort = {
  requestFailed: () => "Request failed.",
  unableToReachServer: () => "Unable to reach the server.",
};

let bound: ApiMessagesPort = fallbackMessages;

/**
 * Narrow transport error message contract for core/api. Bootstrap binds
 * localized message getters during application initialization.
 */
export const apiMessagesBinding = {
  bind(port: ApiMessagesPort): void {
    bound = port;
  },
  get(): ApiMessagesPort {
    return bound;
  },
};
