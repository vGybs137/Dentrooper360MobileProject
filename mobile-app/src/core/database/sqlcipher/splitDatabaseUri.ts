export function splitDatabaseUri(uri: string): {
  directory: string;
  databaseName: string;
} {
  const slash = uri.lastIndexOf("/");
  if (slash <= 0 || slash === uri.length - 1) {
    throw new Error(`Clinic database URI is not a file path: ${uri}`);
  }

  return {
    directory: uri.slice(0, slash),
    databaseName: uri.slice(slash + 1),
  };
}
