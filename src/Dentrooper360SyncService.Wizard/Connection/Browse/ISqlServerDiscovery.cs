using System.Data.Odbc;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Dentrooper360SyncService.Wizard.Connection;

internal interface ISqlServerDiscovery
{
    IReadOnlyList<string> Discover();
}
