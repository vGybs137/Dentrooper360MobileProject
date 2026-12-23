import { resolveProviderCurrencySymbol } from "./resolveProviderCurrencySymbol";

/**
 * Format an amount with an explicit currency code/symbol (e.g. payment rows).
 * Defaults to 2 decimal places.
 */
export function formatMoneyAmount(
  amount: number,
  currencySymbol: string | null | undefined,
  options?: { decimals?: number; locale?: string },
): string {
  const decimals = options?.decimals ?? 2;
  const symbol = resolveProviderCurrencySymbol(currencySymbol);
  const absolute = Math.abs(amount);
  if (options?.locale) {
    return `${symbol} ${absolute.toLocaleString(options.locale, {
      minimumFractionDigits: decimals,
      maximumFractionDigits: decimals,
    })}`;
  }
  return `${symbol} ${absolute.toFixed(decimals)}`;
}
