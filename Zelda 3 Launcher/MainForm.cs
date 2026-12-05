using System.Diagnostics;
using LibGit2Sharp;

namespace Zelda_3_Launcher
{
    public partial class MainForm : Form
    {
        // Stato del repository del gioco, letto in sottofondo
        // FastExe: il gioco installato e' compilato con TCC e nella release c'e'
        // l'exe veloce (MSVC) dello stesso commit, da scaricare senza ricompilare
        private record RepoState(bool Exists, bool Online, int Behind, int Modified, string Sha, bool FastExe = false);

        private RepoState repoState = new(false, true, 0, 0, "");
        private bool checking, building, running, translating;

        public MainForm()
        {
            InitializeComponent();
            // the window has the icon of the exe (Triforza.ico)
            Icon = System.Drawing.Icon.ExtractAssociatedIcon(Application.ExecutablePath) ?? Icon;
            Lang.Apply(this, null);
            UpdateTexts();
            RefreshStatus(fetch: true);

            // Controlla se su GitHub c'e' una versione piu' recente del launcher
            this.Shown += (s, e) => { KeepFocus(); WhatsNew.ShowOnce(); LauncherUpdate.CheckAsync(this); };
        }

        private FlatButton[] Buttons => new[] { launch, settings, build };

        // Il focus resta su un pulsante attivo: se quello che lo aveva si spegne
        // (Gioca mentre il gioco gira, Aggiorna durante il controllo) passa al primo
        private void KeepFocus()
        {
            if (ActiveControl is FlatButton { Enabled: true }) return;
            var first = Buttons.FirstOrDefault(b => b.Enabled && b.Visible);
            if (first != null) ActiveControl = first;
        }

        // Tab, Maiusc+Tab e le frecce passano da un pulsante all'altro; Invio e
        // Spazio premono quello scelto
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            var key = keyData & Keys.KeyCode;
            if ((key is Keys.Tab or Keys.Up or Keys.Down or Keys.Left or Keys.Right) && (keyData & (Keys.Control | Keys.Alt)) == 0)
            {
                bool forward = key is Keys.Down or Keys.Right || (key == Keys.Tab && (keyData & Keys.Shift) == 0);
                var list = Buttons.Where(b => b.Enabled && b.Visible).ToList();
                if (list.Count > 0)
                {
                    int i = ActiveControl is FlatButton fb ? list.IndexOf(fb) : -1;
                    // Tab fa il giro, le frecce si fermano al primo e all'ultimo
                    int next = i < 0 ? 0 : key == Keys.Tab ? (i + (forward ? 1 : list.Count - 1)) % list.Count
                        : Math.Clamp(i + (forward ? 1 : -1), 0, list.Count - 1);
                    FlatButton.KeyboardCues = true;
                    ActiveControl = list[next];
                    foreach (var b in Buttons) b.Invalidate();
                }
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        private void Relocalize()
        {
            Lang.Apply(this, null);
            UpdateTexts();
        }

        private static bool GameBuilt => File.Exists(Path.Combine(Program.repoDir, "zelda3.exe"));

        // Testi e stato dei pulsanti secondo il repository e quello che sta succedendo
        private void UpdateTexts()
        {
            bool busy = building || running || translating;
            launch.Text = Lang.T(running ? "Running..." : "Play");
            launch.Enabled = !busy && GameBuilt;
            settings.Text = Lang.T("Settings");
            settings.Enabled = !busy && GameBuilt;

            if (!repoState.Exists && !checking)
            {
                build.Text = Lang.T("Download");
                build.Enabled = !busy;
            }
            else if (checking)
            {
                build.Text = Lang.T("Checking for updates...");
                build.Enabled = false;
            }
            else if (repoState.Behind > 0)
            {
                build.Text = Lang.T("Update") + " · " + string.Format(Lang.T("{0} new"), repoState.Behind);
                build.Enabled = !busy;
            }
            else if (!GameBuilt)
            {
                // sorgenti presenti ma zelda3.exe mancante (cancellato o compilazione
                // fallita): senza questo non ci sarebbe modo di ricompilare
                build.Text = Lang.T("Repair");
                build.Enabled = !busy;
            }
            else if (repoState.FastExe)
            {
                build.Text = Lang.T("Update") + " · " + Lang.T("faster game");
                build.Enabled = !busy;
            }
            else
            {
                build.Text = Lang.T("Update") + " · " + Lang.T(repoState.Online ? "no news" : "offline");
                build.Enabled = false;
            }
            if (building) build.Text = Lang.T("Building...");
            if (translating)
            {
                build.Text = Lang.T("Updating the Italian translation...");
                build.Enabled = false;
            }

            if (ContainsFocus || ActiveControl == null) KeepFocus();
            status.Invalidate();
        }

        private async void RefreshStatus(bool fetch)
        {
            if (!Directory.Exists(Program.repoDir))
            {
                repoState = new(false, true, 0, 0, "");
                UpdateTexts();
                return;
            }
            checking = true;
            UpdateTexts();
            repoState = await Task.Run(() => ReadRepo(fetch));
            checking = false;
            UpdateTexts();
            if (fetch && repoState.Online)
                await UpdateItalianTranslation();
        }

        // La traduzione italiana sta in un repository a parte e cambia anche
        // senza aggiornamenti del gioco: a ogni controllo si scarica e, se e'
        // diversa da quella installata, si sostituisce e si ricompilano le
        // lingue. Se la compilazione non riesce (per esempio il gioco e' aperto
        // e tiene il file delle risorse) si rimette quella di prima, cosi' al
        // prossimo avvio si riprova.
        // Solo con l'italiano scelto per il gioco (Language = it in zelda3.ini)
        private static bool ItalianSelected()
        {
            try
            {
                if (!File.Exists(IniFile.UserIni)) return false;
                var ini = IniFile.Load(IniFile.UserIni);
                return string.Equals(ini["General"]["Language"]?.Trim(), "it", StringComparison.OrdinalIgnoreCase);
            }
            catch { return false; }
        }

        private async Task UpdateItalianTranslation()
        {
            var assets = Path.Combine(Program.repoDir, "assets");
            var local = Path.Combine(assets, "dialogue_it.txt");
            if (!GameBuilt || !ItalianSelected() || !File.Exists(local) || !File.Exists(Path.Combine(assets, "font_it.png")))
                return;
            var remote = await Task.Run(SettingsWindow.DownloadItalianTranslation);
            if (remote == null || building || running || translating)
                return;
            byte[] old;
            try
            {
                old = File.ReadAllBytes(local);
                if (old.AsSpan().SequenceEqual(remote))
                    return;
            }
            catch { return; }

            translating = true;
            UpdateTexts();
            try
            {
                var tmp = local + ".tmp";
                File.WriteAllBytes(tmp, remote);
                File.Move(tmp, local, true);
                var langs = IniFile.AvailableLanguages();
                if (langs.Length > 0 &&
                    runProcess("cmd.exe", @"/C cd .\assets && .\python.exe restool.py --languages=" + string.Join(",", langs)))
                    File.WriteAllBytes(local, old);
            }
            catch
            {
                try { File.WriteAllBytes(local, old); } catch { }
            }
            finally
            {
                translating = false;
                UpdateTexts();
            }
        }

        private static RepoState ReadRepo(bool fetch)
        {
            try
            {
                using var repo = new Repository(Program.repoDir);
                bool online = true;
                // Controlla se nel repository ci sono novita' (senza connessione si va avanti)
                if (fetch)
                {
                    try
                    {
                        var remote = repo.Network.Remotes["origin"];
                        Commands.Fetch(repo, remote.Name, remote.FetchRefSpecs.Select(x => x.Specification), null, null);
                    }
                    catch
                    {
                        online = false;
                    }
                }
                int behind = repo.Head.TrackingDetails.BehindBy ?? 0;
                var sha = repo.Head.Tip?.Sha ?? "";
                int modified = SourceChanges(repo);
                // exe lento (TCC) e nella release quello veloce dello stesso commit:
                // succede a chi ha aggiornato prima che l'exe fosse caricato. Con
                // sorgenti modificati a mano l'exe della release non e' il loro
                bool fast = online && behind == 0 && modified == 0 && sha.Length > 0 && GameBuilt &&
                    GameExe.IsSlowBuild(Path.Combine(Program.repoDir, "zelda3.exe")) && GameExe.Available(sha);
                return new(true, online, behind, modified, sha.Length > 7 ? sha[..7] : sha, fast);
            }
            catch
            {
                return new(false, true, 0, 0, "");
            }
        }

        // Sorgenti modificati a mano. zelda3.ini non conta: cambia a ogni salvataggio
        // delle impostazioni e il launcher lo conserva durante l'aggiornamento.
        private static int SourceChanges(Repository repo)
        {
            int n = 0;
            foreach (var entry in repo.RetrieveStatus(new StatusOptions { IncludeUntracked = false }))
            {
                if (entry.State != FileStatus.Unaltered && entry.State != FileStatus.Ignored && entry.FilePath != "zelda3.ini")
                    n++;
            }
            return n;
        }

        // Link sprite (LinkGraphics) missing or not valid: the launcher says so
        // in its own window and stops using it, so the game starts with the
        // classic Link (the game has its own Windows warning when started
        // without the launcher). Same checks as ParseLinkGraphics in main.c.
        private static void CheckLinkSprite()
        {
            try
            {
                var iniPath = IniFile.UserIni;
                if (!File.Exists(iniPath))
                    return;
                var ini = IniFile.Load(iniPath);
                var link = ini.Sections.ContainsSection("Graphics") ? ini["Graphics"]["LinkGraphics"]?.Trim() : null;
                if (string.IsNullOrEmpty(link))
                    return;
                var path = Path.Combine(Program.repoDir, link);
                bool missing = !File.Exists(path);
                if (!missing && IsValidSprite(File.ReadAllBytes(path)))
                    return;
                string text = Lang.Italian
                    ? (missing ? "Lo sprite non è stato trovato. Verificare che non sia stato spostato, rinominato o eliminato." : "Lo sprite non è valido.") +
                      "\nVerrà usato l'aspetto classico di Link."
                    : (missing ? "The sprite was not found. Check that it has not been moved, renamed or deleted." : "The sprite is not valid.") +
                      "\nLink's classic look will be used.";
                DarkMessage.Show(text + "\n(" + link + ")", "", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                ini["Graphics"].RemoveKey("LinkGraphics");
                IniFile.Save(iniPath, ini);
            }
            catch
            {
            }
        }

        private static bool IsValidSprite(byte[] f)
        {
            if (f.Length < 27 || f[0] != 'Z' || f[1] != 'S' || f[2] != 'P' || f[3] != 'R')
                return false;
            long pixelOffs = BitConverter.ToUInt32(f, 9), pixelLength = BitConverter.ToUInt16(f, 13);
            long paletteOffs = BitConverter.ToUInt32(f, 15), paletteLength = BitConverter.ToUInt16(f, 19);
            return pixelOffs + pixelLength <= f.Length && paletteOffs + paletteLength <= f.Length && pixelLength == 0x7000;
        }

        private void launch_click(object sender, EventArgs e)
        {
            CheckLinkSprite();
            running = true;
            UpdateTexts();

            this.WindowState = FormWindowState.Minimized;
            bool failed = runProcess("cmd.exe", "/C zelda3.exe");

            // la lingua puo' essere cambiata dal menu del gioco
            running = false;
            Lang.Load();
            Relocalize();

            this.WindowState = FormWindowState.Normal;
            if (failed)
                ShowGameError(gameErrorCode, gameErrorText);
        }

        // The game closed with an error: the launcher explains it in its own
        // window and language, and offers the way out when there is one
        private void ShowGameError(string? code, string? text)
        {
            bool it = Lang.Italian;
            string? detail = null;
            if (code != null && code.IndexOf(' ') is int sp && sp > 0)
            {
                detail = code.Substring(sp + 1);
                code = code.Substring(0, sp);
            }

            switch (code)
            {
                case "assets_missing":
                case "assets_invalid":
                case "assets_corrupt":
                    {
                        string what = code switch
                        {
                            "assets_missing" => it ? "Il gioco non è partito perché manca il file dei dati del gioco (zelda3_assets.dat)."
                                                   : "The game did not start because the game data file (zelda3_assets.dat) is missing.",
                            "assets_invalid" => it ? "Il gioco non è partito perché il file dei dati del gioco (zelda3_assets.dat) non è di questa versione del gioco."
                                                   : "The game did not start because the game data file (zelda3_assets.dat) does not belong to this version of the game.",
                            _ => it ? "Il gioco non è partito perché il file dei dati del gioco (zelda3_assets.dat) è danneggiato."
                                    : "The game did not start because the game data file (zelda3_assets.dat) is damaged.",
                        };
                        string ask = it ? "\n\nVuoi ricrearlo adesso dalla ROM?" : "\n\nDo you want to make it again now from the ROM?";
                        if (DarkMessage.Show(what + ask, "", MessageBoxButtons.YesNo, MessageBoxIcon.Error) == DialogResult.Yes)
                            RemakeAssets();
                        break;
                    }
                case "opengl":
                    {
                        string msg = it
                            ? "Il gioco non è partito perché la scheda video di questo computer non supporta OpenGL 3.3, che serve all'uscita video OpenGL.\n\n" +
                              "Vuoi passare all'uscita video SDL? Il gioco funziona lo stesso, ma senza gli shader e senza la Triforza e i Cristalli in 3D."
                            : "The game did not start because the graphics card of this computer does not support OpenGL 3.3, which the OpenGL video output needs.\n\n" +
                              "Do you want to switch to the SDL video output? The game works the same, but without shaders and without the 3D Triforce and Crystals.";
                        if (DarkMessage.Show(msg, "", MessageBoxButtons.YesNo, MessageBoxIcon.Error) == DialogResult.Yes)
                        {
                            try
                            {
                                var iniPath = IniFile.UserIni;
                                var ini = IniFile.Load(iniPath);
                                if (!ini.Sections.ContainsSection("Graphics"))
                                    ini.Sections.AddSection("Graphics");
                                ini["Graphics"]["OutputMethod"] = "SDL";
                                IniFile.Save(iniPath, ini);
                                DarkMessage.Show(it ? "Uscita video impostata su SDL. Premi Gioca per avviare il gioco."
                                                    : "Video output set to SDL. Press Play to start the game.",
                                    "", MessageBoxButtons.OK, MessageBoxIcon.Information);
                            }
                            catch (Exception ex)
                            {
                                DarkMessage.Show(Lang.T("Unable to save zelda3.ini:\n\n") + ex.Message, Lang.T("Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                            }
                        }
                        break;
                    }
                case "savestate":
                    DarkMessage.Show(it
                        ? "Il gioco si è chiuso perché il salvataggio rapido che hai caricato è danneggiato." +
                          "\n\nLe partite normali non sono state toccate. Per sostituire il salvataggio rapido basta salvare di nuovo nello stesso posto." +
                          (detail != null ? "\n(" + detail + ")" : "")
                        : "The game closed because the quick save you loaded is damaged." +
                          "\n\nYour normal game files have not been touched. To replace the quick save, just save again in the same slot." +
                          (detail != null ? "\n(" + detail + ")" : ""),
                        "", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    break;
                default:
                    Lang.Show("Error occurred while launching Zelda 3.\n\n" + (text != null ? text + "\n\n" : "") +
                        "Please refer to " + Path.Combine(Program.currentDirectory, "zelda3.log") + " for further details.");
                    break;
            }
        }

        // zelda3_assets.dat again from the ROM, as in the build: when the ROM or
        // Python are not there any more the whole repair does it (it asks for the ROM)
        private void RemakeAssets()
        {
            if (!File.Exists(Path.Combine(Program.repoDir, "zelda3.sfc")) ||
                !File.Exists(Path.Combine(Program.repoDir, "assets", "python.exe")))
            {
                RunBuild(Lang.T("Repair"));
                return;
            }
            building = true;
            UpdateTexts();
            progressCompile.Value = 0;
            progressCompile.Visible = true;
            labelCompileStatus.Visible = true;
            LayoutControls();
            try
            {
                if (ExtractAssets())
                    DarkMessage.Show(Lang.Italian ? "Dati del gioco ricreati. Premi Gioca per avviare il gioco."
                                                  : "Game data made again. Press Play to start the game.",
                        "", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            finally
            {
                building = false;
                progressCompile.Visible = false;
                labelCompileStatus.Visible = false;
                LayoutControls();
                RefreshStatus(fetch: false);
            }
        }

        private void settings_click(object sender, EventArgs e)
        {
            CheckLinkSprite();
            SettingsRequest request;
            using (var window = new SettingsWindow())
            {
                window.ShowDialog(this);
                request = window.Request;
            }

            // La lingua del launcher segue quella dei dialoghi salvata in zelda3.ini
            Lang.Load();
            Relocalize();

            if (request == SettingsRequest.Rebuild)
                RunBuild(Lang.T("Re-build"));
            else
                RefreshStatus(fetch: false);
        }

        private void build_Click(object sender, EventArgs e)
        {
            if (repoState.Exists && repoState.Behind == 0 && repoState.FastExe && GameBuilt)
            {
                DownloadFastExe();
                return;
            }
            RunBuild(Lang.T(!repoState.Exists ? "Download" : GameBuilt ? "Update" : "Repair"));
        }

        // Solo lo scambio dell'exe lento con quello veloce: sorgenti, dati del
        // gioco e impostazioni restano come sono
        private void DownloadFastExe()
        {
            building = true;
            UpdateTexts();
            try
            {
                if (!GameExe.TryDownload())
                    Lang.Show("Unable to download the faster zelda3.exe.\n\nPlease refer to " + Path.Combine(Program.currentDirectory, "zelda3.log") + " for further details.");
            }
            finally
            {
                building = false;
                RefreshStatus(fetch: false);
            }
        }

        private void RunBuild(string action)
        {
            // Il ripristino del repository riporta i sorgenti allo stato scaricato:
            // le modifiche fatte a mano ai file del repository andrebbero perse.
            if (Directory.Exists(Program.repoDir))
            {
                int modified = 0;
                try
                {
                    using (var repo = new Repository(Program.repoDir))
                        modified = SourceChanges(repo);
                }
                catch { }
                if (modified > 0)
                {
                    var answer = Lang.Show("The zelda3 folder contains local changes to the source files.\n\n" +
                        action + " will reset the source files to the original repository and these changes will be lost.\n\n" +
                        "Do you want to continue?", "Local changes", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
                        MessageBoxDefaultButton.Button2);
                    if (answer == DialogResult.No) return;
                }
            }

            building = true;
            UpdateTexts();
            try
            {
                Build();
            }
            finally
            {
                building = false;
                progressCompile.Visible = false;
                labelCompileStatus.Visible = false;
                LayoutControls();
                File.AppendAllText(Program.currentDirectory + "\\zelda3.log", "\n\n\n\n");
                RefreshStatus(fetch: false);
            }
        }

        private void Build()
        {
            using (progressForm cloneRepo = new progressForm("Repository Download", "Downloading a fresh copy of the zelda3 repository..."))
            {
                cloneRepo.ShowDialog(this);
            }

            // scaricamento non riuscito: senza i sorgenti non si va avanti
            if (!progressForm.RepoUsable(Program.repoDir)) return;

            using (progressForm copyROM = new progressForm("Copying ROM File", "Copying ROM file to proper directory..."))
            {
                copyROM.ShowDialog(this);
            }

            if (!File.Exists(Path.Combine(Program.repoDir, "zelda3.sfc")))
            {
                Lang.Show("No ROM provided. Process cancelled.", "No ROM", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }

            using (progressForm downloadTCC = new progressForm("Downloading TCC", "Downloading TCC build tools..."))
            {
                downloadTCC.ShowDialog(this);
            }

            using (progressForm downloadSDL2 = new progressForm("Downloading SDL2", "Downloading SDL2..."))
            {
                downloadSDL2.ShowDialog(this);
            }

            using (progressForm downloadPython = new progressForm("Downloading Python", "Downloading Python..."))
            {
                downloadPython.ShowDialog(this);
            }

            using (progressForm downloadPip = new progressForm("Downloading pip", "Downloading pip..."))
            {
                downloadPip.ShowDialog(this);
            }

            progressCompile.Visible = true;
            labelCompileStatus.Visible = true;
            progressCompile.Value = 0;
            LayoutControls();

            var pythonEXE = @".\assets\python.exe";
            var python311 = @".\zelda3\assets\python311._pth";
            var python311Old = @".\zelda3\assets\python311._pth.old";

            File.AppendAllText(Program.currentDirectory + "\\zelda3.log", "Starting commandline processess...");

            Step("Modifying python311._pth...");
            // Modify python311._pth to allow for pip installation
            File.Move(python311, python311Old);
            using (var pythonFile = File.AppendText(python311))
            {
                foreach (var line in File.ReadLines(python311Old))
                {
                    if (line == "#import site") pythonFile.WriteLine("import site");
                    else pythonFile.WriteLine(line);
                }
            }
            File.Delete(python311Old);

            // Download pip
            Step("Downloading pip...");
            if (runProcess("cmd.exe", "/C " + pythonEXE + @" .\assets\get-pip.py"))
            {
                Lang.Show("Error occurred while downloding pip.\n\nPlease refer to " + Path.Combine(Program.currentDirectory, "zelda3.log") + " for further details.");
                return;
            }

            // Install dependencies
            Step("Installing dependencies...");
            if (runProcess("cmd.exe", @"/C " + pythonEXE + " -m pip install --upgrade pip pillow pyyaml"))
            {
                Lang.Show("Error occurred while installing/updating dependencies.\n\nPlease refer to " + Path.Combine(Program.currentDirectory, "zelda3.log") + " for further details.");
                return;
            }

            if (!ExtractAssets())
                return;

            // Se su GitHub c'e' l'exe veloce (MSVC) di questo commit si usa quello
            Step("Downloading zelda3.exe...");
            if (GameExe.TryDownload())
            {
                progressCompile.Value += 2;
            }
            else
            {
                // Need to make some small modifications to bat before exectuting
                Step("Modifying installation bat...");
                var batOld = Path.Combine(Program.repoDir, "run_with_tcc.bat");
                var batNew = Path.Combine(Program.repoDir, "radzprower.bat");
                using (var pythonFile = File.AppendText(batNew))
                {
                    foreach (var line in File.ReadLines(batOld))
                    {
                        if (line != "pause" && line != "echo Running..." && line != "zelda3.exe") pythonFile.WriteLine(line);
                    }
                }

                // build zelda3.exe
                Step("Building zelda3.exe...");
                if (runProcess("cmd.exe", @"/C radzprower.bat"))
                {
                    Lang.Show("Error occurred while building executable.\n\nPlease refer to " + Path.Combine(Program.currentDirectory, "zelda3.log") + " for further details.");
                    return;
                }
            }

            // zelda3.ini si sistema sul posto (senza spostarlo e senza creare una
            // seconda riga Language); se manca si rimette quello predefinito
            Step("Modifying zelda3.ini...");
            var iniFile = IniFile.UserIni;
            if (File.Exists(iniFile)) IniFile.PrepareInPlace(iniFile);
            else IniFile.RestoreDefaults(iniFile);
        }

        // zelda3_assets.dat from the ROM, with the languages that are ready
        private bool ExtractAssets()
        {
            // Extract assets
            Step("Extracting assets...");
            if (runProcess("cmd.exe", @"/C cd .\assets && .\python.exe restool.py --extract-from-rom"))
            {
                Lang.Show("Error occurred while extracting resources.\n\nPlease refer to " + Path.Combine(Program.currentDirectory, "zelda3.log") + " for further details.");
                return false;
            }

            // The extraction builds only English: the languages that are ready are
            // added (Italian always, when the translation is there), otherwise
            // after every update the dialogues would go back to English
            var assetsDir = Path.Combine(Program.repoDir, "assets");
            SettingsWindow.FetchItalianTranslation(Path.Combine(assetsDir, "dialogue_it.txt"));
            if (File.Exists(Path.Combine(assetsDir, "dialogue_it.txt")) && !File.Exists(Path.Combine(assetsDir, "font_it.png")))
                runProcess("cmd.exe", @"/C cd .\assets && .\python.exe make_font_it.py");
            var langs = IniFile.AvailableLanguages().Where(l => l != "it" || File.Exists(Path.Combine(assetsDir, "font_it.png"))).ToArray();
            if (langs.Length > 0 &&
                runProcess("cmd.exe", @"/C cd .\assets && .\python.exe restool.py --languages=" + string.Join(",", langs)))
            {
                Lang.Show("Error occurred while generating language files.\n\nPlease refer to " + Path.Combine(Program.currentDirectory, "zelda3.log") + " for further details.");
                return false;
            }
            return true;
        }

        private void Step(string text)
        {
            progressCompile.Value++;
            labelCompileStatus.Text = Lang.T(text);
            labelCompileStatus.Refresh();
            progressCompile.Refresh();
        }

        //
        // Finestra
        //

        private readonly TriforceLogo logo = new();
        private readonly Label heading = new() { Text = "A Link to the Past HD", AutoSize = false, TextAlign = ContentAlignment.MiddleCenter, Font = new Font("Segoe UI", 13F, FontStyle.Bold), ForeColor = Color.White };
        private readonly Label caption = new() { Text = "ZELDA 3 LAUNCHER", AutoSize = false, TextAlign = ContentAlignment.MiddleCenter, Font = Theme.Caption, ForeColor = Theme.Muted };
        private StatusPanel status = null!;

        private void InitializeComponent()
        {
            System.ComponentModel.ComponentResourceManager resources = new System.ComponentModel.ComponentResourceManager(typeof(MainForm));
            this.launch = new FlatButton { Style = FlatButton.Kind.Primary, Height = 54, Font = new Font("Segoe UI", 12F, FontStyle.Bold), Radius = 11, TabIndex = 0 };
            this.settings = new FlatButton { Height = 40, TabIndex = 1 };
            this.build = new FlatButton { Height = 40, TabIndex = 2 };
            this.labelCompileStatus = new Label { AutoSize = false, TextAlign = ContentAlignment.MiddleLeft, ForeColor = Theme.Muted, Font = Theme.Small, Visible = false };
            this.progressCompile = new SlimProgress { Maximum = 8, Visible = false };
            this.status = new StatusPanel(this);
            this.SuspendLayout();

            this.launch.Click += new System.EventHandler(this.launch_click);
            this.settings.Click += new System.EventHandler(this.settings_click);
            this.build.Click += new System.EventHandler(this.build_Click);

            Theme.Window(this);
            this.Controls.AddRange(new Control[] { logo, heading, caption, launch, settings, build, labelCompileStatus, progressCompile, status });
            this.Icon = ((System.Drawing.Icon)(resources.GetObject("$this.Icon")));
            this.Text = "Zelda 3 Launcher HD";
            this.FormBorderStyle = FormBorderStyle.FixedSingle;
            this.MaximizeBox = false;
            this.Name = "MainForm";
            this.StartPosition = System.Windows.Forms.FormStartPosition.CenterScreen;
            this.AutoScaleMode = AutoScaleMode.Dpi;
            LayoutControls();
            this.ResumeLayout(false);
        }

        private void LayoutControls()
        {
            const int w = 300, pad = 22;
            logo.Location = new Point((w - logo.Width) / 2, 22);
            heading.SetBounds(0, logo.Bottom + 8, w, 28);
            caption.SetBounds(0, heading.Bottom, w, 18);
            launch.SetBounds(pad, caption.Bottom + 18, w - 2 * pad, launch.Height);
            settings.SetBounds(pad, launch.Bottom + 10, w - 2 * pad, settings.Height);
            build.SetBounds(pad, settings.Bottom + 10, w - 2 * pad, build.Height);
            int y = build.Bottom + 14;
            if (progressCompile.Visible)
            {
                labelCompileStatus.SetBounds(pad, y, w - 2 * pad, 20);
                progressCompile.SetBounds(pad, labelCompileStatus.Bottom + 2, w - 2 * pad, 8);
                y = progressCompile.Bottom + 14;
            }
            status.SetBounds(pad, y, w - 2 * pad, 76);
            ClientSize = new Size(w, status.Bottom + pad);
        }

        // Riquadro in basso: versione del gioco, modifiche locali, versione del launcher
        private class StatusPanel : Control
        {
            private readonly MainForm form;

            public StatusPanel(MainForm form)
            {
                this.form = form;
                SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
                SetStyle(ControlStyles.Selectable, false);
                TabStop = false;
            }

            protected override void OnPaint(PaintEventArgs e)
            {
                var g = e.Graphics;
                g.Clear(Theme.Back);
                Theme.Smooth(g);
                Theme.FillRound(g, Theme.Deep, new RectangleF(0, 0, Width - 1, Height - 1), 10);

                var s = form.repoState;
                int y = 10;
                void Line(params (string text, Font font, Color color)[] parts)
                {
                    int x = 12;
                    foreach (var (text, font, color) in parts)
                    {
                        TextRenderer.DrawText(g, text, font, new Point(x, y), color, TextFormatFlags.NoPadding);
                        x += TextRenderer.MeasureText(g, text, font, Size.Empty, TextFormatFlags.NoPadding).Width;
                    }
                    y += 19;
                }

                if (s.Exists)
                    Line((Lang.T("Game") + ": ", Theme.Body, Theme.Muted), (s.Sha, Theme.Bold, Color.White));
                else
                    Line((Lang.T("Game") + ": ", Theme.Body, Theme.Muted), (Lang.T("not downloaded"), Theme.Body, Theme.Warn));

                if (s.Modified > 0)
                    Line(new[] { (s.Modified == 1 ? Lang.T("Modified locally (1 file)") : string.Format(Lang.T("Modified locally ({0} files)"), s.Modified), Theme.Body, Theme.Warn) });
                else if (s.Exists && !GameBuilt)
                    Line(new[] { (Lang.T("Not built yet"), Theme.Body, Theme.Warn) });
                else if (s.Exists)
                    Line(new[] { (Lang.T("No local changes"), Theme.Body, Theme.Muted) });
                else
                    Line(new[] { (Lang.T("Press Download to get the game"), Theme.Body, Theme.Muted) });

                var v = System.Reflection.Assembly.GetExecutingAssembly().GetName().Version ?? new System.Version(0, 0, 0);
                Line(("Launcher: ", Theme.Body, Theme.Muted), (v.ToString(3), Theme.Bold, Color.White),
                    (" · .NET " + Environment.Version.Major, Theme.Body, Theme.Muted));
            }
        }

        public Boolean runProcess(string filename, string arguments)
        {
            var logFile = Program.currentDirectory + "\\zelda3.log";

            bool createdNew;
            var waitHandle = new EventWaitHandle(false, EventResetMode.AutoReset, "console process", out createdNew);
            var signaled = false;

            if(!createdNew)
            {
                waitHandle.Set();
            }

            File.AppendAllText(logFile, "\n" + DateTime.Now.ToString() + "\n----------------------------\n");

            File.AppendAllText(logFile, "Executing via " + filename + ":\n " + arguments + "\n");

            ProcessStartInfo sInfo = new ProcessStartInfo();
            sInfo.FileName = filename;
            sInfo.Arguments = arguments;
            sInfo.WorkingDirectory = Program.repoDir;
            sInfo.RedirectStandardOutput = true;
            sInfo.RedirectStandardError = true;
            sInfo.UseShellExecute = false;
            sInfo.CreateNoWindow = true;
            // started by the launcher the game shows no error windows of its own:
            // it writes "LauncherError: <code>" and the launcher explains it
            sInfo.EnvironmentVariables["ZELDA3_LAUNCHER"] = "1";
            gameErrorCode = gameErrorText = null;

            Process process = new Process();
            process.StartInfo = sInfo;
            processes.Add(process);

            while (!IsHandleCreated)
            {
                this.CreateHandle();
            }

            process.OutputDataReceived += new DataReceivedEventHandler((s, e) =>
            {
                this.BeginInvoke(new MethodInvoker(() =>
                {
                    File.AppendAllText(logFile, e.Data + "\n");
                }));
            });

            process.ErrorDataReceived += new DataReceivedEventHandler((s, e) =>
            {
                if (e.Data != null && e.Data.StartsWith("LauncherError: "))
                    gameErrorCode = e.Data.Substring(15).Trim();
                else if (e.Data != null && e.Data.StartsWith("Error: "))
                    gameErrorText = e.Data.Substring(7).Trim();
                this.BeginInvoke(new MethodInvoker(() =>
                {
                    File.AppendAllText(logFile, e.Data + "\n");
                }));
            });

            process.Start();
            process.BeginOutputReadLine();
            process.BeginErrorReadLine();
            do
            {
                Application.DoEvents();

                signaled = waitHandle.WaitOne(TimeSpan.FromSeconds(1));
            } while (!process.HasExited);
            process.WaitForExit();  // the last lines of its output are read too

            processes.Remove(process);

            if (process.ExitCode > 0)
            {
                return true;
            }

            process.Close();

            File.AppendAllText(logFile, "\n");

            if (File.Exists(logFile))
            {
                var fileInfo = new FileInfo(logFile);

                while (fileInfo.Length > (51200))
                {
                    var lines = File.ReadLines(logFile).ToArray();

                    File.WriteAllLines(logFile, lines.Skip(1).ToArray());

                    fileInfo = new FileInfo(logFile);
                }
            }

            return false;
        }

        List<Process> processes = new List<Process>();

        // The error the game wrote before closing: its code for the launcher
        // ("LauncherError: <code> [detail]") and its own text ("Error: ...")
        private volatile string? gameErrorCode, gameErrorText;
    }
}
