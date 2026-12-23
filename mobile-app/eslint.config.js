// https://docs.expo.dev/guides/using-eslint/
const { defineConfig } = require('eslint/config');
const expoConfig = require("eslint-config-expo/flat");

module.exports = defineConfig([
  expoConfig,
  {
    ignores: ["dist/*", "artifacts/*", "scripts/validation/__tests__/**"],
  },
  {
    files: ["src/**/*.{ts,tsx}"],
    rules: {
      // Architecture, naming, and responsibility rules that need owner maps,
      // module-graph resolution, or the migration baseline are enforced by
      // scripts/validation rather than duplicated here.
      "no-restricted-syntax": [
        "error",
        {
          selector: "ExportAllDeclaration",
          message: "Wildcard re-exports (export *) are prohibited; use explicit named exports.",
        },
      ],
    },
  },
]);
