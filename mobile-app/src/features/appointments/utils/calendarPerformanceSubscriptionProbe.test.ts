import assert from "node:assert/strict";

import { appSchema, Database, Model, tableSchema } from "@nozbe/watermelondb";
import LokiJSAdapterImport from "@nozbe/watermelondb/adapters/lokijs";
import QueryImport from "@nozbe/watermelondb/Query";

import { calendarPerformanceSubscriptionCounter } from "./calendarPerformanceSubscriptionCounter";
import { calendarPerformanceSubscriptionProbe } from "./calendarPerformanceSubscriptionProbe";
import { countCalendarPerformanceObservableSubscriptions } from "./countCalendarPerformanceObservableSubscriptions";
import { isCalendarPerformanceBaselineEnabled } from "./isCalendarPerformanceBaselineEnabled";

function resolvedDefault<T>(value: T): T {
  return (value as { default?: T }).default ?? value;
}

const LokiJSAdapter = resolvedDefault(LokiJSAdapterImport);
const Query = resolvedDefault(QueryImport);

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

async function createDatabase(): Promise<Database> {
  const adapter = new LokiJSAdapter({
    schema,
    dbName: "subscription-probe",
    useWebWorker: false,
    useIncrementalIndexedDB: true,
  });
  return new Database({
    adapter,
    modelClasses: [TestLocation, TestAppointment],
  });
}

async function waitForNext(): Promise<void> {
  await new Promise((resolve) => setTimeout(resolve, 20));
}

async function run(): Promise<void> {
  const originalObserve = Query.prototype.observe;
  const originalObserveWithColumns = Query.prototype.observeWithColumns;

  calendarPerformanceSubscriptionProbe.uninstall();
  calendarPerformanceSubscriptionCounter.reset();
  const database = await createDatabase();

  delete process.env.EXPO_PUBLIC_CALENDAR_PERFORMANCE_BASELINE;
  assert.equal(isCalendarPerformanceBaselineEnabled(undefined, false), false);
  calendarPerformanceSubscriptionProbe.install(database);
  assert.equal(calendarPerformanceSubscriptionProbe.isInstalled(), false);
  const inactive = database
    .get("appointments")
    .query()
    .observe()
    .subscribe({ next: () => undefined });
  await waitForNext();
  assert.equal(calendarPerformanceSubscriptionCounter.read(), 0);
  inactive.unsubscribe();
  assert.equal(Query.prototype.observe, originalObserve);
  assert.equal(Query.prototype.observeWithColumns, originalObserveWithColumns);

  process.env.EXPO_PUBLIC_CALENDAR_PERFORMANCE_BASELINE = "1";
  calendarPerformanceSubscriptionProbe.install(database);
  assert.equal(calendarPerformanceSubscriptionProbe.isInstalled(), true);
  assert.equal(Query.prototype.observe, originalObserve);
  assert.equal(Query.prototype.observeWithColumns, originalObserveWithColumns);

  const observable = database
    .get("appointments")
    .query()
    .observeWithColumns(["start_time", "end_time"]);
  assert.equal(typeof observable.pipe, "function");
  assert.equal(typeof observable.subscribe, "function");

  let emissions = 0;
  const appointmentSubscription = observable.subscribe({
    next: () => {
      emissions += 1;
    },
    error: () => undefined,
  });
  await waitForNext();
  assert.equal(calendarPerformanceSubscriptionCounter.read(), 1);
  assert.equal(emissions > 0, true);

  const locationSubscription = database
    .get("locations")
    .query()
    .observe()
    .subscribe({ next: () => undefined });
  await waitForNext();
  assert.equal(calendarPerformanceSubscriptionCounter.read(), 1);

  appointmentSubscription.unsubscribe();
  appointmentSubscription.unsubscribe();
  assert.equal(calendarPerformanceSubscriptionCounter.read(), 0);
  locationSubscription.unsubscribe();

  let capturedError: unknown = null;
  const throwing = {
    pipe() {
      return this;
    },
    subscribe() {
      throw new Error("subscribe failed");
    },
  };
  countCalendarPerformanceObservableSubscriptions(throwing);
  assert.throws(() => throwing.subscribe(), /subscribe failed/);
  assert.equal(calendarPerformanceSubscriptionCounter.read(), 0);

  const failing = {
    subscribe(observer: { error?: (error: unknown) => void }) {
      observer.error?.(new Error("observe failed"));
      return { unsubscribe() {} };
    },
  };
  countCalendarPerformanceObservableSubscriptions(failing);
  failing.subscribe({
    error: (error) => {
      capturedError = error;
    },
  });
  assert.equal(calendarPerformanceSubscriptionCounter.read(), 0);
  assert.equal(
    capturedError instanceof Error && capturedError.message === "observe failed",
    true,
  );

  const live = database.get("appointments").query().observe();
  const liveSubscription = live.subscribe(() => undefined);
  await waitForNext();
  assert.equal(calendarPerformanceSubscriptionCounter.read(), 1);
  calendarPerformanceSubscriptionProbe.uninstall();
  assert.equal(calendarPerformanceSubscriptionProbe.isInstalled(), false);
  assert.equal(calendarPerformanceSubscriptionCounter.read(), 0);
  liveSubscription.unsubscribe();

  const afterUninstall = database
    .get("appointments")
    .query()
    .observe()
    .subscribe({ next: () => undefined });
  await waitForNext();
  assert.equal(calendarPerformanceSubscriptionCounter.read(), 0);
  afterUninstall.unsubscribe();

  await database.adapter.unsafeResetDatabase();
}

run()
  .then(() => {
    console.log(
      "calendarPerformanceSubscriptionProbe.test.ts: all tests passed",
    );
    process.exit(0);
  })
  .catch((error: unknown) => {
    console.error(error);
    process.exit(1);
  });
