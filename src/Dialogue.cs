using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;

namespace WrathLingua
{
    internal static class Dialogue
    {
        internal static string Hash(byte[] bytes)
        {
            using (var sha = SHA256.Create())
                return BitConverter.ToString(sha.ComputeHash(bytes)).Replace("-", "");
        }

        internal static void CheckFile(string path, string expected)
        {
            using (var file = File.OpenRead(path))
            using (var sha = SHA256.Create())
                if (BitConverter.ToString(sha.ComputeHash(file)).Replace("-", "") != expected)
                    throw new InvalidDataException("Changed " + Path.GetFileName(path));
        }

        // The game has already formatted the speaker, skill checks and Chinese line.
        internal static string Append(string shown, string original, string[] row,
                                      string sound, string chinese, Func<string, string> process)
        {
            if (row == null || row.Length != 3 || row[0] != sound ||
                String.IsNullOrWhiteSpace(shown) || String.IsNullOrWhiteSpace(original) ||
                !shown.Contains(original) || String.IsNullOrWhiteSpace(chinese) ||
                Hash(Encoding.UTF8.GetBytes(chinese)) != row[1])
                return shown;

            string english = row[2];
            if (String.IsNullOrWhiteSpace(english)) return shown;
            if (english.Contains("{")) english = process(english);
            if (String.IsNullOrWhiteSpace(english) || english.Contains("{") ||
                english.Contains("}") || english.Trim() == original.Trim()) return shown;

            string suffix = "\n<size=88%>" + english + "</size>";
            return shown.EndsWith(suffix, StringComparison.Ordinal) ? shown : shown + suffix;
        }
    }
}
