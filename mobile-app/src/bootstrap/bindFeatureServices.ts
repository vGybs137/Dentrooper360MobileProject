import { loginWorkflowBinding } from "@/features/authentication";

import { clearForcedApplicationData } from "./startup/clearForcedApplicationData";
import { prepareScheduleEntry } from "./startup/prepareScheduleEntry";

/** Binds the feature injection points. Must run before the first render. */
export function bindFeatureServices(): void {
  loginWorkflowBinding.bind({ clearForcedApplicationData, prepareScheduleEntry });
}
