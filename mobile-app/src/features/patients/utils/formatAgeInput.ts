import dayjs from "dayjs";

export function formatAgeInput(birthDate: Date | null | undefined): string {
  if (!birthDate || Number.isNaN(birthDate.getTime())) {
    return "";
  }

  const years = dayjs().diff(dayjs(birthDate), "year");
  return years >= 0 ? String(years) : "";
}
