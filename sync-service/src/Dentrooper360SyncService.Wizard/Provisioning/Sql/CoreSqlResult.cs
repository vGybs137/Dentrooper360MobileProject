using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.Json;
using Microsoft.Data.SqlClient;

namespace Dentrooper360SyncService.Wizard.Provisioning.Sql;

internal readonly record struct CoreSqlResult(bool Succeeded, string Message, CoreSqlTestFailure Failure = CoreSqlTestFailure.None)
{
    public static CoreSqlResult Ok() => new(true, "");

    public static CoreSqlResult Fail(string message, CoreSqlTestFailure failure = CoreSqlTestFailure.None) => new(false, message, failure);
}
