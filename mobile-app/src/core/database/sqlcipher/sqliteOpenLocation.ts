import { fileUriToSqlitePath } from "./fileUriToSqlitePath";
import { splitDatabaseUri } from "./splitDatabaseUri";

export function sqliteOpenLocation(uri: string): {
  directory: string;
  databaseName: string;
} {
  return splitDatabaseUri(fileUriToSqlitePath(uri));
}
