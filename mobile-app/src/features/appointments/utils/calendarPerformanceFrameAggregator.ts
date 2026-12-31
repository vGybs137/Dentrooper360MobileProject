type FrameStats = {
  maxGapMs: number;
  droppedFrames: number;
  sampleCount: number;
};

const stats: FrameStats = {
  maxGapMs: 0,
  droppedFrames: 0,
  sampleCount: 0,
};

/** JS frame-gap aggregation outside React state. */
export const calendarPerformanceFrameAggregator = {
  record(gapMs: number, dropped: boolean): void {
    stats.sampleCount += 1;
    if (gapMs > stats.maxGapMs) {
      stats.maxGapMs = gapMs;
    }
    if (dropped) {
      stats.droppedFrames += 1;
    }
  },
  read(): FrameStats {
    return { ...stats };
  },
  reset(): void {
    stats.maxGapMs = 0;
    stats.droppedFrames = 0;
    stats.sampleCount = 0;
  },
};
