using SDL2;

namespace Zelda_3_Launcher
{
    public class MyController
    {
        public bool connected = false;

        public MyController()
        {
            // SDL already started by the window may not have seen a controller
            // attached since: PadConnected updates it first. Every one connected
            // is opened and stays open: its buttons reach KeyBindings.Poll
            connected = PadConnected();
            if (connected)
                foreach (var _ in OpenPads()) { }
        }

        internal static string? ConvertButtonID(byte button)
        {
            switch (button)
            {
                case 0:
                    return "A";
                case 1:
                    return "B";
                case 2:
                    return "X";
                case 3:
                    return "Y";
                case 4:
                    return "Back";
                case 5:
                    return "Guide";
                case 6:
                    return "Start";
                case 7:
                    return "L3";
                case 8:
                    return "R3";
                case 9:
                    return "Lb";
                case 10:
                    return "Rb";
                case 11:
                    return "DPadUp";
                case 12:
                    return "DPadDown";
                case 13:
                    return "DPadLeft";
                case 14:
                    return "DPadRight";
                default:
                    return null;
            }
        }

        // Vibrazione di prova con la forza scelta, come quella del menu del gioco
        // (Host_Rumble: solo il motore pesante, leggera 40%, media 70%, forte 100%)
        private static System.Windows.Forms.Timer? rumbleStop;
        public static void TestRumble(int level)
        {
            float[] scale = { 0, 0.4f, 0.7f, 1.0f };
            if (level <= 0 || level > 3) return;
            try
            {
                SDL.SDL_SetHint(SDL.SDL_HINT_JOYSTICK_ALLOW_BACKGROUND_EVENTS, "1");
                if (SDL.SDL_WasInit(SDL.SDL_INIT_GAMECONTROLLER) == 0)
                    SDL.SDL_InitSubSystem(SDL.SDL_INIT_GAMECONTROLLER);
                SDL.SDL_GameControllerUpdate();
                var strength = (ushort)(scale[level] * 0xffff);
                // restano aperti: chiuderli fermerebbe la vibrazione
                foreach (var gc in OpenPads())
                    SDL.SDL_GameControllerRumble(gc, strength, 0, 500);
                // nel launcher nessuno aggiorna SDL: la fermiamo noi dopo 500 ms
                rumbleStop?.Stop();
                rumbleStop = new System.Windows.Forms.Timer { Interval = 500 };
                rumbleStop.Tick += (s, e) =>
                {
                    ((System.Windows.Forms.Timer)s!).Stop();
                    if (SDL.SDL_WasInit(SDL.SDL_INIT_GAMECONTROLLER) == 0) return;
                    for (int i = 0; i < SDL.SDL_NumJoysticks(); i++)
                    {
                        var gc = SDL.SDL_GameControllerFromInstanceID(SDL.SDL_JoystickGetDeviceInstanceID(i));
                        if (gc != IntPtr.Zero) SDL.SDL_GameControllerRumble(gc, 0, 0, 0);
                    }
                };
                rumbleStop.Start();
            }
            catch (Exception) { }  // SDL2.dll mancante o controller staccato
        }

        // Un controller e' collegato adesso (anche attaccato o staccato dopo l'avvio)
        public static bool PadConnected()
        {
            try
            {
                if (SDL.SDL_WasInit(SDL.SDL_INIT_GAMECONTROLLER) == 0)
                {
                    SDL.SDL_SetHint(SDL.SDL_HINT_JOYSTICK_ALLOW_BACKGROUND_EVENTS, "1");
                    SDL.SDL_InitSubSystem(SDL.SDL_INIT_GAMECONTROLLER);
                }
                SDL.SDL_GameControllerUpdate();  // nota i controller attaccati o staccati
                for (int i = 0; i < SDL.SDL_NumJoysticks(); i++)
                    if (SDL.SDL_IsGameController(i) == SDL.SDL_bool.SDL_TRUE)
                        return true;
            }
            catch (Exception) { }  // SDL2.dll mancante
            return false;
        }

        // Family of the connected controller, for the names of shoulders and
        // triggers on screen (as in the game, Host_PadButtonLabel): the one with
        // triggers first, otherwise the first one. Xbox also for unknown pads
        public enum Family { None, Xbox, PlayStation, Nintendo }
        // the one shown now (SettingsWindow keeps it up to date)
        public static Family Shown = Family.None;

        public static Family PadFamily()
        {
            if (!PadConnected()) return Family.None;
            var found = Family.None;
            try
            {
                foreach (var gc in OpenPads())
                {
                    var f = SDL.SDL_GameControllerGetType(gc) switch
                    {
                        SDL.SDL_GameControllerType.SDL_CONTROLLER_TYPE_PS3 or
                        SDL.SDL_GameControllerType.SDL_CONTROLLER_TYPE_PS4 or
                        SDL.SDL_GameControllerType.SDL_CONTROLLER_TYPE_PS5 => Family.PlayStation,
                        SDL.SDL_GameControllerType.SDL_CONTROLLER_TYPE_NINTENDO_SWITCH_PRO => Family.Nintendo,
                        _ => Family.Xbox,
                    };
                    if (HasTriggers(gc)) return f;
                    if (found == Family.None) found = f;
                }
            }
            catch (Exception) { }
            return found;
        }

        // Name on screen of a pad button of zelda3.ini (Lb, L1, LT...): shoulders
        // and triggers as written on the connected controller
        public static string PadLabel(string button)
        {
            int i = button.ToLowerInvariant() switch { "lb" or "l1" => 0, "rb" or "r1" => 1, "lt" => 2, "rt" => 3, _ => -1 };
            if (i < 0)
            {
                // the face and middle buttons as printed on the connected one
                // (SDL names them by position on PlayStation: A is the cross)
                var b = button.ToLowerInvariant();
                return Shown switch
                {
                    Family.PlayStation => b switch { "a" => "✕", "b" => "○", "x" => "□", "y" => "△", "back" => "Share", "start" => "Options", "guide" => "PS", _ => button },
                    Family.Nintendo => b switch { "back" => "−", "start" => "+", "guide" => "Home", _ => button },
                    Family.Xbox => b switch { "back" => "View", "start" => "Menu", _ => button },
                    _ => button,
                };
            }
            string[][] names = { new[] { "LB", "RB", "LT", "RT" }, new[] { "L1", "R1", "L2", "R2" }, new[] { "L", "R", "ZL", "ZR" } };
            return names[Shown == Family.PlayStation ? 1 : Shown == Family.Nintendo ? 2 : 0][i];
        }

        // Keys on LT or RT on the keyboard: L and R are the shoulders of a
        // modern controller and are called as on one (LB and RB)
        public static bool KeyboardShoulders;

        // LT and RT in a text (already translated) as the connected controller calls them
        public static string TriggerText(string s)
        {
            if (KeyboardShoulders)
            {
                // L and R alone (not L' of an Italian word, not LT)
                s = System.Text.RegularExpressions.Regex.Replace(s, @"(?<![\w'’])L(?![\w'’])", PadLabel("LB"));
                s = System.Text.RegularExpressions.Regex.Replace(s, @"(?<![\w'’])R(?![\w'’])", PadLabel("RB"));
            }
            if (Shown != Family.PlayStation && Shown != Family.Nintendo) return s;
            s = System.Text.RegularExpressions.Regex.Replace(s, @"\bLT\b", PadLabel("LT"));
            return System.Text.RegularExpressions.Regex.Replace(s, @"\bRT\b", PadLabel("RT"));
        }

        // A connected controller has LT and RT (a modern one): an SNES-style
        // controller has only L and R. As in the game (UpdatePadConnected)
        public static bool PadHasTriggers()
        {
            if (!PadConnected()) return false;
            try
            {
                return OpenPads().Any(HasTriggers);
            }
            catch (Exception) { }
            return false;
        }

        // Every connected controller, opened if needed (they stay open)
        private static IEnumerable<IntPtr> OpenPads()
        {
            for (int i = 0; i < SDL.SDL_NumJoysticks(); i++)
            {
                if (SDL.SDL_IsGameController(i) != SDL.SDL_bool.SDL_TRUE) continue;
                var gc = SDL.SDL_GameControllerFromInstanceID(SDL.SDL_JoystickGetDeviceInstanceID(i));
                if (gc == IntPtr.Zero) gc = SDL.SDL_GameControllerOpen(i);
                if (gc != IntPtr.Zero) yield return gc;
            }
        }

        private static bool HasTriggers(IntPtr gc) =>
            SDL.SDL_GameControllerHasAxis(gc, SDL.SDL_GameControllerAxis.SDL_CONTROLLER_AXIS_TRIGGERLEFT) == SDL.SDL_bool.SDL_TRUE &&
            SDL.SDL_GameControllerHasAxis(gc, SDL.SDL_GameControllerAxis.SDL_CONTROLLER_AXIS_TRIGGERRIGHT) == SDL.SDL_bool.SDL_TRUE;
    }

}
