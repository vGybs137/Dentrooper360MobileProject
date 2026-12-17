using System.Runtime.InteropServices;
using System.Security.AccessControl;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using Dentrooper360SyncService.Wizard;
using Microsoft.Win32.SafeHandles;
using Xunit;

namespace Dentrooper360SyncService.Wizard.Tests;

public sealed class RuntimeSecretAccessTests
{
    [Fact]
    public void Service_account_can_read_the_secret_and_other_identities_cannot()
    {
        var password = "runtime-" + Guid.NewGuid().ToString("D");
        var directory = Directory.CreateTempSubdirectory("d360-secret-");
        var secretPath = Path.Combine(directory.FullName, "runtime-sql-secret.bin");
        var protectedPassword = ProtectedData.Protect(Encoding.UTF8.GetBytes(password), null, DataProtectionScope.LocalMachine);
        File.WriteAllBytes(secretPath, protectedPassword);
        try
        {
            var decrypted = Encoding.UTF8.GetString(ProtectedData.Unprotect(protectedPassword, null, DataProtectionScope.LocalMachine));
            Assert.Equal(password, decrypted);

            RuntimeConfigStore.ApplyAccess(directory.FullName, isDirectory: true);
            RuntimeConfigStore.ApplyAccess(secretPath, isDirectory: false);

            var serviceSid = ServiceAccountSid.ForServiceName(CoreSql.WindowsServiceName);
            Assert.True(WindowsObjectAccess.IsGranted(secretPath, serviceSid, FileSystemRights.ReadData));
            Assert.False(WindowsObjectAccess.IsGranted(secretPath, new SecurityIdentifier(WellKnownSidType.BuiltinUsersSid, null), FileSystemRights.ReadData));
            Assert.False(WindowsObjectAccess.IsGranted(secretPath, new SecurityIdentifier(WellKnownSidType.AuthenticatedUserSid, null), FileSystemRights.ReadData));
            Assert.False(WindowsObjectAccess.IsGranted(secretPath, new SecurityIdentifier(WellKnownSidType.WorldSid, null), FileSystemRights.ReadData));
            Assert.False(WindowsObjectAccess.IsGranted(secretPath, new SecurityIdentifier(WellKnownSidType.BuiltinGuestsSid, null), FileSystemRights.ReadData));

            AssertReadableSecret(secretPath, password);
        }
        finally
        {
            GrantCurrentUser(directory.FullName, isDirectory: true);
            if (File.Exists(secretPath))
            {
                GrantCurrentUser(secretPath, isDirectory: false);
                File.Delete(secretPath);
            }

            directory.Delete(true);
        }
    }

    private static void GrantCurrentUser(string path, bool isDirectory)
    {
        var user = WindowsIdentity.GetCurrent().User ?? throw new InvalidOperationException("The current user has no SID.");
        var security = new DirectorySecurity();
        security.SetAccessRuleProtection(false, false);
        var inherit = isDirectory ? InheritanceFlags.ContainerInherit | InheritanceFlags.ObjectInherit : InheritanceFlags.None;
        security.AddAccessRule(new FileSystemAccessRule(user, FileSystemRights.FullControl, inherit, PropagationFlags.None, AccessControlType.Allow));
        if (isDirectory)
        {
            new DirectoryInfo(path).SetAccessControl(security);
            return;
        }

        var fileSecurity = new FileSecurity();
        fileSecurity.SetAccessRuleProtection(false, false);
        fileSecurity.AddAccessRule(new FileSystemAccessRule(user, FileSystemRights.FullControl, AccessControlType.Allow));
        new FileInfo(path).SetAccessControl(fileSecurity);
    }

    private static void AssertReadableSecret(string secretPath, string password)
    {
        var elevated = new WindowsPrincipal(WindowsIdentity.GetCurrent()).IsInRole(WindowsBuiltInRole.Administrator);
        if (elevated)
        {
            var fromDisk = Encoding.UTF8.GetString(ProtectedData.Unprotect(File.ReadAllBytes(secretPath), null, DataProtectionScope.LocalMachine));
            Assert.Equal(password, fromDisk);
        }

        Assert.Throws<UnauthorizedAccessException>(() =>
        {
            using var restricted = RestrictedToken.WithoutAdministrators();
            WindowsIdentity.RunImpersonated(restricted.AccessToken, () => File.ReadAllBytes(secretPath));
        });
    }

    private static class WindowsObjectAccess
    {
        // Virtual NT SERVICE\... SIDs are not mapped until the Windows service exists.
        // Skip group evaluation so Authz can check the DACL against the raw SID on CI.
        private const int AuthzSkipTokenGroups = 0x2;

        public static bool IsGranted(string path, SecurityIdentifier sid, FileSystemRights rights)
        {
            var descriptor = new FileInfo(path).GetAccessControl().GetSecurityDescriptorBinaryForm();
            var sidBytes = new byte[sid.BinaryLength];
            sid.GetBinaryForm(sidBytes, 0);
            if (!AuthzInitializeResourceManager(1, IntPtr.Zero, IntPtr.Zero, IntPtr.Zero, "Dentrooper360SyncService", out var manager))
            {
                throw new InvalidOperationException("AuthzInitializeResourceManager failed: " + Marshal.GetLastWin32Error());
            }

            try
            {
                if (!AuthzInitializeContextFromSid(AuthzSkipTokenGroups, sidBytes, manager, IntPtr.Zero, default, IntPtr.Zero, out var context))
                {
                    throw new InvalidOperationException("AuthzInitializeContextFromSid failed: " + Marshal.GetLastWin32Error());
                }

                try
                {
                    var granted = Marshal.AllocHGlobal(sizeof(int));
                    var error = Marshal.AllocHGlobal(sizeof(int));
                    try
                    {
                        Marshal.WriteInt32(granted, 0);
                        Marshal.WriteInt32(error, 0);
                        var request = new AuthzAccessRequest { DesiredAccess = (int)rights };
                        var reply = new AuthzAccessReply
                        {
                            ResultListLength = 1,
                            GrantedAccessMask = granted,
                            Error = error,
                        };
                        if (!AuthzAccessCheck(0, context, ref request, IntPtr.Zero, descriptor, IntPtr.Zero, 0, ref reply, IntPtr.Zero))
                        {
                            throw new InvalidOperationException("AuthzAccessCheck failed: " + Marshal.GetLastWin32Error());
                        }

                        return Marshal.ReadInt32(error) == 0 && (Marshal.ReadInt32(granted) & (int)rights) == (int)rights;
                    }
                    finally
                    {
                        Marshal.FreeHGlobal(granted);
                        Marshal.FreeHGlobal(error);
                    }
                }
                finally
                {
                    AuthzFreeContext(context);
                }
            }
            finally
            {
                AuthzFreeResourceManager(manager);
            }
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct AuthzAccessRequest
        {
            public int DesiredAccess;
            public IntPtr PrincipalSelfSid;
            public IntPtr ObjectTypeList;
            public int ObjectTypeListLength;
            public IntPtr OptionalArguments;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct AuthzAccessReply
        {
            public int ResultListLength;
            public IntPtr GrantedAccessMask;
            public IntPtr SaclEvaluationResults;
            public IntPtr Error;
        }

        [DllImport("authz.dll", SetLastError = true, CharSet = CharSet.Unicode)]
        private static extern bool AuthzInitializeResourceManager(int flags, IntPtr accessCheck, IntPtr computeGroups, IntPtr freeGroups, string name, out IntPtr manager);

        [DllImport("authz.dll", SetLastError = true)]
        private static extern bool AuthzInitializeContextFromSid(int flags, byte[] sid, IntPtr manager, IntPtr expiration, Luid identifier, IntPtr dynamicGroups, out IntPtr context);

        [DllImport("authz.dll", SetLastError = true)]
        private static extern bool AuthzAccessCheck(int flags, IntPtr context, ref AuthzAccessRequest request, IntPtr audit, byte[] securityDescriptor, IntPtr optionalDescriptors, int optionalDescriptorCount, ref AuthzAccessReply reply, IntPtr cache);

        [DllImport("authz.dll")]
        private static extern bool AuthzFreeContext(IntPtr context);

        [DllImport("authz.dll")]
        private static extern bool AuthzFreeResourceManager(IntPtr manager);

        [StructLayout(LayoutKind.Sequential)]
        private struct Luid
        {
            public uint LowPart;
            public int HighPart;
        }
    }

    private sealed class RestrictedToken : IDisposable
    {
        private RestrictedToken(IntPtr token)
        {
            Token = token;
            _identity = new WindowsIdentity(token);
        }

        private readonly WindowsIdentity _identity;
        private readonly IntPtr Token;

        public SafeAccessTokenHandle AccessToken => _identity.AccessToken;

        public static RestrictedToken WithoutAdministrators()
        {
            if (!OpenProcessToken(GetCurrentProcess(), 0x02000000, out var current))
            {
                throw new InvalidOperationException("OpenProcessToken failed: " + Marshal.GetLastWin32Error());
            }

            try
            {
                var administrators = new SecurityIdentifier(WellKnownSidType.BuiltinAdministratorsSid, null);
                var sidBytes = new byte[administrators.BinaryLength];
                administrators.GetBinaryForm(sidBytes, 0);
                var sid = Marshal.AllocHGlobal(sidBytes.Length);
                Marshal.Copy(sidBytes, 0, sid, sidBytes.Length);
                var disable = Marshal.AllocHGlobal(Marshal.SizeOf<SidAndAttributes>());
                try
                {
                    Marshal.StructureToPtr(new SidAndAttributes { Sid = sid, Attributes = 0 }, disable, false);
                    if (!CreateRestrictedToken(current, 0, 1, disable, 0, IntPtr.Zero, 0, IntPtr.Zero, out var restricted))
                    {
                        throw new InvalidOperationException("CreateRestrictedToken failed: " + Marshal.GetLastWin32Error());
                    }

                    return new RestrictedToken(restricted);
                }
                finally
                {
                    Marshal.FreeHGlobal(disable);
                    Marshal.FreeHGlobal(sid);
                }
            }
            finally
            {
                CloseHandle(current);
            }
        }

        public void Dispose()
        {
            _identity.Dispose();
            CloseHandle(Token);
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct SidAndAttributes
        {
            public IntPtr Sid;
            public int Attributes;
        }

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool OpenProcessToken(IntPtr process, uint access, out IntPtr token);

        [DllImport("advapi32.dll", SetLastError = true)]
        private static extern bool CreateRestrictedToken(IntPtr existing, uint flags, uint disableCount, IntPtr sidsToDisable, uint deletePrivilegeCount, IntPtr privilegesToDelete, uint restrictedCount, IntPtr sidsToRestrict, out IntPtr newToken);

        [DllImport("kernel32.dll")]
        private static extern IntPtr GetCurrentProcess();

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool CloseHandle(IntPtr handle);
    }
}
