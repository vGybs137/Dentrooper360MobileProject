import { assignColumnsInCluster } from "./assignColumnsInCluster";
import { buildOverlapClusters } from "./buildOverlapClusters";
import type { TimedEventInput, TimedEventLayout } from "./timedEventLayout.types";

/** Assign columns for all events on one day column, cluster by cluster. */
export function assignColumns(events: TimedEventInput[]): TimedEventLayout[] {
  const clusters = buildOverlapClusters(events);
  return clusters.flatMap((cluster) =>
    assignColumnsInCluster(cluster.clusterId, cluster.events),
  );
}
