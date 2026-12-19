import assert from "node:assert/strict";

import { ClinicContextChangedError } from "./clinicContextChanged";

const error = new ClinicContextChangedError();
assert.equal(error.name, "ClinicContextChangedError");
assert.equal(error instanceof Error, true);

console.log("clinicContextChanged: all assertions passed");
