import assert from "node:assert/strict";

import { formatMoneyAmount } from "./formatMoneyAmount";
import { formatProviderCurrency } from "./formatProviderCurrency";
import { formatProviderCurrencyAmount } from "./formatProviderCurrencyAmount";
import { resolveProviderCurrencySymbol } from "./resolveProviderCurrencySymbol";

/**
 * Phase 6 moved the currency helpers from helpers/payments to localization
 * without changing their code. These assertions pin the existing output.
 */

assert.equal(resolveProviderCurrencySymbol(undefined), "$");
assert.equal(resolveProviderCurrencySymbol("  "), "$");
assert.equal(resolveProviderCurrencySymbol(" EGP "), "EGP");

assert.equal(formatProviderCurrencyAmount(-1234.56, { locale: "en-US" }), "1,235");
assert.equal(formatProviderCurrencyAmount(1234.5, { decimals: 2, locale: "en-US" }), "1,234.50");
assert.equal(formatProviderCurrency(-99.4, null, { locale: "en-US" }), "$99");
assert.equal(formatProviderCurrency(1500, " SAR ", { locale: "en-US" }), "SAR1,500");

assert.equal(formatMoneyAmount(-12.345, "EGP"), "EGP 12.35");
assert.equal(formatMoneyAmount(0, undefined), "$ 0.00");
assert.equal(formatMoneyAmount(1234.5, "EGP", { locale: "en-US" }), "EGP 1,234.50");
assert.equal(formatMoneyAmount(7, "EGP", { decimals: 0 }), "EGP 7");

console.log("currency: all assertions passed");
