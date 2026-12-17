using System.Data.Odbc;
using System.Globalization;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using Microsoft.Data.SqlClient;

namespace Dentrooper360SyncService.Wizard.Provisioning.Permissions;

internal readonly record struct DatabaseGrant(string ClassName, string PermissionName, string SchemaName, string ObjectName, string ObjectType);
