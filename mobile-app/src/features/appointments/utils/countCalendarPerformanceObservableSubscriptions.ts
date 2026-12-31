import { calendarPerformanceSubscriptionCounter } from "./calendarPerformanceSubscriptionCounter";

type SubscriptionLike = {
  unsubscribe: () => void;
};

type ObserverLike = {
  next?: (value: unknown) => void;
  error?: (error: unknown) => void;
  complete?: () => void;
};

type ObservableLike = {
  subscribe: (...args: unknown[]) => SubscriptionLike;
};

function closeOnce(state: { closed: boolean }): void {
  if (state.closed) {
    return;
  }
  state.closed = true;
  calendarPerformanceSubscriptionCounter.decrement();
}

function wrapObserver(
  args: unknown[],
  state: { closed: boolean },
): unknown[] {
  const [observerOrNext, error, complete] = args;
  if (typeof observerOrNext === "function") {
    return [
      {
        next: observerOrNext,
        error: (err: unknown) => {
          closeOnce(state);
          if (typeof error === "function") {
            error(err);
          }
        },
        complete: () => {
          closeOnce(state);
          if (typeof complete === "function") {
            complete();
          }
        },
      },
    ];
  }

  const observer = (observerOrNext ?? {}) as ObserverLike;
  return [
    {
      next: (value: unknown) => observer.next?.(value),
      error: (err: unknown) => {
        closeOnce(state);
        observer.error?.(err);
      },
      complete: () => {
        closeOnce(state);
        observer.complete?.();
      },
    },
  ];
}

/**
 * Count live subscriptions on an existing Watermelon observable.
 * The original observable object is preserved, including `pipe`.
 */
export function countCalendarPerformanceObservableSubscriptions<T>(
  observable: T,
): T {
  const countable = observable as T & ObservableLike;
  const originalSubscribe = countable.subscribe.bind(countable);
  countable.subscribe = ((...args: unknown[]) => {
    calendarPerformanceSubscriptionCounter.increment();
    const state = { closed: false };
    try {
      const subscription = originalSubscribe(...wrapObserver(args, state));
      return {
        unsubscribe() {
          closeOnce(state);
          subscription.unsubscribe();
        },
      };
    } catch (error) {
      closeOnce(state);
      throw error;
    }
  }) as ObservableLike["subscribe"];
  return observable;
}
