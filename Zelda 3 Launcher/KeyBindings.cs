using IniParser.Model;
using SDL2;
using System.Drawing.Drawing2D;
using System.Runtime.InteropServices;

namespace Zelda_3_Launcher
{
    // Tasti di zelda3.ini (sezioni KeyMap e GamepadMap) per la scheda Controlli
    // delle impostazioni. Il tasto si legge dentro la finestra: la tastiera dai
    // messaggi di Windows, convertita nei nomi di SDL che legge zelda3.exe, il
    // controller da SDL. Esc annulla; dopo 5 secondi resta il tasto di prima.
    internal class KeyBindings
    {
        private const double kWait = 5;
        // at the bottom of the window while nothing is pointed at (SettingsWindow too)
        public const string kHint = "Click a box and press the key or button to assign. Hover over an item for details. A command can have a key and a controller button: right click takes the button away.";
        // grilletto premuto oltre meta' corsa, poi lasciato (valori da 0 a 32767)
        private const short kTriggerPressed = 16000, kTriggerReleased = 4000;

        private IniData settings = new();
        private readonly string iniFile = IniFile.UserIni;
        private MyController? controller;
        private bool loaded, touched;
        private int inputType;  // 0 tastiera, 1 controller

        public readonly ControllerView View;
        public readonly KeyChip Reset = new(), Pause = new(), WindowBigger = new(), WindowSmaller = new(),
            VolumeUp = new(), VolumeDown = new(), Life = new(), Keys = new(), NoClip = new(), KillLink = new(), Turbo = new(),
            Renderer = new(), Fps = new(), ReplayTurbo = new(), StopReplay = new(), Rewind = new(),
            ZoomIn = new() { Signs = true }, ZoomOut = new() { Signs = true };
        public ToggleSwitch Dim = null!;

        // Titolo e testo da mostrare in fondo alla finestra mentre si aspetta il tasto
        public Action<string, string>? Status;
        public bool Changed => touched;
        // LT or RT has a keyboard key: the options for LT and RT work as with a
        // controller that has them (Host_TriggersAvailable in the game)
        public event Action? Lr2Changed;
        public bool KeyboardLr2 => inputType == 0
            ? View.LT.Key.Length > 0 || View.RT.Key.Length > 0
            : (settings["KeyMap"]["LT"] ?? "").Length > 0 || (settings["KeyMap"]["RT"] ?? "").Length > 0;
        public static bool HasKeyboardLr2(IniData ini) =>
            (ini["KeyMap"]["LT"] ?? "").Trim().Length > 0 || (ini["KeyMap"]["RT"] ?? "").Trim().Length > 0;

        public KeyBindings()
        {
            View = new ControllerView();
            View.Input.SelectedIndexChanged += (s, e) => SwitchInput();
            View.AssignAll.Click += (s, e) => AssignAll();
            View.Defaults.Click += (s, e) => RestoreDefaults();
            foreach (var chip in View.Chips.Append(View.LT).Append(View.RT)) chip.Click += (s, e) => Start((KeyChip)s!);
            // right click takes the key away from LT and RT (the only ones that
            // may have none); on the controller it puts back the trigger
            foreach (var chip in new[] { View.LT, View.RT })
                chip.Cleared += (s, e) =>
                {
                    Cancel();
                    touched = true;
                    if (inputType == 1)
                    {
                        var trigger = s == View.LT ? "LT" : "RT";
                        TakePadButton((KeyChip)s!, trigger);
                        ((KeyChip)s!).Key = trigger;
                        RefreshPadTriggers();
                    }
                    Lr2Changed?.Invoke();
                };
            foreach (var chip in Commands) chip.Click += (s, e) => Start((KeyChip)s!);
            // Pausa senza modificatori: con Shift davanti e' la pausa che scurisce
            Pause.Modifiers = false;
            foreach (var chip in Commands) chip.Command = true;
            // right click takes the controller button away from a command, the key stays
            foreach (var chip in Commands)
                chip.Cleared += (s, e) =>
                {
                    Cancel();
                    touched = true;
                    SetPadButton((KeyChip)s!, "");
                };
        }

        // The commands with a box and their names in zelda3.ini, the same for
        // the key ([KeyMap]) and for the controller button ([GamepadMap])
        private IEnumerable<(KeyChip chip, string name)> CommandNames => new[]
        {
            (Reset, "Reset"), (Pause, dimLoaded ? "PauseDimmed" : "Pause"), (WindowBigger, "WindowBigger"), (WindowSmaller, "WindowSmaller"),
            (VolumeUp, "VolumeUp"), (VolumeDown, "VolumeDown"), (Life, "CheatLife"), (Keys, "CheatKeys"), (NoClip, "CheatWalkThroughWalls"),
            (KillLink, "CheatKillLink"), (Turbo, "Turbo"), (ReplayTurbo, "ReplayTurbo"), (StopReplay, "StopReplay"),
            (Renderer, "ToggleRenderer"), (Fps, "DisplayPerf"), (Rewind, "Rewind"), (ZoomIn, "ZoomIn"), (ZoomOut, "ZoomOut"),
        };
        private IEnumerable<KeyChip> Commands => CommandNames.Select(c => c.chip);
        private bool dimLoaded;  // the pause in zelda3.ini is the one that dims

        //
        // Lettura e scrittura
        //

        // Alla prima apertura della scheda: controller e zelda3.ini
        public void EnsureLoaded()
        {
            if (loaded) return;
            controller ??= new MyController();
            View.Input.SetEnabled(1, controller.connected);
            inputType = controller.connected ? 1 : 0;
            View.Input.SelectedIndex = inputType;
            Load();
            loaded = true;
        }

        // A controller attached or detached while the window is open
        // (SettingsWindow, WM_DEVICECHANGE): the Controller choice follows it,
        // and the side shown is the one of the tab opened now
        public void PadPlugged(bool connected)
        {
            if (!loaded || controller == null) return;
            ShowPadButtons();  // with the names of the one connected now
            if (connected == controller.connected) return;
            controller.connected = connected;
            View.Input.SetEnabled(1, connected);
            View.Input.SelectedIndex = connected ? 1 : 0;  // SwitchInput
        }

        // Rilegge l'ini (dopo il ripristino delle impostazioni)
        public void Reload()
        {
            if (!loaded) return;
            Cancel();
            Load();
            touched = false;
        }

        private void Load()
        {
            if (!File.Exists(iniFile))
                IniFile.RestoreDefaults(iniFile);
            settings = IniFile.Load(iniFile);
            // missing, they are the game's (RegisterDefaultKeys)
            var map = settings["GamepadMap"];
            map["Controls"] ??= "DpadUp, DpadDown, DpadLeft, DpadRight, Back, Start, B, A, Y, X, Lb, Rb";
            map["HdMenu"] ??= "R3";
            ShowAll();
        }

        private void ShowAll()
        {
            ShowPad();
            var k = settings["KeyMap"];
            Life.Key = k["CheatLife"];
            Keys.Key = k["CheatKeys"];
            NoClip.Key = k["CheatWalkThroughWalls"];
            // tasto nuovo: negli ini di prima manca, vale quello del gioco
            KillLink.Key = k["CheatKillLink"] ?? "Ctrl+k";
            StopReplay.Key = k["StopReplay"];
            Reset.Key = k["Reset"];
            Turbo.Key = k["Turbo"];
            ReplayTurbo.Key = k["ReplayTurbo"];
            WindowBigger.Key = k["WindowBigger"];
            WindowSmaller.Key = k["WindowSmaller"];
            VolumeUp.Key = k["VolumeUp"];
            VolumeDown.Key = k["VolumeDown"];
            Renderer.Key = k["ToggleRenderer"] ?? "r";
            Fps.Key = k["DisplayPerf"] ?? "f";
            // tasto nuovo: negli ini di prima manca, M se nessun altro comando lo usa
            // (come fa il gioco), altrimenti nessun tasto
            Rewind.Key = k["Rewind"] ?? (KeyInUse(k, "m") ? "" : "m");
            // new keys too: missing, they are the game's, each if it is free
            string Free(params string[] keys) => string.Join(", ", keys.Where(key => !KeyInUse(k, key)));
            ZoomIn.AllKeys = k["ZoomIn"] ?? Free("+", "=", "Keypad +");
            ZoomOut.AllKeys = k["ZoomOut"] ?? Free("-", "Keypad -");

            // Pause e PauseDimmed: quella con Shift davanti e' l'altra
            bool dim = k["Pause"]?.Contains("Shift") == true;
            Dim.Checked = dimLoaded = dim;
            Pause.Key = dim ? k["PauseDimmed"] : k["Pause"];
            MoveOldButtons();
            ShowPadButtons();
        }

        // The controller button of each command, next to its key
        private void ShowPadButtons()
        {
            var map = settings["GamepadMap"];
            foreach (var (chip, name) in CommandNames)
                chip.Pad = (map[name] ?? "").Split(',').Select(p => p.Trim()).FirstOrDefault(p => p.Length > 0) ?? "";
        }

        // Names only of controller buttons (A, B, X and Y are also keys)
        private static readonly HashSet<string> kOnlyPad = new(StringComparer.OrdinalIgnoreCase)
        {
            "Back", "Guide", "Start", "L3", "R3", "Lb", "Rb", "L1", "R1", "LT", "RT", "DpadUp", "DpadDown", "DpadLeft", "DpadRight",
        };

        // Up to launcher 1.9.5 a controller button chosen for a command was
        // written among the keys, where the game does not know it: it goes to
        // its place, if it is free, and the command has its first key back
        private void MoveOldButtons()
        {
            var old = CommandNames.Where(c => kOnlyPad.Contains(c.chip.Key)).ToList();
            if (old.Count == 0) return;
            var map = settings["GamepadMap"];
            var defaults = IniFile.DefaultsText(allowDownload: false);
            var first = defaults == null ? null : IniFile.Parse(defaults)["KeyMap"];
            foreach (var (chip, name) in old)
            {
                if ((map[name] ?? "").Length == 0 && !map.Any(d => HasButton(d.Value, chip.Key)))
                    map[name] = chip.Key;
                // (of the two pauses the one without Shift)
                var keys = (first?[chip == Pause ? "PauseDimmed" : name] ?? "").Split(',').Select(v => v.Trim());
                chip.AllKeys = string.Join(", ", keys.Where(v => v.Length > 0 && KeyOwner(chip, v) == null));
            }
            ShowPad();  // one of them may be LT or RT
        }

        // Il tasto e' gia' di un comando della sezione KeyMap (anche fra i tasti di gioco)
        private static bool KeyInUse(KeyDataCollection k, string key) =>
            k.Any(d => d.KeyName != "Rewind" && (d.Value ?? "").Split(',').Any(v => v.Trim().Equals(key, StringComparison.OrdinalIgnoreCase)));

        private string PadKey => inputType == 1 ? "GamepadMap" : "KeyMap";

        private void ShowPad()
        {
            var keys = (settings[PadKey]["Controls"] ?? "").Replace(" ", "").Split(",");
            for (int i = 0; i < View.Chips.Length; i++)
            {
                View.Chips[i].Key = i < keys.Length ? keys[i] : "";
                View.Chips[i].PadButton = inputType == 1;
            }
            if (inputType == 0 && View.Chips[4].Key.Contains("Shift")) View.Chips[4].Key = @"\";
            // LT and RT: on the keyboard keys of KeyMap, none at first; on the
            // controller buttons of GamepadMap, empty = the trigger itself
            var k = settings[PadKey];
            View.ShowTriggers(inputType == 1, (k["LT"] ?? "").Trim(), (k["RT"] ?? "").Trim());
            if (inputType == 1) RefreshPadTriggers();
        }

        // Pad button names of zelda3.ini compared as the game does (Lb = L1)
        private static string PadNorm(string b)
        {
            var s = b.Trim().ToLowerInvariant();
            return s == "l1" ? "lb" : s == "r1" ? "rb" : s;
        }

        // A list of [GamepadMap] has this button, not together with others (Back+Rb)
        private static bool HasButton(string? list, string button) =>
            (list ?? "").Split(',').Any(p => PadNorm(p) == PadNorm(button));

        // The 12 buttons, LT and RT: on the controller side the boxes have them
        // until KeepPad writes them, on the keyboard side they are in zelda3.ini
        private bool InBoxes(string name) => inputType == 1 && name.ToLowerInvariant() is "controls" or "lt" or "rt";

        // A button does one thing only. The one chosen last takes it and the
        // box or the command that had it is left without (HdMenu too); the
        // game's Esc menu does the same (Config_SetPadButtonForCmd). Returns
        // the name of the one that had it, null if it was free
        private string? TakePadButton(KeyChip chip, string button)
        {
            var b = PadNorm(button);
            string? had = null;
            if (inputType == 1)
                foreach (var other in View.Chips.Append(View.LT).Append(View.RT))
                    if (other != chip && PadNorm(other.Key) == b)
                    {
                        other.Key = "";
                        int i = Array.IndexOf(View.Chips, other);
                        had = i >= 0 ? View.ShownName(i) : other.Caption;
                    }
            var own = CommandNames.FirstOrDefault(c => c.chip == chip).name;
            var map = settings["GamepadMap"];
            foreach (var d in map.ToList())
            {
                if (InBoxes(d.KeyName) || d.KeyName.Equals(own, StringComparison.OrdinalIgnoreCase)) continue;
                // the others keep their place in the list: it says which one they are
                var parts = (d.Value ?? "").Split(',').Select(p => p.Trim()).ToList();
                int at = parts.FindIndex(p => PadNorm(p) == b);
                if (at < 0) continue;
                map[d.KeyName] = string.Join(", ", parts.Select(p => PadNorm(p) == b ? "" : p));
                had = d.KeyName.Equals("Controls", StringComparison.OrdinalIgnoreCase) && at < ControllerView.Names.Length
                    ? View.ShownName(at) : CommandCaption(d.KeyName);
            }
            ShowPadButtons();
            return had;
        }

        // Name on screen of a command of zelda3.ini (its own if it has no box)
        private string CommandCaption(string name)
        {
            if (name.Equals("HdMenu", StringComparison.OrdinalIgnoreCase)) return Lang.T("Options menu");
            var chip = CommandNames.FirstOrDefault(c => c.name.Equals(name, StringComparison.OrdinalIgnoreCase)).chip;
            return chip != null && chip.Caption.Length > 0 ? Lang.T(chip.Caption) : name;
        }

        // The controller button of a command ("" = none)
        private void SetPadButton(KeyChip chip, string button)
        {
            settings["GamepadMap"][CommandNames.First(c => c.chip == chip).name] = button;
            ShowPadButtons();
            if (inputType == 1) RefreshPadTriggers();
        }

        // LT/RT with no button: in the game it is the trigger, when no other
        // box or command uses it (otherwise LT or RT is on no button)
        private void RefreshPadTriggers()
        {
            foreach (var (chip, trigger) in new[] { (View.LT, "lt"), (View.RT, "rt") })
                if (chip.Key.Length == 0 && !View.Chips.Append(View.LT).Append(View.RT).Any(c => PadNorm(c.Key) == trigger) &&
                    !settings["GamepadMap"].Any(d => !InBoxes(d.KeyName) && HasButton(d.Value, trigger)))
                    chip.Key = trigger.ToUpperInvariant();
            View.UpdateMissing();
        }

        // Le due serie di tasti (tastiera e controller) restano in memoria:
        // passando dall'una all'altra non si perde niente, si salva tutto insieme
        private void KeepPad()
        {
            settings[PadKey]["Controls"] = string.Join(", ", View.Chips.Select(c => c.Key));
            if (inputType == 0)
            {
                settings["KeyMap"]["LT"] = View.LT.Key;
                settings["KeyMap"]["RT"] = View.RT.Key;
            }
            else
            {
                // the trigger itself (or no button) is written as nothing
                settings["GamepadMap"]["LT"] = PadNorm(View.LT.Key) == "lt" ? "" : View.LT.Key;
                settings["GamepadMap"]["RT"] = PadNorm(View.RT.Key) == "rt" ? "" : View.RT.Key;
            }
        }

        private void SwitchInput()
        {
            if (!loaded || View.Input.SelectedIndex == inputType) return;
            Cancel();
            KeepPad();
            inputType = View.Input.SelectedIndex;
            ShowPad();
        }

        public void Save()
        {
            if (!loaded) return;
            Cancel();
            KeepPad();
            var k = settings["KeyMap"];
            k["CheatLife"] = Life.Key;
            k["CheatKeys"] = Keys.Key;
            k["CheatWalkThroughWalls"] = NoClip.Key;
            k["CheatKillLink"] = KillLink.Key;
            k["StopReplay"] = StopReplay.Key;
            k["Reset"] = Reset.Key;
            k["Turbo"] = Turbo.Key;
            k["ReplayTurbo"] = ReplayTurbo.Key;
            k["WindowBigger"] = WindowBigger.Key;
            k["WindowSmaller"] = WindowSmaller.Key;
            k["VolumeUp"] = VolumeUp.Key;
            k["VolumeDown"] = VolumeDown.Key;
            k["ToggleRenderer"] = Renderer.Key;
            k["DisplayPerf"] = Fps.Key;
            k["Rewind"] = Rewind.Key;
            k["ZoomIn"] = ZoomIn.AllKeys;
            k["ZoomOut"] = ZoomOut.AllKeys;
            k["Pause"] = Dim.Checked ? "Shift+" + Pause.Key : Pause.Key;
            k["PauseDimmed"] = Dim.Checked ? Pause.Key : "Shift+" + Pause.Key;
            // the controller button too goes with the pause in use
            var map = settings["GamepadMap"];
            if (Dim.Checked != dimLoaded && (map.ContainsKey("Pause") || map.ContainsKey("PauseDimmed")))
                (map["Pause"], map["PauseDimmed"]) = (map["PauseDimmed"] ?? "", map["Pause"] ?? "");
            dimLoaded = Dim.Checked;
            IniFile.Save(iniFile, settings);
        }

        // Tasti predefiniti dall'ini della versione installata (si salvano con Salva)
        private void RestoreDefaults()
        {
            Cancel();
            var defaults = IniFile.DefaultsText();
            if (defaults == null)
            {
                Lang.Show("Unable to find the default zelda3.ini and unable to connect to the internet to download it.",
                    "No Connection", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            var backup = IniFile.Parse(defaults);
            foreach (var option in backup["KeyMap"]) settings["KeyMap"][option.KeyName] = option.Value;
            var map = settings["GamepadMap"];
            foreach (var option in backup["GamepadMap"]) map[option.KeyName] = option.Value;
            // the commands have no controller button at first
            foreach (var d in map.ToList())
                if (kShownKeys.Contains(d.KeyName) && !backup["GamepadMap"].ContainsKey(d.KeyName)) map[d.KeyName] = "";
            ShowAll();
            touched = true;
            Lr2Changed?.Invoke();
        }

        //
        // Attesa del tasto
        //

        private class Pending
        {
            public KeyChip Chip = null!;
            public string Original = "";
            public DateTime Stop;
            public bool LeftTrigger, RightTrigger;
            public TaskCompletionSource Done = new();
        }

        private Pending? capture;
        private readonly System.Windows.Forms.Timer timer = new() { Interval = 15 };
        private bool assigning, stopAssign;
        private bool timerHooked;

        private void Start(KeyChip chip)
        {
            if (assigning) return;
            _ = Capture(chip);
        }

        private Task Capture(KeyChip chip)
        {
            Cancel();
            touched = true;
            capture = new Pending { Chip = chip, Original = chip.Key, Stop = DateTime.Now.AddSeconds(kWait) };
            chip.Waiting = 1;
            View.Hot = chip;
            chip.Focus();

            string what = Lang.T(chip.Caption);
            bool pad = !chip.Command;
            Status?.Invoke(Lang.T("Press a key") + (what.Length > 0 ? " · " + what : ""),
                pad && inputType == 1 ? Lang.T("Press the controller button. Esc cancels, after 5 seconds the previous one stays.")
                : pad ? Lang.T("Press the key. Esc cancels, after 5 seconds the previous one stays.")
                : Lang.T("Press the key (Ctrl, Shift and Alt can go with it) or a controller button. Esc cancels, after 5 seconds the previous one stays."));

            SDL.SDL_PumpEvents();
            SDL.SDL_FlushEvents(SDL.SDL_EventType.SDL_FIRSTEVENT, SDL.SDL_EventType.SDL_LASTEVENT);
            if (!timerHooked)
            {
                timer.Tick += (s, e) => Poll();
                timerHooked = true;
            }
            timer.Start();
            return capture.Done.Task;
        }

        // Fine dell'attesa: il tasto nuovo, oppure null per lasciare quello di prima
        private void Finish(string? key)
        {
            var c = capture;
            if (c == null) return;
            capture = null;
            timer.Stop();
            c.Chip.Waiting = 0;
            c.Chip.Key = key ?? c.Original;
            // a new key takes the place of all those the command had
            if (c.Chip.Key != c.Original) c.Chip.MoreKeys = "";
            View.Hot = null;
            if (c.Chip == View.LT || c.Chip == View.RT) Lr2Changed?.Invoke();
            Status?.Invoke("", Lang.T(kHint));
            c.Done.TrySetResult();
        }

        public void Cancel()
        {
            stopAssign = true;
            Finish(null);
        }

        // Il controller (e il tempo che passa)
        private void Poll()
        {
            var c = capture;
            if (c == null) return;
            bool wantPad = c.Chip.Command || inputType == 1;
            while (SDL.SDL_PollEvent(out var ev) != 0)
            {
                if (!wantPad) continue;
                if (ev.type == SDL.SDL_EventType.SDL_CONTROLLERBUTTONDOWN)
                {
                    var name = MyController.ConvertButtonID(ev.cbutton.button);
                    if (name != null) { FinishPad(c, name); return; }
                }
                else if (ev.type == SDL.SDL_EventType.SDL_CONTROLLERAXISMOTION)
                {
                    // i grilletti contano quando si lasciano, e solo dopo averli premuti
                    // oltre meta' corsa: i controller PlayStation mandano movimenti dei
                    // grilletti anche da fermi (o tremolii di quelli consumati)
                    var axis = (SDL.SDL_GameControllerAxis)ev.caxis.axis;
                    short value = ev.caxis.axisValue;
                    if (axis == SDL.SDL_GameControllerAxis.SDL_CONTROLLER_AXIS_TRIGGERLEFT)
                    {
                        if (value > kTriggerPressed) c.LeftTrigger = true;
                        else if (value < kTriggerReleased && c.LeftTrigger) { FinishPad(c, "LT"); return; }
                    }
                    else if (axis == SDL.SDL_GameControllerAxis.SDL_CONTROLLER_AXIS_TRIGGERRIGHT)
                    {
                        if (value > kTriggerPressed) c.RightTrigger = true;
                        else if (value < kTriggerReleased && c.RightTrigger) { FinishPad(c, "RT"); return; }
                    }
                }
            }
            double left = (c.Stop - DateTime.Now).TotalSeconds;
            if (left <= 0) Finish(null);
            else c.Chip.Waiting = (float)(left / kWait);
        }

        // A controller button pressed: it moves to this box or, for a command,
        // next to its key, which stays
        private void FinishPad(Pending c, string name)
        {
            var had = TakePadButton(c.Chip, name);
            if (c.Chip.Command)
            {
                SetPadButton(c.Chip, name);
                Finish(null);
            }
            else
            {
                Finish(name);
                RefreshPadTriggers();
                Lr2Changed?.Invoke();
            }
            if (had != null)
                Status?.Invoke(Lang.T(c.Chip.Caption), Lang.F("The controller button {0} was used by \"{1}\", which is now left without one.",
                    MyController.PadLabel(name), had));
        }

        // La tastiera: la finestra passa qui i tasti mentre si aspetta
        public bool HandleKey(ref Message msg, System.Windows.Forms.Keys keyData)
        {
            var c = capture;
            if (c == null) return false;
            const int WM_KEYDOWN = 0x100, WM_SYSKEYDOWN = 0x104;
            if (msg.Msg != WM_KEYDOWN && msg.Msg != WM_SYSKEYDOWN) return true;

            var code = keyData & System.Windows.Forms.Keys.KeyCode;
            bool extended = ((long)msg.LParam & (1 << 24)) != 0;
            int scan = (int)(((long)msg.LParam >> 16) & 0xff);
            if (code == System.Windows.Forms.Keys.Escape) { Finish(null); return true; }

            // tasti del controller in modalita' controller: dalla tastiera solo Esc
            if (!c.Chip.Command && inputType == 1) return true;

            var key = SdlKey(code, extended, scan);
            if (key == null) return true;
            bool modifier = IsModifier(key.Value);
            // Ctrl, Maiusc e Alt da soli: si aspetta il tasto che li accompagna
            if (c.Chip.Command && modifier) return true;

            // il messaggio d'errore e' una finestra modale: intanto il tempo non conta
            timer.Stop();
            string? result;
            if (c.Chip.Command && c.Chip.Modifiers)
            {
                var mod = SDL.SDL_Keymod.KMOD_NONE;
                if ((keyData & System.Windows.Forms.Keys.Control) != 0) mod |= SDL.SDL_Keymod.KMOD_LCTRL;
                if ((keyData & System.Windows.Forms.Keys.Shift) != 0) mod |= SDL.SDL_Keymod.KMOD_LSHIFT;
                if ((keyData & System.Windows.Forms.Keys.Alt) != 0) mod |= SDL.SDL_Keymod.KMOD_LALT;
                result = FormatKeyInput(key.Value, mod, c.Chip.Signs);
            }
            else result = FormatKeyInput(key.Value);
            // One keyboard key, one command: in the game a key on two commands
            // works only for the first one (KeyMapHash_Add), so it is refused
            // (Pause also takes Shift+ its key, the dimmed pause)
            var owner = result == null ? null : KeyOwner(c.Chip, result) ?? (c.Chip == Pause ? KeyOwner(c.Chip, "Shift+" + result) : null);
            if (owner != null)
            {
                Lang.Show(Lang.F("The {0} key is already used by {1}.\n\nThe previous key stays: take the key away from the other command first.", result!, owner),
                    "Key already used", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                result = null;
            }
            // tasto rifiutato: resta quello di prima
            Finish(result);
            return true;
        }

        // KeyMap entries the boxes of this page show (the rest are only in zelda3.ini)
        private static readonly HashSet<string> kShownKeys = new(StringComparer.OrdinalIgnoreCase)
        {
            "Controls", "LT", "RT", "CheatLife", "CheatKeys", "CheatWalkThroughWalls", "CheatKillLink", "StopReplay",
            "Reset", "Turbo", "ReplayTurbo", "WindowBigger", "WindowSmaller", "VolumeUp", "VolumeDown",
            "ToggleRenderer", "DisplayPerf", "Rewind", "ZoomIn", "ZoomOut", "Pause", "PauseDimmed",
        };

        // Who already has this keyboard key, other than the box being set: a
        // box of the page or a command of zelda3.ini. Null when it is free.
        // Ctrl/Shift/Alt make a different key (k and Ctrl+k are two keys)
        private string? KeyOwner(KeyChip chip, string key)
        {
            bool Same(string? a) => (a ?? "").Trim().Equals(key, StringComparison.OrdinalIgnoreCase);
            var k = settings["KeyMap"];
            // the 12 buttons and LT/RT: the boxes on the keyboard side, from
            // the ini on the controller side
            var controls = inputType == 0 ? View.Chips.Select(c => c.Key).ToArray()
                : (k["Controls"] ?? "").Split(',');
            for (int i = 0; i < controls.Length && i < ControllerView.Names.Length; i++)
                if ((inputType != 0 || View.Chips[i] != chip) && Same(controls[i]))
                    return View.ShownName(i);
            foreach (var (t, name) in new[] { (View.LT, "LT"), (View.RT, "RT") })
                if ((inputType == 0 ? t != chip && Same(t.Key) : Same(k[name])))
                    return name;
            // commands; Pause is two keys, the one of the box and Shift+ it
            foreach (var cmd in Commands)
                if (cmd != chip && (cmd.AllKeys.Split(',').Any(v => Same(v)) || (cmd == Pause && cmd.Key.Length > 0 && Same("Shift+" + cmd.Key))))
                    return Lang.T(cmd.Caption);
            foreach (var d in k)
                if (!kShownKeys.Contains(d.KeyName) && (d.Value ?? "").Split(',').Any(v => Same(v)))
                    return CommandCaption(d.KeyName);
            return null;
        }

        private static bool IsModifier(SDL.SDL_Keycode key) =>
            key is SDL.SDL_Keycode.SDLK_LCTRL or SDL.SDL_Keycode.SDLK_RCTRL or
                SDL.SDL_Keycode.SDLK_LSHIFT or SDL.SDL_Keycode.SDLK_RSHIFT or
                SDL.SDL_Keycode.SDLK_LALT or SDL.SDL_Keycode.SDLK_RALT or
                SDL.SDL_Keycode.SDLK_LGUI or SDL.SDL_Keycode.SDLK_RGUI;

        [DllImport("user32.dll")]
        private static extern uint MapVirtualKey(uint code, uint mapType);

        // Tasto di Windows -> tasto di SDL, come lo vedrebbe SDL nel gioco
        private static SDL.SDL_Keycode? SdlKey(System.Windows.Forms.Keys code, bool extended, int scan)
        {
            switch (code)
            {
                case System.Windows.Forms.Keys.ShiftKey: return scan == 0x36 ? SDL.SDL_Keycode.SDLK_RSHIFT : SDL.SDL_Keycode.SDLK_LSHIFT;
                case System.Windows.Forms.Keys.ControlKey: return extended ? SDL.SDL_Keycode.SDLK_RCTRL : SDL.SDL_Keycode.SDLK_LCTRL;
                case System.Windows.Forms.Keys.Menu: return extended ? SDL.SDL_Keycode.SDLK_RALT : SDL.SDL_Keycode.SDLK_LALT;
                case System.Windows.Forms.Keys.Return: return extended ? SDL.SDL_Keycode.SDLK_KP_ENTER : SDL.SDL_Keycode.SDLK_RETURN;
            }
            // frecce e tasti di navigazione senza il bit esteso: sono quelli del tastierino
            if (!extended && kKeypad.TryGetValue(code, out var kp)) return kp;
            if (kSpecial.TryGetValue(code, out var sp)) return sp;
            if (code >= System.Windows.Forms.Keys.F1 && code <= System.Windows.Forms.Keys.F12)
                return SDL.SDL_Keycode.SDLK_F1 + (code - System.Windows.Forms.Keys.F1);
            if (code >= System.Windows.Forms.Keys.NumPad1 && code <= System.Windows.Forms.Keys.NumPad9)
                return SDL.SDL_Keycode.SDLK_KP_1 + (code - System.Windows.Forms.Keys.NumPad1);

            // Tasti con un carattere: quello della tastiera in uso, in minuscolo (come SDL)
            uint ch = MapVirtualKey((uint)code, 2) & 0x7fffffff;
            if (ch == 0) return null;
            return (SDL.SDL_Keycode)char.ToLowerInvariant((char)ch);
        }

        private static readonly Dictionary<System.Windows.Forms.Keys, SDL.SDL_Keycode> kSpecial = new()
            {
                [System.Windows.Forms.Keys.Back] = SDL.SDL_Keycode.SDLK_BACKSPACE,
                [System.Windows.Forms.Keys.Tab] = SDL.SDL_Keycode.SDLK_TAB,
                [System.Windows.Forms.Keys.Space] = SDL.SDL_Keycode.SDLK_SPACE,
                [System.Windows.Forms.Keys.PageUp] = SDL.SDL_Keycode.SDLK_PAGEUP,
                [System.Windows.Forms.Keys.PageDown] = SDL.SDL_Keycode.SDLK_PAGEDOWN,
                [System.Windows.Forms.Keys.End] = SDL.SDL_Keycode.SDLK_END,
                [System.Windows.Forms.Keys.Home] = SDL.SDL_Keycode.SDLK_HOME,
                [System.Windows.Forms.Keys.Left] = SDL.SDL_Keycode.SDLK_LEFT,
                [System.Windows.Forms.Keys.Up] = SDL.SDL_Keycode.SDLK_UP,
                [System.Windows.Forms.Keys.Right] = SDL.SDL_Keycode.SDLK_RIGHT,
                [System.Windows.Forms.Keys.Down] = SDL.SDL_Keycode.SDLK_DOWN,
                [System.Windows.Forms.Keys.Insert] = SDL.SDL_Keycode.SDLK_INSERT,
                [System.Windows.Forms.Keys.Delete] = SDL.SDL_Keycode.SDLK_DELETE,
                [System.Windows.Forms.Keys.NumPad0] = SDL.SDL_Keycode.SDLK_KP_0,
                [System.Windows.Forms.Keys.Multiply] = SDL.SDL_Keycode.SDLK_KP_MULTIPLY,
                [System.Windows.Forms.Keys.Add] = SDL.SDL_Keycode.SDLK_KP_PLUS,
                [System.Windows.Forms.Keys.Subtract] = SDL.SDL_Keycode.SDLK_KP_MINUS,
                [System.Windows.Forms.Keys.Decimal] = SDL.SDL_Keycode.SDLK_KP_PERIOD,
                [System.Windows.Forms.Keys.Divide] = SDL.SDL_Keycode.SDLK_KP_DIVIDE,
                [System.Windows.Forms.Keys.CapsLock] = SDL.SDL_Keycode.SDLK_CAPSLOCK,
                [System.Windows.Forms.Keys.NumLock] = SDL.SDL_Keycode.SDLK_NUMLOCKCLEAR,
                [System.Windows.Forms.Keys.Scroll] = SDL.SDL_Keycode.SDLK_SCROLLLOCK,
                [System.Windows.Forms.Keys.Pause] = SDL.SDL_Keycode.SDLK_PAUSE,
                [System.Windows.Forms.Keys.PrintScreen] = SDL.SDL_Keycode.SDLK_PRINTSCREEN,
                [System.Windows.Forms.Keys.Apps] = SDL.SDL_Keycode.SDLK_APPLICATION,
                [System.Windows.Forms.Keys.LWin] = SDL.SDL_Keycode.SDLK_LGUI,
                [System.Windows.Forms.Keys.RWin] = SDL.SDL_Keycode.SDLK_RGUI,
            };
        private static readonly Dictionary<System.Windows.Forms.Keys, SDL.SDL_Keycode> kKeypad = new()
            {
                [System.Windows.Forms.Keys.Insert] = SDL.SDL_Keycode.SDLK_KP_0,
                [System.Windows.Forms.Keys.End] = SDL.SDL_Keycode.SDLK_KP_1,
                [System.Windows.Forms.Keys.Down] = SDL.SDL_Keycode.SDLK_KP_2,
                [System.Windows.Forms.Keys.PageDown] = SDL.SDL_Keycode.SDLK_KP_3,
                [System.Windows.Forms.Keys.Left] = SDL.SDL_Keycode.SDLK_KP_4,
                [System.Windows.Forms.Keys.Clear] = SDL.SDL_Keycode.SDLK_KP_5,
                [System.Windows.Forms.Keys.Right] = SDL.SDL_Keycode.SDLK_KP_6,
                [System.Windows.Forms.Keys.Home] = SDL.SDL_Keycode.SDLK_KP_7,
                [System.Windows.Forms.Keys.Up] = SDL.SDL_Keycode.SDLK_KP_8,
                [System.Windows.Forms.Keys.PageUp] = SDL.SDL_Keycode.SDLK_KP_9,
                [System.Windows.Forms.Keys.Delete] = SDL.SDL_Keycode.SDLK_KP_PERIOD,
            };

        // Comandi del gioco: il tasto puo' avere Ctrl, Shift e Alt davanti
        // (zelda3.exe legge "Ctrl+o", "Shift+=" e cosi' via)
        private static string? FormatKeyInput(SDL.SDL_Keycode key, SDL.SDL_Keymod mod, bool signs)
        {
            var prefix = "";
            if ((mod & SDL.SDL_Keymod.KMOD_CTRL) != 0) prefix += "Ctrl+";
            if ((mod & SDL.SDL_Keymod.KMOD_SHIFT) != 0) prefix += "Shift+";
            if ((mod & SDL.SDL_Keymod.KMOD_ALT) != 0) prefix += "Alt+";
            if (prefix == "") return FormatKeyInput(key, signs);

            var result = SDL.SDL_GetKeyName(key);
            if (result.Length.Equals(1))
                result = result.ToLower();

            // F1-F10 con Shift salvano, con Ctrl ripercorrono il replay
            if (result.StartsWith("F") && result.Length is 2 or 3 && result.Substring(1).All(char.IsDigit))
            {
                Lang.Show("The function keys are utilized by zelda3.exe's replay/savestate functionality and thus cannot be used for other inputs.", "Invalid Input", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null;
            }
            return prefix + result;
        }

        // signs: also - and =, the first keys of the zoom
        private static string? FormatKeyInput(SDL.SDL_Keycode key, bool signs = false)
        {
            var result = SDL.SDL_GetKeyName(key);

            if (result.Length.Equals(1))
                result = result.ToLower();

            if (result.Contains("Shift"))
            {
                Lang.Show("The Shift keys are not recognized by zelda3.exe and thus cannot be used.", "Invalid Input", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null;
            }

            if (result.Contains("Ctrl"))
            {
                Lang.Show("The Control keys are not recognized by zelda3.exe and thus cannot be used.", "Invalid Input", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null;
            }

            if (result.Contains("Alt"))
            {
                Lang.Show("The Alt keys are not recognized by zelda3.exe and thus cannot be used.", "Invalid Input", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null;
            }

            if (result.StartsWith("F") && result.Length is 2 or 3 && result.Substring(1).All(char.IsDigit))
            {
                Lang.Show("The function keys are utilized by zelda3.exe's replay/savestate functionality and thus cannot be used for other inputs.", "Invalid Input", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null;
            }

            if (result.Length > 0 && result.All(char.IsDigit))
            {
                Lang.Show("The number keys are utilized by zelda3.exe's replay/savestate functionality and thus cannot be used for other inputs.", "Invalid Input", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null;
            }

            if (result.Equals("Backspace") || (!signs && result is "-" or "="))
            {
                Lang.Show(Lang.F("The {0} key is utilized by zelda3.exe's replay/savestate functionality and thus cannot be used for other inputs.", result), "Invalid Input", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return null;
            }

            return result;
        }

        // Tutti i tasti uno dopo l'altro; Esc passa al successivo, il pulsante ferma
        private async void AssignAll()
        {
            if (assigning)
            {
                stopAssign = true;
                Finish(null);
                return;
            }
            assigning = true;
            stopAssign = false;
            View.AssignAll.Text = Lang.T("Stop");
            try
            {
                foreach (var chip in View.Chips.Append(View.LT).Append(View.RT).Concat(Commands))
                {
                    if (!chip.Visible) continue;
                    if (stopAssign) break;
                    var wait = Capture(chip);
                    // Capture annulla l'attesa precedente e con lei la serie: si riparte
                    stopAssign = false;
                    await wait;
                }
            }
            finally
            {
                assigning = false;
                View.AssignAll.Text = Lang.T("Assign all");
            }
        }
    }

    // Casella di un tasto: si clicca e si preme il tasto nuovo
    internal partial class KeyChip : Control
    {
        private string key = "";
        private float waiting;
        private bool hover;

        public string Key { get => key; set { key = value ?? ""; FitPad(); Invalidate(); Parent?.Invalidate(); } }
        // Commands: their controller button in zelda3.ini, shown after the key
        // as in the game's Esc menu. The box gets wider if they need it
        private string pad = "";
        private int narrow;
        public string Pad { get => pad; set { pad = value ?? ""; FitPad(); Invalidate(); } }
        private void FitPad()
        {
            if (narrow == 0)
            {
                if (pad.Length == 0) return;
                narrow = Width;
            }
            Width = pad.Length == 0 ? narrow : Math.Clamp(TextRenderer.MeasureText(ShownText, Font).Width + 10, narrow, narrow * 3 / 2);
        }
        private string ShownText => (key.Length == 0 ? "—" : PadButton ? MyController.PadLabel(key) : Shown(key)) +
            (pad.Length == 0 ? "" : " · " + string.Join("+", pad.Split('+').Select(b => MyController.PadLabel(b.Trim()))));
        // A command can have more keys in zelda3.ini (ZoomIn = +, =, Keypad +):
        // the box shows the first, the others stay until a new key is chosen
        public string MoreKeys { get; set; } = "";
        public string AllKeys
        {
            get => MoreKeys.Length > 0 ? key + ", " + MoreKeys : key;
            set
            {
                var all = (value ?? "").Split(',').Select(v => v.Trim()).Where(v => v.Length > 0).ToArray();
                Key = all.FirstOrDefault() ?? "";
                MoreKeys = string.Join(", ", all.Skip(1));
            }
        }
        // - and = can be chosen (the other commands leave them to the replays)
        public bool Signs { get; init; }
        // Testo della voce (per il messaggio in fondo), in inglese
        public string Caption { get; set; } = "";
        // Comando del gioco (non un pulsante del controller) e se accetta Ctrl/Shift/Alt
        public bool Command { get; set; }
        public bool Modifiers { get; set; } = true;
        // Right click takes the key away (only boxes that may stay empty) or, for
        // a command, its controller button. It does not wait for a new one
        public bool Clearable { get; set; }
        public event EventHandler? Cleared;
        protected override void OnClick(EventArgs e)
        {
            if (e is MouseEventArgs m && m.Button != MouseButtons.Left) return;
            base.OnClick(e);
        }
        protected override void OnMouseUp(MouseEventArgs e)
        {
            if (e.Button == MouseButtons.Right && waiting == 0 && (Command ? pad.Length > 0 : Clearable && key.Length > 0))
            {
                if (!Command) Key = "";
                Cleared?.Invoke(this, EventArgs.Empty);
            }
            base.OnMouseUp(e);
        }
        // The key is a pad button of zelda3.ini: shown with the name written on
        // the connected controller (Lb = LB, L1 or L)
        public bool PadButton { get; set; }
        // 0 = fermo; altrimenti il tempo che resta (1 -> 0)
        // The drawing around the box changes only when the wait starts or ends:
        // while the bar gets shorter only the box is painted again
        public float Waiting
        {
            get => waiting;
            set
            {
                bool changed = (waiting > 0) != (value > 0);
                waiting = value;
                Invalidate();
                if (changed) Parent?.Invalidate();
            }
        }
        public bool Hot => hover || waiting > 0;

        public KeyChip()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer |
                ControlStyles.ResizeRedraw | ControlStyles.Selectable, true);
            Size = new Size(112, 28);
            Font = Theme.Bold;
            Cursor = Cursors.Hand;
            TabStop = true;
        }

        protected override void OnMouseEnter(EventArgs e) { hover = true; Invalidate(); Parent?.Invalidate(); base.OnMouseEnter(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = false; Invalidate(); Parent?.Invalidate(); base.OnMouseLeave(e); }
        protected override void OnGotFocus(EventArgs e) { Invalidate(); base.OnGotFocus(e); }
        protected override void OnLostFocus(EventArgs e) { Invalidate(); base.OnLostFocus(e); }
        protected override void OnEnabledChanged(EventArgs e) { Invalidate(); base.OnEnabledChanged(e); }
        protected override void OnMouseDown(MouseEventArgs e) { Focus(); base.OnMouseDown(e); }

        protected override void OnKeyDown(KeyEventArgs e)
        {
            if (waiting == 0 && (e.KeyCode == System.Windows.Forms.Keys.Space || e.KeyCode == System.Windows.Forms.Keys.Enter))
            {
                e.Handled = e.SuppressKeyPress = true;
                OnClick(EventArgs.Empty);
            }
            base.OnKeyDown(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent?.BackColor ?? Theme.CardBack);
            Theme.Smooth(g);
            var r = new RectangleF(0.5f, 0.5f, Width - 2, Height - 2);
            bool wait = waiting > 0;
            Theme.Field(g, !Enabled || wait ? Theme.Deep : hover ? Theme.Hover : Theme.Input, r, 7);
            if (wait)
            {
                Theme.DrawRound(g, Theme.Accent, r, 7);
                // il tempo che resta, come una barra che si accorcia
                using var b = new SolidBrush(Theme.Accent);
                float w = (Width - 16) * waiting;
                g.FillRectangle(b, 8 + (Width - 16 - w) / 2, Height - 5, w, 2);
            }
            else if (Focused && ShowFocusCues)
                Theme.DrawRound(g, Theme.AccentLight, r, 7);
            string text = wait ? Lang.T("Press...") : ShownText;
            var color = !Enabled ? Theme.Faint : wait ? Theme.AccentLight : key.Length + pad.Length > 0 ? Theme.Text : Theme.Faint;
            TextRenderer.DrawText(g, text, wait ? Theme.Body : Font, new Rectangle(4, 0, Width - 8, Height - 1), color,
                TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix);
        }
    }

    partial class KeyChip
    {
        // Italian names of some keys, only on screen (zelda3.ini keeps the SDL
        // names): Return = Invio, the arrows "F. su", "F. giù"... Modifiers
        // (Ctrl+...) stay as they are
        private static readonly Dictionary<string, string> kItalianKeys = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Return"] = "Invio", ["Up"] = "F. su", ["Down"] = "F. giù", ["Left"] = "F. sinistra", ["Right"] = "F. destra",
        };
        // The same in French, German and Spanish, with the names on their keyboards
        private static readonly Dictionary<string, string> kFrenchKeys = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Return"] = "Entrée", ["Up"] = "F. haut", ["Down"] = "F. bas", ["Left"] = "F. gauche", ["Right"] = "F. droite",
        };
        private static readonly Dictionary<string, string> kGermanKeys = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Return"] = "Eingabe", ["Up"] = "Pfeil oben", ["Down"] = "Pfeil unten", ["Left"] = "Pfeil links", ["Right"] = "Pfeil rechts",
        };
        private static readonly Dictionary<string, string> kSpanishKeys = new(StringComparer.OrdinalIgnoreCase)
        {
            ["Return"] = "Intro", ["Up"] = "F. arriba", ["Down"] = "F. abajo", ["Left"] = "F. izquierda", ["Right"] = "F. derecha",
        };

        public static string Shown(string key)
        {
            var table = Lang.Code switch { "it" => kItalianKeys, "fr" => kFrenchKeys, "de" => kGermanKeys, "es" => kSpanishKeys, _ => null };
            if (table == null) return key;
            int plus = key.LastIndexOf('+', key.Length - 2 < 0 ? 0 : key.Length - 2);
            string mods = plus >= 0 ? key[..(plus + 1)] : "", name = key[(plus + 1)..];
            return table.TryGetValue(name, out var it) ? mods + it : key;
        }
    }

    // Il controller disegnato, con le caselle dei 12 pulsanti ai lati
    // collegate al pulsante da una linea; sopra la scelta tastiera/controller
    internal partial class ControllerView : Control
    {
        public readonly Segmented Input = new(new[] { "Keyboard", "Controller" }) { Width = 230 };
        public readonly FlatButton AssignAll = new() { Text = "Assign all", Width = 150, Height = 30 };
        public readonly FlatButton Defaults = new() { Text = "Default keys", Width = 150, Height = 30 };

        // Nell'ordine di zelda3.ini: su, giu', sinistra, destra, select, start, A, B, X, Y, L, R
        public readonly KeyChip[] Chips = Enumerable.Range(0, 12).Select(_ => new KeyChip()).ToArray();
        public static readonly string[] Names = { "Up", "Down", "Left", "Right", "Select", "Start", "A", "B", "X", "Y", "L", "R" };

        // The name of box i on screen. Keyboard with a key on LT or RT: L and R
        // are the shoulders of a modern controller, LB and RB
        public string ShownName(int i)
        {
            if (!padMode && i >= 10 && (LT.Key.Trim().Length > 0 || RT.Key.Trim().Length > 0))
                return i == 10 ? "LB" : "RB";
            return Lang.T(Names[i]);
        }

        // Le due colonne di caselle, dall'alto: indici in Chips
        private static readonly int[] kLeft = { 10, 0, 2, 3, 1, 4 };
        private static readonly int[] kRight = { 11, 8, 9, 6, 7, 5 };

        // LT and RT are not on the SNES controller: floating above L and R.
        // On the keyboard they are the LT and RT keys of KeyMap
        public readonly KeyChip LT = new(), RT = new();
        private KeyChip[] Triggers => new[] { LT, RT };

        private const int kTop = 90, kPadW = 440, kRow = 42, kGap = 34;
        // LT and RT floating above L and R: left edge, top, size (in the drawing)
        private const float kTrigX = 60, kTrigY = -14, kTrigW = 60, kTrigH = 28;
        private KeyChip? hot;
        // Colours of the buttons as in the game (HdHud_ButtonColor): the North
        // American controller with English (US), French (CA) and Redux
        private bool us = true;
        public bool UsController { get => us; set { if (us != value) { us = value; Invalidate(); } } }
        public KeyChip? Hot { get => hot; set { hot = value; Invalidate(); } }

        public ControllerView()
        {
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.CardBack;
            Height = kTop + 6 + 5 * kRow + 32;
            Controls.Add(Input);
            Controls.Add(AssignAll);
            Controls.Add(Defaults);
            for (int i = 0; i < Chips.Length; i++)
            {
                Chips[i].Caption = Names[i];
                Chips[i].Width = 104;
                Controls.Add(Chips[i]);
            }
            foreach (var (chip, name) in new[] { (LT, "LT"), (RT, "RT") })
            {
                chip.Caption = name;
                chip.Width = 104;
                chip.Clearable = true;
                Controls.Add(chip);
            }
        }

        // LT and RT: buttons of the controller (the triggers at first) or keys
        // of the keyboard (none at first)
        public void ShowTriggers(bool pad, string lt, string rt)
        {
            padMode = pad;
            Invalidate();
            LT.PadButton = RT.PadButton = pad;
            LT.Key = lt;
            RT.Key = rt;
            UpdateMissing();
        }

        // A controller without LT and RT (SNES-style) cannot have them: on the
        // Controller side no boxes and no triggers on the drawing
        private bool NoTriggers => padMode && triggersMissing;
        public void UpdateMissing() => LT.Visible = RT.Visible = !NoTriggers;

        // The connected controller has no LT and RT (SNES-style). Also repaints
        // the names of the connected controller (MyController.Shown)
        private bool triggersMissing;
        public void SetConnectedPad(bool missing)
        {
            triggersMissing = missing;
            UpdateMissing();
            Invalidate(true);
        }

        private int PadLeft => (Width - kPadW) / 2;

        protected override void OnLayout(LayoutEventArgs e)
        {
            Input.Location = new Point(8, 0);
            Defaults.Location = new Point(Width - Defaults.Width - 2, 0);
            AssignAll.Location = new Point(Defaults.Left - 10 - AssignAll.Width, 0);
            int x0 = PadLeft;
            for (int row = 0; row < 6; row++)
            {
                int y = kTop + 6 + row * kRow;
                Chips[kLeft[row]].Location = new Point(x0 - kGap - Chips[kLeft[row]].Width, y);
                Chips[kRight[row]].Location = new Point(x0 + kPadW + kGap, y);
            }
            LT.Location = new Point(x0 - kGap - LT.Width, kTop + 6 - kRow);
            RT.Location = new Point(x0 + kPadW + kGap, kTop + 6 - kRow);
            base.OnLayout(e);
        }

        // Punto del pulsante a cui arriva la linea, nel disegno (440 x 236), e il
        // raggio del pulsante: la linea passa sotto e il puntino resta sul bordo
        private static (PointF at, float radius) ButtonAnchor(int i) => i switch
        {
            0 => (new(91, 103), 0),     // su
            1 => (new(91, 157), 0),     // giu'
            2 => (new(64, 130), 0),     // sinistra
            3 => (new(118, 130), 0),    // destra
            4 => (new(175, 144.5f), 0), // select (centre of its capsule)
            5 => (new(221.5f, 144.5f), 0), // start
            6 => (new(380, 130), 18.5f),    // A
            7 => (new(339, 161.5f), 18.5f), // B
            8 => (new(339, 98.5f), 18.5f),  // X
            9 => (new(298, 130), 18.5f),    // Y
            10 => (new(98, 36), 0),     // L (middle of the visible part)
            _ => (new(332, 36), 0),     // R
        };

        // Colori del controller: la forma del Super Nintendo nei toni scuri del launcher
        // Colours of the real grey controller (the same for every language, only
        // A B X Y change): body, D-pad dish, D-pad and its arrows, ring of the
        // face buttons and its diagonal connectors, Start/Select, printed text,
        // cable. Edges and shoulders are shades of the body
        private static readonly Color kBody = Color.FromArgb(0xa8, 0xaa, 0xaa), kBodyTop = Color.FromArgb(0xb4, 0xb6, 0xb6),
            kBodyEdge = Color.FromArgb(0x8a, 0x8c, 0x8c),
            kDish = Color.FromArgb(0xa3, 0xa5, 0xa4), kDishEdge = Color.FromArgb(0x92, 0x94, 0x93),
            kPlate = Color.FromArgb(0x71, 0x76, 0x79), kPill = Color.FromArgb(0xa2, 0xa3, 0xa0),
            kShoulder = Color.FromArgb(0x9a, 0x9c, 0x9c), kKeys = Color.FromArgb(0x3c, 0x33, 0x31),
            kArrows = Color.FromArgb(0x51, 0x51, 0x51), kStartSelect = Color.FromArgb(0x4e, 0x59, 0x55),
            kPrint = Color.FromArgb(0x36, 0x3a, 0x3a), kCable = Color.FromArgb(0x08, 0x09, 0x07);

        // Proportions of the real controller (144 x 61 mm, 2.36:1), measured
        // pixel by pixel on a technical drawing and scaled to a body 430 x 182:
        // round ends of radius 91 (centres 91 and 339, middle line 130); the
        // D-pad dish (51) on the left centre, the ring of the face buttons (79)
        // on the right one; buttons of radius 17.5, 37.5 apart across and
        // 31.5 up and down; the waist is straight, 22 above the bottom
        private const float kLX = 91, kRX = 339, kCY = 130, kBR = 91;
        private const float kDpadX = kLX, kPlateX = kRX, kBtn = 16.5f, kBtnDX = 41, kBtnDY = 31.5f;

        // Controller side with a modern controller connected (it has LT and RT):
        // its own drawing (Xbox, PlayStation or Switch Pro) instead of the SNES one
        private bool padMode;
        // Keyboard: the Switch Pro drawing (A B X Y where the SNES has them,
        // and LT/RT as triggers); the SNES drawing only for an SNES-style pad
        private MyController.Family Modern =>
            !padMode ? MyController.Family.Nintendo : !triggersMissing ? MyController.Shown : MyController.Family.None;

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            Theme.Smooth(g);
            if (Modern != MyController.Family.None)
            {
                PaintModern(g, Modern);
                return;
            }
            float ox = PadLeft, oy = kTop;
            PointF P(float x, float y) => new(ox + x, oy + y);
            RectangleF R(float x, float y, float w, float h) => new(ox + x, oy + y, w, h);
            RectangleF C(float x, float y, float r) => R(x - r, y - r, 2 * r, 2 * r);

            // Capsula da a a b (due cerchi uniti da un rettangolo ruotato)
            GraphicsPath Capsule(PointF a, PointF b, float r)
            {
                var path = new GraphicsPath();
                float dx = b.X - a.X, dy = b.Y - a.Y, len = MathF.Sqrt(dx * dx + dy * dy);
                float ang = MathF.Atan2(dy, dx) * 180 / MathF.PI;
                path.AddArc(-r, -r, 2 * r, 2 * r, 90, 180);
                path.AddArc(len - r, -r, 2 * r, 2 * r, 270, 180);
                path.CloseFigure();
                using var m = new Matrix();
                m.Translate(ox + a.X, oy + a.Y);
                m.Rotate(ang);
                path.Transform(m);
                return path;
            }

            // Cable out of the top edge, in the middle
            using (var cable = new SolidBrush(kCable))
                g.FillRectangle(cable, R(208, 0, 13, kCY - kBR + 2));

            // Dorsali L e R: like the real controller they follow its outline, a
            // curved band on the top corner of each end; the body covers its
            // inner half. From 40 degrees down the round end (left of the top
            // for L) up to its top, then straight along the top edge to x end
            void Shoulder(float cx, float cy, bool left, float end)
            {
                // both ends rounded: half circles as wide as the band
                const float ro = kBR + 6, ri = kBR - 8, arc = 27, rm = (ro + ri) / 2, rc = (ro - ri) / 2;
                float rad = (left ? 270 - arc : 270 + arc) * MathF.PI / 180;
                float ex = cx + rm * MathF.Cos(rad), ey = cy + rm * MathF.Sin(rad);
                float ea = left ? 270 - arc : 270 + arc;
                using var path = new GraphicsPath();
                if (left)
                {
                    path.AddArc(C(cx, cy, ro), 270 - arc, arc);
                    path.AddLine(P(cx, cy - ro), P(end, cy - ro));
                    path.AddArc(C(end, cy - rm, rc), 270, 180);
                    path.AddLine(P(end, cy - ri), P(cx, cy - ri));
                    path.AddArc(C(cx, cy, ri), 270, -arc);
                    path.AddArc(C(ex, ey, rc), ea + 180, 180);
                }
                else
                {
                    path.AddLine(P(end, cy - ro), P(cx, cy - ro));
                    path.AddArc(C(cx, cy, ro), 270, arc);
                    path.AddArc(C(ex, ey, rc), ea, 180);
                    path.AddArc(C(cx, cy, ri), 270 + arc, -arc);
                    path.AddLine(P(cx, cy - ri), P(end, cy - ri));
                    path.AddArc(C(end, cy - rm, rc), 90, 180);
                }
                path.CloseFigure();
                using var b = new SolidBrush(kShoulder);
                g.FillPath(b, path);
                using var pen = new Pen(kBodyEdge, 1.5f) { LineJoin = LineJoin.Round };
                g.DrawPath(pen, path);
            }
            // LT and RT floating above L and R, shaped as a trigger: rounded
            // on the side away from the controller (the top), almost square
            // towards it, the name printed inside
            void Trigger(float x, string name)
            {
                const float rt = 13, rb = 5;
                using var path = new GraphicsPath();
                var r = R(x, kTrigY, kTrigW, kTrigH);
                path.AddArc(r.Left, r.Top, 2 * rt, 2 * rt, 180, 90);
                path.AddArc(r.Right - 2 * rt, r.Top, 2 * rt, 2 * rt, 270, 90);
                path.AddArc(r.Right - 2 * rb, r.Bottom - 2 * rb, 2 * rb, 2 * rb, 0, 90);
                path.AddArc(r.Left, r.Bottom - 2 * rb, 2 * rb, 2 * rb, 90, 90);
                path.CloseFigure();
                using var fill = new LinearGradientBrush(r, kBodyTop, kShoulder, 90f);
                g.FillPath(fill, path);
                using var pen = new Pen(kBodyEdge, 1.5f) { LineJoin = LineJoin.Round };
                g.DrawPath(pen, path);
                TextRenderer.DrawText(g, name, Theme.Bold, Rectangle.Round(r), kPrint,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }
            if (!NoTriggers)
            {
                Trigger(kTrigX, MyController.PadLabel("LT"));
                Trigger(kPadW - kTrigX - kTrigW, MyController.PadLabel("RT"));
            }
            Shoulder(kLX, kCY, true, kLX + 51);
            Shoulder(kRX, kCY, false, kRX - 51);

            // Corpo "a osso": due cerchi, sopra dritto, sotto la vita incavata
            using (var body = new GraphicsPath())
            {
                body.AddLine(P(kLX, kCY - kBR), P(kRX, kCY - kBR));
                body.AddArc(C(kRX, kCY, kBR), 270, 200);
                var r1 = P(kRX + kBR * MathF.Cos(110 * MathF.PI / 180), kCY + kBR * MathF.Sin(110 * MathF.PI / 180));
                var l1 = P(kLX + kBR * MathF.Cos(70 * MathF.PI / 180), kCY + kBR * MathF.Sin(70 * MathF.PI / 180));
                // straight waist between the two grips, 22 above the bottom
                const float waist = kCY + kBR - 22;
                body.AddBezier(r1, P(300, kCY + kBR - 6), P(292, waist), P(283, waist));
                body.AddLine(P(283, waist), P(147, waist));
                body.AddBezier(P(147, waist), P(138, waist), P(130, kCY + kBR - 6), l1);
                body.AddArc(C(kLX, kCY, kBR), 70, 200);
                body.CloseFigure();
                using var fill = new LinearGradientBrush(R(0, kCY - kBR, 440, 2 * kBR), kBodyTop, kBody, 90f);
                g.FillPath(fill, body);
                using var pen = new Pen(kBodyEdge, 1.5f);
                g.DrawPath(pen, body);
            }

            // Conca della croce e piastra scura dei pulsanti
            using (var b = new SolidBrush(kDish)) g.FillEllipse(b, C(kDpadX, kCY, 51));
            using (var pen = new Pen(kDishEdge, 1.2f)) g.DrawEllipse(pen, C(kDpadX, kCY, 51));
            using (var b = new SolidBrush(kPlate)) g.FillEllipse(b, C(kPlateX, kCY, 81));
            using (var pen = new Pen(kDishEdge, 1.2f)) g.DrawEllipse(pen, C(kPlateX, kCY, 81));
            // le due capsule in diagonale: Y-X e B-A, close around the buttons
            // with a light rim (measured on a photo of the controller)
            using (var b = new SolidBrush(kPill))
            using (var rim = new Pen(Color.FromArgb(0xc6, 0xc8, 0xc8), 1.5f))
            {
                using var p1 = Capsule(new(kPlateX - kBtnDX, kCY), new(kPlateX, kCY - kBtnDY), 21);
                using var p2 = Capsule(new(kPlateX, kCY + kBtnDY), new(kPlateX + kBtnDX, kCY), 21);
                g.FillPath(b, p1);
                g.FillPath(b, p2);
                g.DrawPath(rim, p1);
                g.DrawPath(rim, p2);
            }

            // Croce con le frecce in rilievo e l'incavo al centro
            using (var cross = new GraphicsPath())
            {
                cross.AddPath(Theme.Round(R(kDpadX - 35, kCY - 13, 70, 26), 4), false);
                cross.AddPath(Theme.Round(R(kDpadX - 13, kCY - 35, 26, 70), 4), false);
                cross.FillMode = FillMode.Winding;
                using var b = new SolidBrush(kKeys);
                g.FillPath(b, cross);
            }
            using (var b = new SolidBrush(kArrows))
            {
                g.FillEllipse(b, C(kDpadX, kCY, 8));
                void Arrow(float x, float y, float ux, float uy)
                {
                    // triangolo che punta verso (ux, uy)
                    float px = -uy, py = ux;
                    g.FillPolygon(b, new[] { P(x + ux * 5, y + uy * 5), P(x - ux * 3.5f + px * 5, y - uy * 3.5f + py * 5), P(x - ux * 3.5f - px * 5, y - uy * 3.5f - py * 5) });
                }
                Arrow(kDpadX, kCY - 26, 0, -1);
                Arrow(kDpadX, kCY + 26, 0, 1);
                Arrow(kDpadX - 26, kCY, -1, 0);
                Arrow(kDpadX + 26, kCY, 1, 0);
            }

            // Select e Start inclinati
            using (var b = new SolidBrush(kStartSelect))
            {
                // tilted by 35 degrees, as on the photo
                using var s1 = Capsule(new(166, 150.8f), new(184, 138.2f), 6);
                using var s2 = Capsule(new(212.5f, 150.8f), new(230.5f, 138.2f), 6);
                g.FillPath(b, s1);
                g.FillPath(b, s2);
            }
            TextRenderer.DrawText(g, "SELECT", Theme.Caption, Rectangle.Round(R(140, 160, 70, 16)), kPrint, TextFormatFlags.HorizontalCenter);
            TextRenderer.DrawText(g, "START", Theme.Caption, Rectangle.Round(R(186.5f, 160, 70, 16)), kPrint, TextFormatFlags.HorizontalCenter);

            // Linee dalle caselle ai pulsanti (over the cross, Select and Start up to their dot, under A B X Y)
            var ends = new PointF[Chips.Length];
            for (int row = 0; row < 6; row++)
            {
                foreach (var (i, left) in new[] { (kLeft[row], true), (kRight[row], false) })
                {
                    var chip = Chips[i];
                    var (a, radius) = ButtonAnchor(i);
                    var center = P(a.X, a.Y);
                    var start = new PointF(left ? chip.Right + 2 : chip.Left - 2, chip.Top + chip.Height / 2f);
                    var elbow = new PointF(left ? ox + 14 : ox + kPadW - 14, start.Y);
                    float dx = elbow.X - center.X, dy = elbow.Y - center.Y, len = MathF.Max(1, MathF.Sqrt(dx * dx + dy * dy));
                    ends[i] = new PointF(center.X + dx / len * radius, center.Y + dy / len * radius);
                    bool lit = chip == hot || chip.Hot;
                    // light line on a dark border: it stands out both on the
                    // dark page and on the grey controller
                    // on the controller side a box left with no button has no line
                    if (!padMode || chip.Key.Length > 0)
                    {
                        var line = new[] { start, elbow, ends[i] };
                        using (var under = new Pen(Theme.Back, lit ? 4f : 3f) { LineJoin = LineJoin.Round })
                            g.DrawLines(under, line);
                        using var pen = new Pen(lit ? Theme.Accent : Theme.Muted, lit ? 1.6f : 1.2f) { LineJoin = LineJoin.Round };
                        g.DrawLines(pen, line);
                    }

                    var text = ShownName(i);
                    var size = TextRenderer.MeasureText(text, Theme.Body);
                    var at = left ? new Point(chip.Left - 10 - size.Width, chip.Top + (chip.Height - size.Height) / 2)
                        : new Point(chip.Right + 10, chip.Top + (chip.Height - size.Height) / 2);
                    TextRenderer.DrawText(g, text, Theme.Body, at, lit ? Theme.Text : Theme.Muted);
                }
            }

            // LT and RT: to the middle of the floating band
            var trigEnds = new PointF[2];
            for (int t = 0; t < 2 && !NoTriggers; t++)
            {
                var chip = Triggers[t];
                bool left = t == 0;
                // to the outer side of the trigger, off the printed name
                var a = left ? P(kTrigX, kTrigY + kTrigH / 2) : P(kPadW - kTrigX, kTrigY + kTrigH / 2);
                var start = new PointF(left ? chip.Right + 2 : chip.Left - 2, chip.Top + chip.Height / 2f);
                var elbow = new PointF(left ? ox + 14 : ox + kPadW - 14, start.Y);
                trigEnds[t] = a;
                bool lit = chip == hot || chip.Hot;
                var line = new[] { start, elbow, a };
                using (var under = new Pen(Theme.Back, lit ? 4f : 3f) { LineJoin = LineJoin.Round })
                    g.DrawLines(under, line);
                using var pen = new Pen(lit ? Theme.Accent : Theme.Muted, lit ? 1.6f : 1.2f) { LineJoin = LineJoin.Round };
                g.DrawLines(pen, line);
                var text = chip.Caption;
                var size = TextRenderer.MeasureText(text, Theme.Body);
                var at = left ? new Point(chip.Left - 10 - size.Width, chip.Top + (chip.Height - size.Height) / 2)
                    : new Point(chip.Right + 10, chip.Top + (chip.Height - size.Height) / 2);
                TextRenderer.DrawText(g, text, Theme.Body, at, lit ? Theme.Text : Theme.Muted);
            }

            // A B X Y with the colours of the game for the chosen language, a
            // shine on top and the letter in the middle in a darker tone (as the
            // buttons in the game's HUD)
            Color Tone(char ch) => us ? (ch == 'X' || ch == 'Y' ? Color.FromArgb(0x9e, 0xa0, 0xb8) : Color.FromArgb(0x62, 0x57, 0x94))
                : ch == 'A' ? Color.FromArgb(0xeb, 0x1a, 0x1d) : ch == 'B' ? Color.FromArgb(0xfe, 0xce, 0x15)
                : ch == 'X' ? Color.FromArgb(0x07, 0x49, 0xb4) : Color.FromArgb(0x00, 0x8d, 0x45);
            void Button(float x, float y, char ch)
            {
                var c = Tone(ch);
                if (us && (ch == 'X' || ch == 'Y'))
                {
                    // North American X and Y: light from the centre, darker
                    // towards the edge, nothing else
                    using var path = new GraphicsPath();
                    path.AddEllipse(C(x, y, kBtn));
                    Color Mix(Color k, Color to, float t) => Color.FromArgb((int)(k.R + (to.R - k.R) * t), (int)(k.G + (to.G - k.G) * t), (int)(k.B + (to.B - k.B) * t));
                    using var pb = new PathGradientBrush(path) { CenterPoint = P(x, y), CenterColor = Mix(c, Color.White, 0.3f), SurroundColors = new[] { Mix(c, Color.Black, 0.3f) } };
                    g.FillPath(pb, path);
                }
                else
                {
                    using var b = new SolidBrush(c);
                    g.FillEllipse(b, C(x, y, kBtn));
                    using var shine = new SolidBrush(Color.FromArgb(70, Color.White));
                    g.FillEllipse(shine, R(x - 9, y - 12.5f, 12, 7.5f));
                }
                using var pen = new Pen(Color.FromArgb(90, Color.Black), 1.5f);
                g.DrawEllipse(pen, C(x, y, kBtn));
            }
            Button(kPlateX, kCY - kBtnDY, 'X');
            Button(kPlateX + kBtnDX, kCY, 'A');
            Button(kPlateX, kCY + kBtnDY, 'B');
            Button(kPlateX - kBtnDX, kCY, 'Y');
            // letters printed in light grey on the ring, outside the buttons
            // (where the photo of the controller has them)
            var ink = Color.FromArgb(0xc6, 0xc8, 0xc8);
            void Print(string t, float x, float y) =>
                TextRenderer.DrawText(g, t, Theme.Bold, Rectangle.Round(C(x, y, 9)), ink,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            Print("X", kPlateX + 30, kCY - kBtnDY - 22);
            Print("A", kPlateX + kBtnDX + 25, kCY - 17);
            Print("Y", kPlateX - kBtnDX - 27, kCY + 16);
            Print("B", kPlateX - 30, kCY + kBtnDY + 23);

            // Puntini in cima a tutto
            for (int i = 0; i < Chips.Length; i++)
            {
                if (padMode && Chips[i].Key.Length == 0) continue;
                bool lit = Chips[i] == hot || Chips[i].Hot;
                using var dot = new SolidBrush(lit ? Theme.AccentLight : Theme.Text);
                using var ring = new Pen(Theme.Back, 1.5f);
                g.FillEllipse(dot, ends[i].X - 3.5f, ends[i].Y - 3.5f, 7, 7);
                g.DrawEllipse(ring, ends[i].X - 3.5f, ends[i].Y - 3.5f, 7, 7);
            }
            for (int t = 0; t < 2 && !NoTriggers; t++)
            {
                bool lit = Triggers[t] == hot || Triggers[t].Hot;
                using var dot = new SolidBrush(lit ? Theme.AccentLight : Theme.Text);
                using var ring = new Pen(Theme.Back, 1.5f);
                g.FillEllipse(dot, trigEnds[t].X - 3.5f, trigEnds[t].Y - 3.5f, 7, 7);
                g.DrawEllipse(ring, trigEnds[t].X - 3.5f, trigEnds[t].Y - 3.5f, 7, 7);
            }
        }
    }

    // Scelta tra poche voci, come pulsanti uniti: la voce scelta e' verde
    internal class Segmented : Control
    {
        private readonly string[] items;
        private readonly bool[] enabled;
        private int selected, hover = -1;
        public event EventHandler? SelectedIndexChanged;

        public int SelectedIndex
        {
            get => selected;
            set
            {
                if (value == selected || value < 0 || value >= items.Length) return;
                selected = value;
                Invalidate();
                SelectedIndexChanged?.Invoke(this, EventArgs.Empty);
            }
        }

        public Segmented(string[] items)
        {
            this.items = items;
            enabled = items.Select(_ => true).ToArray();
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            Height = 30;
            Font = Theme.Bold;
            Cursor = Cursors.Hand;
        }

        public void SetEnabled(int i, bool on) { enabled[i] = on; Invalidate(); }

        private int At(int x) => Math.Clamp(x * items.Length / Math.Max(1, Width), 0, items.Length - 1);

        protected override void OnMouseMove(MouseEventArgs e) { int h = At(e.X); if (h != hover) { hover = h; Invalidate(); } base.OnMouseMove(e); }
        protected override void OnMouseLeave(EventArgs e) { hover = -1; Invalidate(); base.OnMouseLeave(e); }
        protected override void OnMouseClick(MouseEventArgs e)
        {
            int i = At(e.X);
            if (enabled[i]) SelectedIndex = i;
            base.OnMouseClick(e);
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(Parent?.BackColor ?? Theme.CardBack);
            Theme.Smooth(g);
            var r = new RectangleF(0.5f, 0.5f, Width - 2, Height - 2);
            Theme.FillRound(g, Theme.Deep, r, 9);
            Theme.DrawRound(g, Theme.ButtonOff, r, 9);
            float w = (Width - 2) / (float)items.Length;
            for (int i = 0; i < items.Length; i++)
            {
                var cell = new RectangleF(0.5f + i * w + 3, 3.5f, w - 6, Height - 8);
                if (i == selected)
                {
                    Theme.FillRound(g, Theme.Active, cell, 7);
                    if (Theme.ActiveBorder.A > 0) Theme.DrawRound(g, Theme.ActiveBorder, cell, 7);
                }
                else if (i == hover && enabled[i])
                    Theme.FillRound(g, Theme.Hover, cell, 7);
                var color = i == selected ? Theme.ActiveText : enabled[i] ? Theme.Text : Theme.Faint;
                TextRenderer.DrawText(g, Lang.T(items[i]), Font, Rectangle.Round(cell), color,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.EndEllipsis);
            }
        }
    }
}
