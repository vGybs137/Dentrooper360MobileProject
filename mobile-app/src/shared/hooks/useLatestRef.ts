import { useLayoutEffect, useRef, type RefObject } from "react";

/**
 * Keeps a ref synchronized with the latest rendered value inside `useLayoutEffect`
 * so event handlers and subscriptions read fresh state without mutating refs in render.
 */
export function useLatestRef<T>(value: T): RefObject<T> {
  const ref = useRef(value);
  useLayoutEffect(() => {
    ref.current = value;
  });
  return ref;
}
