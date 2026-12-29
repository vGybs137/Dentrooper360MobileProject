# Shared requirements

Sources: `references/Dentrooper_Core_Menu_And_User_Rules.txt`, `references/Dentrooper_Mobile_Technical_Task_Reference.txt`, `references/Dentrooper_Mobile_Developer_Briefing.txt`, and [DECISIONS.md](DECISIONS.md). Core desktop source and the Core business-rule SQL reference were not available.

## R-ID Identity

- **R-ID-01** Operator = Core login (`TB_Operateur`). Provider = clinical owner (`TB_Provider`). Documented Core requirement.
- **R-ID-02** Internal operator id unique per customer; keep original `CodeOperateur`. Documented.
- **R-ID-03** Two operators may share one provider. A provider may have no login. Documented.
- **R-ID-04** Login requires a linked provider (`IsProvider`). Missing specialty does not block login. Documented.
- **R-ID-05** Login refused when `Active` or `ActiveOperatore` is off, `Islocked` is on, or expiry is due. Documented.
- **R-ID-06** Password hashes never leave the backend. Documented.
- **R-ID-07** Operator-to-provider assignment is Core-controlled. Decision D-01.3.

## R-PERM Permissions

Menu keys and owners (documented Core):

| Key | Owner (documented) | Effect |
| --- | --- | --- |
| `Patient_List` | `frmMain` | Clinic-wide patient list |
| `NewPatient` | patient list | Create patient |
| `ViewPatient` | patient list | Open patient form (same edit form as Edit) |
| `EditPatient` | patient list | Open patient form |
| `DeletePatient` | patient list | Deactivate patient |
| `Schedule` | `frmMain` | Schedule by provider |
| `Schedule_byclinic` | `frmMain` | Schedule by treatment room |
| `EditAppointment` | schedule | Create or edit appointment |
| `Deleted` | schedule | Delete appointment |
| `Cancel appointment` | schedule | Cancel with reason |
| `Payment_List` | `frmMain` | Payment list |
| `RecallList` | `frmMain` | Recall list |

- **R-PERM-01** Mobile denies when a permission row is missing, null or not visible. Core desktop leaves a missing row visible. Documented difference; Decision D-02.2.
- **R-PERM-02** User manage flags do not replace object permissions. Documented.
- **R-PERM-03** `AllowManageAll` and `DomainUser` expand feature scopes after the view permission is granted. Documented.
- **R-PERM-04** Insured patient: `TB_Patient.SyncCode` parses as GUID → read-only. Null or non-GUID does not restrict. Documented. **Backend `Patient` model currently has no `SyncCode` field.**

## R-SCOPE Feature scopes

- **R-SCOPE-01** Neither manage flag: schedule = own provider + login branch and its rooms. Documented.
- **R-SCOPE-02** `DomainUser`: schedule = all providers, only branches linked to this user's provider. Documented.
- **R-SCOPE-03** `AllowManageAll`: schedule = all providers, all active branches and rooms. Documented.
- **R-SCOPE-04** Patient list is never branch- or provider-filtered. Documented.
- **R-SCOPE-05** Payments: `Payment_List` required. Either manage flag = full customer view, no branch filter. Neither flag = `PAY_TO` equals linked provider; specialty 3 stops there; any other specialty also requires `ISNULL(PAY_CREATED_FROM,'0')`. Missing specialty uses payment default 3. Documented. Procedure body was not in this repository.
- **R-SCOPE-06** Recalls: `RecallList` required. `AllowManageAll` = all active recalls for the customer. Else `DomainUser` = recalls at the provider's assigned locations. Else own provider + session branch. Documented.
- **R-SCOPE-07** Login branch is chosen at sign-in from branches the user may use. Documented.

## R-PAT Patient rules

- **R-PAT-01** Delete blocked when balance > 0. Specialty type from the linked provider is required for deletion; do not invent `0` or `3`. Documented. Desktop `GetPatientBalance` body is not in this repository.
- **R-PAT-02** Core required-field, duplicate-name and file-number checks must run on apply. Documented. Desktop procedure bodies are not in this repository.
- **R-PAT-03** New person and patient commit or roll back together. Documented.

## R-APT Appointment rules

- **R-APT-01** Delete marks `Deleted`, removes appointment services, calls `sp_CancelRecall` once. Documented. Current `SP_ApplyAppointmentSync` already does this in script text; effects of `sp_CancelRecall` are unverified.
- **R-APT-02** Cancel is distinct from delete and requires a reason. Documented. Mobile currently has no cancel action.
- **R-APT-03** Hours, past-time and overlap warnings follow Core order and confirmation/skip rules. Documented. Current apply script states interactive desktop conflict warnings are not implemented.
- **R-APT-04** Hybrid validation: local preliminary check, then Core authority. Decision D-04.3.

## R-PAY Payments and recalls

- **R-PAY-01** Payments online-only and read-only. Decision D-03.8.
- **R-PAY-02** Payment projection must match `vw_PaymentsList`, including advances, negative amounts, method `-10` label, and distinct PAY/FUND identities. Documented. View definition is not in this repository.
- **R-REC-01** Recalls are read-only except indirect changes from supported clinical operations. Decision D-02.9.
- **R-REC-02** Creating an appointment from a recall updates `appointmentId` in the same Core transaction. Decision D-04.7.

## R-OFF Offline and local storage

- **R-OFF-01** 24-hour offline window from last successful server authorization. Decision D-03.5.
- **R-OFF-02** Expiry blocks the clinical application and retains pending work. Decision D-03.6.
- **R-OFF-03** Per customer/operator encrypted databases. Decision D-03.1–D-03.3.
- **R-OFF-04** Clock manipulation must be addressed. Decision D-03.7.

## R-SYNC Sync results

- **R-SYNC-01** Backend accept ≠ Core commit. Decision D-04.2.
- **R-SYNC-02** Core wins conflicts. Decision D-04.5.
- **R-SYNC-03** Rejected input retained as private editable draft. Decision D-04.6.
- **R-SYNC-04** Stamp real `CodeOperateur`, never `-1` or a client-supplied author. Documented.
- **R-SYNC-05** Security change propagation target 5–10 seconds online. Decision D-02.10.

## R-ISO Isolation

- **R-ISO-01** Customer isolation on every clinical and security table. Documented; verified as current query-level `CustomerId` filtering.
- **R-ISO-02** Two customers may share Core numeric ids; routing uses `CustomerId`. Documented.
