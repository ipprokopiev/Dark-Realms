// Compiled with the Windows .NET Framework compiler, independent of Unity's Mono runtime.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Security.Cryptography;
using System.Windows.Forms;

internal static class WindowsUpdater
{
    const string Game = "Dark Realms.exe";
    const string Stamp = "release-version.txt";

    [STAThread]
    static int Main(string[] args)
    {
        if (args.Length != 3 || !File.Exists(Game) || !File.Exists(Stamp)) return 1;
        string zip = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Dark-Realms-Windows.zip");
        try
        {
            Process parent = null;
            try { parent = Process.GetProcessById(int.Parse(args[0])); }
            catch (ArgumentException) { } // Unity already exited.
            if (parent != null && !parent.WaitForExit(60000))
                throw new IOException("Please close Dark Realms and try again.");
            Install(Environment.CurrentDirectory, zip, args[1], args[2]);
        }
        catch (Exception error)
        {
            MessageBox.Show(error.Message, "Dark Realms - Update stopped", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return 1;
        }
        finally
        {
            try { File.Delete(zip); } catch (IOException) { }
        }
        try { Process.Start(Path.GetFullPath(Game)); }
        catch (Exception e) { MessageBox.Show(e.Message, "Dark Realms - Start the game manually"); }
        return 0;
    }

    internal static void Install(string root, string archive, string version, string digest)
    {
        string work = Path.Combine(root, ".update-" + Guid.NewGuid().ToString("N"));
        string stage = Path.Combine(work, "new");
        string old = Path.Combine(work, "old");
        bool keepBackup = false;
        Directory.CreateDirectory(stage);
        try
        {
            var files = new List<string>();
            using (var stream = File.OpenRead(archive))
            using (var sha = SHA256.Create())
            {
                string hash = BitConverter.ToString(sha.ComputeHash(stream)).Replace("-", "").ToLowerInvariant();
                if (hash != digest) throw new InvalidDataException("Download checksum mismatch.");
                stream.Position = 0;
                using (var zip = new ZipArchive(stream, ZipArchiveMode.Read))
                {
                    const string prefix = "Dark Realms/";
                    foreach (var entry in zip.Entries)
                    {
                        if (!entry.FullName.StartsWith(prefix, StringComparison.Ordinal))
                            throw new InvalidDataException("Unexpected archive layout.");
                        string name = entry.FullName.Substring(prefix.Length);
                        foreach (var part in name.Split('/'))
                            if (part.Length == 0 || part.TrimEnd(' ', '.') != part ||
                                part.IndexOfAny(Path.GetInvalidFileNameChars()) >= 0)
                                throw new InvalidDataException("Invalid update path.");
                        if (name.Equals("DarkRealms.balance.json", StringComparison.OrdinalIgnoreCase) ||
                            Path.GetFileName(name).StartsWith("ravenwatch.json", StringComparison.OrdinalIgnoreCase))
                            continue;
                        string target = Path.Combine(stage, name);
                        Directory.CreateDirectory(Path.GetDirectoryName(target));
                        entry.ExtractToFile(target);
                        files.Add(name);
                    }
                }
            }
            foreach (string required in new[] { Game, Stamp, "UnityPlayer.dll", "Dark Realms_Data/level0", "DarkRealms.Update.exe" })
                if (!files.Contains(required)) throw new InvalidDataException("Missing " + required);
            if (File.ReadAllText(Path.Combine(stage, Stamp)).Trim() != version)
                throw new InvalidDataException("Wrong package version.");

            // Commit the version marker last. Keep local-only files and reverse completed moves on failure.
            files.Remove(Stamp);
            files.Add(Stamp);
            var installed = new Stack<string>();
            try
            {
                foreach (string name in files)
                {
                    string target = Path.GetFullPath(Path.Combine(root, name));
                    string backup = Path.Combine(old, name);
                    for (string dir = Path.GetDirectoryName(target); dir != root; dir = Path.GetDirectoryName(dir))
                        if (Directory.Exists(dir) && (File.GetAttributes(dir) & FileAttributes.ReparsePoint) != 0)
                            throw new IOException("Linked directory in installation: " + dir);
                    Directory.CreateDirectory(Path.GetDirectoryName(target));
                    if (File.Exists(target))
                    {
                        Directory.CreateDirectory(Path.GetDirectoryName(backup));
                        File.Move(target, backup);
                    }
                    installed.Push(name);
                    File.Move(Path.Combine(stage, name), target);
                }
            }
            catch
            {
                keepBackup = true;
                foreach (string name in installed)
                {
                    string target = Path.Combine(root, name);
                    string backup = Path.Combine(old, name);
                    if (File.Exists(target)) File.Delete(target);
                    if (File.Exists(backup)) File.Move(backup, target);
                }
                keepBackup = false;
                throw;
            }
        }
        finally
        {
            if (!keepBackup)
            {
                try { Directory.Delete(work, true); }
                catch (IOException) { }
                catch (UnauthorizedAccessException) { }
            }
        }
    }
}
