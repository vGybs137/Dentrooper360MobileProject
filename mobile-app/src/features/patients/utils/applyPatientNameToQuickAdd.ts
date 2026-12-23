/** Replace the matched suggestion query in text with the chosen display name. */
export function applyPatientNameToQuickAdd(
  text: string,
  query: string,
  displayName: string,
): string {
  const q = query.trim();
  if (!q) {
    if (text.toLowerCase().includes(displayName.toLowerCase())) {
      return text;
    }
    const trimmed = text.trim();
    return trimmed.length === 0 ? displayName : `${trimmed} ${displayName}`;
  }

  const lowerText = text.toLowerCase();
  const lowerQuery = q.toLowerCase();
  const index = lowerText.lastIndexOf(lowerQuery);
  if (index < 0) {
    const trimmed = text.trim();
    return trimmed.length === 0 ? displayName : `${trimmed} ${displayName}`;
  }

  return text.slice(0, index) + displayName + text.slice(index + q.length);
}
