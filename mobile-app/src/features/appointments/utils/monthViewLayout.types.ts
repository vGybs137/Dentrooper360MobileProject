export type MonthViewLayoutInsets = {
  top: number;
  bottom: number;
};

export type EstimateMonthViewLayoutInput = {
  windowHeight: number;
  insets: MonthViewLayoutInsets;
  /** Sync-status banner height when visible. */
  bannerHeight?: number;
  /** Native tab bar height already subtracted from the window. */
  tabBarInset?: number;
};

export type MonthViewLayout = {
  chromeHeight: number;
  quickAddHeight: number;
  hostHeight: number;
  pagerHeight: number;
  weekHeight: number;
  cellHeight: number;
  eventsAvailableHeight: number;
  chipCapacity: number;
  sheetSnapHeight: number;
};
