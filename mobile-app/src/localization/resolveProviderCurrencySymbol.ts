export function resolveProviderCurrencySymbol(
  currencySymbol: string | null | undefined,
): string {
  return currencySymbol?.trim() || "$";
}
