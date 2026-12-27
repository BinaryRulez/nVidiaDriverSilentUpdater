using System;
using System.Runtime.InteropServices;
using System.Security.Cryptography.X509Certificates;
using System.Text.RegularExpressions;

namespace nVidiaDriverSilentUpdater.Driver
{
    /// <summary>Checks that a file is intact and signed by NVIDIA, before it runs as administrator.</summary>
    internal static class Signature
    {
        public static bool IsFromNvidia(string path)
        {
            if (!IsTrusted(path)) return false;
            try
            {
                using (var certificate = X509Certificate.CreateFromSignedFile(path)) return IsNvidiaSubject(certificate.Subject);
            }
            catch (System.Security.Cryptography.CryptographicException) { return false; }
        }

        internal static bool IsNvidiaSubject(string subject) =>
            Regex.IsMatch(subject ?? "", @"(^|,\s*)O=""?NVIDIA Corporation""?\s*(,|$)", RegexOptions.IgnoreCase);

        /// <summary>Windows' own verification: valid signature, trusted chain, content unchanged.</summary>
        private static bool IsTrusted(string path)
        {
            var file = new FileInfo { Size = Marshal.SizeOf(typeof(FileInfo)), Path = path };
            IntPtr filePointer = Marshal.AllocHGlobal(file.Size);
            Marshal.StructureToPtr(file, filePointer, false);
            var data = new TrustData
            {
                Size = Marshal.SizeOf(typeof(TrustData)),
                UiChoice = 2,         // no window
                RevocationChecks = 0, // the chain is still verified; revocation servers may be unreachable
                UnionChoice = 1,      // a file
                File = filePointer,
                StateAction = 1,      // verify
            };
            var action = new Guid("00AAC56B-CD44-11d0-8CC2-00C04FC295EE"); // Authenticode
            try
            {
                int result = WinVerifyTrust(new IntPtr(-1), ref action, ref data);
                data.StateAction = 2; // close
                WinVerifyTrust(new IntPtr(-1), ref action, ref data);
                return result == 0;
            }
            finally
            {
                Marshal.DestroyStructure(filePointer, typeof(FileInfo));
                Marshal.FreeHGlobal(filePointer);
            }
        }

        [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
        private struct FileInfo
        {
            public int Size;
            [MarshalAs(UnmanagedType.LPWStr)] public string Path;
            public IntPtr Handle, KnownSubject;
        }

        [StructLayout(LayoutKind.Sequential)]
        private struct TrustData
        {
            public int Size;
            public IntPtr PolicyCallbackData, SipClientData;
            public int UiChoice, RevocationChecks, UnionChoice;
            public IntPtr File;
            public int StateAction;
            public IntPtr StateData, UrlReference;
            public int ProviderFlags, UiContext;
            public IntPtr SignatureSettings;
        }

        [DllImport("wintrust.dll", CharSet = CharSet.Unicode)]
        private static extern int WinVerifyTrust(IntPtr window, ref Guid action, ref TrustData data);
    }
}
