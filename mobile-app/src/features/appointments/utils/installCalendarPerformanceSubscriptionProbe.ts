import Query from "@nozbe/watermelondb/Query";

import { calendarPerformanceSubscriptionCounter } from "./calendarPerformanceSubscriptionCounter";

type SubscribeFn = (observer: unknown) => { unsubscribe: () => void };

type ObservableLike = {
  subscribe: SubscribeFn;
};

let installed = false;
let originalObserve: typeof Query.prototype.observe | null = null;
let originalObserveWithColumns:
  | typeof Query.prototype.observeWithColumns
  | null = null;

function wrapObservable(
  query: { table: string },
  observable: ObservableLike,
): ObservableLike {
  if (query.table !== "appointments") {
    return observable;
  }

  const originalSubscribe = observable.subscribe.bind(observable);
  return {
    subscribe(observer: unknown) {
      calendarPerformanceSubscriptionCounter.increment();
      const subscription = originalSubscribe(observer);
      let closed = false;
      return {
        unsubscribe() {
          if (closed) {
            return;
          }
          closed = true;
          calendarPerformanceSubscriptionCounter.decrement();
          subscription.unsubscribe();
        },
      };
    },
  };
}

/** Count live appointment observers without editing locked cache hooks. */
export function installCalendarPerformanceSubscriptionProbe(): void {
  if (installed) {
    return;
  }

  originalObserve = Query.prototype.observe;
  originalObserveWithColumns = Query.prototype.observeWithColumns;

  Query.prototype.observe = function observeWithCount() {
    const observable = originalObserve!.call(this) as unknown as ObservableLike;
    return wrapObservable(this, observable) as unknown as ReturnType<
      typeof Query.prototype.observe
    >;
  };

  Query.prototype.observeWithColumns = function observeWithColumnsAndCount(
    columnNames,
  ) {
    const observable = originalObserveWithColumns!.call(
      this,
      columnNames,
    ) as unknown as ObservableLike;
    return wrapObservable(this, observable) as unknown as ReturnType<
      typeof Query.prototype.observeWithColumns
    >;
  };

  installed = true;
}
