using System.Diagnostics;
using System.IO.Compression;
using System.Net.Http;
using System.Reflection;
using System.Text.RegularExpressions;

namespace Zelda_3_Launcher
{
    // All'avvio chiede a GitHub qual e' l'ultima release del launcher e, se e'
    // piu' recente di quella in uso, propone di aggiornarlo.
    // Senza connessione (o se GitHub non risponde in pochi secondi) non dice nulla.
    //
    // The update installs itself like modern programs: the zip of the release
    // is downloaded and unpacked, the files in use are renamed to .old (Windows
    // lets a running exe or dll be renamed, not overwritten), the new ones are
    // copied in their place and the launcher restarts. The next start deletes
    // the .old files. Only the launcher's own files are replaced: the game,
    // zelda3.ini and the saves are not touched. When the folder can't be
    // written (Program Files) or something fails, the download page opens as
    // before; a failed copy puts the old files back.
    internal static class LauncherUpdate
    {
        public const string LatestApi = "https://api.github.com/repos/ghost19880/Zelda-3-Launcher-HD/releases/latest";
        public const string LatestPage = "https://github.com/ghost19880/Zelda-3-Launcher-HD/releases/latest";

        private const string OldSuffix = ".old";
        // list of the files renamed to .old, so that only those are deleted
        private const string OldList = "update_old.txt";

        private static string LauncherDir => AppContext.BaseDirectory;

        public static async void CheckAsync(Form owner)
        {
            // what an update left behind (the old files were still in use)
            DeleteOldFilesSoon();
            try
            {
                using var client = NewClient(TimeSpan.FromSeconds(5));
                var json = await client.GetStringAsync(LatestApi);
                var m = Regex.Match(json, "\"tag_name\"\\s*:\\s*\"v?([0-9.]+)\"");
                if (!m.Success)
                    return;
                var latest = Version.Parse(Normalize(m.Groups[1].Value));
                var current = Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0);
                if (latest <= Version.Parse(Normalize(current.ToString())))
                    return;
                // the launcher's zip among the files of the release
                var zip = Regex.Match(json, "\"browser_download_url\"\\s*:\\s*\"([^\"]*Zelda_3_Launcher[^\"]*\\.zip)\"");
                if (!zip.Success || !CanWrite(LauncherDir))
                {
                    OfferPage(latest, current);
                    return;
                }
                var answer = Lang.Show("A new version of the launcher is available (" + latest.ToString(3) + ", you have " +
                    current.ToString(3) + ").\n\nDo you want to update now? The launcher downloads it, restarts by itself and keeps your settings, the game and the saves.",
                    "Launcher update", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
                if (answer == DialogResult.Yes)
                    await UpdateAsync(owner, zip.Groups[1].Value);
            }
            catch
            {
            }
        }

        private static HttpClient NewClient(TimeSpan timeout)
        {
            var client = new HttpClient { Timeout = timeout };
            client.DefaultRequestHeaders.UserAgent.ParseAdd("Zelda-3-Launcher");
            return client;
        }

        private static void OfferPage(Version latest, Version current)
        {
            var answer = Lang.Show("A new version of the launcher is available (" + latest.ToString(3) + ", you have " +
                current.ToString(3) + ").\n\nDo you want to open the download page?",
                "Launcher update", MessageBoxButtons.YesNo, MessageBoxIcon.Information);
            if (answer == DialogResult.Yes)
                OpenPage();
        }

        private static void OpenPage() =>
            Process.Start(new ProcessStartInfo(LatestPage) { UseShellExecute = true });

        // The folder of the launcher can be written without administrator rights
        private static bool CanWrite(string dir)
        {
            try
            {
                var probe = Path.Combine(dir, "update_probe.tmp");
                File.WriteAllText(probe, "");
                File.Delete(probe);
                return true;
            }
            catch
            {
                return false;
            }
        }

        private static async Task UpdateAsync(Form owner, string url)
        {
            var temp = Path.Combine(Path.GetTempPath(), "Zelda3LauncherUpdate");
            var progress = new progressForm { Text = Lang.T("Launcher update") };
            owner.Enabled = false;
            progress.Show(owner);
            bool replaced = false;
            try
            {
                // download, with the progress bar
                progress.ShowStatus(Lang.T("Downloading the new launcher..."), 0);
                if (Directory.Exists(temp))
                    Directory.Delete(temp, true);
                Directory.CreateDirectory(temp);
                var zipPath = Path.Combine(temp, "launcher.zip");
                using (var client = NewClient(TimeSpan.FromMinutes(5)))
                using (var response = await client.GetAsync(url, HttpCompletionOption.ResponseHeadersRead))
                {
                    response.EnsureSuccessStatusCode();
                    long total = response.Content.Headers.ContentLength ?? 0;
                    using var input = await response.Content.ReadAsStreamAsync();
                    using var output = File.Create(zipPath);
                    var buffer = new byte[81920];
                    long done = 0;
                    int n;
                    while ((n = await input.ReadAsync(buffer)) > 0)
                    {
                        await output.WriteAsync(buffer.AsMemory(0, n));
                        done += n;
                        if (total > 0)
                            progress.ShowStatus(null, (int)(done * 1000 / total));
                    }
                }

                progress.ShowStatus(Lang.T("Installing the new launcher..."), 1000);
                var files = Path.Combine(temp, "files");
                await Task.Run(() => ZipFile.ExtractToDirectory(zipPath, files));
                // a launcher zip: the exe and the dll at the top
                if (!File.Exists(Path.Combine(files, "Zelda 3 Launcher.exe")) || !File.Exists(Path.Combine(files, "Zelda 3 Launcher.dll")))
                    throw new InvalidDataException("not a launcher zip");

                var moved = Replace(files, LauncherDir);
                replaced = true;
                File.WriteAllLines(Path.Combine(LauncherDir, OldList), moved.Select(f => f + OldSuffix));
                try { Directory.Delete(temp, true); } catch { }

                // the new launcher, in the same working folder (Program.currentDirectory)
                Process.Start(new ProcessStartInfo(Path.Combine(LauncherDir, "Zelda 3 Launcher.exe"))
                {
                    WorkingDirectory = Program.currentDirectory,
                    UseShellExecute = false,
                });
                progress.Close();
                Application.Exit();
            }
            catch
            {
                progress.Close();
                owner.Enabled = true;
                if (replaced)
                {
                    // the new files are in place: only the restart failed
                    Lang.Show("The launcher has been updated: close it and start it again.", "Launcher update",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    return;
                }
                var answer = Lang.Show("The launcher could not be updated. Your launcher is unchanged.\n\nDo you want to open the download page?",
                    "Launcher update", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);
                if (answer == DialogResult.Yes)
                    OpenPage();
            }
        }

        // Copies every file of from into to: a file already there is renamed to
        // .old first. If a copy fails, everything goes back as it was
        private static List<string> Replace(string from, string to)
        {
            var moved = new List<string>();   // files renamed to .old
            var copied = new List<string>();  // new files written
            try
            {
                foreach (var src in Directory.GetFiles(from, "*", SearchOption.AllDirectories))
                {
                    var dst = Path.Combine(to, Path.GetRelativePath(from, src));
                    Directory.CreateDirectory(Path.GetDirectoryName(dst)!);
                    if (File.Exists(dst))
                    {
                        File.Move(dst, dst + OldSuffix, true);
                        moved.Add(dst);
                    }
                    File.Copy(src, dst);
                    copied.Add(dst);
                }
                return moved;
            }
            catch
            {
                foreach (var f in copied)
                    try { File.Delete(f); } catch { }
                foreach (var f in moved)
                    try { File.Move(f + OldSuffix, f, true); } catch { }
                throw;
            }
        }

        // The old files can still be in use for a moment while the previous
        // launcher closes: a few tries, then the next start does it
        private static void DeleteOldFilesSoon()
        {
            Task.Run(async () =>
            {
                var list = Path.Combine(LauncherDir, OldList);
                for (int i = 0; i < 10; i++)
                {
                    bool left = false;
                    try
                    {
                        if (!File.Exists(list))
                            return;
                        foreach (var f in File.ReadAllLines(list))
                        {
                            // only files of the launcher's folder, named as the update named them
                            var path = Path.GetFullPath(f);
                            if (!path.EndsWith(OldSuffix) || !path.StartsWith(Path.GetFullPath(LauncherDir), StringComparison.OrdinalIgnoreCase))
                                continue;
                            try { if (File.Exists(path)) File.Delete(path); } catch { left = true; }
                        }
                        if (!left)
                        {
                            File.Delete(list);
                            return;
                        }
                    }
                    catch
                    {
                        return;
                    }
                    await Task.Delay(1000);
                }
            });
        }

        // "1.4" -> "1.4.0.0": Version confronta bene solo con lo stesso numero di parti
        private static string Normalize(string v)
        {
            var parts = v.Split('.').ToList();
            while (parts.Count < 4)
                parts.Add("0");
            return string.Join(".", parts.Take(4));
        }
    }
}
