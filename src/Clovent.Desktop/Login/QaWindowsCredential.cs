#if DEBUG && CBOS_QA_DEBUG
using System.Runtime.InteropServices;

namespace Clovent.Desktop.Login;

internal static class QaWindowsCredential
{
    [StructLayout(LayoutKind.Sequential)]
    private struct Credential
    {
        public uint Flags, Type;
        public IntPtr Target, Comment;
        public System.Runtime.InteropServices.ComTypes.FILETIME LastWritten;
        public uint Size;
        public IntPtr Blob;
        public uint Persist, AttributeCount;
        public IntPtr Attributes, Alias, Username;
    }

    [DllImport("advapi32.dll", EntryPoint = "CredReadW", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern bool ReadNative(string target, uint type, uint flags, out IntPtr result);

    [DllImport("advapi32.dll", ExactSpelling = true)]
    private static extern void CredFree(IntPtr buffer);

    internal static string? Read(QaLoginOptions settings, Guid database)
    {
        if (!ReadNative(settings.CredentialKey, 1, 0, out var pointer)) return null;
        try
        {
            var c = Marshal.PtrToStructure<Credential>(pointer);
            if (c.Blob == IntPtr.Zero || c.Size == 0 || c.Size > 2560 || c.Size % 2 != 0) return null;
            try
            {
                var tag = $"CBOS-QA-v1|{Environment.MachineName}|{database:D}|{settings.AuthenticationMode}";
                if (c.Type != 1 || c.Persist != 2 ||
                    !string.Equals(Marshal.PtrToStringUni(c.Comment), tag, StringComparison.OrdinalIgnoreCase) ||
                    !string.Equals(Marshal.PtrToStringUni(c.Username), settings.Username, StringComparison.OrdinalIgnoreCase))
                    return null;
                return Marshal.PtrToStringUni(c.Blob, checked((int)c.Size / 2));
            }
            finally
            {
                for (var i = 0; i < c.Size; ++i) Marshal.WriteByte(c.Blob, i, 0);
            }
        }
        finally { CredFree(pointer); }
    }
}
#endif
