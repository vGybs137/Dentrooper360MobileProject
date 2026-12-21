/**
 * Public bootstrap surface for `src/app` routes: application initialization,
 * root providers, startup screen, route guards and the tab shell.
 */

export { AppTabs } from "./components/AppTabs";
export { AuthGate } from "./components/AuthGate";
export { RouteErrorBoundary } from "./components/RouteErrorBoundary";
export { initializeApplication } from "./initializeApplication";
export { useAppLifecycle } from "./lifecycle/useAppLifecycle";
export { AppProviders } from "./providers/AppProviders";
export { ClinicDatabaseBoundary } from "./providers/ClinicDatabaseBoundary";
export { ClinicSheetDatabaseProvider } from "./providers/ClinicSheetDatabaseProvider";
export { hideNativeSplash } from "./startup/hideNativeSplash";
export { StartupScreen } from "./startup/StartupScreen";
