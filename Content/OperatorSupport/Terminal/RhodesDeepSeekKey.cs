using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using Terraria;

namespace ArknightsMod.Content.OperatorSupport;

// Client only. Never put the key in a ModConfig, a player/world tag, or a network packet.
internal static class RhodesDeepSeekKey
{
    private static string FileName => Path.Combine(Main.SavePath, "ArknightsMod", "DeepSeek.key");
    private static string current;
    internal static string Current => current ??= Read();
    internal static bool SessionOnly { get; private set; }
    internal static bool Unreadable { get; private set; }
    internal static bool HasKey => Current.Length > 0;

    private static string Read()
    {
        if (!OperatingSystem.IsWindows() || !File.Exists(FileName)) return "";
        try
        {
            if (new FileInfo(FileName).Length <= 4096)
            {
                byte[] plain = ProtectedData.Unprotect(File.ReadAllBytes(FileName), null, DataProtectionScope.CurrentUser);
                string key = Encoding.UTF8.GetString(plain);
                CryptographicOperations.ZeroMemory(plain);
                if (RhodesSmallTalk.ValidKey(key)) return key;
            }
        }
        catch (Exception ex) when (StorageError(ex)) { }
        Unreadable = true;
        return "";
    }

    private static bool StorageError(Exception ex) => ex is IOException or UnauthorizedAccessException
        or CryptographicException or NotSupportedException or System.Security.SecurityException;

    // Called only after DeepSeek accepted the replacement. Never fall back to plaintext.
    internal static void Remember(string key)
    {
        if (!RhodesSmallTalk.ValidKey(key)) return;
        current = key;
        Unreadable = false;
        SessionOnly = true;
        if (!OperatingSystem.IsWindows()) return;
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(FileName));
            byte[] plain = Encoding.UTF8.GetBytes(key);
            byte[] data;
            try { data = ProtectedData.Protect(plain, null, DataProtectionScope.CurrentUser); }
            finally { CryptographicOperations.ZeroMemory(plain); }
            File.WriteAllBytes(FileName + ".tmp", data);
            File.Move(FileName + ".tmp", FileName, true);
            SessionOnly = false;
        }
        catch (Exception ex) when (StorageError(ex)) { }
    }

    internal static bool Forget()
    {
        current = "";
        SessionOnly = false;
        try
        {
            if (File.Exists(FileName)) File.Delete(FileName);
            if (File.Exists(FileName + ".tmp")) File.Delete(FileName + ".tmp");
            Unreadable = false;
            return true;
        }
        catch (Exception ex) when (StorageError(ex)) { Unreadable = true; return false; }
    }
}
