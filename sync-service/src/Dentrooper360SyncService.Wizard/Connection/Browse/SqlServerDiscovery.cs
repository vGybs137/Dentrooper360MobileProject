using System.Data.Odbc;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Dentrooper360SyncService.Wizard.Connection.Browse;

internal sealed class SqlServerDiscovery : ISqlServerDiscovery
{
    public IReadOnlyList<string> Discover()
    {
        var names = new List<string>();
        names.AddRange(SqlServerListParser.FromLocalInstances(ReadLocalInstanceNames(), Environment.MachineName));
        names.AddRange(SqlServerListParser.FromBrowseConnect(TryBrowseConnect()));
        return names.Distinct(StringComparer.OrdinalIgnoreCase).ToArray();
    }

    private static IEnumerable<string> ReadLocalInstanceNames()
    {
        foreach (var path in new[]
        {
            @"SOFTWARE\Microsoft\Microsoft SQL Server\Instance Names\SQL",
            @"SOFTWARE\WOW6432Node\Microsoft\Microsoft SQL Server\Instance Names\SQL",
        })
        {
            using var key = Registry.LocalMachine.OpenSubKey(path);
            if (key is null)
            {
                continue;
            }

            foreach (var name in key.GetValueNames())
            {
                yield return name;
            }
        }
    }

    private static string TryBrowseConnect()
    {
        if (!OdbcDriver18.IsInstalled())
        {
            return "";
        }

        try
        {
            return OdbcServerBrowse.BrowseServers();
        }
        catch (Exception)
        {
            return "";
        }
    }
}
