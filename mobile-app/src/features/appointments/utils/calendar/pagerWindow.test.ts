import assert from "node:assert/strict";

import {
  PAGER_RECENTER_EDGE,
  PAGER_WINDOW_RADIUS,
} from "./pagerWindow.constants";
import { pagerWindowLength } from "./pagerWindowLength";
import { shouldIgnoreStalePagerSelection } from "./shouldIgnoreStalePagerSelection";
import { shouldRecenterPagerWindow } from "./shouldRecenterPagerWindow";

const length = pagerWindowLength();
assert.equal(PAGER_WINDOW_RADIUS, 12);
assert.equal(length, 25);
assert.equal(pagerWindowLength(120), 241);

assert.equal(shouldRecenterPagerWindow(0, length), true);
assert.equal(shouldRecenterPagerWindow(PAGER_RECENTER_EDGE, length), true);
assert.equal(shouldRecenterPagerWindow(PAGER_RECENTER_EDGE + 1, length), false);
assert.equal(shouldRecenterPagerWindow(12, length), false);
assert.equal(shouldRecenterPagerWindow(length - 1 - PAGER_RECENTER_EDGE, length), true);
assert.equal(shouldRecenterPagerWindow(length - 1, length), true);
assert.equal(shouldRecenterPagerWindow(-1, length), false);
assert.equal(shouldRecenterPagerWindow(length, length), false);
assert.equal(shouldRecenterPagerWindow(1.5, length), false);

// A window with no stable interior must not recenter forever.
assert.equal(shouldRecenterPagerWindow(0, 5, 2), false);

assert.equal(shouldIgnoreStalePagerSelection(22, 12, 100, 200), true);
assert.equal(shouldIgnoreStalePagerSelection(12, 12, 100, 200), false);
assert.equal(shouldIgnoreStalePagerSelection(22, 12, 200, 200), false);
assert.equal(shouldIgnoreStalePagerSelection(12, 12, 100, 200), false);
assert.equal(shouldIgnoreStalePagerSelection(11, 12, 100, 200), true);

console.log("pagerWindow: all assertions passed");
