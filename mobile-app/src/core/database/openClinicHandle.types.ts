import type { Database } from "@nozbe/watermelondb";

import type { ActiveOperatorScope } from "./readActiveOperatorScope";

export type OpenClinicHandle = {
  database: Database;
  scope: ActiveOperatorScope;
};
