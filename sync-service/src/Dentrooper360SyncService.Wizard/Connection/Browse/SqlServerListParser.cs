using System.Data.Odbc;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Dentrooper360SyncService.Wizard.Connection.Browse;

internal static class SqlServerListParser
{
    public static IReadOnlyList<string> FromBrowseConnect(string? browseResult)
    {
        if (string.IsNullOrWhiteSpace(browseResult))
        {
            return [];
        }

        var match = System.Text.RegularExpressions.Regex.Match(browseResult, @"Server=\{([^{}]*)\}", System.Text.RegularExpressions.RegexOptions.IgnoreCase);
        if (!match.Success)
        {
            return [];
        }

        return match.Groups[1].Value
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }

    public static IReadOnlyList<string> FromLocalInstances(IEnumerable<string> instanceNames, string machineName)
    {
        var names = new List<string>();
        foreach (var instanceName in instanceNames)
        {
            if (string.IsNullOrWhiteSpace(instanceName))
            {
                continue;
            }

            names.Add(instanceName.Equals("MSSQLSERVER", StringComparison.OrdinalIgnoreCase)
                ? machineName
                : machineName + "\\" + instanceName);
        }

        return names
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .ToArray();
    }
}
