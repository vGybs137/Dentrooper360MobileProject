using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using Microsoft.Data.SqlClient;

namespace Dentrooper360SyncService.Wizard;

internal enum CoreSqlTestFailure
{
    None,
    ServerUnreachable,
    DatabaseUnavailable,
    InvalidCredentials,
    CertificateNotTrusted,
}

internal readonly record struct CoreSqlResult(bool Succeeded, string Message, CoreSqlTestFailure Failure = CoreSqlTestFailure.None)
{
    public static CoreSqlResult Ok() => new(true, "");

    public static CoreSqlResult Fail(string message, CoreSqlTestFailure failure = CoreSqlTestFailure.None) => new(false, message, failure);
}

internal static class CoreSql
{
    public const string ConfigDirectory = @"C:\ProgramData\Dentrooper360\SyncService";
    public const string LogDirectory = @"C:\ProgramData\Dentrooper360\SyncService\Installer\Logs";
    public const string WindowsServiceName = "Dentrooper360SyncService";
    internal const string WindowsServiceAccount = @"NT SERVICE\Dentrooper360SyncService";

    public static CoreSqlResult TestProvisioningConnection(SetupRequest request)
    {
        try
        {
            using var connection = new SqlConnection(ProvisioningConnectionString(request));
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT DB_NAME()";
            var name = command.ExecuteScalar() as string;
            if (!string.Equals(name, request.DatabaseName, StringComparison.OrdinalIgnoreCase))
            {
                return CoreSqlResult.Fail(
                    "The database was found, but the provisioning login could not use it.",
                    CoreSqlTestFailure.DatabaseUnavailable);
            }

            return CoreSqlResult.Ok();
        }
        catch (SqlException ex)
        {
            return Classify(ex);
        }
    }

    public static CoreSqlResult Provision(SetupRequest request) => Provision(request, retainExistingLogin: false);

    public static CoreSqlResult Provision(SetupRequest request, bool retainExistingLogin)
    {
        var connection = TestProvisioningConnection(request);
        if (!connection.Succeeded)
        {
            return connection;
        }

        var package = SqlProcedurePackage.Load(Path.Combine(AppContext.BaseDirectory, "sql"));
        var packageReady = SqlProcedurePackageRules.RequireReady(package);
        if (!packageReady.Succeeded)
        {
            return packageReady;
        }

        var capability = ValidateProvisioningCapability(request, package.Procedures);
        if (!capability.Succeeded)
        {
            return capability;
        }

        var previousLogin = request.RuntimeSqlLogin;
        if (!retainExistingLogin && IsGeneratedSyncLogin(previousLogin))
        {
            if (!TryDropRuntimeLogin(request, previousLogin))
            {
                return CoreSqlResult.Fail("The previous generated SQL login for this setup could not be removed.");
            }

            request.ClearRuntimeSqlLogin();
            previousLogin = "";
        }

        var identity = CreateSyncIdentity();
        var createdLogin = false;
        var backup = retainExistingLogin ? RuntimeConfigStore.Capture() : (RuntimeConfigBackup?)null;
        try
        {
            CreateRuntimeLogin(request, identity.Login, identity.Password);
            createdLogin = true;
            CreateRuntimeUser(request, identity.Login);
            ExecuteScripts(request, package.Scripts);
            RequireCreatedProcedures(request, package.Procedures);
            GrantExecute(request, identity.Login, package.Procedures);

            var permissionError = VerifyRuntimeAccess(request, identity.Login, package.Procedures);
            if (permissionError is not null)
            {
                throw new InvalidOperationException(permissionError);
            }

            ProveRuntimeConnection(request, identity.Login, identity.Password);
            request.RuntimeSqlLogin = identity.Login;
            request.LoginCreatedThisRun = true;
            request.PreviousRuntimeSqlLogin = retainExistingLogin && IsGeneratedSyncLogin(previousLogin) && previousLogin != identity.Login
                ? previousLogin
                : "";
            request.SynchronizationProceduresApplied = true;
            RuntimeConfigStore.Save(request, identity.Password, package.SchemaVersion);
            return CoreSqlResult.Ok();
        }
        catch (SqlException ex)
        {
            var result = FailProvision(request, identity.Login, identity.Password, createdLogin, $"SQL provisioning failed ({ex.Number}). {SafeSqlMessage(ex, identity)}", retainExistingLogin ? previousLogin : null);
            if (backup is not null)
            {
                RuntimeConfigStore.Restore(backup.Value);
            }

            return result;
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException or UnauthorizedAccessException)
        {
            var result = FailProvision(request, identity.Login, identity.Password, createdLogin, ex.Message, retainExistingLogin ? previousLogin : null);
            if (backup is not null)
            {
                RuntimeConfigStore.Restore(backup.Value);
            }

            return result;
        }
    }

    private static CoreSqlResult FailProvision(SetupRequest request, string runtimeLogin, string runtimePassword, bool createdLogin, string message, string? restoreLogin = null)
    {
        if (createdLogin && !TryDropRuntimeLogin(request, runtimeLogin))
        {
            message += " The generated SQL login could not be removed.";
        }

        request.LoginCreatedThisRun = false;
        if (restoreLogin is null)
        {
            request.ClearRuntimeSqlLogin();
        }
        else
        {
            request.RuntimeSqlLogin = restoreLogin;
        }

        if (message.Contains(runtimePassword, StringComparison.Ordinal) || message.Contains(runtimeLogin, StringComparison.Ordinal))
        {
            message = "SQL provisioning failed. The error text was omitted because it may contain a secret.";
        }

        return CoreSqlResult.Fail(message);
    }

    private static CoreSqlResult Classify(SqlException ex)
    {
        return ex.Number switch
        {
            18456 => CoreSqlResult.Fail(
                "The provisioning credentials were rejected.",
                CoreSqlTestFailure.InvalidCredentials),
            4060 or 911 or 5120 => CoreSqlResult.Fail(
                "The database does not exist or the provisioning login cannot access it.",
                CoreSqlTestFailure.DatabaseUnavailable),
            -2 or -1 or 2 or 53 or 40 or 258 or 10060 or 11001 => CoreSqlResult.Fail(
                "The SQL Server could not be reached.",
                CoreSqlTestFailure.ServerUnreachable),
            _ when SqlTransportSecurity.IsUntrustedCertificate(ex.Message) => CoreSqlResult.Fail(
                SqlTransportSecurity.CertificateMessage,
                CoreSqlTestFailure.CertificateNotTrusted),
            _ when ex.Message.Contains("network-related", StringComparison.OrdinalIgnoreCase)
                || ex.Message.Contains("server was not found", StringComparison.OrdinalIgnoreCase) => CoreSqlResult.Fail(
                    "The SQL Server could not be reached.",
                    CoreSqlTestFailure.ServerUnreachable),
            _ => CoreSqlResult.Fail($"The Core database connection failed ({ex.Number})."),
        };
    }

    private static string ProvisioningConnectionString(SetupRequest request)
    {
        var builder = new SqlConnectionStringBuilder
        {
            DataSource = request.SqlServer,
            InitialCatalog = request.DatabaseName,
            ConnectTimeout = 15,
        };

        builder.UserID = request.ProvisioningUser;
        builder.Password = request.ProvisioningPassword;
        SqlTransportSecurity.Apply(builder);
        return builder.ConnectionString;
    }

    private static string RuntimeConnectionString(SetupRequest request, string runtimeLogin, string runtimePassword)
    {
        var builder = new SqlConnectionStringBuilder
        {
            DataSource = request.SqlServer,
            InitialCatalog = request.DatabaseName,
            UserID = runtimeLogin,
            Password = runtimePassword,
            ConnectTimeout = 15,
        };
        SqlTransportSecurity.Apply(builder);
        return builder.ConnectionString;
    }

    private static SyncSqlIdentity CreateSyncIdentity()
    {
        var guid = Guid.NewGuid().ToString("D");
        return new SyncSqlIdentity("sync_" + guid, guid);
    }

    private static void CreateRuntimeLogin(SetupRequest request, string runtimeLogin, string runtimePassword)
    {
        using var connection = OpenMaster(request);
        using var exists = connection.CreateCommand();
        exists.CommandText = "SELECT 1 FROM sys.server_principals WHERE name = @name";
        exists.Parameters.AddWithValue("@name", runtimeLogin);
        if (exists.ExecuteScalar() is not null)
        {
            throw new InvalidOperationException("The generated SQL login already exists.");
        }

        using var create = connection.CreateCommand();
        create.CommandText = $"CREATE LOGIN {Bracket(runtimeLogin)} WITH PASSWORD = N'{EscapeLiteral(runtimePassword)}', CHECK_POLICY = ON, CHECK_EXPIRATION = OFF";
        create.ExecuteNonQuery();
    }

    private static void CreateRuntimeUser(SetupRequest request, string runtimeLogin)
    {
        using var connection = new SqlConnection(ProvisioningConnectionString(request));
        connection.Open();
        using var command = connection.CreateCommand();
        command.CommandText = $"CREATE USER {Bracket(runtimeLogin)} FOR LOGIN {Bracket(runtimeLogin)}";
        command.ExecuteNonQuery();
    }

    private static void ExecuteScripts(SetupRequest request, IReadOnlyList<string> scripts)
    {
        if (scripts.Count == 0)
        {
            return;
        }

        using var connection = new SqlConnection(ProvisioningConnectionString(request));
        connection.Open();
        foreach (var script in scripts)
        {
            foreach (var batch in SplitBatches(File.ReadAllText(script)))
            {
                using var command = connection.CreateCommand();
                command.CommandText = batch;
                command.ExecuteNonQuery();
            }
        }
    }

    private static CoreSqlResult ValidateProvisioningCapability(SetupRequest request, IReadOnlyList<string> procedures)
    {
        try
        {
            var permissions = ReadProvisioningPermissions(request, procedures);
            return ProvisioningCapabilityPolicy.IsSufficient(permissions)
                ? CoreSqlResult.Ok()
                : CoreSqlResult.Fail(ProvisioningCapabilityPolicy.InsufficientMessage);
        }
        catch (SqlException ex)
        {
            var classified = Classify(ex);
            if (classified.Failure is CoreSqlTestFailure.InvalidCredentials
                or CoreSqlTestFailure.ServerUnreachable
                or CoreSqlTestFailure.DatabaseUnavailable
                or CoreSqlTestFailure.CertificateNotTrusted)
            {
                return classified;
            }

            return CoreSqlResult.Fail(ProvisioningCapabilityPolicy.InsufficientMessage);
        }
    }

    private static ProvisioningPermissions ReadProvisioningPermissions(SetupRequest request, IReadOnlyList<string> procedures)
    {
        using var master = OpenMaster(request);
        using var loginPermission = master.CreateCommand();
        loginPermission.CommandText = "SELECT CASE WHEN HAS_PERMS_BY_NAME(NULL, NULL, 'ALTER ANY LOGIN') = 1 THEN 1 ELSE 0 END";
        var canAlterAnyLogin = (int)loginPermission.ExecuteScalar()! == 1;

        using var database = new SqlConnection(ProvisioningConnectionString(request));
        database.Open();
        using var databasePermissions = database.CreateCommand();
        databasePermissions.CommandText = """
            SELECT
                CASE WHEN HAS_PERMS_BY_NAME(DB_NAME(), 'DATABASE', 'ALTER ANY USER') = 1 THEN 1 ELSE 0 END,
                CASE WHEN HAS_PERMS_BY_NAME(DB_NAME(), 'DATABASE', 'CREATE PROCEDURE') = 1 THEN 1 ELSE 0 END,
                CASE WHEN HAS_PERMS_BY_NAME(N'dbo', 'SCHEMA', 'ALTER') = 1 THEN 1 ELSE 0 END,
                CASE WHEN HAS_PERMS_BY_NAME(DB_NAME(), 'DATABASE', 'CONTROL') = 1 THEN 1 ELSE 0 END
            """;
        using var reader = databasePermissions.ExecuteReader();
        reader.Read();
        var canAlterAnyUser = reader.GetInt32(0) == 1;
        var canCreateProcedure = reader.GetInt32(1) == 1;
        var canAlterDboSchema = reader.GetInt32(2) == 1;
        var canControlDatabase = reader.GetInt32(3) == 1;
        reader.Close();

        var withoutGrant = new List<string>();
        foreach (var procedure in procedures)
        {
            var (schema, name) = SplitProcedureName(procedure);
            using var grant = database.CreateCommand();
            grant.CommandText = """
                DECLARE @object nvarchar(300) = QUOTENAME(@schema) + N'.' + QUOTENAME(@name);
                DECLARE @id int = OBJECT_ID(@object, N'P');
                SELECT CASE
                    WHEN @id IS NULL THEN 1
                    WHEN HAS_PERMS_BY_NAME(@object, 'OBJECT', 'CONTROL') = 1 THEN 1
                    WHEN HAS_PERMS_BY_NAME(DB_NAME(), 'DATABASE', 'CONTROL') = 1 THEN 1
                    ELSE 0
                END
                """;
            grant.Parameters.AddWithValue("@schema", schema);
            grant.Parameters.AddWithValue("@name", name);
            if ((int)grant.ExecuteScalar()! == 0)
            {
                withoutGrant.Add(procedure);
            }
        }

        return new ProvisioningPermissions(true, canAlterAnyLogin, canAlterAnyUser, canCreateProcedure, canAlterDboSchema, canControlDatabase, withoutGrant);
    }

    private static void RequireCreatedProcedures(SetupRequest request, IReadOnlyList<string> procedures)
    {
        using var connection = new SqlConnection(ProvisioningConnectionString(request));
        connection.Open();
        foreach (var procedure in procedures)
        {
            var (schema, name) = SplitProcedureName(procedure);
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT CASE WHEN OBJECT_ID(QUOTENAME(@schema) + N'.' + QUOTENAME(@name), N'P') IS NULL THEN 0 ELSE 1 END";
            command.Parameters.AddWithValue("@schema", schema);
            command.Parameters.AddWithValue("@name", name);
            if ((int)command.ExecuteScalar()! == 0)
            {
                throw new InvalidOperationException($"{SqlProcedurePackageRules.NotCreatedMessage} Missing {schema}.{name}.");
            }
        }
    }

    private static void GrantExecute(SetupRequest request, string runtimeLogin, IReadOnlyList<string> procedures)
    {
        using var connection = new SqlConnection(ProvisioningConnectionString(request));
        connection.Open();
        foreach (var procedure in procedures)
        {
            var (schema, name) = SplitProcedureName(procedure);
            using var command = connection.CreateCommand();
            command.CommandText = $"GRANT EXECUTE ON OBJECT::{Bracket(schema)}.{Bracket(name)} TO {Bracket(runtimeLogin)}";
            command.ExecuteNonQuery();
        }
    }

    private static string? VerifyRuntimeAccess(SetupRequest request, string runtimeLogin, IReadOnlyList<string> procedures)
    {
        using (var master = OpenMaster(request))
        using (var command = master.CreateCommand())
        {
            command.CommandText = """
                SELECT
                    CASE WHEN EXISTS (
                        SELECT 1 FROM sys.server_principals
                        WHERE name = @login AND type_desc = N'SQL_LOGIN'
                    ) THEN 1 ELSE 0 END,
                    (
                        SELECT COUNT(*)
                        FROM sys.server_role_members membership
                        JOIN sys.server_principals memberPrincipal ON membership.member_principal_id = memberPrincipal.principal_id
                        WHERE memberPrincipal.name = @login
                    )
                """;
            command.Parameters.AddWithValue("@login", runtimeLogin);
            using var reader = command.ExecuteReader();
            reader.Read();
            if (reader.GetInt32(0) == 0)
            {
                return "The generated SQL login does not exist as a SQL Authentication login.";
            }

            if (reader.GetInt32(1) > 0)
            {
                return "The generated SQL login is a member of a server role.";
            }
        }

        using (var masterPermissions = OpenMaster(request))
        using (var command = masterPermissions.CreateCommand())
        {
            command.CommandText = """
                SELECT permission.permission_name
                FROM sys.server_permissions permission
                JOIN sys.server_principals grantee ON permission.grantee_principal_id = grantee.principal_id
                WHERE grantee.name = @login
                  AND permission.state IN ('G', 'W')
                """;
            command.Parameters.AddWithValue("@login", runtimeLogin);
            using var permissionReader = command.ExecuteReader();
            while (permissionReader.Read())
            {
                var problem = RuntimePrivilegePolicy.UnintendedServerPermission(permissionReader.GetString(0));
                if (problem is not null)
                {
                    return problem;
                }
            }
        }

        using var connection = new SqlConnection(ProvisioningConnectionString(request));
        connection.Open();
        using (var command = connection.CreateCommand())
        {
            command.CommandText = """
                SELECT
                    CASE WHEN EXISTS (
                        SELECT 1
                        FROM sys.database_principals dbUser
                        JOIN sys.server_principals serverLogin ON dbUser.sid = serverLogin.sid
                        WHERE dbUser.name = @login
                          AND serverLogin.name = @login
                          AND dbUser.type_desc = N'SQL_USER'
                    ) THEN 1 ELSE 0 END,
                    (
                        SELECT COUNT(*)
                        FROM sys.database_role_members membership
                        JOIN sys.database_principals memberPrincipal ON membership.member_principal_id = memberPrincipal.principal_id
                        WHERE memberPrincipal.name = @login
                    )
                """;
            command.Parameters.AddWithValue("@login", runtimeLogin);
            using var reader = command.ExecuteReader();
            reader.Read();
            if (reader.GetInt32(0) == 0)
            {
                return "The generated database user does not exist or is not mapped to the generated login.";
            }

            if (reader.GetInt32(1) > 0)
            {
                return "The generated database user is a member of a database role.";
            }
        }

        using (var grants = connection.CreateCommand())
        {
            grants.CommandText = """
                SELECT
                    permission.class_desc,
                    permission.permission_name,
                    ISNULL(schemaName.name, N''),
                    ISNULL(targetObject.name, N''),
                    ISNULL(targetObject.type, N'')
                FROM sys.database_permissions permission
                JOIN sys.database_principals grantee ON permission.grantee_principal_id = grantee.principal_id
                LEFT JOIN sys.objects targetObject ON permission.major_id = targetObject.object_id
                    AND permission.class_desc = N'OBJECT_OR_COLUMN'
                LEFT JOIN sys.schemas schemaName ON targetObject.schema_id = schemaName.schema_id
                WHERE grantee.name = @login
                  AND permission.state IN ('G', 'W')
                """;
            grants.Parameters.AddWithValue("@login", runtimeLogin);
            using var grantReader = grants.ExecuteReader();
            while (grantReader.Read())
            {
                var grant = new DatabaseGrant(
                    grantReader.GetString(0),
                    grantReader.GetString(1),
                    grantReader.GetString(2),
                    grantReader.GetString(3),
                    grantReader.GetString(4));
                var problem = RuntimePrivilegePolicy.UnintendedDatabaseGrant(grant, procedures);
                if (problem is not null)
                {
                    return problem;
                }
            }
        }

        foreach (var procedure in procedures)
        {
            var (schema, name) = SplitProcedureName(procedure);
            using var grantCheck = connection.CreateCommand();
            grantCheck.CommandText = """
                SELECT COUNT(*)
                FROM sys.database_permissions permission
                JOIN sys.database_principals grantee ON permission.grantee_principal_id = grantee.principal_id
                JOIN sys.objects targetObject ON permission.major_id = targetObject.object_id
                JOIN sys.schemas schemaName ON targetObject.schema_id = schemaName.schema_id
                WHERE grantee.name = @login
                  AND targetObject.type = 'P'
                  AND schemaName.name = @schema
                  AND targetObject.name = @name
                  AND permission.permission_name = N'EXECUTE'
                  AND permission.state IN ('G', 'W')
                """;
            grantCheck.Parameters.AddWithValue("@login", runtimeLogin);
            grantCheck.Parameters.AddWithValue("@schema", schema);
            grantCheck.Parameters.AddWithValue("@name", name);
            var count = (int)grantCheck.ExecuteScalar()!;
            if (count == 0)
            {
                return $"The generated SQL login is missing EXECUTE on {schema}.{name}.";
            }
        }

        return null;
    }

    public static CoreSqlResult RevalidateInstalledRuntime(SetupRequest request)
    {
        if (!IsGeneratedSyncLogin(request.RuntimeSqlLogin))
        {
            return CoreSqlResult.Fail("The runtime SQL login was not created by this installation.");
        }

        string runtimePassword;
        try
        {
            runtimePassword = RuntimeConfigStore.ReadRuntimePassword();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or CryptographicException)
        {
            return CoreSqlResult.Fail("The stored runtime SQL secret could not be read.");
        }

        var package = SqlProcedurePackage.Load(Path.Combine(AppContext.BaseDirectory, "sql"));
        var packageReady = SqlProcedurePackageRules.RequireReady(package);
        if (!packageReady.Succeeded)
        {
            return CoreSqlResult.Fail(InstallationText.WithoutSecrets(packageReady.Message, request.RuntimeSqlLogin, runtimePassword));
        }

        var procedures = package.Procedures;
        try
        {
            var permissionError = VerifyRuntimeAccess(request, request.RuntimeSqlLogin, procedures);
            if (permissionError is not null)
            {
                return CoreSqlResult.Fail(InstallationText.WithoutSecrets(permissionError, request.RuntimeSqlLogin, runtimePassword));
            }

            ProveRuntimeConnection(request, request.RuntimeSqlLogin, runtimePassword);
            return CoreSqlResult.Ok();
        }
        catch (SqlException)
        {
            return CoreSqlResult.Fail("The runtime SQL login could not connect or its permissions could not be checked.");
        }
    }

    public static SqlRollbackResult RollbackGeneratedLogin(SetupRequest request)
    {
        if (!request.LoginCreatedThisRun)
        {
            return new SqlRollbackResult(true, true);
        }

        var loginRemoved = true;
        if (IsGeneratedSyncLogin(request.RuntimeSqlLogin))
        {
            loginRemoved = TryDropRuntimeLogin(request, request.RuntimeSqlLogin);
        }

        if (!loginRemoved)
        {
            return new SqlRollbackResult(false, false);
        }

        request.LoginCreatedThisRun = false;
        var keepStoredConfig = IsGeneratedSyncLogin(request.PreviousRuntimeSqlLogin);
        request.RuntimeSqlLogin = request.PreviousRuntimeSqlLogin;
        request.PreviousRuntimeSqlLogin = "";
        if (keepStoredConfig || !request.RuntimeConfigWritten)
        {
            return new SqlRollbackResult(true, true);
        }

        var deleted = RuntimeConfigStore.DeleteRuntimeFiles();
        if (deleted)
        {
            request.RuntimeConfigWritten = false;
        }

        return new SqlRollbackResult(true, deleted);
    }

    public static bool DropPreviousGeneratedLogin(SetupRequest request)
    {
        if (!IsGeneratedSyncLogin(request.PreviousRuntimeSqlLogin))
        {
            return true;
        }

        var dropped = TryDropRuntimeLogin(request, request.PreviousRuntimeSqlLogin);
        if (dropped)
        {
            request.PreviousRuntimeSqlLogin = "";
        }

        return dropped;
    }

    public static bool DropStoredGeneratedLogin(SetupRequest request)
    {
        if (!IsGeneratedSyncLogin(request.RuntimeSqlLogin))
        {
            return false;
        }

        return TryDropRuntimeLogin(request, request.RuntimeSqlLogin);
    }

    public static CoreSqlResult ProveStoredRuntimeConnection(SetupRequest request)
    {
        if (!IsGeneratedSyncLogin(request.RuntimeSqlLogin))
        {
            return CoreSqlResult.Fail("The stored runtime SQL login could not be verified. Reconfigure the Core database.");
        }

        try
        {
            var runtimePassword = RuntimeConfigStore.ReadRuntimePassword();
            using var connection = new SqlConnection(RuntimeConnectionString(request, request.RuntimeSqlLogin, runtimePassword));
            connection.Open();
            using var command = connection.CreateCommand();
            command.CommandText = "SELECT DB_NAME()";
            var name = command.ExecuteScalar() as string;
            if (!string.Equals(name, request.DatabaseName, StringComparison.OrdinalIgnoreCase))
            {
                return CoreSqlResult.Fail("The stored runtime SQL login could not open the configured database. Reconfigure the Core database.");
            }

            return CoreSqlResult.Ok();
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or CryptographicException or SqlException)
        {
            return CoreSqlResult.Fail("The stored runtime SQL login could not connect. Reconfigure the Core database. The existing runtime secret was left in place.");
        }
    }

    private static void ProveRuntimeConnection(SetupRequest request, string runtimeLogin, string runtimePassword)
    {
        using var connection = new SqlConnection(RuntimeConnectionString(request, runtimeLogin, runtimePassword));
        connection.Open();
    }

    private static bool TryDropRuntimeLogin(SetupRequest request, string runtimeLogin)
    {
        if (!IsGeneratedSyncLogin(runtimeLogin))
        {
            return false;
        }

        try
        {
            using var database = new SqlConnection(ProvisioningConnectionString(request));
            database.Open();
            using var dropUser = database.CreateCommand();
            dropUser.CommandText = $"""
                IF EXISTS (SELECT 1 FROM sys.database_principals WHERE name = @name)
                    DROP USER {Bracket(runtimeLogin)};
                """;
            dropUser.Parameters.AddWithValue("@name", runtimeLogin);
            dropUser.ExecuteNonQuery();

            using var master = OpenMaster(request);
            using var dropLogin = master.CreateCommand();
            dropLogin.CommandText = $"""
                IF EXISTS (SELECT 1 FROM sys.server_principals WHERE name = @name)
                    DROP LOGIN {Bracket(runtimeLogin)};
                """;
            dropLogin.Parameters.AddWithValue("@name", runtimeLogin);
            dropLogin.ExecuteNonQuery();
            return true;
        }
        catch (SqlException)
        {
            return false;
        }
    }

    private static bool IsGeneratedSyncLogin(string login)
    {
        const string prefix = "sync_";
        return login.StartsWith(prefix, StringComparison.Ordinal)
            && Guid.TryParseExact(login[prefix.Length..], "D", out _);
    }

    private static SqlConnection OpenMaster(SetupRequest request)
    {
        var builder = new SqlConnectionStringBuilder(ProvisioningConnectionString(request))
        {
            InitialCatalog = "master",
        };
        var connection = new SqlConnection(builder.ConnectionString);
        connection.Open();
        return connection;
    }

    private static IEnumerable<string> SplitBatches(string script)
    {
        var batch = new StringBuilder();
        using var reader = new StringReader(script);
        while (reader.ReadLine() is { } line)
        {
            if (line.Trim().Equals("GO", StringComparison.OrdinalIgnoreCase))
            {
                if (batch.Length > 0)
                {
                    yield return batch.ToString();
                    batch.Clear();
                }

                continue;
            }

            batch.AppendLine(line);
        }

        if (batch.Length > 0)
        {
            yield return batch.ToString();
        }
    }

    private static (string Schema, string Name) SplitProcedureName(string procedure)
    {
        var parts = procedure.Split('.', 2, StringSplitOptions.TrimEntries | StringSplitOptions.RemoveEmptyEntries);
        return parts.Length == 2 ? (parts[0], parts[1]) : ("dbo", parts[0]);
    }

    private static string Bracket(string identifier) => "[" + identifier.Replace("]", "]]", StringComparison.Ordinal) + "]";

    private static string EscapeLiteral(string value) => value.Replace("'", "''", StringComparison.Ordinal);

    private static string SafeSqlMessage(SqlException ex, SyncSqlIdentity identity)
    {
        var message = ex.Message;
        if (message.Contains(identity.Password, StringComparison.Ordinal)
            || message.Contains(identity.Login, StringComparison.Ordinal)
            || message.Contains("Password", StringComparison.OrdinalIgnoreCase))
        {
            return "The SQL error text was omitted because it may contain a secret.";
        }

        return message;
    }
}

internal readonly record struct SyncSqlIdentity(string Login, string Password);

internal readonly record struct SqlRollbackResult(bool LoginRemoved, bool LocalSecretRemoved);

internal readonly record struct RuntimeConfigBackup(byte[]? Config, byte[]? Secret);

internal enum SqlPackageState
{
    NotSupplied,
    Ready,
    Invalid,
}

internal sealed class SqlProcedurePackage
{
    private SqlProcedurePackage(SqlPackageState state, string error, int schemaVersion, IReadOnlyList<string> procedures, IReadOnlyList<string> scripts)
    {
        State = state;
        Error = error;
        SchemaVersion = schemaVersion;
        Procedures = procedures;
        Scripts = scripts;
    }

    public SqlPackageState State { get; }

    public string Error { get; }

    public int SchemaVersion { get; }

    public IReadOnlyList<string> Procedures { get; }

    public IReadOnlyList<string> Scripts { get; }

    public static SqlProcedurePackage Load(string directory)
    {
        var versionPath = Path.Combine(directory, "version.txt");
        var proceduresPath = Path.Combine(directory, "procedures.txt");
        var versionExists = File.Exists(versionPath);
        var proceduresExist = File.Exists(proceduresPath);
        if (!versionExists && !proceduresExist)
        {
            return new SqlProcedurePackage(SqlPackageState.NotSupplied, SqlProcedurePackageRules.MissingMessage, 0, [], []);
        }

        if (!versionExists || !proceduresExist)
        {
            return new SqlProcedurePackage(
                SqlPackageState.Invalid,
                "The SQL procedure package is incomplete. version.txt and procedures.txt must both be present.",
                0,
                [],
                []);
        }

        if (!int.TryParse(File.ReadAllText(versionPath).Trim(), out var version))
        {
            return new SqlProcedurePackage(SqlPackageState.Invalid, "The SQL procedure package version is not a whole number.", 0, [], []);
        }

        var procedures = File.ReadAllLines(proceduresPath)
            .Select(line => line.Trim())
            .Where(line => line.Length > 0 && !line.StartsWith('#'))
            .ToArray();
        if (procedures.Length == 0)
        {
            return new SqlProcedurePackage(SqlPackageState.Invalid, "The SQL procedure package does not list any procedures.", 0, [], []);
        }

        if (procedures.Any(procedure => !SqlProcedureName.IsValid(procedure)))
        {
            return new SqlProcedurePackage(SqlPackageState.Invalid, SqlProcedurePackageRules.InvalidNameMessage, 0, [], []);
        }

        var scripts = Directory.Exists(directory)
            ? Directory.GetFiles(directory, "*.sql").Order(StringComparer.OrdinalIgnoreCase).ToArray()
            : [];
        if (scripts.Length == 0)
        {
            return new SqlProcedurePackage(SqlPackageState.Invalid, SqlProcedurePackageRules.ScriptsMissingMessage, 0, [], []);
        }

        return new SqlProcedurePackage(SqlPackageState.Ready, "", version, procedures, scripts);
    }
}

internal static class RuntimeConfigStore
{
    public static void Save(SetupRequest request, string runtimePassword, int schemaVersion)
    {
        Directory.CreateDirectory(CoreSql.ConfigDirectory);
        Directory.CreateDirectory(CoreSql.LogDirectory);
        var configPath = Path.Combine(CoreSql.ConfigDirectory, "service-config.json");
        var secretPath = Path.Combine(CoreSql.ConfigDirectory, "runtime-sql-secret.bin");
        var config = JsonSerializer.Serialize(new
        {
            deploymentMode = request.DeploymentMode == DeploymentMode.Cloud ? "Cloud" : "OnPremise",
            server = request.SqlServer,
            database = request.DatabaseName,
            runtimeSqlLogin = request.RuntimeSqlLogin,
            provisioningSchemaVersion = schemaVersion,
        });
        File.WriteAllText(configPath, config);
        var protectedPassword = ProtectedData.Protect(Encoding.UTF8.GetBytes(runtimePassword), null, DataProtectionScope.LocalMachine);
        File.WriteAllBytes(secretPath, protectedPassword);
        request.RuntimeConfigWritten = true;
        Protect(CoreSql.ConfigDirectory, isDirectory: true);
        Protect(configPath, isDirectory: false);
        Protect(secretPath, isDirectory: false);
        Protect(CoreSql.LogDirectory, isDirectory: true);
    }

    public static string ReadRuntimePassword()
    {
        var secretPath = Path.Combine(CoreSql.ConfigDirectory, "runtime-sql-secret.bin");
        var protectedPassword = File.ReadAllBytes(secretPath);
        var password = ProtectedData.Unprotect(protectedPassword, null, DataProtectionScope.LocalMachine);
        return Encoding.UTF8.GetString(password);
    }

    public static void EnsureServiceAccess()
    {
        try
        {
            if (!Directory.Exists(CoreSql.ConfigDirectory))
            {
                return;
            }

            Directory.CreateDirectory(CoreSql.LogDirectory);
            Protect(CoreSql.ConfigDirectory, isDirectory: true);
            ProtectIfExists(Path.Combine(CoreSql.ConfigDirectory, "service-config.json"), isDirectory: false);
            ProtectIfExists(Path.Combine(CoreSql.ConfigDirectory, "runtime-sql-secret.bin"), isDirectory: false);
            Protect(Path.Combine(CoreSql.ConfigDirectory, "Installer"), isDirectory: true);
            Protect(CoreSql.LogDirectory, isDirectory: true);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or System.Security.SecurityException)
        {
        }
    }

    public static bool DeleteRuntimeFiles()
    {
        try
        {
            DeleteIfExists(Path.Combine(CoreSql.ConfigDirectory, "service-config.json"));
            DeleteIfExists(Path.Combine(CoreSql.ConfigDirectory, "runtime-sql-secret.bin"));
            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    public static RuntimeConfigBackup Capture()
    {
        return new RuntimeConfigBackup(ReadIfExists(ConfigPath()), ReadIfExists(SecretPath()));
    }

    public static void Restore(RuntimeConfigBackup backup)
    {
        Directory.CreateDirectory(CoreSql.ConfigDirectory);
        WriteOrDelete(ConfigPath(), backup.Config);
        WriteOrDelete(SecretPath(), backup.Secret);
        EnsureServiceAccess();
    }

    public static bool DeleteInstallerLogs()
    {
        try
        {
            if (!Directory.Exists(CoreSql.LogDirectory))
            {
                return true;
            }

            foreach (var file in Directory.GetFiles(CoreSql.LogDirectory))
            {
                try
                {
                    File.Delete(file);
                }
                catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
                {
                }
            }

            return true;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            return false;
        }
    }

    private static string ConfigPath() => Path.Combine(CoreSql.ConfigDirectory, "service-config.json");

    private static string SecretPath() => Path.Combine(CoreSql.ConfigDirectory, "runtime-sql-secret.bin");

    private static byte[]? ReadIfExists(string path) => File.Exists(path) ? File.ReadAllBytes(path) : null;

    private static void WriteOrDelete(string path, byte[]? content)
    {
        if (content is null)
        {
            DeleteIfExists(path);
            return;
        }

        File.WriteAllBytes(path, content);
    }

    internal static void ApplyAccess(string path, bool isDirectory) => Protect(path, isDirectory);

    private static void ProtectIfExists(string path, bool isDirectory)
    {
        if (isDirectory ? Directory.Exists(path) : File.Exists(path))
        {
            Protect(path, isDirectory);
        }
    }

    private static void DeleteIfExists(string path)
    {
        if (File.Exists(path))
        {
            File.Delete(path);
        }
    }

    private static void Protect(string path, bool isDirectory)
    {
        var security = new DirectorySecurity();
        security.SetAccessRuleProtection(true, false);
        var inherit = isDirectory
            ? InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit
            : InheritanceFlags.None;
        void Allow(IdentityReference identity, FileSystemRights rights)
        {
            security.AddAccessRule(new FileSystemAccessRule(identity, rights, inherit, PropagationFlags.None, AccessControlType.Allow));
        }

        Allow(new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null), FileSystemRights.FullControl);
        Allow(new SecurityIdentifier(WellKnownSidType.LocalSystemSid, null), FileSystemRights.FullControl);
        Allow(ServiceAccountSid.ForServiceName(CoreSql.WindowsServiceName), FileSystemRights.ReadAndExecute);

        if (isDirectory)
        {
            new DirectoryInfo(path).SetAccessControl(security);
            return;
        }

        var fileSecurity = new FileSecurity();
        fileSecurity.SetAccessRuleProtection(true, false);
        foreach (FileSystemAccessRule rule in security.GetAccessRules(true, true, typeof(SecurityIdentifier)))
        {
            fileSecurity.AddAccessRule(new FileSystemAccessRule(rule.IdentityReference, rule.FileSystemRights, AccessControlType.Allow));
        }

        new FileInfo(path).SetAccessControl(fileSecurity);
    }
}
