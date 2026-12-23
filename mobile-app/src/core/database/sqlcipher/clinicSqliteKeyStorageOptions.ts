/**
 * The clinic database key is stored with this SecureStore accessibility and no other.
 * `WHEN_UNLOCKED_THIS_DEVICE_ONLY` keeps the key out of iCloud and device transfer.
 */
export function clinicSqliteKeyStorageOptions<T extends number>(accessibility: {
  WHEN_UNLOCKED_THIS_DEVICE_ONLY: T;
}): { keychainAccessible: T } {
  return {
    keychainAccessible: accessibility.WHEN_UNLOCKED_THIS_DEVICE_ONLY,
  };
}
