/**
 * Scale bench for list mapping, relation lookup, day maps, week subscriptions,
 * and pager window size.
 * Run: node scripts/bench-scale.mjs
 *
 * Measures the JS work the mobile performance changes target.
 * Not an on-device FPS trace.
 */

const SIZES = [1_000, 5_000, 10_000];
const OLD_PAGER_RADIUS = 120;
const NEW_PAGER_RADIUS = 12;

function bench(label, fn, iterations = 1) {
  fn();
  const start = performance.now();
  for (let i = 0; i < iterations; i++) fn();
  const totalMs = performance.now() - start;
  return { label, iterations, totalMs, perOpMs: totalMs / iterations };
}

function patients(count) {
  const rows = [];
  for (let i = 0; i < count; i++) {
    rows.push({
      id: `p${i}`,
      first: `First${i % 200}`,
      last: `Last${i}`,
      fileDate: i * 86_400_000,
    });
  }
  return rows;
}

function appointments(count) {
  const rows = [];
  for (let i = 0; i < count; i++) {
    rows.push({
      id: `a${i}`,
      patientId: `p${i % Math.max(1, Math.floor(count / 2))}`,
      startTime: 1_700_000_000_000 + i * 60_000,
      typeId: `t${i % 12}`,
    });
  }
  return rows;
}

function buildNextVisit(appts) {
  const next = new Map();
  for (const appointment of appts) {
    const existing = next.get(appointment.patientId);
    if (existing == null || appointment.startTime < existing) {
      next.set(appointment.patientId, appointment.startTime);
    }
  }
  return next;
}

function mapAndSort(rows, nextByPatient) {
  const mapped = rows.map((patient) => ({
    id: patient.id,
    name: `${patient.first} ${patient.last}`,
    nextVisit: nextByPatient.get(patient.id) ?? null,
    fileDate: patient.fileDate,
  }));
  mapped.sort((a, b) => a.name.localeCompare(b.name));
  return mapped;
}

function dayKey(timestamp) {
  const date = new Date(timestamp);
  const month = String(date.getUTCMonth() + 1).padStart(2, "0");
  const day = String(date.getUTCDate()).padStart(2, "0");
  return `${date.getUTCFullYear()}-${month}-${day}`;
}

function buildDayMap(appts) {
  const sorted = [...appts].sort((a, b) => a.startTime - b.startTime);
  const map = {};
  for (const appointment of sorted) {
    const key = dayKey(appointment.startTime);
    const bucket = map[key] ?? (map[key] = []);
    bucket.push({
      id: appointment.id,
      startTime: appointment.startTime,
      typeId: appointment.typeId,
    });
  }
  return map;
}

const ID_LOOKUP_CHUNK_SIZE = 400;

function relationQueryCount(rowCount, mode) {
  if (mode === "n-plus-one") return rowCount;
  const distinct = rowCount;
  return Math.ceil(distinct / ID_LOOKUP_CHUNK_SIZE);
}

function subscriptionGrowth(steps, prune) {
  const subs = new Set();
  const cache = new Set();
  let peakSubs = 0;
  for (let step = 0; step < steps; step++) {
    for (let offset = -1; offset <= 1; offset++) {
      subs.add(step + offset);
      cache.add(step + offset);
    }
    if (prune) {
      for (const key of [...subs]) {
        if (Math.abs(key - step) > 1) subs.delete(key);
      }
      for (const key of [...cache]) {
        if (Math.abs(key - step) > 6) cache.delete(key);
      }
    }
    peakSubs = Math.max(peakSubs, subs.size);
  }
  return { subs: subs.size, cache: cache.size, peakSubs };
}

function printResult(result) {
  console.log(
    `${result.label}: ${result.perOpMs.toFixed(2)} ms/op (${result.iterations} runs, ${result.totalMs.toFixed(1)} ms total)`,
  );
}

console.log("pager children");
console.log(`  before radius ${OLD_PAGER_RADIUS}: ${OLD_PAGER_RADIUS * 2 + 1} pages`);
console.log(`  after radius ${NEW_PAGER_RADIUS}: ${NEW_PAGER_RADIUS * 2 + 1} pages`);
console.log(
  `  three mounted modes before: ${(OLD_PAGER_RADIUS * 2 + 1) * 3} pages`,
);
console.log(`  active mode after: ${NEW_PAGER_RADIUS * 2 + 1} pages`);
console.log(
  `  all three modes visited after: ${(NEW_PAGER_RADIUS * 2 + 1) * 3} pages`,
);

const unpruned = subscriptionGrowth(100, false);
const pruned = subscriptionGrowth(100, true);
console.log(
  `week observers after 100 navigations: unpruned subs ${unpruned.subs} (peak ${unpruned.peakSubs}), pruned subs ${pruned.subs} soft-cache ${pruned.cache} (peak subs ${pruned.peakSubs})`,
);

for (const size of SIZES) {
  console.log(`\n${size} records`);
  const patientRows = patients(size);
  const appointmentRows = appointments(size);

  printResult(
    bench(
      "next-visit index",
      () => buildNextVisit(appointmentRows),
      5,
    ),
  );
  const nextByPatient = buildNextVisit(appointmentRows);
  printResult(
    bench(
      "patient map + sort",
      () => mapAndSort(patientRows, nextByPatient),
      5,
    ),
  );
  printResult(
    bench("month/week day map", () => buildDayMap(appointmentRows), 5),
  );

  console.log(
    `relation queries if every row has its own id: N+1 ${relationQueryCount(size, "n-plus-one")}, batched ${relationQueryCount(size, "batch")} (chunk ${ID_LOOKUP_CHUNK_SIZE})`,
  );
}
