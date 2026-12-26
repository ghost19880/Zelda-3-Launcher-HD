using LibGit2Sharp;
using System.Net.NetworkInformation;
using System.Security.Cryptography;
using System.IO.Compression;

namespace Zelda_3_Launcher
{
    partial class progressForm : Form
    {
        private volatile int progress = 0;
        private volatile int max = 999999;

        // The work could not be done (the window has already said why)
        public bool Failed { get; private set; }

        public progressForm(string title, string message)
        {
            InitializeComponent();
            ApplyTheme();

            this.Text = Lang.T(title);
            this.updateLabel.Text = Lang.T(message);

            switch (title)
            {
                case "Repository Download":
                    this.Shown += new System.EventHandler(this.cloneRepo);
                    break;
                case "Copying ROM File":
                    this.Shown += new System.EventHandler(this.copyROM);
                    break;
                case "Downloading TCC":
                    this.Shown += new System.EventHandler(this.downloadTCC);
                    break;
                case "Downloading SDL2":
                    this.Shown += new System.EventHandler(this.downloadSDL2);
                    break;
                case "Downloading Python":
                    this.Shown += new System.EventHandler(this.downloadPython);
                    break;
                case "Downloading pip":
                    this.Shown += new System.EventHandler(this.downloadPip);
                    break;
            }
        }

        private void copyROM(object sender, EventArgs e)
        {
            this.Refresh();

            if (File.Exists(Path.Combine(Program.repoDir, "zelda3.sfc")))
            {
                this.Close();
                return;
            }

            if (File.Exists(Path.Combine(Program.currentDirectory, "zelda3.sfc")))
            {
                File.Move(Path.Combine(Program.currentDirectory, "zelda3.sfc"), Path.Combine(Program.repoDir, "zelda3.sfc"));
                this.Close();
                return;
            }

            Boolean exit = false;
            var result = new OpenFileDialog();
            result.Filter = "Zelda 3 ROM (*.sfc)|*.sfc";
            while (!exit)
            {
                if (result.ShowDialog() == DialogResult.OK)
                {
                    var hashCheck = checkHash(result.FileName);
                    if (hashCheck.success)
                    {
                        File.Copy(result.FileName, Path.Combine(Program.repoDir, "zelda3.sfc"));
                        exit = true;
                    }
                    else
                    {
                        var answer = Lang.Show("ROM hash is not valid for the English (US) version.\n\n" +
                            "The hash of the file selected is " + hashCheck.yourHash + ".\n\n" + 
                            "The correct hash is " + hashCheck.hash + ".\n\n" +
                            "Would you like to select another?", "Invalid ROM Hash", MessageBoxButtons.YesNo, MessageBoxIcon.Error); ;
                        if (answer == DialogResult.No) exit = true;
                    }
                }
                else exit = true;
            }

            this.Close();
        }

        private async void cloneRepo(object sender, EventArgs e)
        {
            this.Refresh();

            if (!await Task.Run(IsConnectedToInternet))
            {
                Lang.Show("Unable to connect to the internet.\n\nPlease ensure you have a stable internet connection before updating your repository.", "No Connection", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Failed = true;
                this.Close();
                return;
            }

            var repoDir = Program.repoDir;
            bool update = RepoUsable(repoDir);
            try
            {
                if (update)
                    await Follow(Task.Run(() => UpdateInPlace(repoDir)));
                // Cartella zelda3 senza un repository valido ma con dei file (di solito
                // saves e zelda3.ini tenuti per reinstallare): il clone la rifiuta,
                // quindi il repository si crea sul posto e i file dell'utente restano
                else if (Directory.Exists(repoDir) && Directory.EnumerateFileSystemEntries(repoDir).Any())
                    await Follow(Task.Run(() => DownloadInPlace(repoDir)));
                else
                    await Follow(Task.Run(() => DownloadNew(repoDir)));
            }
            catch (Exception ex)
            {
                Lang.Show((update ? "Unable to update the game:\n\n" : "Unable to download the game:\n\n") + ex.Message, "Error", MessageBoxButtons.OK, MessageBoxIcon.Error);
                Failed = true;
            }

            this.Close();
        }

        // Follows a work done on another thread: the bar moves and the window
        // keeps answering. An error of the work comes out from here
        private async Task Follow(Task work)
        {
            while (!work.IsCompleted)
            {
                int m = Math.Max(max, 1);
                progBar.Maximum = m;
                progBar.Value = Math.Clamp(progress, 0, m);
                await Task.WhenAny(work, Task.Delay(30));
            }
            await work;
        }

        // Scarica le novita' dal repository e porta il gioco all'ultima versione
        // (le impostazioni e i salvataggi non sono nel repository e restano)
        private void UpdateInPlace(string repoDir)
        {
            using var repo = new Repository(repoDir);
            bool hadIni = BackupIni(repoDir);
            try
            {
                var trackedBranch = repo.Head.TrackedBranch;
                var remote = repo.Network.Remotes["origin"];
                Commands.Fetch(repo, remote.Name, remote.FetchRefSpecs.Select(x => x.Specification),
                    new FetchOptions { OnTransferProgress = TransferProgress }, null);
                Commit originHeadCommit = repo.Branches[trackedBranch.FriendlyName].Tip;
                repo.Reset(ResetMode.Hard, originHeadCommit, new CheckoutOptions { OnCheckoutProgress = CheckoutProgress });
            }
            finally
            {
                // Succede anche se l'aggiornamento non e' riuscito
                if (hadIni) RestoreIni(repoDir);
            }
        }

        private void DownloadNew(string repoDir)
        {
            Repository.Clone(Program.GameRepository, repoDir, new CloneOptions { OnCheckoutProgress = CheckoutProgress });
            // prima installazione: tutte le opzioni spente, sceglie l'utente
            var ini = Path.Combine(repoDir, "zelda3.ini");
            if (File.Exists(ini))
                IniFile.WriteAtomic(ini, IniFile.LauncherDefaults(File.ReadAllText(ini, IniFile.kBytes)));
        }

        // zelda3.ini dell'utente messo da parte in saves; false se non c'e'
        private static bool BackupIni(string repoDir)
        {
            var iniFile = Path.Combine(repoDir, "zelda3.ini");
            if (!File.Exists(iniFile)) return false;
            var saves = Path.Combine(repoDir, "saves");
            Directory.CreateDirectory(saves);
            File.Copy(iniFile, Path.Combine(saves, "zelda3.ini"), true);
            return true;
        }

        // Dopo il reset zelda3.ini e' quello predefinito della nuova versione:
        // si rimettono le impostazioni dell'utente aggiungendo le voci nuove
        private static void RestoreIni(string repoDir)
        {
            var iniFile = Path.Combine(repoDir, "zelda3.ini");
            var defaultsText = File.Exists(iniFile) ? File.ReadAllText(iniFile, IniFile.kBytes) : "";
            IniFile.WriteAtomic(iniFile, File.ReadAllText(Path.Combine(repoDir, "saves", "zelda3.ini"), IniFile.kBytes));
            if (defaultsText.Length == 0) return;
            // le voci nuove arrivano spente, come nell'ini creato dal launcher
            try { IniMerge.AddMissingKeys(iniFile, IniFile.LauncherDefaults(defaultsText)); } catch { }
            // e si tolgono le opzioni che il gioco non ha piu'
            try { IniMerge.RemoveObsoleteKeys(iniFile, defaultsText); } catch { }
        }

        // Repository pronto da aggiornare: valido, con un commit e il ramo di GitHub collegato
        // (uno scaricamento interrotto lascia un .git a meta')
        public static bool RepoUsable(string dir)
        {
            try
            {
                if (!Repository.IsValid(dir)) return false;
                using var repo = new Repository(dir);
                return repo.Head.Tip != null && repo.Head.TrackedBranch != null;
            }
            catch
            {
                return false;
            }
        }

        // Scarica il gioco dentro una cartella zelda3 che ha gia' dei file:
        // repository nuovo sul posto, origin, fetch e checkout forzato del ramo
        // principale. I file che non sono nel repository (saves...) restano;
        // zelda3.ini dell'utente si rimette come dopo un aggiornamento.
        private void DownloadInPlace(string repoDir)
        {
            var gitDir = Path.Combine(repoDir, ".git");
            var iniFile = Path.Combine(repoDir, "zelda3.ini");
            bool hadIni = BackupIni(repoDir);

            DeleteGitDir(gitDir);
            try
            {
                Repository.Init(repoDir);
                using var repo = new Repository(repoDir);
                var remote = repo.Network.Remotes.Add("origin", Program.GameRepository);
                Commands.Fetch(repo, remote.Name, remote.FetchRefSpecs.Select(x => x.Specification),
                    new FetchOptions { OnTransferProgress = TransferProgress }, null);
                var remoteBranch = repo.Branches["origin/master"] ?? repo.Branches["origin/main"]
                    ?? throw new Exception("origin/master not found");
                var local = repo.CreateBranch(remoteBranch.FriendlyName.Substring("origin/".Length), remoteBranch.Tip);
                repo.Branches.Update(local, b => b.TrackedBranch = remoteBranch.CanonicalName);
                Commands.Checkout(repo, local, new CheckoutOptions
                {
                    CheckoutModifiers = CheckoutModifiers.Force,
                    OnCheckoutProgress = CheckoutProgress
                });
            }
            catch
            {
                // niente repository a meta': al prossimo tentativo si riparte da capo
                DeleteGitDir(gitDir);
                throw;
            }

            if (hadIni)
                RestoreIni(repoDir);
            else if (File.Exists(iniFile))
                IniFile.WriteAtomic(iniFile, IniFile.LauncherDefaults(File.ReadAllText(iniFile, IniFile.kBytes)));
        }

        // I file degli oggetti di git sono in sola lettura: si tolgono gli attributi prima
        private static void DeleteGitDir(string gitDir)
        {
            if (!Directory.Exists(gitDir)) return;
            foreach (var f in Directory.EnumerateFiles(gitDir, "*", SearchOption.AllDirectories))
                File.SetAttributes(f, FileAttributes.Normal);
            Directory.Delete(gitDir, true);
        }

        private void CheckoutProgress(string path, int completed, int total)
        {
            max = total;
            progress = completed;
        }

        private bool TransferProgress(TransferProgress p)
        {
            max = p.TotalObjects;
            progress = p.ReceivedObjects;
            return true;
        }

        private async void downloadTCC(object sender, EventArgs e) =>
            await DownloadZip("https://github.com/FitzRoyX/tinycc/releases/download/tcc_20221020/tcc_20221020.zip",
                "TCC.zip", "tcc", files => ReplaceFolder(files, "tcc"));

        private async void downloadSDL2(object sender, EventArgs e) =>
            await DownloadZip("https://github.com/libsdl-org/SDL/releases/download/release-2.28.2/SDL2-devel-2.28.2-VC.zip",
                "SDL2.zip", "SDL2-2.28.2", files => ReplaceFolder(files, "SDL2-2.28.2"));

        // Python goes among the files of the game's assets
        private async void downloadPython(object sender, EventArgs e) =>
            await DownloadZip("https://www.python.org/ftp/python/3.11.1/python-3.11.1-embed-amd64.zip",
                "Python.zip", "assets", files => MoveFiles(files, Path.Combine(Program.repoDir, "assets")));

        private async void downloadPip(object sender, EventArgs e) =>
            await Download("get-pip.py", () => Http.DownloadAsync("https://bootstrap.pypa.io/get-pip.py",
                Path.Combine(Program.repoDir, "assets", "get-pip.py"), p => ShowStatus(null, p)));

        // Does a download and closes the window. When it doesn't end well it says
        // so and Failed stays on: who opened the window stops there
        private async Task Download(string filename, Func<Task> work)
        {
            this.Refresh();
            try
            {
                await work();
            }
            catch (Exception ex)
            {
                GameLog.Write("\n" + filename + " download failed: " + ex.Message + "\n");
                // a download that stopped has no message of its own worth showing
                DarkMessage.Show(Lang.M("Unable to download " + filename + ".\n\nPlease check the internet connection and try again.") +
                    (ex is OperationCanceledException ? "" : "\n\n" + ex.Message),
                    Lang.T("Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                Failed = true;
            }
            this.Close();
        }

        // The zip is unpacked in a folder of its own and install puts the files in
        // their place: until then what was there before is not touched
        private Task DownloadZip(string url, string filename, string folder, Action<string> install) =>
            Download(filename, async () =>
            {
                var zip = Path.Combine(Program.third_partyDir, filename);
                var files = zip + ".files";
                try
                {
                    Directory.CreateDirectory(Program.third_partyDir);
                    await Http.DownloadAsync(url, zip, p => ShowStatus(null, p));
                    updateLabel.Text = Lang.M("Extracting " + filename + " to " + folder + "...");
                    await Task.Run(() =>
                    {
                        if (Directory.Exists(files)) Directory.Delete(files, true);
                        ZipFile.ExtractToDirectory(zip, files);
                        install(files);
                    });
                }
                finally
                {
                    try
                    {
                        File.Delete(zip);
                        if (Directory.Exists(files)) Directory.Delete(files, true);
                    }
                    catch { }
                }
            });

        // The folder of that name in the zip takes the place of the one in third_party
        private static void ReplaceFolder(string files, string folder)
        {
            var from = Path.Combine(files, folder);
            var to = Path.Combine(Program.third_partyDir, folder);
            if (!Directory.Exists(from)) throw new InvalidDataException(folder);
            if (Directory.Exists(to)) Directory.Delete(to, true);
            Directory.Move(from, to);
        }

        private static void MoveFiles(string files, string to)
        {
            foreach (var file in Directory.GetFiles(files, "*", SearchOption.AllDirectories))
            {
                var target = Path.Combine(to, Path.GetRelativePath(files, file));
                Directory.CreateDirectory(Path.GetDirectoryName(target)!);
                File.Move(file, target, true);
            }
        }

        public static bool IsConnectedToInternet()
        {
            Ping p = new Ping();
            try
            {
                PingReply reply = p.Send("github.com", 10000);
                if (reply.Status == IPStatus.Success)
                    return true;
            }
            catch { }
            try
            {
                PingReply reply = p.Send("python.org", 10000);
                if (reply.Status == IPStatus.Success)
                    return true;
            }
            catch { }
            try
            {
                PingReply reply = p.Send("google.com", 10000);
                if (reply.Status == IPStatus.Success)
                    return true;
            }
            catch { }

            return false;
        }

        // SHA1 of the ROMs. With more than one, the first is the one shown when
        // the chosen file is another
        private static readonly Dictionary<string, string[]> kRomHashes = new()
        {
            ["us"] = new[] { "6D4F10A8B10E10DBE624CB23CF03B88BB8252973" },
            ["de"] = new[] { "2E62494967FB0AFDF5DA1635607F9641DF7C6559" },
            ["fr"] = new[] { "229364A1B92A05167CD38609B1AA98F7041987CC" },
            ["fr-c"] = new[] { "C1C6C7F76FFF936C534FF11F87A54162FC0AA100" },
            ["en"] = new[] { "7C073A222569B9B8E8CA5FCB5DFEC3B5E31DA895" },
            ["es"] = new[] { "461FCBD700D1332009C0E85A7A136E2A8E4B111E" },
            ["pl"] = new[] { "3C4D605EEFDA1D76F101965138F238476655B11D" },
            ["pt"] = new[] { "D0D09ED41F9C373FE6AFDCCAFBF0DA8C88D3D90D" },
            ["redux"] = new[] { "9325C22EB0A2A1F0017157C8B620BC3A605CEDE1", "B2A07A59E64C498BC1B2F28728F9BF4014C8D582" },
            ["nl"] = new[] { "FA8ADFDBA2697C9A54D583A1284A22AC764C7637" },
            ["sv"] = new[] { "43CD3438469B2C3FE879EA2F410B3EF3CB3F1CA4" },
        };

        public static (bool success, string hash, string yourHash) checkHash(string file, string version = "us")
        {
            using var stream = File.OpenRead(file);
            var yourHash = Convert.ToHexString(SHA1.HashData(stream));
            var hashes = kRomHashes[version];
            return (hashes.Contains(yourHash), hashes[0], yourHash);
        }

        private SlimProgress progBar;
        private Label updateLabel;
    }
}