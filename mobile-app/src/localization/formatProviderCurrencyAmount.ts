/** Format amounts with the provider's currency symbol. */
export function formatProviderCurrencyAmount(
  amount: number,
  options?: { decimals?: number; locale?: string },
): string {
  const decimals = options?.decimals ?? 0;
  return Math.abs(amount).toLocaleString(options?.locale, {
    minimumFractionDigits: decimals,
    maximumFractionDigits: decimals,
  });
}
