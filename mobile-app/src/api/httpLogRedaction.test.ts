import assert from "node:assert/strict";

import { redactHttpLogValue } from "./httpLogRedaction";

assert.deepEqual(
  redactHttpLogValue({
    username: "ada",
    password: "secret",
    email: "ada@example.test",
    first_name: "Ada",
    profilePhoto: "abc",
    nested: { refresh_token: "r", subject: "Checkup" },
  }),
  {
    username: "[redacted]",
    password: "[redacted]",
    email: "[redacted]",
    first_name: "[redacted]",
    profilePhoto: "[redacted]",
    nested: { refresh_token: "[redacted]", subject: "Checkup" },
  },
);

console.log("httpLogRedaction: all assertions passed");
