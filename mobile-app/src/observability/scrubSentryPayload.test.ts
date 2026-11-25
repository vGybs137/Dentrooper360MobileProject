import assert from "node:assert/strict";

import {
  scrubSentryLog,
  scrubText,
} from "./scrubSentryPayload";

const jwt = "eyJhbGciOiJIUzI1NiIsInR5cCI6IkpXVCJ9.eyJzdWIiOiIxIn0.signature";

assert.equal(
  scrubText(`Authorization: Bearer ${jwt}`),
  "Authorization: Bearer [redacted]",
);
assert.equal(scrubText(`token=${jwt}`), "token=[redacted]");
assert.equal(
  scrubText('{"password":"hunter2","name":"Ada"}'),
  '{"password":"[redacted]","name":"Ada"}',
);
assert.equal(
  scrubText("Opened clinic north"),
  "Opened clinic north",
);

const log = scrubSentryLog({
  message: "login failed",
  attributes: {
    access_token: jwt,
    clinic: "north",
  },
});

assert.equal(log.attributes?.access_token, "[redacted]");
assert.equal(log.attributes?.clinic, "north");
assert.equal(JSON.stringify(log).includes(jwt), false);

console.log("scrubSentryPayload: all assertions passed");
