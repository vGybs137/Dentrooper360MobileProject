import { useEffect, useState } from "react";
import { useLatestRef } from "@/shared";

type ObservableSubscription = {
  unsubscribe: () => void;
};

type ObserveWithColumnsSource = {
  observeWithColumns: (columns: string[]) => {
    subscribe: (observer: {
      next: (records: unknown[]) => void;
      error: (err: unknown) => void;
    }) => ObservableSubscription;
  };
};

export type UseObservedQueryResult<TData> = {
  data: TData;
  isLoading: boolean;
  error: Error | null;
};

/**
 * Watermelon observeWithColumns → map → state, with cancel + generation guards
 * so stale async maps cannot overwrite newer emissions.
 *
 * `getQuery` / `mapRecords` may be unstable; only `enabled` + `deps` re-subscribe.
 */
export function useObservedQuery<TRecord, TData>({
  enabled,
  deps,
  getQuery,
  columns,
  mapRecords,
  emptyData,
}: {
  enabled: boolean;
  /** Extra effect dependencies (ids, flags, etc.). */
  deps: readonly unknown[];
  getQuery: () => ObserveWithColumnsSource;
  columns: readonly string[];
  mapRecords: (records: TRecord[]) => TData | Promise<TData>;
  emptyData: TData;
}): UseObservedQueryResult<TData> {
  const [data, setData] = useState<TData>(emptyData);
  const [isLoading, setIsLoading] = useState(enabled);
  const [error, setError] = useState<Error | null>(null);

  const latestRef = useLatestRef({ getQuery, mapRecords, columns, emptyData });

  useEffect(() => {
    if (!enabled) {
      setData(latestRef.current.emptyData);
      setIsLoading(false);
      setError(null);
      return;
    }

    let cancelled = false;
    let generation = 0;
    setIsLoading(true);
    setError(null);

    const subscription = latestRef.current
      .getQuery()
      .observeWithColumns([...latestRef.current.columns])
      .subscribe({
        next: (records) => {
          const requestId = ++generation;
          void Promise.resolve(
            latestRef.current.mapRecords(records as TRecord[]),
          ).then(
            (mapped) => {
              if (cancelled || requestId !== generation) {
                return;
              }

              setData(mapped);
              setIsLoading(false);
              setError(null);
            },
            (err) => {
              if (cancelled || requestId !== generation) {
                return;
              }

              setData(latestRef.current.emptyData);
              setIsLoading(false);
              setError(err instanceof Error ? err : new Error(String(err)));
            },
          );
        },
        error: (err) => {
          if (cancelled) {
            return;
          }

          setData(latestRef.current.emptyData);
          setIsLoading(false);
          setError(err instanceof Error ? err : new Error(String(err)));
        },
      });

    return () => {
      cancelled = true;
      subscription.unsubscribe();
    };
    // eslint-disable-next-line react-hooks/exhaustive-deps -- deps array is intentional
  }, [enabled, latestRef, ...deps]);

  return { data, isLoading, error };
}
