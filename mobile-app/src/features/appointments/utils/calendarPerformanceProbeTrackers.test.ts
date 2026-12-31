import assert from "node:assert/strict";

import { calendarPerformanceFrameAggregator } from "./calendarPerformanceFrameAggregator";
import { calendarPerformancePagerMountTracker } from "./calendarPerformancePagerMountTracker";
import { calendarPerformanceSubscriptionCounter } from "./calendarPerformanceSubscriptionCounter";

calendarPerformanceFrameAggregator.reset();
calendarPerformanceFrameAggregator.record(12, false);
calendarPerformanceFrameAggregator.record(40, true);
calendarPerformanceFrameAggregator.record(18, false);
assert.deepEqual(calendarPerformanceFrameAggregator.read(), {
  maxGapMs: 40,
  droppedFrames: 1,
  sampleCount: 3,
});
calendarPerformanceFrameAggregator.reset();
assert.equal(calendarPerformanceFrameAggregator.read().sampleCount, 0);

calendarPerformancePagerMountTracker.reset("week");
calendarPerformancePagerMountTracker.increment("week");
calendarPerformancePagerMountTracker.increment("week");
assert.equal(calendarPerformancePagerMountTracker.read().week, 2);
calendarPerformancePagerMountTracker.decrement("week");
assert.equal(calendarPerformancePagerMountTracker.read().week, 1);
calendarPerformancePagerMountTracker.decrement("week");
calendarPerformancePagerMountTracker.decrement("week");
assert.equal(calendarPerformancePagerMountTracker.read().week, 0);

calendarPerformanceSubscriptionCounter.reset();
calendarPerformanceSubscriptionCounter.increment();
calendarPerformanceSubscriptionCounter.increment();
assert.equal(calendarPerformanceSubscriptionCounter.read(), 2);
calendarPerformanceSubscriptionCounter.decrement();
assert.equal(calendarPerformanceSubscriptionCounter.read(), 1);
calendarPerformanceSubscriptionCounter.reset();
assert.equal(calendarPerformanceSubscriptionCounter.read(), 0);

console.log("calendarPerformanceProbeTrackers.test.ts: all tests passed");
