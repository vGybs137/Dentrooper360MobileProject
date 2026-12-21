import { formatProviderCurrencyAmount } from "./formatProviderCurrencyAmount";

export function formatProviderCurrency(
  amount: number,
  currencySymbol: string | null | undefined,
  options?: { decimals?: number; locale?: string },
): string {
  const symbol = currencySymbol?.trim() || "$";
  return `${symbol}${formatProviderCurrencyAmount(amount, options)}`;
}
