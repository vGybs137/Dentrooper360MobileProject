import { t } from "@/localization";

export function formatPatientBalance(
  balance: number | null | undefined,
  currency: string | null | undefined,
): string {
  if (balance == null || balance === 0) {
    return t("patients:card.balanceEmpty");
  }

  const prefix = currency ?? "$";
  return `${prefix} ${Math.abs(balance).toFixed(2)}`;
}
