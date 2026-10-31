import assert from "node:assert/strict";

import { parseValidatedQrPayload } from "./parseValidatedQrPayload";

const customerId = "11111111-1111-1111-1111-111111111111";
const productId = "22222222-2222-2222-2222-222222222222";

assert.deepEqual(parseValidatedQrPayload(`${productId}|${customerId}`), {
  customerId,
  productId,
});

assert.equal(parseValidatedQrPayload(""), null);
assert.equal(parseValidatedQrPayload("not-a-payload"), null);
assert.equal(parseValidatedQrPayload(productId), null);
assert.equal(parseValidatedQrPayload(`${productId}|not-a-guid`), null);
assert.equal(
  parseValidatedQrPayload(`${productId}|${customerId}|extra`),
  null,
);
assert.equal(
  parseValidatedQrPayload(
    JSON.stringify({
      registration_key: `${productId}|${customerId}`,
    }),
  ),
  null,
);

console.log("parseValidatedQrPayload: all assertions passed");
