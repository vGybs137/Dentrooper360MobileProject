export type ThemePersistenceStorage = {
  getItem: (key: string) => Promise<string | null>;
  setItem: (key: string, value: string | null) => Promise<void>;
};

let boundStorage: ThemePersistenceStorage | null = null;
let resolveReady: ((storage: ThemePersistenceStorage) => void) | null = null;
const readyPromise = new Promise<ThemePersistenceStorage>((resolve) => {
  resolveReady = resolve;
});

function awaitStorage(): Promise<ThemePersistenceStorage> {
  return boundStorage ? Promise.resolve(boundStorage) : readyPromise;
}

/**
 * Narrow persistence contract for theme preferences. Bootstrap binds the
 * device key-value adapter during application initialization before startup
 * hydration completes.
 */
export const themeStorageBinding = {
  bind(storage: ThemePersistenceStorage): void {
    boundStorage = storage;
    resolveReady?.(storage);
    resolveReady = null;
  },
  getItem(key: string): Promise<string | null> {
    return awaitStorage().then((storage) => storage.getItem(key));
  },
  setItem(key: string, value: string | null): Promise<void> {
    return awaitStorage().then((storage) => storage.setItem(key, value));
  },
};
