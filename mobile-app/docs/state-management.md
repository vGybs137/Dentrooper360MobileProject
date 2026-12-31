# State ownership
Status: active permanent policy.

- **React local state**: ephemeral component/interaction state.
- **React Hook Form**: form field state, dirty/touched tracking, and validation.
- **Zustand**: shared client state and persisted user/device preferences.
- **TanStack Query (React Query)**: remote request lifecycle, deduplication, and server cache.
- **WatermelonDB**: durable encrypted per customer/operator clinical records and reactive local queries.

Do not mirror authoritative clinical records into Zustand or React Query without a documented derived-cache lifecycle (such as bounded schedule month/week window caches invalidated on database changes and clinic switch). Use React Context for dependency injection or scoped component subtree coordination, not default global state. Select minimal Zustand slices; never create or import global store barrels.

Store placement and persistence boundaries:
- Feature stores live in `src/features/<feature>/state/`.
- Security, session, and sync stores live in `src/core/{security,session,sync}/state/`.
- Global appearance preferences live in `src/design-system/state/themePreferencesStore.ts` (`theme.preferences.store`), and locale preferences live in `src/localization/state/localePreferencesStore.ts` (`locale.preferences.store`). Both use `createDeferredPersistStorage` from `@/shared`, bound to SecureStore in `src/bootstrap/bindCoreServices.ts` before store hydration so neither `design-system` nor `localization` depends on `core/security`.
- Cross-feature transient snackbars live in `src/shared/state/snackbarStore.ts`.

Query keys are owned by their feature or `core/session` (`AUTH_CLINICS_QUERY_KEY`, `AUTH_CLINIC_REGISTRY_QUERY_KEY`) and scoped by clinic and user where applicable. Cancel and invalidate stale queries on clinic switch (`sessionUiTeardown.ts`); clear user runtime state without deleting unrelated clinic databases. Preserve all persisted store names, versions, SecureStore keys, and hydration ordering. Keep access tokens in memory only; never store credentials or patient data in generic preference stores. Verify hydration, cancellation, stale session epochs, provider generation, offline entry, logout sealing, operator-key retention across logout, and clinic-switch races when modifying state lifecycles.
