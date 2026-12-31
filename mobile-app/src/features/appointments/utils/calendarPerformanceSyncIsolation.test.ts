import assert from "node:assert/strict";
import Module from "node:module";

import { appSchema, Database, Model, tableSchema } from "@nozbe/watermelondb";
import LokiJSAdapterImport from "@nozbe/watermelondb/adapters/lokijs";
import { hasUnsyncedChanges, synchronize } from "@nozbe/watermelondb/sync";

process.env.EXPO_PUBLIC_CALENDAR_PERFORMANCE_BASELINE = "1";

const files = new Map<string, string>();
const memoryFs = {
  documentDirectory: "file:///tmp/",
  getInfoAsync: async (uri: string) => ({ exists: files.has(uri) }),
  readAsStringAsync: async (uri: string) => {
    const value = files.get(uri);
    if (value == null) {
      throw new Error(`Missing fixture registry ${uri}`);
    }
    return value;
  },
  writeAsStringAsync: async (uri: string, contents: string) => {
    files.set(uri, contents);
  },
  deleteAsync: async (uri: string) => {
    files.delete(uri);
  },
};

const moduleWithLoad = Module as typeof Module & {
  _load: (request: string, parent: unknown, isMain: boolean) => unknown;
};
const previousLoad = moduleWithLoad._load;
moduleWithLoad._load = function loadWithFixtureRegistry(
  request,
  parent,
  isMain,
) {
  if (request === "expo-file-system/legacy") {
    return memoryFs;
  }
  return previousLoad.call(this, request, parent, isMain);
};

function resolvedDefault<T>(value: T): T {
  return (value as { default?: T }).default ?? value;
}

const LokiJSAdapter = resolvedDefault(LokiJSAdapterImport);

const schema = appSchema({
  version: 1,
  tables: [
    tableSchema({
      name: "locations",
      columns: [
        { name: "name_en", type: "string" },
        { name: "name_ar", type: "string", isOptional: true },
        { name: "name_fr", type: "string", isOptional: true },
      ],
    }),
    tableSchema({
      name: "appointments",
      columns: [
        { name: "provider_id", type: "string", isIndexed: true },
        { name: "patient_id", type: "string", isOptional: true, isIndexed: true },
        { name: "type_id", type: "string", isOptional: true, isIndexed: true },
        { name: "location_id", type: "string", isOptional: true, isIndexed: true },
        { name: "subject", type: "string" },
        { name: "status", type: "string", isIndexed: true },
        { name: "description", type: "string", isOptional: true },
        { name: "start_time", type: "number", isIndexed: true },
        { name: "end_time", type: "number" },
      ],
    }),
  ],
});

class TestLocation extends Model {
  static table = "locations";
  static associations = {
    appointments: { type: "has_many" as const, foreignKey: "location_id" },
  };
}
class TestAppointment extends Model {
  static table = "appointments";
  static associations = {
    locations: { type: "belongs_to" as const, key: "location_id" },
  };
}

const MODEL_CLASSES = [TestLocation, TestAppointment];

async function createClinicDatabase(dbName: string): Promise<Database> {
  const adapter = new LokiJSAdapter({
    schema,
    dbName,
    useWebWorker: false,
    useIncrementalIndexedDB: true,
  });
  const database = new Database({
    adapter,
    modelClasses: MODEL_CLASSES,
  });
  await database.write(async () => {
    await database.batch(
      database.get("locations").prepareCreateFromDirtyRaw({
        id: `${dbName}-location`,
        _status: "synced",
        _changed: "",
        name_en: "Synthetic room",
        name_ar: null,
        name_fr: null,
      }),
    );
  });
  return database;
}

function appointmentIds(changeSet: {
  created: { id: string }[];
  updated: { id: string }[];
  deleted: string[];
}): string[] {
  return [
    ...changeSet.created.map((row) => row.id),
    ...changeSet.updated.map((row) => row.id),
    ...changeSet.deleted,
  ];
}

async function run(): Promise<void> {
  const { seedCalendarPerformanceFixture } = await import(
    "../services/seedCalendarPerformanceFixture"
  );
  const { clearCalendarPerformanceFixture } = await import(
    "../services/clearCalendarPerformanceFixture"
  );
  const { readCalendarPerformanceAppointmentChangeSet } = await import(
    "./readCalendarPerformanceAppointmentChangeSet"
  );
  const { calendarPerformanceFixtureWriteGuard } = await import(
    "./calendarPerformanceFixtureWriteGuard"
  );
  const { readCalendarPerformanceFixtureRegistry } = await import(
    "../services/readCalendarPerformanceFixtureRegistry"
  );

  const clinicA = await createClinicDatabase("clinic-a");
  const clinicB = await createClinicDatabase("clinic-b");

  await assert.rejects(
    () =>
      seedCalendarPerformanceFixture({
        database: clinicA,
        clinicId: "clinic-a",
        providerId: "provider-1",
        dataset: "typical",
        anchorDayKey: "2026-08-14",
        isolatedClinicConfirmed: false,
        options: { dayCount: 1 },
      }),
    /isolated clinic/,
  );

  const seeded = await seedCalendarPerformanceFixture({
    database: clinicA,
    clinicId: "clinic-a",
    providerId: "provider-1",
    dataset: "typical",
    anchorDayKey: "2026-08-14",
    isolatedClinicConfirmed: true,
    options: { dayCount: 1 },
  });
  assert.equal(seeded > 0, true);

  const afterSeed = await readCalendarPerformanceAppointmentChangeSet(clinicA);
  assert.deepEqual(appointmentIds(afterSeed), []);
  assert.equal(await hasUnsyncedChanges({ database: clinicA }), false);

  let pushed = false;
  await synchronize({
    database: clinicA,
    pullChanges: async () => ({ changes: {}, timestamp: Date.now() }),
    pushChanges: async () => {
      pushed = true;
    },
  });
  assert.equal(pushed, false);
  const remainingAfterSync = await clinicA
    .get("appointments")
    .query()
    .fetchIds();
  assert.equal(remainingAfterSync.length, seeded);

  const registryA = await readCalendarPerformanceFixtureRegistry("clinic-a");
  const fixtureId = registryA.ids[0];
  assert.equal(typeof fixtureId, "string");

  const unguarded = await clinicA.get("appointments").find(fixtureId);
  await clinicA.write(async () => {
    await unguarded.update((record) => {
      record._setRaw("subject", "edited without guard");
    });
  });
  const afterUnguardedEdit =
    await readCalendarPerformanceAppointmentChangeSet(clinicA);
  assert.equal(afterUnguardedEdit.updated.some((row) => row.id === fixtureId), true);

  calendarPerformanceFixtureWriteGuard.install(clinicA, "clinic-a");
  await clinicA.write(async () => {
    const dirty = await clinicA.get("appointments").find(fixtureId);
    await dirty.update((record) => {
      record._setRaw("subject", "edited with guard");
    });
  });
  const afterGuardedEdit =
    await readCalendarPerformanceAppointmentChangeSet(clinicA);
  assert.deepEqual(appointmentIds(afterGuardedEdit), []);
  assert.equal(await hasUnsyncedChanges({ database: clinicA }), false);
  const restored = await clinicA.get("appointments").find(fixtureId);
  assert.equal(restored._raw.subject, "edited with guard");
  assert.equal(restored.syncStatus, "synced");

  await clinicA.write(async () => {
    const current = await clinicA.get("appointments").find(fixtureId);
    await current.markAsDeleted();
  });
  const afterGuardedDelete =
    await readCalendarPerformanceAppointmentChangeSet(clinicA);
  assert.deepEqual(appointmentIds(afterGuardedDelete), []);
  await assert.rejects(() => clinicA.get("appointments").find(fixtureId));

  calendarPerformanceFixtureWriteGuard.uninstall();

  const remainingIds = (
    await readCalendarPerformanceFixtureRegistry("clinic-a")
  ).ids.filter((id) => id !== fixtureId);
  if (remainingIds[0]) {
    const leftover = await clinicA.get("appointments").find(remainingIds[0]);
    await clinicA.write(async () => {
      await leftover.markAsDeleted();
    });
    const afterUnguardedDelete =
      await readCalendarPerformanceAppointmentChangeSet(clinicA);
    assert.equal(afterUnguardedDelete.deleted.includes(remainingIds[0]), true);
  }

  const cleared = await clearCalendarPerformanceFixture(clinicA, "clinic-a");
  assert.equal(cleared >= 1, true);
  const afterClear = await readCalendarPerformanceAppointmentChangeSet(clinicA);
  assert.deepEqual(appointmentIds(afterClear), []);
  assert.equal((await clinicA.get("appointments").query().fetchIds()).length, 0);
  assert.equal(
    (await clinicA.adapter.getDeletedRecords("appointments")).length,
    0,
  );

  await clinicB.write(async () => {
    await clinicB.get("appointments").create((record) => {
      record._setRaw("provider_id", "provider-2");
      record._setRaw("patient_id", null);
      record._setRaw("type_id", null);
      record._setRaw("location_id", "clinic-b-location");
      record._setRaw("subject", "Real clinic appointment");
      record._setRaw("status", "New");
      record._setRaw("description", null);
      record._setRaw("start_time", new Date("2026-08-14T09:00:00").getTime());
      record._setRaw("end_time", new Date("2026-08-14T10:00:00").getTime());
    });
  });
  await assert.rejects(
    () =>
      seedCalendarPerformanceFixture({
        database: clinicB,
        clinicId: "clinic-b",
        providerId: "provider-2",
        dataset: "typical",
        anchorDayKey: "2026-08-14",
        isolatedClinicConfirmed: true,
        options: { dayCount: 1 },
      }),
    /isolated clinic/,
  );
  const clinicBChanges =
    await readCalendarPerformanceAppointmentChangeSet(clinicB);
  assert.equal(clinicBChanges.created.length, 1);
  assert.equal((await clinicB.get("appointments").query().fetchIds()).length, 1);

  await clinicA.adapter.unsafeResetDatabase();
  await clinicB.adapter.unsafeResetDatabase();
}

run()
  .then(() => {
    console.log("calendarPerformanceSyncIsolation.test.ts: all tests passed");
    process.exit(0);
  })
  .catch((error: unknown) => {
    console.error(error);
    process.exit(1);
  });
