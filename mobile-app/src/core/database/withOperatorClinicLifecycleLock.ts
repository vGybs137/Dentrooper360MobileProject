export type OperatorClinicLifecycleLease = {
  readonly storeKey: string;
  readonly token: symbol;
};

const tails = new Map<string, Promise<unknown>>();
const holders = new Map<string, symbol>();

function canReuseLease(
  storeKey: string,
  lease: OperatorClinicLifecycleLease | undefined,
): lease is OperatorClinicLifecycleLease {
  return Boolean(
    lease &&
      lease.storeKey === storeKey &&
      holders.get(storeKey) === lease.token,
  );
}

/**
 * Serializes open, close, inspection, demotion, deletion, recreation and key
 * operations for one operator database in this JS runtime.
 */
export async function withOperatorClinicLifecycleLock<T>(
  storeKey: string,
  action: (lease: OperatorClinicLifecycleLease) => Promise<T> | T,
  lease?: OperatorClinicLifecycleLease,
): Promise<T> {
  if (!storeKey) {
    throw new Error("A clinic database lifecycle lock requires a store key.");
  }
  if (canReuseLease(storeKey, lease)) {
    return action(lease);
  }

  let release: () => void = () => undefined;
  const previous = tails.get(storeKey) ?? Promise.resolve();
  const current = new Promise<void>((resolve) => {
    release = resolve;
  });
  tails.set(
    storeKey,
    previous.then(
      () => current,
      () => current,
    ),
  );
  await previous.then(
    () => undefined,
    () => undefined,
  );

  const nextLease: OperatorClinicLifecycleLease = {
    storeKey,
    token: Symbol(storeKey),
  };
  holders.set(storeKey, nextLease.token);
  try {
    return await action(nextLease);
  } finally {
    if (holders.get(storeKey) === nextLease.token) {
      holders.delete(storeKey);
    }
    release();
  }
}
