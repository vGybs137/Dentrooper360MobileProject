using System.Data.Odbc;
using System.Runtime.InteropServices;
using Microsoft.Win32;

namespace Dentrooper360SyncService.Wizard.Connection.Browse;

internal static class OdbcServerBrowse
{
    private const short SqlHandleEnvironment = 1;
    private const short SqlHandleConnection = 2;
    private const int SqlAttributeOdbcVersion = 200;
    private const int SqlOdbcVersion3 = 3;
    private const short SqlNeedData = 99;
    private const short SqlNullTerminated = -3;

    public static string BrowseServers()
    {
        var environment = IntPtr.Zero;
        var connection = IntPtr.Zero;
        try
        {
            if (!SqlSucceeded(SQLAllocHandle(SqlHandleEnvironment, IntPtr.Zero, out environment)))
            {
                return "";
            }

            if (!SqlSucceeded(SQLSetEnvAttr(environment, SqlAttributeOdbcVersion, (IntPtr)SqlOdbcVersion3, 0)))
            {
                return "";
            }

            if (!SqlSucceeded(SQLAllocHandle(SqlHandleConnection, environment, out connection)))
            {
                return "";
            }

            var buffer = new char[8192];
            var inConnection = "DRIVER={" + OdbcDriver18.Name + "};";
            var result = SQLBrowseConnectW(connection, inConnection, SqlNullTerminated, buffer, (short)buffer.Length, out var length);
            if (result != SqlNeedData && !SqlSucceeded(result))
            {
                return "";
            }

            var count = length > 0 && length < buffer.Length ? length : Array.IndexOf(buffer, '\0');
            if (count < 0)
            {
                count = buffer.Length;
            }

            return new string(buffer, 0, count);
        }
        finally
        {
            if (connection != IntPtr.Zero)
            {
                SQLFreeHandle(SqlHandleConnection, connection);
            }

            if (environment != IntPtr.Zero)
            {
                SQLFreeHandle(SqlHandleEnvironment, environment);
            }
        }
    }

    private static bool SqlSucceeded(short result) => result is 0 or 1;

    [DllImport("odbc32.dll", CharSet = CharSet.Unicode)]
    private static extern short SQLAllocHandle(short handleType, IntPtr inputHandle, out IntPtr outputHandle);

    [DllImport("odbc32.dll")]
    private static extern short SQLSetEnvAttr(IntPtr environmentHandle, int attribute, IntPtr value, int stringLength);

    [DllImport("odbc32.dll", CharSet = CharSet.Unicode)]
    private static extern short SQLBrowseConnectW(
        IntPtr connectionHandle,
        string inConnectionString,
        short inStringLength,
        char[] outConnectionString,
        short bufferLength,
        out short outStringLength);

    [DllImport("odbc32.dll")]
    private static extern short SQLFreeHandle(short handleType, IntPtr handle);
}
