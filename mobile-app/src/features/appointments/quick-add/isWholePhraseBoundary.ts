export function isWholePhraseBoundary(
  text: string,
  start: number,
  end: number,
): boolean {
  const before = start > 0 ? text[start - 1] : " ";
  const after = end < text.length ? text[end] : " ";
  const boundary = /[^A-Za-z0-9]/;
  return boundary.test(before ?? " ") && boundary.test(after ?? " ");
}
