import assert from "node:assert/strict";
import fs from "node:fs";
import Module from "node:module";
import path from "node:path";

/**
 * Characterization and named regression coverage for the quick-add parser and
 * free-slot search. The golden file records the complete output (subject, ids,
 * day, minutes, matched span offsets and confidence) so decomposition cannot
 * change parser behavior. Regenerate only for an approved behavior change:
 * UPDATE_QUICK_ADD_GOLDEN=1 npx tsx --tsconfig tsconfig.json <this file>
 */

const moduleInternals = Module as unknown as {
  _load: (request: string, ...rest: unknown[]) => unknown;
};
const originalLoad = moduleInternals._load;
const stubs: Record<string, unknown> = {
  "@/localization": { t: (key: string) => key },
  // Fixtures carry no country code, so the patients formatter reduces to the trimmed number.
  "@/features/patients": {
    formatPatientPhone: (_countryCode: unknown, phoneNumber?: string | null) =>
      phoneNumber?.trim() || null,
  },
};
moduleInternals._load = function load(request: string, ...rest: unknown[]) {
  if (request in stubs) return stubs[request];
  return originalLoad.call(this, request, ...rest);
};

async function main() {
  const { parseQuickAddAppointment } = await import("./parseQuickAddAppointment");
  const { findFirstFreeSlotMinutes } = await import(
    "../availability/findFirstFreeSlotMinutes"
  );
  const { addDays, toDayKey } = await import("../utils/calendar");

  const patients = [
    { id: "p-gabriel", displayName: "Gabriel Al Chabab", phoneNumber: "03123456" },
    { id: "p-sara", displayName: "Sara Haddad", phoneNumber: "70111222" },
    { id: "p-john", displayName: "John Smith", phoneNumber: null },
    { id: "p-marie", displayName: "Marie Claire", phoneNumber: "03999888" },
    { id: "p-jo", displayName: "Jo", phoneNumber: null },
    { id: "p-rene", displayName: "René Van Der Berg", phoneNumber: "01222333" },
  ];
  const types = [
    { id: "t-endo", names: ["Endo", "Endodontics"] },
    { id: "t-cleaning", names: ["Cleaning"] },
    { id: "t-consult", names: ["Consultation", "Consult"] },
    { id: "t-ortho", names: ["Ortho", "Orthodontics"] },
    { id: "t-appointment", names: ["Appointment"] },
    { id: "t-checkup", names: ["Check up", "Visit"] },
    { id: "t-root", names: ["Root canal therapy"] },
  ];
  const locations = [
    { id: "l-beirut", names: ["Beirut"] },
    { id: "l-dbayeh", names: ["Dbayeh"] },
    { id: "l-achrafieh", names: ["Achrafieh"] },
    { id: "l-main", names: ["Main clinic", "HQ"] },
  ];

  const texts = [
    "Gabriel Al Chabab Endo appointment at 3PM, Beirut",
    "Sara Haddad cleaning at 9am in Dbayeh",
    "John Smith consultation at 14:30 Achrafieh",
    "Gabriel Al Chabab at 3, Beirut",
    "Follow up at 10:00 AM",
    "Marie Claire",
    "Ortho appointment in Beirut",
    "Sara Haddad at 4 PM",
    "see Gabriel Al Chabab for Endo, tomorrow-ish at 11am, Beirut clinic",
    "Random Person cleaning at 2pm in Dbayeh",
    "Gabriel cleaning at 9am",
    "Gabriel Chabab Endo at 3pm Beirut",
    "Sara Haddad Endodontics at 10am Beirut",
    "Endo with Gabriel Al Chabab at 2pm in Achrafieh",
    "John Smith at noon Beirut",
    "John Smith at midnight Beirut",
    "Gabriel Al Chabab tomorrow at 3pm Beirut",
    "Beirut",
    "Sara Haddad cleaning at3pm Dbayeh",
    "Marie Claire at 3:45pm in Beirut",
    "John Smith consult at 8am",
    "Beirut: Gabriel Al Chabab Endo at 5pm",
    "quick checkup",
    "Sara Haddad at 9:15 a.m. Dbayeh",
    "John Smith at 8pm Beirut",
    "GABRIEL AL CHABAB endo AT 3Pm , beirut",
    "New appointment, Gabriel al chabab endo at 3pm, Beirut clinic.",
    "This friday, endo appointment for gabriel al chabab at 11",
    "John Smith cleaning next monday at 9am",
    "John Smith next wednesday",
    "John Smith this wednesday",
    "Sara Haddad on sunday at 10",
    "Monday, Sara Haddad cleaning",
    "cleaning, friday at 9",
    "today at 12am John Smith",
    "today at 12pm John Smith",
    "at 12:00 am",
    "at 12:30pm",
    "at 25",
    "at 13:75",
    "at 0",
    "at 14",
    "at 7",
    "at 19",
    "at 13pm",
    "09:05",
    "23:59",
    "24:00",
    "Jo cleaning",
    "jo",
    "Rene Berg root canal therapy HQ",
    "René Van Der Berg Root at 9",
    "Visit for Sara Haddad",
    "check up with Marie Claire main clinic",
    "appointment",
    "  spaced   out   Sara   Haddad   ",
    "",
    "a",
    "Gabriel Al Chabab, Gabriel Al Chabab at 3pm",
    "Endo Ortho at 4pm",
    "Orthodontics consult in Achrafieh at 9:30",
    "Dbayeh Beirut",
    "Sara Haddad / cleaning | Beirut : at 10",
    "\u201cJohn Smith\u201d at 10 o\u2019clock",
    "in Beirut with Sara Haddad for cleaning",
  ];

  const referenceDayKey = toDayKey({ year: 2026, month: 7, day: 19 });
  const parsed = texts.map((text) => ({
    text,
    result: parseQuickAddAppointment({
      text,
      patients,
      types,
      locations,
      startHour: 8,
      endHour: 18,
      referenceDayKey,
    }),
  }));

  const dayStartMs = Date.UTC(2026, 7, 19);
  const minute = 60_000;
  const slotCases = [
    { events: [], startHour: 8, endHour: 18, duration: 30 },
    {
      events: [{ startTime: dayStartMs + 480 * minute, endTime: dayStartMs + 540 * minute }],
      startHour: 8,
      endHour: 18,
      duration: 30,
    },
    {
      events: [{ startTime: dayStartMs + 480 * minute, endTime: dayStartMs + 500 * minute }],
      startHour: 8,
      endHour: 18,
      duration: 30,
    },
    {
      events: [{ startTime: dayStartMs, endTime: dayStartMs + 24 * 60 * minute }],
      startHour: 8,
      endHour: 18,
      duration: 30,
    },
    {
      events: [{ startTime: dayStartMs + 600 * minute, endTime: dayStartMs + 660 * minute }],
      startHour: 10,
      endHour: 11,
      duration: 60,
    },
    { events: [], startHour: 9, endHour: 9, duration: 90 },
  ];
  const slots = slotCases.map((item) => ({
    ...item,
    result: findFirstFreeSlotMinutes(
      item.events,
      item.startHour,
      item.endHour,
      item.duration,
      dayStartMs,
    ),
  }));

  const actual = { parsed, slots };
  const goldenPath = path.join(__dirname, "parseQuickAddAppointment.golden.json");

  if (process.env.UPDATE_QUICK_ADD_GOLDEN === "1") {
    fs.writeFileSync(goldenPath, `${JSON.stringify(actual, null, 2)}\n`);
    console.log(
      `quickAddParser: wrote ${parsed.length} parser and ${slots.length} slot characterizations`,
    );
    return;
  }

  const golden = JSON.parse(fs.readFileSync(goldenPath, "utf8")) as typeof actual;
  assert.equal(parsed.length, golden.parsed.length);
  parsed.forEach((item, index) => {
    assert.deepEqual(
      item,
      golden.parsed[index],
      `parser output changed for "${item.text}"`,
    );
  });
  assert.deepEqual(slots, golden.slots);

  // Named expectation suite consolidated from the retired scripts/test-quick-add-parser.ts
  const legacyPatients = patients.slice(0, 4);
  const legacyTypes = types.slice(0, 5);
  const legacyLocations = locations.slice(0, 3);
  const thisFriday = toDayKey(addDays({ year: 2026, month: 7, day: 19 }, 2));
  const tomorrow = toDayKey({ year: 2026, month: 7, day: 20 });
  const nextMonday = toDayKey({ year: 2026, month: 7, day: 24 });

  type Expectation = {
    patientId?: string | null;
    typeId?: string | null;
    locationId?: string | null;
    dayKey?: string | null;
    minutes?: number | null;
    subjectIncludes?: string;
    subjectExact?: string;
  };

  const namedCases: { name: string; text: string; expect: Expectation }[] = [
    {
      name: "canonical example",
      text: "Gabriel Al Chabab Endo appointment at 3PM, Beirut",
      expect: {
        patientId: "p-gabriel",
        typeId: "t-endo",
        locationId: "l-beirut",
        minutes: 15 * 60,
        subjectExact: "Gabriel Al Chabab 03123456",
      },
    },
    {
      name: "lowercase time am",
      text: "Sara Haddad cleaning at 9am in Dbayeh",
      expect: {
        patientId: "p-sara",
        typeId: "t-cleaning",
        locationId: "l-dbayeh",
        minutes: 9 * 60,
        subjectExact: "Sara Haddad 70111222",
      },
    },
    {
      name: "24h time",
      text: "John Smith consultation at 14:30 Achrafieh",
      expect: {
        patientId: "p-john",
        typeId: "t-consult",
        locationId: "l-achrafieh",
        minutes: 14 * 60 + 30,
        subjectExact: "John Smith",
      },
    },
    {
      name: "bare at hour (should prefer working-hours)",
      text: "Gabriel Al Chabab at 3, Beirut",
      expect: {
        patientId: "p-gabriel",
        locationId: "l-beirut",
        minutes: 15 * 60,
        subjectExact: "Gabriel Al Chabab 03123456",
      },
    },
    {
      name: "time only + subject leftover",
      text: "Follow up at 10:00 AM",
      expect: {
        patientId: null,
        typeId: null,
        locationId: null,
        minutes: 10 * 60,
        subjectIncludes: "Follow up",
      },
    },
    {
      name: "patient only",
      text: "Marie Claire",
      expect: {
        patientId: "p-marie",
        minutes: null,
        subjectExact: "Marie Claire 03999888",
      },
    },
    {
      name: "type + location no patient",
      text: "Ortho appointment in Beirut",
      expect: {
        patientId: null,
        typeId: "t-ortho",
        locationId: "l-beirut",
        minutes: null,
        subjectExact: "appointment",
      },
    },
    {
      name: "pm with space",
      text: "Sara Haddad at 4 PM",
      expect: {
        patientId: "p-sara",
        minutes: 16 * 60,
        subjectExact: "Sara Haddad 70111222",
      },
    },
    {
      name: "messy commas and extra words",
      text: "see Gabriel Al Chabab for Endo, tomorrow-ish at 11am, Beirut clinic",
      expect: {
        patientId: "p-gabriel",
        typeId: "t-endo",
        locationId: "l-beirut",
        minutes: 11 * 60,
        subjectExact: "Gabriel Al Chabab 03123456",
      },
    },
    {
      name: "unknown person keeps cleaned subject",
      text: "Random Person cleaning at 2pm in Dbayeh",
      expect: {
        patientId: null,
        typeId: "t-cleaning",
        locationId: "l-dbayeh",
        minutes: 14 * 60,
        subjectExact: "Random Person",
      },
    },
    {
      name: "partial first name should not match multi-token patient",
      text: "Gabriel cleaning at 9am",
      expect: {
        patientId: null,
        typeId: "t-cleaning",
        minutes: 9 * 60,
        subjectExact: "Gabriel",
      },
    },
    {
      name: "missing middle particle still fuzzy-matches",
      text: "Gabriel Chabab Endo at 3pm Beirut",
      expect: {
        patientId: "p-gabriel",
        typeId: "t-endo",
        locationId: "l-beirut",
        minutes: 15 * 60,
        subjectExact: "Gabriel Al Chabab 03123456",
      },
    },
    {
      name: "full type name Endodontics",
      text: "Sara Haddad Endodontics at 10am Beirut",
      expect: {
        patientId: "p-sara",
        typeId: "t-endo",
        locationId: "l-beirut",
        minutes: 10 * 60,
        subjectExact: "Sara Haddad 70111222",
      },
    },
    {
      name: "with-preposition patient",
      text: "Endo with Gabriel Al Chabab at 2pm in Achrafieh",
      expect: {
        patientId: "p-gabriel",
        typeId: "t-endo",
        locationId: "l-achrafieh",
        minutes: 14 * 60,
        subjectExact: "Gabriel Al Chabab 03123456",
      },
    },
    {
      name: "noon supported",
      text: "John Smith at noon Beirut",
      expect: {
        patientId: "p-john",
        locationId: "l-beirut",
        minutes: 12 * 60,
        subjectExact: "John Smith",
      },
    },
    {
      name: "midnight supported",
      text: "John Smith at midnight Beirut",
      expect: {
        patientId: "p-john",
        locationId: "l-beirut",
        minutes: 0,
        subjectExact: "John Smith",
      },
    },
    {
      name: "tomorrow relative date",
      text: "Gabriel Al Chabab tomorrow at 3pm Beirut",
      expect: {
        patientId: "p-gabriel",
        locationId: "l-beirut",
        dayKey: tomorrow,
        minutes: 15 * 60,
        subjectExact: "Gabriel Al Chabab 03123456",
      },
    },
    {
      name: "only location",
      text: "Beirut",
      expect: {
        patientId: null,
        locationId: "l-beirut",
        minutes: null,
        subjectExact: "Beirut",
      },
    },
    {
      name: "time glued after at",
      text: "Sara Haddad cleaning at3pm Dbayeh",
      expect: {
        patientId: "p-sara",
        typeId: "t-cleaning",
        locationId: "l-dbayeh",
        minutes: 15 * 60,
        subjectExact: "Sara Haddad 70111222",
      },
    },
    {
      name: "hour with minutes and pm",
      text: "Marie Claire at 3:45pm in Beirut",
      expect: {
        patientId: "p-marie",
        locationId: "l-beirut",
        minutes: 15 * 60 + 45,
        subjectExact: "Marie Claire 03999888",
      },
    },
    {
      name: "consult alias",
      text: "John Smith consult at 8am",
      expect: {
        patientId: "p-john",
        typeId: "t-consult",
        minutes: 8 * 60,
        subjectExact: "John Smith",
      },
    },
    {
      name: "location first",
      text: "Beirut: Gabriel Al Chabab Endo at 5pm",
      expect: {
        patientId: "p-gabriel",
        typeId: "t-endo",
        locationId: "l-beirut",
        minutes: 17 * 60,
        subjectExact: "Gabriel Al Chabab 03123456",
      },
    },
    {
      name: "no entities",
      text: "quick checkup",
      expect: {
        patientId: null,
        typeId: null,
        locationId: null,
        minutes: null,
        subjectExact: "quick checkup",
      },
    },
    {
      name: "a.m. with dots",
      text: "Sara Haddad at 9:15 a.m. Dbayeh",
      expect: {
        patientId: "p-sara",
        locationId: "l-dbayeh",
        minutes: 9 * 60 + 15,
        subjectExact: "Sara Haddad 70111222",
      },
    },
    {
      name: "evening outside window still parses explicit pm",
      text: "John Smith at 8pm Beirut",
      expect: {
        patientId: "p-john",
        locationId: "l-beirut",
        minutes: 20 * 60,
        subjectExact: "John Smith",
      },
    },
    {
      name: "mixed case / spacing",
      text: "GABRIEL AL CHABAB endo AT 3Pm , beirut",
      expect: {
        patientId: "p-gabriel",
        typeId: "t-endo",
        locationId: "l-beirut",
        minutes: 15 * 60,
        subjectExact: "Gabriel Al Chabab 03123456",
      },
    },
    {
      name: "user report: New appointment + endo (Appointment type exists)",
      text: "New appointment, Gabriel al chabab endo at 3pm, Beirut clinic.",
      expect: {
        patientId: "p-gabriel",
        typeId: "t-endo",
        locationId: "l-beirut",
        dayKey: null,
        minutes: 15 * 60,
        subjectExact: "Gabriel Al Chabab 03123456",
      },
    },
    {
      name: "user report: This friday + endo at 11",
      text: "This friday, endo appointment for gabriel al chabab at 11",
      expect: {
        patientId: "p-gabriel",
        typeId: "t-endo",
        dayKey: thisFriday,
        minutes: 11 * 60,
        subjectExact: "Gabriel Al Chabab 03123456",
      },
    },
    {
      name: "next monday",
      text: "John Smith cleaning next monday at 9am",
      expect: {
        patientId: "p-john",
        typeId: "t-cleaning",
        dayKey: nextMonday,
        minutes: 9 * 60,
        subjectExact: "John Smith",
      },
    },
  ];

  for (const testCase of namedCases) {
    const result = parseQuickAddAppointment({
      text: testCase.text,
      patients: legacyPatients,
      types: legacyTypes,
      locations: legacyLocations,
      startHour: 8,
      endHour: 18,
      referenceDayKey,
    });
    if ("patientId" in testCase.expect) {
      assert.equal(result.patientId, testCase.expect.patientId, `${testCase.name}: patientId`);
    }
    if ("typeId" in testCase.expect) {
      assert.equal(result.typeId, testCase.expect.typeId, `${testCase.name}: typeId`);
    }
    if ("locationId" in testCase.expect) {
      assert.equal(result.locationId, testCase.expect.locationId, `${testCase.name}: locationId`);
    }
    if ("dayKey" in testCase.expect) {
      assert.equal(result.preferredDayKey, testCase.expect.dayKey, `${testCase.name}: dayKey`);
    }
    if ("minutes" in testCase.expect) {
      assert.equal(
        result.preferredStartMinutes,
        testCase.expect.minutes,
        `${testCase.name}: minutes`,
      );
    }
    if (testCase.expect.subjectExact != null) {
      assert.equal(result.subject, testCase.expect.subjectExact, `${testCase.name}: subjectExact`);
    }
    if (testCase.expect.subjectIncludes != null) {
      assert.equal(
        result.subject.toLowerCase().includes(testCase.expect.subjectIncludes.toLowerCase()),
        true,
        `${testCase.name}: subjectIncludes`,
      );
    }
  }

  console.log(
    `quickAddParser: ${parsed.length} golden, ${namedCases.length} named, and ${slots.length} slot checks passed`,
  );
}

main()
  .catch((error: unknown) => {
    console.error(error);
    process.exitCode = 1;
  })
  .finally(() => {
    moduleInternals._load = originalLoad;
  });
