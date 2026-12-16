using System;
using System.Collections;
using System.IO;
using System.Text.RegularExpressions;
using UnityEngine;
using UnityEngine.Networking;
using UnityEngine.UIElements;

namespace DarkRealms
{
    internal sealed class WindowsUpdate
    {
        private const string Api = "https://api.github.com/repos/ipprokopiev/Dark-Realms/releases/latest";
        private const string Releases = "https://github.com/ipprokopiev/Dark-Realms/releases/download/";
        private const string Package = "Dark-Realms-Windows.zip";
        private const string Helper = "DarkRealms.Update.exe";
        private static string Root => Path.GetDirectoryName(Application.dataPath);
        private static string Stamp => Path.Combine(Root, "release-version.txt");

        [Serializable] private class Release { public string tag_name; public Asset[] assets; }
        [Serializable] private class Asset { public string name, digest; public long size; }

        private string installed, available, hash;
        private long bytes;
        private Label status;
        private Button button;
        private string message = "Checking GitHub for updates…";
        public bool Busy { get; private set; }
        public bool Enabled => Application.platform == RuntimePlatform.WindowsPlayer && File.Exists(Stamp);

        public void Bind(Label label, Button action)
        {
            status = label;
            button = action;
            Display(message);
        }

        private void Display(string text)
        {
            message = text;
            status.text = string.IsNullOrEmpty(installed) ? text : installed + "    ·    " + text;
            button.style.display = available == null ? DisplayStyle.None : DisplayStyle.Flex;
            button.text = "Update & restart   " + available;
        }

        internal static bool Newer(string next, string current)
        {
            const string pattern = @"^v(\d+\.\d+\.\d+)(?:-([A-Za-z0-9.-]+))?$";
            var a = Regex.Match(next ?? "", pattern);
            var b = Regex.Match(current ?? "", pattern);
            if (!Version.TryParse(a.Groups[1].Value, out var x) ||
                !Version.TryParse(b.Groups[1].Value, out var y)) return false;
            if (x != y) return x > y;
            if (!a.Groups[2].Success || !b.Groups[2].Success)
                return !a.Groups[2].Success && b.Groups[2].Success;
            var left = a.Groups[2].Value.Split('.');
            var right = b.Groups[2].Value.Split('.');
            for (int i = 0; i < Math.Min(left.Length, right.Length); i++)
            {
                bool l = int.TryParse(left[i], out int m), r = int.TryParse(right[i], out int n);
                int order = l && r ? m.CompareTo(n) : l ? -1 : r ? 1 : string.CompareOrdinal(left[i], right[i]);
                if (order != 0) return order > 0;
            }
            return left.Length > right.Length;
        }

        public IEnumerator Check()
        {
            using var request = UnityWebRequest.Get(Api);
            request.SetRequestHeader("User-Agent", "DarkRealms-Windows");
            request.timeout = 9;
            yield return request.SendWebRequest();
            ReadRelease(request);
        }

        private void ReadRelease(UnityWebRequest request)
        {
            try
            {
                installed = File.ReadAllText(Stamp).Trim();
                if (request.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogWarning("GitHub update check: " + request.error);
                    Display("Update check unavailable. You can still play.");
                    return;
                }
                var release = JsonUtility.FromJson<Release>(request.downloadHandler.text);
                Debug.Log($"Windows update check: installed {installed}, GitHub {release.tag_name}");
                if (!Newer(release.tag_name, installed))
                {
                    Display("No newer version available");
                    return;
                }
                var asset = Array.Find(release.assets, item => item.name == Package);
                if (asset == null || asset.size <= 0 ||
                    !Regex.IsMatch(asset.digest ?? "", "^sha256:[0-9a-f]{64}$") ||
                    !File.Exists(Path.Combine(Root, Helper)))
                    throw new InvalidDataException("Missing updater or release metadata.");
                hash = asset.digest.Substring(7);
                bytes = asset.size;
                available = release.tag_name;
                Display($"New version available   ·   {bytes / 1000000f:0.#} MB   ·   Progress will be backed up");
            }
            catch (Exception e)
            {
                Debug.LogWarning("Update check: " + e.Message);
                Display("Update check unavailable. You can still play.");
            }
        }

        public IEnumerator Install(VisualElement menu, WorldJourney world)
        {
            if (Busy || available == null) yield break;
            Busy = true;
            menu.SetEnabled(false);
            bool started = false;
            string folder = Path.Combine(Path.GetTempPath(), "DarkRealms-" + Guid.NewGuid().ToString("N"));
            try
            {
                Display("Downloading update…");
                using var request = new UnityWebRequest(Releases + available + "/" + Package, "GET");
                request.timeout = 180;
                try
                {
                    Directory.CreateDirectory(folder);
                    request.downloadHandler = new DownloadHandlerFile(Path.Combine(folder, Package)) { removeFileOnAbort = true };
                }
                catch (Exception e)
                {
                    Debug.LogWarning(e.Message);
                    Display("Cannot create the download. Check free disk space.");
                    yield break;
                }
                var op = request.SendWebRequest();
                while (!op.isDone)
                {
                    Display($"Downloading   {request.downloadedBytes * 100.0 / bytes:0}%");
                    yield return null;
                }
                if (request.result != UnityWebRequest.Result.Success || request.downloadedBytes != (ulong)bytes)
                {
                    Display("Download failed. Please try again.");
                    yield break;
                }
                if (!world.PrepareForUpdate())
                {
                    Display("Cannot save progress. Update stopped.");
                    yield break;
                }
                try
                {
                    Backup();
                    string exe = Path.Combine(folder, Helper);
                    File.Copy(Path.Combine(Root, Helper), exe);
                    int pid = System.Diagnostics.Process.GetCurrentProcess().Id;
                    var info = new System.Diagnostics.ProcessStartInfo(exe, $"{pid} {available} {hash}")
                        { WorkingDirectory = Root, UseShellExecute = false };
                    using var process = System.Diagnostics.Process.Start(info);
                    started = process != null;
                }
                catch (Exception e)
                {
                    Debug.LogWarning("Update: " + e.Message);
                    Display("Cannot back up progress or start updater. Update stopped.");
                }
                if (started) Application.Quit();
            }
            finally
            {
                if (!started)
                {
                    Busy = false;
                    menu.SetEnabled(true);
                    try { if (Directory.Exists(folder)) Directory.Delete(folder, true); }
                    catch (Exception e) { Debug.LogWarning(e.Message); }
                }
            }
        }

        private static void Backup()
        {
            string path = Environment.GetEnvironmentVariable("DARK_REALMS_SAVE_DIR");
            if (string.IsNullOrEmpty(path)) path = Application.persistentDataPath;
            if (!Directory.Exists(path)) return;
            string backup = Path.Combine(path, "UpdateBackups", DateTime.UtcNow.ToString("yyyyMMdd-HHmmss-fff"));
            foreach (string file in Directory.GetFiles(path, "ravenwatch.json*"))
            {
                Directory.CreateDirectory(backup);
                File.Copy(file, Path.Combine(backup, Path.GetFileName(file)));
            }
        }
    }
}
