export type LocalePersistenceStorage = {
  getItem: (key: string) => Promise<string | null>;
  setItem: (key: string, value: string | null) => Promise<void>;
};

let boundStorage: LocalePersistenceStorage | null = null;
let resolveReady: ((storage: LocalePersistenceStorage) => void) | null = null;
const readyPromise = new Promise<LocalePersistenceStorage>((resolve) => {
  resolveReady = resolve;
});

function awaitStorage(): Promise<LocalePersistenceStorage> {
  return boundStorage ? Promise.resolve(boundStorage) : readyPromise;
}

/**
 * Narrow persistence contract for locale preferences. Bootstrap binds the
 * device key-value adapter during application initialization before startup
 * hydration completes.
 */
export const localeStorageBinding = {
  bind(storage: LocalePersistenceStorage): void {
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
