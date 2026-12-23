export function fileUriToSqlitePath(uri: string): string {
  if (!uri.startsWith("file://")) {
    return uri;
  }

  return decodeURIComponent(uri.slice("file://".length));
}
