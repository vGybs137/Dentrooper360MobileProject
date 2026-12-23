import dayjs from "dayjs";

/** Approximate birth date from a whole-number age entered in a form. */
export function birthDateFromAge(age: number): Date | null {
  if (!Number.isFinite(age) || age < 0 || age > 150) {
    return null;
  }

  return dayjs().subtract(age, "year").startOf("day").toDate();
}
