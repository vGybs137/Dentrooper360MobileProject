export function getEstimatedLoginLogoRestTranslateY(
  windowHeight: number,
  logoHeight: number,
  headingBlock: number,
  fieldsBlock: number,
): number {
  "worklet";

  const logoRestTop =
    (windowHeight - fieldsBlock) / 2 - headingBlock - logoHeight;

  return logoRestTop - (windowHeight - logoHeight) / 2;
}
