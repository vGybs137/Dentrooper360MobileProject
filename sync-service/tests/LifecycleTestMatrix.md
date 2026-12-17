# Installer lifecycle test matrix

Automated tests live in `tests/Dentrooper360SyncService.Wizard.Tests`, relative to the `sync-service` directory. Run the commands below from `sync-service`. The procedure package path is also relative to `sync-service`.

- `LifecyclePolicyTests` and `InstallerFileLogTests` are the only classes marked `[Trait("Category", "Unit")]`. `--filter Category=Unit` selects those two classes and no others.
- The other Wizard test classes have no Category trait. They decide install, upgrade, repair, reconfigure, uninstall, silent, package, and connection behavior in process, without Windows setup or SQL Server. `--filter Category=Unit` does not run them.
- `--filter "Category!=Integration"` runs the uncategorized classes together with the Unit-trait classes and excludes `LifecycleIntegrationTests`.
- `LifecycleIntegrationTests` is marked `[Trait("Category", "Integration")]`. It calls Wizard provisioning (`CoreSql.Provision`) on this computer: DPAPI, file ACLs, and a SQL connection attempt. It can write under `C:\ProgramData\Dentrooper360` when no runtime secret exists. It does not install the Windows service. `--filter Category=Integration` selects that class. The command with no filter runs every Wizard test, including that class.
- Manual tests need an elevated clean virtual machine, a SQL Server certificate trusted by that machine, and the real procedure package in `src/Dentrooper360SyncService.Wizard/sql` (`version.txt`, `procedures.txt`, and the procedure scripts).

```text
dotnet test tests/Dentrooper360SyncService.Wizard.Tests/Dentrooper360SyncService.Wizard.Tests.csproj -c Release --filter Category=Unit
dotnet test tests/Dentrooper360SyncService.Wizard.Tests/Dentrooper360SyncService.Wizard.Tests.csproj -c Release --filter "Category!=Integration"
dotnet test tests/Dentrooper360SyncService.Wizard.Tests/Dentrooper360SyncService.Wizard.Tests.csproj -c Release --filter Category=Integration
dotnet test tests/Dentrooper360SyncService.Wizard.Tests/Dentrooper360SyncService.Wizard.Tests.csproj -c Release
```

The product runtime login remains `sync_{guid}` with that GUID as its password. Do not print that login name in logs. The provisioning password is a different credential and must not be stored.

## Prerequisites for every manual scenario

- Windows x64, elevated `Dentrooper360SyncServiceSetup.exe`.
- ODBC Driver 18 for SQL Server installed.
- SQL Server reachable with encryption. Connections set `TrustServerCertificate`.
- A disposable database. The installer does not create or drop databases.
- A SQL login that can access `master`, create and drop logins, create a database user, create or alter the packaged procedures, and grant `EXECUTE`.
- `src/Dentrooper360SyncService.Wizard/sql` contains the real procedure package. A missing package is a failed install.
- No previous `Dentrooper360SyncService` registration, and no existing `C:\ProgramData\Dentrooper360\SyncService` config, unless the scenario says otherwise.

## Manual scenarios

| Scenario | Steps | Expected result |
| --- | --- | --- |
| Fresh install, On-Premise and Cloud | Run the bundle elevated. Use the same SQL server, database, and SQL Authentication provisioning account for each mode. | Exit 0. Service `Dentrooper360SyncService` is Automatic, delayed auto-start, account `NT SERVICE\Dentrooper360SyncService`. One `sync_{guid}` login and mapped user exist. Each packaged procedure exists and that user has `EXECUTE` only. `service-config.json` has no provisioning password. `runtime-sql-secret.bin` is DPAPI LocalMachine and readable by Administrators, SYSTEM, and the service SID. |
| Service startup | Start the service after a successful fresh install. | The service reaches Running. The installer log has no DPAPI, ACL, or configuration error. The service process image is under the install folder. |
| Upgrade, same procedure package version | Install the older build, then the newer build. Do not supply a provisioning password. | Server, database, and the same runtime login remain. The service returns to Running. No second `sync_{guid}` login is created. |
| Upgrade, higher package version | Increase `version.txt` and supply the provisioning password file. | A new `sync_{guid}` login is created and granted. The previous generated login is removed only after the new login is verified. The database is not dropped. |
| Upgrade, missing package | Upgrade when `src/Dentrooper360SyncService.Wizard/sql` is missing or invalid. | Setup exits non-zero and names the package error. The previous secret and login stay. |
| Repair, secret present | Delete the installed exe, then run repair. Do not supply SQL credentials. | The exe is restored. The runtime secret is unchanged. No new SQL login is created. The service runs. |
| Repair, secret missing | Delete `runtime-sql-secret.bin`, then repair. | Files may be restored. Setup exits non-zero and says reconfigure is required. It does not write an empty secret. |
| Reconfigure success | From maintenance, change the database and supply provisioning credentials. | The new login works. The previous generated login is removed after success. The new secret replaces the old one only after validation. |
| Reconfigure failure | Start reconfigure with a provisioning account that can connect but cannot create a procedure, or cancel after the new login is created. | The new login created by that attempt is dropped. The previous secret is restored. The installed service remains. |
| Invalid SQL credentials | Fresh install with a wrong provisioning password. | The connection test fails with a credential error. No `sync_{guid}` login, no service, and no ProgramData secret. |
| Insufficient provisioning rights | Use a SQL login that can open the database but cannot create logins or grant `EXECUTE`. | Setup says the login can connect but cannot provision. No runtime login is left behind. |
| Missing or invalid procedure package | Remove `version.txt`, `procedures.txt`, or the `.sql` scripts. | Setup fails before creating a login. |
| Procedure script failure | Use a package whose script does not create every listed procedure. | Setup fails. A login created during that attempt is dropped. ProgramData does not keep the new secret. |
| Service installation failure | Use an install folder that cannot be written, or stop the MSI after provisioning and before the service starts. | Setup exits non-zero. A login created by that run is dropped when the provisioning password is still in memory. An existing install's secret is not deleted. |
| Configuration write failure | Make `C:\ProgramData\Dentrooper360\SyncService` impossible to replace after a login is created. | Setup fails. The login created by that run is dropped. |
| Uninstall, keep the SQL login | Uninstall without `REMOVE_SQL_LOGIN`. | Service, program files, `service-config.json`, and `runtime-sql-secret.bin` are removed. The database and the `sync_{guid}` login remain. Installer logs remain unless `REMOVEINSTALLERLOGS=1`. |
| Uninstall, remove the SQL login | Uninstall with `REMOVE_SQL_LOGIN=1`, the provisioning user, and the password file. | Only that `sync_{guid}` login and its database user are dropped. The database remains. A missing or wrong password does not drop the login or the database. |
| Silent fresh install | `Dentrooper360SyncServiceSetup.exe /install /quiet /norestart` with `DEPLOYMENT_MODE`, `SQL_SERVER`, `SQL_DATABASE`, `SQL_PROVISIONING_USER`, and `SQL_PROVISIONING_PASSWORD_FILE`. Repeat for Cloud. | Same SQL result as the wizard. The password file is absolute, not readable by Everyone, Users, or Authenticated Users, and is deleted after it is read. The log contains the server and database and does not contain the password or `PWD=`. |
| Silent password on the command line | Pass a provisioning password as a command-line property. | Setup fails. The password is not accepted as `SQL_PROVISIONING_PASSWORD`. |
| Security boundary | As the runtime login, attempt `SELECT`, `INSERT`, `UPDATE`, and `DELETE` on a user table, and query server and database role membership. Repeat `EXECUTE` on a packaged procedure and on a procedure that was not granted. | Table changes and role membership fail. `EXECUTE` succeeds only for packaged procedures. An unelevated unrelated user cannot read `runtime-sql-secret.bin`. The service identity can. |

## Core push smoke checklist (throwaway Core DB)

Prerequisites: schema package v4 provisioned, Clinic API reachable, licensed tenant configured, Manager or scheduler able to trigger sync.

| Scenario | Steps | Expected result |
| --- | --- | --- |
| Outbox capture | Insert or update a Core `TB_Person` / `TB_Patient` / `TB_Appointments` / `TB_Location` / `TB_Provider` row outside sync. | A `TB_SyncPushOutbox` row appears with the matching API `TableName`, `Operation`, and `CoreId`, `Status = 0`. |
| Pull does not echo | Trigger sync so pull apply runs against Clinic changes for persons/patients/appointments. | Apply SPs succeed and **no** new outbox rows are written for those apply mutations (`sync.suppress_outbox`). |
| Push then ack | With pending outbox rows, run sync (pull may be empty). | Worker claims up to 250 rows, `POST api/sync/core/push` succeeds, `SP_AckPushOutbox` marks claimed rows `Status = 2`. |
| Mobile id allocation | Create a Core person/patient/appointment with `SourceID` NULL, enqueue via trigger, run push. | Claim SP assigns a GUID to `SourceID`, push payload includes that value as `mobile_id`, and Clinic stores it. |
| Push hard failure | Stop Clinic API or force auth failure during push after claim. | Sync run fails, outbox rows stay `Status = 1` (or reclaimable), and a later successful sync reclaims and pushes them. |
| Batch limit | Seed more than 250 pending outbox rows across tables. | One sync push body contains at most 250 changes; remaining rows stay pending for the next run. |
| Locations/providers stubs | Push claimed location/provider rows. | Request is accepted or soft-errors in `data.errors` until claim SPs are recreated with full Core column hydration. |
