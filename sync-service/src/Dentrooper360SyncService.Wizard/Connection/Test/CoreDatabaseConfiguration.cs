using System.Data.Odbc;
using System.Text.RegularExpressions;
using Microsoft.Win32;

namespace Dentrooper360SyncService.Wizard.Connection.Test;

internal readonly record struct CoreDatabaseConfiguration(string Server, string Database, string Username, string Password);
