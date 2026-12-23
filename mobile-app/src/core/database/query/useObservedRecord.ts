import { useEffect, useState } from "react";
import { useLatestRef } from "@/shared";

type ObservableSubscription = {
  unsubscribe: () => void;
};

type FindAndObserveSource<TRecord> = {
  subscribe: (observer: {
    next: (record: TRecord) => void;
    error: (err: unknown) => void;
  }) => ObservableSubscription;
};

export type UseObservedRecordResult<TData> = {
  data: TData | null;
  isLoading: boolean;
  error: Error | null;
};

function sameDeps(
  left: readonly unknown[],
  right: readonly unknown[],
): boolean {
  if (left.length !== right.length) {
    return false;
  }
  for (let index = 0; index < left.length; index += 1) {
    if (!Object.is(left[index], right[index])) {
      return false;
    }
  }
  return true;
}

function toError(err: unknown): Error {
  return err instanceof Error ? err : new Error(String(err));
}

/**
 * Watermelon findAndObserve (or similar single-record stream) → map → state.
 */
export function useObservedRecord<TRecord, TData>({
  enabled, deps, getObserve, map,
}: {
  enabled: boolean;
  deps: readonly unknown[];
  getObserve: () => FindAndObserveSource<TRecord>;
  map: (record: TRecord) => TData | Promise<TData>;
}): UseObservedRecordResult<TData> {
  const [data, setData] = useState<TData | null>(null);
  const [isLoading, setIsLoading] = useState(enabled);
  const [error, setError] = useState<Error | null>(null);
  const [scopeVersion, setScopeVersion] = useState(0);
  const currentKey = [enabled, ...deps];
  const [prevKey, setPrevKey] = useState<readonly unknown[]>(currentKey);
  if (!sameDeps(prevKey, currentKey)) {
    setPrevKey(currentKey);
    setScopeVersion((v) => v + 1);
    if (!enabled) setData(null);
    setIsLoading(enabled);
    setError(null);
  }

  const latestRef = useLatestRef({ getObserve, map });

  useEffect(() => {
    if (!enabled) return;
    let cancelled = false;
    let generation = 0;

    const subscription = latestRef.current.getObserve().subscribe({
      next: (record) => {
        const requestId = ++generation;
        void Promise.resolve(latestRef.current.map(record)).then(
          (mapped) => {
            if (cancelled || requestId !== generation) return;
            setData(mapped);
            setIsLoading(false);
            setError(null);
          },
          (err) => {
            if (cancelled || requestId !== generation) return;
            setData(null);
            setIsLoading(false);
            setError(toError(err));
          },
        );
      },
      error: (err) => {
        if (cancelled) return;
        setData(null);
        setIsLoading(false);
        setError(toError(err));
      },
    });

    return () => {
      cancelled = true;
      subscription.unsubscribe();
    };
  }, [enabled, latestRef, scopeVersion]);

  return { data, isLoading, error };
}
