using System.Runtime.CompilerServices;
using IniParser.Model.Configuration;
using IniParser.Parser;

namespace Zelda_3_Launcher
{
    // I testi restano scritti in inglese nel codice e vengono tradotti qui.
    // The launcher's own language (en, it, fr, de, es) is chosen in the settings
    // and kept in launcher_language.txt next to the launcher; on the first start
    // it is the language of Windows. The French, German and Spanish texts are
    // in Lang.fr.cs, Lang.de.cs and Lang.es.cs.
    internal static partial class Lang
    {
        public static string Code = "en";
        public static bool Italian => Code == "it";

        // The languages of the launcher, with their own names, in alphabetical order
        public static readonly (string code, string name)[] Languages =
        {
            ("de", "Deutsch"), ("en", "English"), ("es", "Español"), ("fr", "Français"), ("it", "Italiano"),
        };

        private static string LanguagePath => Path.Combine(AppContext.BaseDirectory, "launcher_language.txt");

        // The language of Windows when the launcher has it, otherwise English
        public static string WindowsCode
        {
            get
            {
                var c = System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName;
                return Languages.Any(l => l.code == c) ? c : "en";
            }
        }

        // Culture of the launcher's language, for sorting
        public static System.Globalization.CultureInfo Culture =>
            System.Globalization.CultureInfo.GetCultureInfo(Code switch { "it" => "it-IT", "fr" => "fr-FR", "de" => "de-DE", "es" => "es-ES", _ => "en-US" });

        // Windows in italiano: senza impostazioni (primo avvio, ini nuovo) launcher
        // e dialoghi partono in italiano; per tutti gli altri in inglese
        public static bool WindowsItalian =>
            System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "it";

        // Windows in Spanish: without settings the game starts in Spanish (dialogues,
        // when the assets have them, and the options menu); the launcher stays in English
        public static bool WindowsSpanish =>
            System.Globalization.CultureInfo.CurrentUICulture.TwoLetterISOLanguageName == "es";

        // Game language for a new zelda3.ini, from the language of Windows
        public static string DefaultGameLanguage => WindowsItalian ? "it" : WindowsSpanish ? "es" : "us";

        // Reads the language chosen in the launcher. The first time it is the
        // language of Windows; who already had the dialogue in Italian keeps the
        // launcher in Italian (up to 1.9.4 the launcher followed the dialogue)
        public static void Load()
        {
            string? code = null;
            try
            {
                if (File.Exists(LanguagePath))
                    code = File.ReadAllText(LanguagePath).Trim().ToLowerInvariant();
            }
            catch { }
            if (code != null && Languages.Any(l => l.code == code))
            {
                Code = code;
                return;
            }
            code = WindowsCode;
            try
            {
                if (File.Exists(IniFile.UserIni) &&
                    string.Equals(IniFile.Load(IniFile.UserIni)["General"]["Language"]?.Trim(), "it", StringComparison.OrdinalIgnoreCase))
                    code = "it";
            }
            catch { }
            Save(code);
        }

        // The language chosen by the user, kept for the next starts
        public static void Save(string code)
        {
            Code = code;
            try { File.WriteAllText(LanguagePath, code); } catch { }
        }

        private static Dictionary<string, string>? Table => Code switch
        {
            "it" => kItalian, "fr" => kFrench, "de" => kGerman, "es" => kSpanish, _ => null,
        };

        private static (string, string)[]? Sentences => Code switch
        {
            "it" => kSentences, "fr" => kSentencesFr, "de" => kSentencesDe, "es" => kSentencesEs, _ => null,
        };

        // Testo intero (pulsanti, etichette, suggerimenti)
        public static string T(string en)
        {
            var table = Table;
            if (table == null || en == null) return en!;
            return table.TryGetValue(en, out var t) ? t : en;
        }

        // A text with {0}, {1}...: translated, then filled in
        public static string F(string en, params object[] args) => string.Format(T(en), args);

        // Messaggio composto da pezzi: si traducono le frasi che contiene
        public static string M(string en)
        {
            var table = Table;
            if (table == null || en == null) return en!;
            if (table.TryGetValue(en, out var whole)) return whole;
            foreach (var (a, b) in Sentences!)
                en = en.Replace(a, b);
            return en;
        }

        public static DialogResult Show(string text) => DarkMessage.Show(M(text));
        public static DialogResult Show(string text, string caption) => DarkMessage.Show(M(text), T(caption));
        public static DialogResult Show(string text, string caption, MessageBoxButtons b) => DarkMessage.Show(M(text), T(caption), b);
        public static DialogResult Show(string text, string caption, MessageBoxButtons b, MessageBoxIcon i) => DarkMessage.Show(M(text), T(caption), b, i);
        public static DialogResult Show(string text, string caption, MessageBoxButtons b, MessageBoxIcon i, MessageBoxDefaultButton d) => DarkMessage.Show(M(text), T(caption), b, i, d);

        // Testo originale (inglese) dei controlli, per poter tornare all'inglese
        private class Original { public string Text = ""; public string? Tip; }
        private static readonly ConditionalWeakTable<Control, Original> originals = new();

        // Traduce (o riporta in inglese) un form e tutti i suoi controlli
        public static void Apply(Control root, ToolTip? tip)
        {
            Walk(root, tip);
        }

        private static void Walk(Control c, ToolTip? tip)
        {
            if (!originals.TryGetValue(c, out var o))
            {
                o = new Original { Text = c.Text, Tip = tip?.GetToolTip(c) };
                originals.Add(c, o);
            }
            // Nei campi di testo e negli elenchi il testo e' un valore, non un'etichetta
            if (c is not TextBox && c is not ComboBox && c is not NumericUpDown)
                c.Text = o.Text.Contains('\n') ? M(o.Text) : T(o.Text);  // testi su piu' righe: frase per frase
            if (tip != null && !string.IsNullOrEmpty(o.Tip))
                tip.SetToolTip(c, T(o.Tip));
            foreach (Control child in c.Controls)
                Walk(child, tip);
        }

        private static readonly Dictionary<string, string> kItalian = new()
        {
            // Finestra principale
            ["Download"] = "Scarica",
            ["Update"] = "Aggiorna",
            ["Repair"] = "Ripara",
            ["Restore"] = "Ripristina",
            ["Re-build"] = "Ricompila",
            ["Launch Zelda 3"] = "Avvia Zelda 3",
            ["Launching..."] = "Avvio...",
            ["Running..."] = "In esecuzione...",
            ["Settings"] = "Impostazioni",
            ["Restore INI"] = "Ripristina INI",
            ["Downloading..."] = "Download...",
            ["Building..."] = "Compilazione...",
            ["Modifying python311._pth..."] = "Modifica di python311._pth...",
            ["Downloading pip..."] = "Download di pip...",
            ["Installing dependencies..."] = "Installazione dipendenze...",
            ["Extracting assets..."] = "Estrazione risorse...",
            ["Modifying installation bat..."] = "Modifica del file bat...",
            ["Building zelda3.exe..."] = "Compilazione di zelda3.exe...",
            ["Downloading zelda3.exe..."] = "Download di zelda3.exe...",
            ["Backing up zelda3.ini..."] = "Copia di sicurezza di zelda3.ini...",
            ["Modifying zelda3.ini..."] = "Modifica di zelda3.ini...",
            ["Done"] = "Fatto",

            // Finestre di avanzamento
            ["Update Status"] = "Stato",
            ["Repository Download"] = "Download del repository",
            ["Downloading a fresh copy of the zelda3 repository..."] = "Download di una copia aggiornata del repository zelda3...",
            ["Copying ROM File"] = "Copia della ROM",
            ["Copying ROM file to proper directory..."] = "Copia della ROM nella cartella corretta...",
            ["Downloading TCC"] = "Download di TCC",
            ["Downloading TCC build tools..."] = "Download degli strumenti di compilazione TCC...",
            ["Downloading SDL2"] = "Download di SDL2",
            ["Downloading SDL2..."] = "Download di SDL2...",
            ["Downloading Python"] = "Download di Python",
            ["Downloading Python..."] = "Download di Python...",
            ["Downloading pip"] = "Download di pip",

            // Impostazioni
            ["NOTE: You can hover over an option to get a more detailed description of what each setting does."] =
                "NOTA: passa con il mouse su un'opzione per leggerne una descrizione più dettagliata.",
            ["Gameplay"] = "Gioco",
            ["General"] = "Generale",
            ["Graphics"] = "Grafica",
            ["Sound"] = "Audio",
            ["Language:"] = "Lingua:",
            ["Keymapping"] = "Tasti",
            ["HD Improvements..."] = "Migliorie HD...",
            ["HD Improvements"] = "Migliorie HD",
            ["Reset"] = "Ripristina",
            ["Resetting..."] = "Ripristino...",
            ["Save"] = "Salva",
            ["Saving..."] = "Salvataggio...",
            ["Cancel"] = "Annulla",
            ["X button for items"] = "Tasto X per gli strumenti",
            ["Switch items with L and R"] = "Cambio strumenti con L e R",
            ["L and R buttons for items"] = "Tasti L e R per gli strumenti",
            ["Limit L/R switch to first 4 items"] = "L/R solo sui primi 4 strumenti",
            ["Switch items with LT and RT"] = "Cambio strumenti con LT e RT",
            ["Limit LT/RT switch to first 4 items"] = "LT/RT solo sui primi 4 strumenti",
            ["Allow turning while dashing"] = "Sterzata durante la corsa",
            ["Mirror teleports to Dark World"] = "Specchio verso il Mondo delle Tenebre",
            ["Collect Items w/ Sword"] = "Raccogli strumenti con la spada",
            ["Break Pots w/ Sword"] = "Rompi vasi con la spada",
            ["Disable low heart beep"] = "Niente bip con pochi cuori",
            ["Save hearts and magic state"] = "Salva stato cuori e magia",
            ["Skip intro with a key"] = "Salta intro con un tasto",
            ["Indicate max resources"] = "Evidenzia risorse al massimo",
            ["More active bombs"] = "Più bombe attive",
            ["Larger wallet"] = "Borsa più grande",
            ["Miscellaneous minor fixes"] = "Correzioni minori varie",
            ["Game changing bug fixes"] = "Correzioni maggiori",
            ["Various GBA fixes"] = "Correzioni varie GBA",
            ["The small fixes and differences of the GBA version."] = "Le piccole correzioni e differenze della versione GBA.",
            ["Enchanted rocks"] = "Rocce incantate",
            ["As on GBA, when Link enters an area, sometimes one small rock sparkles. Hit it with the sword for a few seconds: it drops rupees and then bombs."] =
                "Come su GBA, entrando in un'area a volte una roccia piccola brilla. Colpiscila con la spada per qualche secondo: lascia cadere rupie e poi bombe.",
            ["Map like A Link Between Worlds"] = "Mappa come A Link Between Worlds",
            ["The map now has the shortcuts of Zelda: A Link Between Worlds."] =
                "La mappa ora ha le scorciatoie di Zelda: A Link Between Worlds.",
            ["Dark World shops as on GBA"] = "Negozi del Mondo delle Tenebre come su GBA",
            ["Palace of the Four Sword"] = "Palazzo Quadrispada",
            ["The extra dungeon of the GBA version, with its doorway on the Pyramid. Inside it Sword and items as on GBA and Game changing bug fixes are always on, as needed to complete it; outside they are as you chose them."] =
                "Il labirinto aggiuntivo della versione GBA con l'ingresso sulla Piramide. Al suo interno Spada e strumenti come su GBA e Correzioni maggiori sono sempre attive, perché servono a completarlo; fuori restano come le hai scelte.",
            ["As on GBA, the ruined house of the Village of Outcasts is a shop that sells a Bee, a fairy and the Golden Bee. The shopkeeper sells the Golden Bee only after seeing one in Link's bottle. The shop of the Red Shield sells the Fighter's Shield in place of the Bee."] =
                "Come su GBA, la casa in rovina del Villaggio dei Reietti è un negozio che vende un'Ape, una fata e l'Ape d'oro. Il negoziante vende l'Ape d'oro solo dopo averne vista una in un'ampolla di Link. Il negozio dello Scudo Rosso vende lo Scudo del Guerriero al posto dell'Ape.",
            ["Title \"Triforce of the Gods\""] = "Titolo \"La Triforza delle Dee\"",
            ["The title screen shows \"Triforce of the Gods\" instead of \"A Link to the Past\", like the Japanese title. The title is in the language of the dialogue: \"La Triforza delle Dee\", \"Trifuerza de los Dioses\", \"La Triforce des Dieux\", \"Triforce der Götter\"."] =
                "Nella schermata del titolo compare \"La Triforza delle Dee\" al posto di \"A Link to the Past\", come nel titolo giapponese. Il titolo è nella lingua dei dialoghi: \"Triforce of the Gods\", \"Trifuerza de los Dioses\", \"La Triforce des Dieux\", \"Triforce der Götter\".",
            ["Bird travel point 9"] = "Punto di volo 9",
            ["Adds the ninth bird travel point of the GBA version, on the eastern summit of Death Mountain. It appears once Turtle Rock is open."] =
                "Aggiunge il nono punto di volo della versione GBA, in cima al Monte Morte a est. Compare quando la Rocca Tartaruga è aperta.",
            ["Adds a ninth point to the bird travel map: the eastern summit of Death Mountain, on the plateau with the pegs above Turtle Rock."] =
                "Aggiunge un nono punto alla mappa del volo con l'uccello: la cima a est del Monte Morte, sulla piattaforma dei pioli sopra la Rocca Tartaruga.",
            ["Autosave"] = "Autosalva",
            ["Performance in title"] = "Prestazioni nel titolo",
            ["Unchanged sprites"] = "Sprite invariati",
            ["Extend Y"] = "Estendi Y",
            ["Disable frame delay"] = "Niente ritardo dei frame",
            ["No visual fixes"] = "Niente correzioni grafiche",
            ["Aspect Ratio"] = "Proporzioni",
            ["Normal (4:3)"] = "Normale (4:3)",
            ["Widescreen (16:9)"] = "Panoramico (16:9)",
            ["Steam Deck (16:10)"] = "Steam Deck (16:10)",
            ["Laptop / tablet (3:2)"] = "Portatile / tablet (3:2)",
            ["Ultrawide (18:9)"] = "Ultrapanoramico (18:9)",
            ["Window size"] = "Dimensione finestra",
            ["Auto"] = "Automatica",
            ["Custom"] = "Personalizzata",
            ["Fullscreen Mode"] = "Schermo intero",
            ["Windowed"] = "Finestra",
            ["Borderless Fullscreen"] = "Schermo intero senza bordi",
            ["Fullscreen"] = "Schermo intero esclusivo",
            ["Optimized SNES PPU"] = "PPU SNES ottimizzata",
            ["No sprite limit"] = "Niente limite degli sprite",
            ["Linear filtering"] = "Filtro lineare",
            ["Enhanced Mode7"] = "Mode7 migliorato",
            ["Stretch"] = "Allarga",
            ["Fewer flashes (VC)"] = "Meno flash VC",
            ["Fewer flashes (GBA)"] = "Meno flash GBA",
            ["Render Method:"] = "Rendering:",
            ["Window Scaling:"] = "Scala finestra:",
            ["Custom Link sprites"] = "Sprite di Link personalizzati",
            ["Custom Sprite Downloads"] = "Scarica sprite",
            ["Use GLSL shader"] = "Usa shader GLSL",
            ["Suggested Shaders"] = "Shader consigliati",
            ["Enable audio"] = "Attiva audio",
            ["Mute"] = "Muto",
            ["Audio Channels"] = "Canali audio",
            ["Stereo"] = "Stereo",
            ["Mono"] = "Mono",
            ["Audio Frequency:"] = "Frequenza audio:",
            ["Audio Samples:"] = "Campioni audio:",
            ["Enable MSU"] = "Attiva MSU",
            ["MSU Settings"] = "Impostazioni MSU",
            ["Resume MSU"] = "Riprendi MSU",
            ["MSU Volume:"] = "Volume MSU:",
            ["MSU volume"] = "Volume MSU",
            ["Volume of the MSU music only (0-100), on top of Volume: the game's music and the sound effects keep Volume. It can also be changed in the game (Esc)."] =
                "Volume della sola musica MSU (0-100), in aggiunta a Volume: la musica del gioco e gli effetti sonori seguono solo Volume. Si può cambiare anche nel gioco (Esc).",
            ["MSU version"] = "Versione MSU",
            ["MSU Directory:"] = "Cartella MSU:",
            ["Copying MSU Files..."] = "Copia dei file MSU...",

            // Suggerimenti delle impostazioni
            ["Limit the items you will cycle through to just the first four items."] = "Con L e R scorri solo i primi quattro strumenti.",
            ["Limit the items you will cycle through with LT and RT to just the first four items."] = "Con LT e RT scorri solo i primi quattro strumenti.",
            ["Allows you to turn when dashing with the Pegasus Boots, as in Ancient Stone Tablets."] = "Puoi cambiare direzione mentre corri con i Calzari di Pegaso come su Ancient Stone Tablets.",
            ["Magic Mirror works in both directions."] = "Lo Specchio Magico funziona in entrambe le direzioni.",
            ["You can collect items with your sword from a distance"] = "Puoi raccogliere strumenti a distanza con la spada",
            ["You can break pots if you have a L2 or higher sword"] = "Puoi rompere i vasi se hai una spada di livello 2 o superiore",
            ["Disables the beeping when you are low health."] = "Disattiva il bip quando hai pochi cuori.",
            ["Save and quit remembers the hearts and magic you have instead of giving back the starting ones; on the file select, hearts that aren't full are shown."] =
                "Salva ed esci ricorda i cuori e la magia che hai invece di ridare quelli di partenza; nella scelta della partita i cuori non pieni vengono visualizzati.",
            ["You can skip the intro as in the EUR version."] = "Puoi saltare l'introduzione come nella versione EUR.",
            ["Values will appear as yellow/orange when you have max resources (rupees, arrows, bombs)."] =
                "I valori diventano gialli/arancioni quando rupie, frecce o bombe sono al massimo.",
            ["Can have 5 active bombs instead of 2."] = "Puoi avere fino a 5 bombe attive anziché 2.",
            ["Can carry 9999 rupees."] = "Puoi portare 9999 rupie.",
            ["Small bugs of the original game fixed, without changing how it plays."] = "Piccoli errori del gioco originale corretti, senza cambiare come si gioca.",
            ["Bugs of the original game fixed that change how it plays. Always on inside the Palace of the Four Sword."] = "Errori del gioco originale corretti che cambiano come si gioca. Sempre attive nel Palazzo Quadrispada.",
            ["Displays 240 vertical lines rather than the default 224."] = "Mostra 240 righe verticali invece delle 224 originali.",
            ["Avoid fixing some graphics glitches. If enabled, memory compare will not work."] = "Non corregge alcuni difetti grafici. Se attivo, il confronto della memoria non funziona.",
            ["Avoid changing sprite spawn/die behavior. (Required for replay compatibility)."] = "Non cambia la comparsa e scomparsa degli sprite (serve per la compatibilità dei replay).",
            ["Steam Deck\'s untraditional aspect ratio"] = "Le proporzioni particolari dello Steam Deck",
            ["Traditional widescreen screens"] = "Schermi panoramici tradizionali",
            ["Original output of the SNES"] = "L'immagine originale dello SNES",
            ["Show current performance in window title."] = "Mostra le prestazioni nel titolo della finestra.",
            ["Wait for the screen refresh when drawing, so the picture never tears. Turned off, the game still runs at 60 frames per second."] =
                "Aspetta l'aggiornamento dello schermo prima di disegnare, così l'immagine non si strappa mai. Spento, il gioco va comunque a 60 fotogrammi al secondo.",
            ["Automatically save state on quit and reload on start"] = "Salva lo stato all'uscita e lo ricarica all'avvio",
            ["Disable the SDL_Delay that happens on each frame (Gives slightly better performance if your display is set to exactly 60Hz)."] =
                "Disattiva l'SDL_Delay a ogni frame (prestazioni un po' migliori se lo schermo è esattamente a 60 Hz).",
            ["This is the aspect ratio which the game will render. All aspect ratios other than Normal will result in black bars on the left and right in various scenarios."] =
                "Le proporzioni con cui il gioco viene disegnato. Con proporzioni diverse da Normale in alcune scene compaiono bande nere ai lati.",
            ["The game will play within a window on the desktop at your selected aspect ratio and window scaling"] =
                "Il gioco si apre in una finestra sul desktop, con le proporzioni e la scala scelte",
            ["Game will launch in exclusive fullscreen mode"] = "Il gioco si avvia a schermo intero esclusivo",
            ["Game will launch in borderless fullscreen"] = "Il gioco si avvia a schermo intero senza bordi",
            ["Height"] = "Altezza",
            ["Width"] = "Larghezza",
            ["Set a custom aspect ratio"] = "Imposta una dimensione personalizzata",
            ["Automatically resize window to match selected aspect ratio"] = "Ridimensiona la finestra in base alle proporzioni scelte",
            ["Use an optimized SNES PPU implementation (potentially buggy)."] = "Usa una versione ottimizzata della PPU dello SNES (può avere difetti).",
            ["This sets the scaling of the game window when not fullscreen"] = "La scala della finestra di gioco quando non è a schermo intero",
            ["Display the world map with higher resolution."] = "Mostra la mappa del mondo ad alta risoluzione.",
            ["3D Triforce and crystals"] = "Triforza e cristalli in 3D",
            ["With OpenGL on, the Triforce and the Crystals are drawn in 3D, sharp at the resolution of the window."] = "Con OpenGL attivo la Triforza e i Cristalli sono disegnati in 3D, nitidi alla risoluzione della finestra.",
            ["Music as in A Link Between Worlds"] = "Musiche come A Link Between Worlds",
            ["Zelda's Lullaby and the Death Mountain theme are longer, with the verses of the modern Zelda games."] = "La ninnananna di Zelda e il tema del Monte Morte sono più lunghe con le strofe degli Zelda moderni.",
            ["Remove the sprite limit per scan line."] = "Rimuove il limite di sprite per riga.",
            ["Use linear filter. Softens image and results in less crisp pixels."] = "Usa il filtro lineare: l'immagine è più morbida e i pixel meno netti.",
            ["Sharp"] = "Nitido",
            ["Soft"] = "Sfocato",
            ["Black page"] = "Pagina nera",
            ["White page (CRT)"] = "Pagina bianca (CRT)",
            ["Sharp: crisp pixels. Soft: linear filter. Black page: less motion blur (OpenGL, 100 Hz or more). White page: tube TV look with scanlines (OpenGL); from 100 Hz also the Blur Busters CRT beam."] =
                "Nitido: pixel netti. Sfocato: filtro lineare. Pagina nera: meno scia nel movimento (OpenGL, da 100 Hz in su). Pagina bianca: aspetto da TV a tubo con le righe (OpenGL); da 100 Hz anche il fascio CRT di Blur Busters.",
            ["Stretches the graphics to take up the entire window/screen regardless of aspect ratio."] = "Allarga l'immagine fino a riempire finestra o schermo, ignorando le proporzioni.",
            ["This will enable the use of GLSL shaders.\r\n\r\nThis is only supported by the OpenGL renderer."] =
                "Attiva l'uso degli shader GLSL.\r\n\r\nFunziona solo con il rendering OpenGL.",
            ["Opens a dialog for selecting your GLSL shader file."] = "Apre una finestra per scegliere il file dello shader GLSL.",
            ["The path where your .glsl or .slslp file is located."] = "Il percorso del file .glsl o .glslp.",
            ["Opens a dialog for selecting your ZSPR custom sprite file."] = "Apre una finestra per scegliere il file ZSPR dello sprite.",
            ["The path where your .zspr file is located."] = "Il percorso del file .zspr.",
            ["Preview of the chosen sprite: Link standing in the four directions, then from the front with the Blue and Red Mail and as a bunny."] =
                "Anteprima dello sprite scelto: Link fermo nelle quattro direzioni, poi di fronte con la Corazza Blu, la Corazza Rossa e da coniglio.",
            ["No sprite chosen."] = "Nessuno sprite scelto.",
            ["File not found."] = "File non trovato.",
            ["This is not a valid ZSPR sprite."] = "Non è uno sprite ZSPR valido.",
            ["Green"] = "Verde",
            ["Blue"] = "Blu",
            ["Red"] = "Rossa",
            ["Bunny"] = "Coniglio",
            ["by"] = "di",
            ["Enables custom ZSPR Link sprites. Not available with Blond Link (Graphics)."] =
                "Attiva gli sprite ZSPR personalizzati di Link. Non disponibile con Link biondo (Grafica).",
            ["Click here for some custom sprites you can download."] = "Clicca qui per scaricare sprite personalizzati.",
            ["Rendering software used. SDL-software rendering may give better performance on Raspberry Pi"] =
                "Il sistema di rendering usato. SDL-Software può andare meglio su Raspberry Pi",
            ["Enable audio output by the game."] = "Attiva l'audio del gioco.",
            ["Silences the game: music and sounds go on unheard, so they come back at the right point. The other audio options are disabled. It can also be changed in the game (Esc)."] =
                "Toglie l'audio del gioco: musica e suoni vanno avanti senza sentirsi e tornano al punto giusto. Le altre opzioni audio si disattivano. Si cambia anche in gioco (Esc).",
            ["DSP frequency in samples per second."] = "Frequenza del DSP in campioni al secondo.",
            ["Audio buffer size in samples."] = "Dimensione del buffer audio in campioni.",
            ["Outputs audio to the left or right speakers based where the sound is generated on screen"] =
                "Manda il suono a sinistra o a destra in base a dove nasce sullo schermo",
            ["Uniform audio output across all speakers"] = "Stesso suono su tutti gli altoparlanti",
            ["Settings specifically for MSU"] = "Impostazioni dedicate alla musica MSU",
            ["Select the version of MSU you wish to use."] = "Scegli la versione MSU da usare.",
            ["MSU directory path"] = "Percorso della cartella MSU",
            ["Directory where MSU files are located."] = "La cartella dei file MSU.",
            ["Volume of all the sound of the game, the MSU music included (0-100). The volume keys change it too while playing."] =
                "Volume di tutto l'audio del gioco, musica MSU compresa (0-100). Lo cambiano anche i tasti del volume mentre si gioca.",
            ["Resume MSU music from the same point in the track when returning to an area."] =
                "Tornando in un'area, la musica MSU riprende dal punto in cui era.",
            ["Open dialog to select MSU directory"] = "Apre una finestra per scegliere la cartella MSU",
            ["Reset all settings to their default values"] = "Riporta tutte le impostazioni ai valori predefiniti",
            ["Save current settings and close window"] = "Salva le impostazioni e chiude la finestra",
            ["Close window without saving any settings"] = "Chiude la finestra senza salvare",
            ["Open a new settings menu exclusively for configuring keymappings for the game"] = "Apre la finestra per assegnare i tasti del gioco",
            ["HD improvements: camera, lighting, effects, transitions, automatic saves."] =
                "Migliorie HD: telecamera, luci, effetti, transizioni, salvataggi automatici.",
            ["This webpage will list the specific fixes"] = "Questa pagina elenca le correzioni",
            ["Select the language you would like to use."] = "Scegli la lingua dei dialoghi (e del launcher, se è l'italiano).",

            // Tasti
            ["Keymapper Utility"] = "Assegnazione tasti",
            ["Input type"] = "Input",
            ["Keyboard"] = "Tastiera",
            ["Controller"] = "Controller",
            ["Assign all Input"] = "Assegna tutti i tasti",
            ["Assign all"] = "Assegna tutti",
            ["Cheats"] = "Trucchi",
            ["Give one key:"] = "Dai una chiave:",
            ["Turbo:"] = "Turbo:",
            ["No Clip:"] = "No clip:",
            ["Restore Health:"] = "Ripristina salute:",
            ["Game Functions"] = "Funzioni di gioco",
            ["Volume down:"] = "Volume giù:",
            ["Volume up:"] = "Volume su:",
            ["Decrease window size:"] = "Riduci finestra:",
            ["Increase window size:"] = "Ingrandisci finestra:",
            ["Dim when paused"] = "Scurisci in pausa",
            ["Controller rumble"] = "Vibrazione del controller",
            ["Vibrates the controller as in Four Swords Adventures: bombs, damage, Pegasus Boots crashes, landings, hammer, medallions, boss defeats. Choosing a strength gives a test rumble."] = "Fa vibrare il controller come in Four Swords Adventures: bombe, danni, schianti con i Calzari di Pegaso, atterraggi, martello, medaglioni, boss sconfitti. Scegliendo una forza il controller vibra per prova.",
            ["Pause:"] = "Pausa:",
            ["Rewind"] = "Riavvolgi",
            ["While the key is held the game goes back in time, as in the emulators, up to one minute; let go and it plays on from there."] =
                "Finché tieni premuto il tasto il gioco torna indietro nel tempo, come negli emulatori, fino a un minuto; lasciato il tasto riprende da lì.",
            ["Reset:"] = "Reset:",
            ["Replays"] = "Replay",
            ["Replay controls"] = "Comandi dei replay",
            ["The game has an integrated replay and savestate system; its controls are listed here."] =
                "Il gioco ha un sistema integrato di replay e salvataggi rapidi; qui sono elencati i comandi.",
            ["Toggle replay speed:"] = "Velocità replay:",
            ["Stop replay:"] = "Ferma replay:",
            ["Performance"] = "Prestazioni",
            ["Switch PPU:"] = "Cambia PPU:",
            ["ToggleFPS:"] = "Mostra FPS:",
            ["Set each input sequentially (hit ESC to skip to the next input)."] = "Assegna i tasti uno dopo l'altro (ESC passa al successivo).",
            ["Select the input type you want to configure"] = "Scegli il tipo di comando da configurare",
            ["Allows you to walk through walls"] = "Permette di attraversare i muri",
            ["If you have no keys, give yourself a single key."] = "Se non hai chiavi, te ne dà una.",
            ["The game plays at an extremely fast speed."] = "Il gioco va a velocità molto alta.",
            ["Decreases the volume output of the game."] = "Abbassa il volume del gioco.",
            ["Increases the volume output of the game."] = "Alza il volume del gioco.",
            ["Decrease window scale by a factor of 1."] = "Riduce la scala della finestra di 1.",
            ["Increase window scale by a factor of 1."] = "Aumenta la scala della finestra di 1.",
            ["If enabled, the game will dim when paused via the special pause key."] = "Se attivo, il gioco si scurisce quando lo metti in pausa con il tasto apposito.",
            ["Pause the game without opening the menu."] = "Mette in pausa senza aprire il menu.",
            ["Reset the game."] = "Riavvia il gioco.",
            ["Toggle between Turbo and regular speed of the replays."] = "Alterna velocità turbo e normale dei replay.",
            ["Stop the current replay in progress."] = "Ferma il replay in corso.",
            ["Save all controller settings and close menu"] = "Salva i tasti e chiude la finestra",
            ["Reset all controller related settings"] = "Riporta i tasti ai valori predefiniti",
            ["Close keymapping utility without saving any changes"] = "Chiude senza salvare le modifiche",
            ["Restores all health. Holding \"Shift\" when pushing the button will refill your other resources."] =
                "Ripristina tutti i cuori. Tenendo premuto \"Shift\" ricarica anche le altre risorse.",
            ["Up"] = "Su",
            ["Down"] = "Giù",
            ["Left"] = "Sinistra",
            ["Right"] = "Destra",
            ["Pause"] = "Pausa",
            ["Increase window size"] = "Ingrandisci finestra",
            ["Decrease window size"] = "Riduci finestra",
            ["Volume up"] = "Volume su",
            ["Volume down"] = "Volume giù",
            ["Restore Health"] = "Ripristina salute",
            ["One Key"] = "Una chiave",
            ["No Clip"] = "Attraversa muri",
            ["Toggle replay speed"] = "Velocità replay",
            ["Stop replay"] = "Ferma replay",
            ["Switch PPU"] = "Cambia PPU",
            ["Toggle FPS"] = "Mostra FPS",
            ["Reset game"] = "Riavvia il gioco",
            ["Default keys"] = "Tasti predefiniti",
            ["Give one key"] = "Dai una chiave",
            ["Stop"] = "Ferma",
            ["Press..."] = "Premi...",
            ["Press a key"] = "Premi un tasto",
            ["Press the controller button. Esc cancels, after 5 seconds the previous one stays."] =
                "Premi il pulsante del controller. Esc annulla; dopo 5 secondi resta quello di prima.",
            ["Press the key. Esc cancels, after 5 seconds the previous one stays."] =
                "Premi il tasto. Esc annulla; dopo 5 secondi resta quello di prima.",
            ["Press the key (Ctrl, Shift and Alt can go with it) or a controller button. Esc cancels, after 5 seconds the previous one stays."] =
                "Premi il tasto (anche insieme a Ctrl, Maiusc o Alt) oppure un pulsante del controller. Esc annulla; dopo 5 secondi resta quello di prima.",
            ["Select the input type you want to configure. Controller can be chosen when one is connected."] =
                "Scegli se configurare la tastiera o il controller. Controller si può scegliere quando ne è collegato uno.",
            ["Puts back the default keys of both keyboard and controller. They are saved with Save."] =
                "Rimette i tasti predefiniti della tastiera e del controller. Si salvano con Salva.",
            ["The triggers of modern controllers: L and R that never hold items. They change page in the modern item menu, zoom the world map and, when L and R hold items, switch the item of Y.\n\nAt first the triggers on the controller, Y and U on the keyboard; right click takes the key away."] =
                "I grilletti dei controller moderni: L e R che non tengono mai strumenti. Cambiano pagina nel menu moderno, ingrandiscono la mappa del mondo e, se L e R tengono strumenti, cambiano quello di Y.\n\nAll'inizio i grilletti sul controller, Y e U sulla tastiera; il tasto destro lo toglie.",
            ["Click the box and press the key, or the controller button if Controller is chosen above. Esc cancels; after 5 seconds the previous one stays."] =
                "Fai clic sulla casella e premi il tasto, o il pulsante del controller se sopra è scelto Controller. Esc annulla; dopo 5 secondi resta quello di prima.",
            ["Switches between the optimized SNES PPU and the original one while playing. Does nothing while the wide screen or the HD effects are on: they need the optimized one."] = "Passa dalla PPU SNES ottimizzata a quella originale e viceversa durante il gioco. Non fa niente con lo schermo largo o gli effetti HD accesi: hanno bisogno di quella ottimizzata.",
            ["Shows or hides the frames per second while playing."] = "Mostra o nasconde i fotogrammi al secondo durante il gioco.",

            // Migliorie HD
            ["You can also change these while playing, from the options menu (Esc or right stick click)."] =
                "Si possono cambiare anche durante il gioco dal menu opzioni (Esc oppure clic della levetta destra).",
            ["Effects"] = "Effetti",
            ["Off"] = "Spenta",
            ["Light"] = "Leggera",
            ["Medium"] = "Media",
            ["Strong"] = "Forte",
            ["Sharp dialogue text"] = "Testo nitido nei dialoghi",
            ["Modern text"] = "Testo moderno",
            ["Dialogues with light upright letters on a translucent dark band instead of the original box, with names coloured as in Ocarina of Time: items red, people blue, places green. It replaces the sharp text."] =
                "Dialoghi con lettere chiare e dritte su una fascia scura trasparente al posto del riquadro originale, con i nomi colorati come in Ocarina of Time: strumenti in rosso, persone in blu, luoghi in verde. Sostituisce il testo nitido.",
            ["Redraws the dialogue box on top of the shader so the letters stay sharp."] = "Ridisegna il riquadro dei dialoghi sopra lo shader, così le lettere restano nitide.",
            ["Smoothness above 60 Hz"] = "Fluidità oltre i 60 Hz",
            ["On displays above 60 Hz, scrolling is interpolated in the extra frames. Nothing changes at 60 Hz."] =
                "Sugli schermi a più di 60 Hz interpola lo scorrimento nei frame in più. A 60 Hz non cambia niente.",
            ["Dynamic lighting"] = "Illuminazione dinamica",
            ["Glow around torches, fire and lava; dark rooms are lit only by burning flames."] =
                "Aloni attorno a torce, fuoco e lava; le stanze buie sono illuminate solo dalle fiamme accese.",
            ["Heat and flames effect"] = "Calore e fiamme",
            ["The heat makes the air shimmer and sparks rise from torches, braziers, fire and lava."] =
                "Il calore fa tremolare l'aria e scintille salgono da torce, bracieri, fuoco e lava.",
            ["Sun rays from windows"] = "Raggi del sole dalle finestre",
            ["Light shafts with floating dust in rooms with windows."] = "Fasci di luce con pulviscolo nelle stanze con le finestre.",
            ["Glow on received items"] = "Bagliore degli strumenti ricevuti",
            ["Light rays behind the newly found item when Link holds it up."] = "Raggi luminosi dietro lo strumento appena trovato quando Link lo solleva.",
            ["Improved rain and lightning"] = "Pioggia e lampi migliorati",
            ["Denser rain with splashes; soft flashes instead of the quick flickers, at the same times (as on GBA with Fewer flashes (GBA))."] =
                "Pioggia più fitta con spruzzi; lampi morbidi al posto dei lampeggi rapidi, negli stessi momenti (come su GBA con Meno flash GBA).",
            ["Improved fog"] = "Nebbia migliorata",
            ["The fog of the Lost Woods (before the Master Sword) and of the Skull Woods becomes soft drifting veils with depth, in the original shades: thicker in some places, thinner around Link."] =
                "La nebbia del Bosco Perduto (prima della Spada Suprema) e del Bosco d'Ossa diventa fatta di veli morbidi che scorrono con profondità, con le tonalità dell'originale: più fitta in certi punti, più rada attorno a Link.",
            ["Realistic water and waterfalls"] = "Acqua e cascate realistiche",
            ["Water as in Four Swords Adventures: depth, foam along the shores and around rocks, moving surface; flowing waterfalls with mist."] =
                "Acqua come in Four Swords Adventures: profondità, schiuma lungo le rive e attorno ai sassi, superficie che si muove; cascate che scorrono con nebbia.",
            ["Tell whirlpools from Zoras"] = "Vortici distinti dagli Zora",
            ["Teleport whirlpools give off magic sparkles."] = "I vortici di teletrasporto emettono bagliori magici.",
            ["Room below in pits"] = "Stanza sotto le buche",
            ["Dungeon pits show the room you fall into, darker and with depth, instead of the plain pattern."] = "Nelle buche dei labirinti si vede la stanza in cui si cade, più scura e in profondità, invece della trama originale.",
            ["Blur behind menus and dialogues"] = "Sfocatura dietro menu e dialoghi",
            ["The game is blurred and darkened behind the inventory and menus, and blurred inside dialogue boxes."] =
                "Il gioco si sfoca e si scurisce dietro l'inventario e i menu, e si sfoca dentro i riquadri dei dialoghi.",
            ["Shadows of characters and enemies"] = "Ombre di personaggi e nemici",
            ["Soft shadows under Link and enemies walking on the ground."] = "Ombre morbide sotto Link e i nemici che camminano a terra.",
            ["Official artwork look"] = "Aspetto dei disegni ufficiali",
            ["Colors closer to the official artwork: Agahnim in red with blue skin, King of Hyrule in red in the ending; the palaces' floor medallion shows the six-pointed star of the Japanese version."] =
                "Colori più vicini ai disegni ufficiali: Agahnim in rosso con la pelle blu, re di Hyrule vestito di rosso nel finale; il medaglione sul pavimento dei palazzi mostra la stella a sei punte della versione giapponese.",
            ["Soft transition circle"] = "Cerchio di transizione morbido",
            ["Soft edge on the circle transition when entering and leaving places."] =
                "Bordo sfumato nel cerchio di transizione quando si entra e si esce dai luoghi.",
            ["Button hints"] = "Suggerimenti dei tasti",
            ["On-screen hints for the buttons in the inventory and on the maps. Wide screens only."] =
                "Suggerimenti a schermo dei tasti nell'inventario e sulle mappe. Solo schermi larghi.",
            ["On-screen hints for the buttons in the inventory and on the maps (wide aspect ratios only)"] =
                "Suggerimenti a schermo dei tasti nell'inventario e sulle mappe (solo con lo schermo largo)",
            ["Dialogue speed"] = "Velocità dei dialoghi",
            ["Original"] = "Originale",
            ["Fast holding A or B"] = "Veloce tenendo A o B",
            ["Instant"] = "Istantanea",
            ["How fast the dialogue text appears."] = "Quanto velocemente compare il testo dei dialoghi.",
            ["Fast transitions"] = "Transizioni veloci",
            ["Moving between areas and rooms is quick and smooth: no loading pauses, Link keeps walking and the camera starts and stops gently."] = "Il passaggio tra aree e stanze è rapido e fluido: niente pause di caricamento, Link non si ferma e la telecamera parte e frena dolcemente.",
            ["Continuous world"] = "Mondo continuo",
            ["Outdoors you see the neighbouring areas beyond the edge, the camera follows Link across it and the world remembers what you changed while you stay outdoors."] =
                "All'aperto si vedono le aree vicine oltre il bordo, la telecamera segue Link oltre il bordo e il mondo ricorda quello che hai cambiato finché resti all'aperto.",
            ["Modern HUD"] = "HUD moderno",
            ["Hearts and magic top left, Y/A/B buttons top right with the item, the sword and what the A button does (Talk, Read, Open...), plus X, L and R when they are used for items; rupees and keys bottom left."] =
                "Cuori e magia in alto a sinistra, tasti Y/A/B in alto a destra con strumento, spada e azione del tasto A (Parla, Leggi, Apri...), più X, L e R se usati per gli strumenti; rupie e chiavi in basso a sinistra.",
            ["Modern item menu"] = "Menu strumenti moderno",
            ["The START menu in HD on two pages, Items and Quest, with the item names. L/R change page unless \"L and R buttons for items\" is on: then go past the edge onto the side arrow. It brings the extended inventory."] =
                "Il menu START in HD su due pagine, Strumento e Avventura, con i nomi degli strumenti. L/R cambiano pagina se \"Tasti L e R per gli strumenti\" è spenta, se no si va oltre il bordo sulla freccia. Include l'inventario esteso.",
            ["GBA HUD"] = "HUD GBA",
            ["Items on the right like on GBA: magic and counters on the left, hearts and item boxes on the right, at the screen edges. The X, L and R boxes sit next to Y.\n\nNot together with \"Modern HUD\": turning one on turns the other off."] =
                "Strumenti a destra come su GBA: magia e contatori a sinistra, cuori e riquadri degli strumenti a destra, ai bordi dello schermo. I riquadri di X, L e R stanno accanto a Y.\n\nNon insieme a \"HUD moderno\": accesa una, l'altra si spegne.",
            ["Extended inventory"] = "Inventario esteso",
            ["The inventory has 6 columns like on GBA: four separate bottles, shovel and flute in separate slots."] =
                "L'inventario è su 6 colonne come su GBA: quattro ampolle separate, pala e ocarina in posti separati.",
            ["Improved map"] = "Mappa migliorata",
            ["Place up to 24 stamps on the map with A so you don't forget anything. Hold B to scroll faster, press Y to go back to Link."] =
                "Inserisci fino a 24 timbri sulla mappa con A per non dimenticare niente. Tieni premuto B per scorrere più veloce, premi Y per tornare su Link.",
            ["Improved dungeon map"] = "Mappa dei labirinti migliorata",
            ["Changing floor on the dungeon map is faster, and the dungeon's name is shown at the top.\n\nNot together with \"Modern dungeon map\": turning one on turns the other off."] =
                "Sulla mappa del labirinto il cambio di piano è più rapido e in alto compare il nome del labirinto.\n\nNon insieme a \"Mappa dei labirinti moderna\": accesa una, l'altra si spegne.",
            ["Modern dungeon map"] = "Mappa dei labirinti moderna",
            ["The dungeon map in HD like the modern item menu: floors, boss skull and dungeon items; with an item on X it is the third page of the menu. In the dungeons a small mini map in the bottom right corner shows where Link is.\n\nNot together with \"Improved dungeon map\": turning one on turns the other off."] =
                "Mappa in HD come il menu strumenti moderno: piani, teschio del boss e strumenti del labirinto; con uno strumento su X è la terza pagina. Nei labirinti una piccola mini mappa in basso a destra mostra dove si trova Link.\n\nNon insieme alla mappa migliorata: accesa una, l'altra si spegne.",
            ["Progressive map"] = "Mappa progressiva",
            ["The map starts covered by clouds and is uncovered area by area as Link visits it."] =
                "La mappa all'inizio è coperta dalle nuvole e si scopre un'area alla volta, man mano che Link la visita.",
            ["Dungeon names"] = "Nomi dei labirinti",
            ["When Link enters a dungeon from outside, its name appears in the middle of the screen like on GBA and disappears as soon as he moves."] =
                "Quando Link entra in un labirinto dall'esterno, il nome compare al centro dello schermo come su GBA e sparisce appena si muove.",
            ["Automatic save"] = "Salvataggio automatico",
            ["Enable all"] = "Attiva tutto",
            ["Four Swords Adventures shader"] = "Shader Four Swords Adventures",
            ["Painted look in the style of Four Swords Adventures (uses OpenGL). The HUD, text and characters stay sharp."] =
                "Aspetto dipinto in stile Four Swords Adventures (usa OpenGL). HUD, testi e personaggi restano nitidi.",
            ["Disable all"] = "Disattiva tutto",
            ["Only the HD improvements: graphics, effects and gameplay."] = "Solo le migliorie HD: grafica, effetti e gioco.",
            ["Convenience"] = "Comodità",
            ["Sword and items as on GBA"] = "Spada e strumenti come su GBA",
            ["Items refill resources"] = "Strumenti riempiono le risorse",
            ["Gold Medicine"] = "Pozione d'oro",
            ["As in Ancient Stone Tablets, a fourth cauldron in the Magic Shop, 50 rupees, one medicine per day (resets at midnight). Refills life and magic, and for 10 minutes the Spin Attack recharges in half the time."] =
                "Come su Ancient Stone Tablets, un quarto calderone nella Bottega Magica, 50 rupie, una pozione al giorno (si resetta a mezzanotte). Riempie vita, magia e per 10 minuti l'attacco rotante si ricarica in metà tempo.",
            ["Ice Palace as on GBA"] = "Forte Ghiaccio come su GBA",
            ["Changes the Ice Palace puzzle to match the GBA version."] = "Modifica l'enigma del Forte Ghiaccio perché rispecchi la versione GBA.",
            ["Getting a magic item refills the magic meter, the Master Sword also the hearts; the Bow comes with 10 arrows."] =
                "Ottenere uno strumento magico riempie la barra della magia, la Spada Suprema anche i cuori; l'Arco arriva con 10 frecce.",
            ["Burn and freeze interaction"] = "Bruciare e congelare",
            ["The world physically reacts to fire and ice: the lamp, the rods, the bombs and the medallions burn or freeze bushes, grass and water; a bomb sets off the bombs near it. In the rain fire doesn't catch and bombs fizzle out."] =
                "Lanterna, bacchette, bombe e medaglioni bruciano o congelano cespugli, erba e acqua; una bomba fa scoppiare le vicine. Con la pioggia fuoco e micce si spengono.",
            ["Fewer flashes during gameplay, like on Virtual Console."] =
                "Meno lampeggiamenti durante il gioco come su Virtual Console.",
            ["Fewer flashes like on GBA: no white strobing, the screen darkens gradually instead (Ether, Agahnim); hit enemies shake and turn grey instead of flashing; slower lightning."] =
                "Meno lampeggiamenti come su GBA: niente lampi bianchi, lo schermo si scurisce piano (Etere, Agahnim); i nemici colpiti tremano e diventano grigi invece di lampeggiare; lampi più lenti.",
            ["Swords collect hearts and rupees, the stronger ones break signs and pots; arrows break pots, the hammer bushes and rocks; lamp and fire rod cut grass. Swimming, B dives; B cancels the bird travel. Always on inside the Palace of the Four Sword."] =
                "Le spade prendono cuori e rupie e le più forti rompono cartelli e vasi; frecce: vasi; martello: cespugli e sassi; Lanterna e Bacchetta del Fuoco tagliano l'erba. Nuotando B fa tuffare Link; B annulla il volo. Sempre attiva nel Palazzo Quadrispada.",
            ["Enemy damage as on GBA"] = "Danni dei nemici come su GBA",
            ["Enemies take the damage of the GBA version: some change with Ether, Bombos, Quake, the hookshot and the magic powder. Takes effect when the game starts."] =
                "I nemici subiscono i danni della versione GBA: alcuni cambiano con i Medaglioni dell'Etere, della Fiamma e Sisma, l'Arpione e la Polvere Magica. Vale dall'avvio del gioco.",
            ["Hurricane Spin"] = "Giravolta Tornado",
            ["As on GBA, once you have the Bug-Catching Net: hold the sword charge longer and the spin attack becomes a Hurricane Spin. Press B while spinning to spin again and move with the D-pad; each spin costs magic."] =
                "Come su GBA, una volta ottenuto il Retino per Farfalle: tenendo la carica della spada più a lungo, l'attacco rotante diventa la Giravolta Tornado. Premi B mentre giri per fare un altro giro e muoverti con la croce; ogni giro costa magia.",
            ["Items as in FSA"] = "Strumenti come FSA",
            ["Hold the button, as in Four Swords Adventures: the boomerang waits in mid-air, the bow charges a faster arrow, the rods keep a stream going (magic), the charged hammer hits twice as hard with a shock wave. Bomb fuses spark and smoke."] =
                "Tieni premuto il tasto, come in FSA: il boomerang resta a mezz'aria, l'arco carica una freccia più veloce, le bacchette fanno un getto (magia), il martello carico colpisce il doppio con un'onda d'urto; le micce fumano.",
            ["Arrows stuck in walls"] = "Frecce piantate nei muri",
            ["The arrows of Link and of the enemies stay stuck in walls instead of vanishing."] =
                "Le frecce di Link e dei nemici restano piantate nei muri invece di sparire.",
            ["Blond Link"] = "Link biondo",
            ["Link with blond hair, as in the official artwork. Custom Link sprites can't be used while it is on."] =
                "Link con i capelli biondi, come nei disegni ufficiali. Finché è acceso non si possono usare Link personalizzati.",
            ["World interaction"] = "Interazione con l'ambiente",
            ["Items and combat"] = "Strumenti e combattimento",
            ["Dungeons"] = "Labirinti",
            ["Saves and start"] = "Salvataggi e avvio",
            ["Items and controls"] = "Strumenti e comandi",
            ["Bug fixes"] = "Correzioni",
            ["In the item menu, hold X and pick an item (modern menu: cursor on it, then X): X will use it.\n\nWith an item on X, Select opens the map; to save and quit, press Select in the item menu. One item per button among Y, X, L and R."] =
                "Nel menu strumenti tieni premuto X e scegli uno strumento (menu moderno: cursore e X).\n\nCon uno strumento su X, Select apre la mappa; per salvare e uscire, Select nel menu strumenti.",
            ["L and R change the item of the Y button without opening the menu.\n\nWith an SNES-style controller not together with \"L and R buttons for items\"; with LT and RT (or keys for them) both can be on, switching with LT and RT."] =
                "L e R cambiano lo strumento del tasto Y senza aprire il menu.\n\nCon un controller stile Super Nintendo non va insieme a \"Tasti L e R per gli strumenti\"; con LT e RT (o tasti per loro) sì, e si cambia con LT e RT.",
            ["L and R change the item of the Y button without opening the menu.\n\nController with LT and RT or keys for them: it can be on together with \"L and R buttons for items\", and then the items are switched with LT and RT."] =
                "L e R cambiano lo strumento del tasto Y senza aprire il menu.\n\nController con LT e RT o tasti per loro: può stare accesa insieme a \"Tasti L e R per gli strumenti\", e allora gli strumenti si cambiano con LT e RT.",
            ["LT and RT change the item of the Y button without opening the menu, while L and R hold items.\n\nOnly with a controller that has LT and RT or keyboard keys for them (Controls)."] =
                "LT e RT cambiano lo strumento del tasto Y senza aprire il menu, mentre L e R tengono gli strumenti.\n\nSolo con un controller che ha LT e RT o tasti della tastiera per loro (Controlli).",
            ["In the item menu, hold L or R and pick an item (modern menu: cursor on it, then L or R).\n\nWith an SNES-style controller not together with \"Switch items with L and R\"; with LT and RT (or keys for them) both can be on."] =
                "Nel menu strumenti tieni premuto L o R e scegli uno strumento (menu moderno: cursore e L o R).\n\nCon un controller stile Super Nintendo non va con \"Cambio strumenti con L e R\"; con LT e RT (o tasti per loro) sì.",
            ["In the item menu, hold L or R and pick an item (modern menu: cursor on it, then L or R).\n\nWith LT and RT (or keys for them) and \"Switch items\" on, the items are switched with LT and RT."] =
                "Nel menu strumenti tieni premuto L o R e scegli uno strumento (menu moderno: cursore e L o R).\n\nCon LT e RT (o tasti per loro) e \"Cambio strumenti\" acceso, gli strumenti si cambiano con LT e RT.",
            ["L and R change the item of the Y button without opening the menu."] =
                "L e R cambiano lo strumento del tasto Y senza aprire il menu.",
            ["In the item menu, hold L or R and pick an item (modern menu: cursor on it, then L or R): that button will use it. One item per button."] =
                "Nel menu strumenti tieni premuto L o R e scegli uno strumento (menu moderno: cursore sullo strumento e L o R): quel tasto lo userà. Uno strumento per tasto.",
            ["Unable to save zelda3.ini:\n\n"] = "Impossibile salvare zelda3.ini:\n\n",
            ["Error"] = "Errore",

            // Finestra principale nuova
            ["Play"] = "Gioca",
            ["Checking for updates..."] = "Controllo aggiornamenti...",
            ["Updating the Italian translation..."] = "Aggiornamento della traduzione italiana...",
            ["{0} new"] = "{0} novità",
            ["no news"] = "nessuna novità",
            ["faster game"] = "gioco più veloce",
            ["offline"] = "senza connessione",
            ["Game"] = "Gioco",
            ["not downloaded"] = "non scaricato",
            ["Modified locally (1 file)"] = "Modificato in locale (1 file)",
            ["Modified locally ({0} files)"] = "Modificato in locale ({0} file)",
            ["Not built yet"] = "Non ancora compilato",
            ["No local changes"] = "Nessuna modifica locale",
            ["Press Download to get the game"] = "Premi Scarica per avere il gioco",

            // Finestra unica delle impostazioni
            ["You can also change these in game (Esc)"] = "Si cambiano anche in gioco (Esc)",

            // Trucchi
            ["Bend the rules to make things easier or to experiment"] = "Altera le regole per facilitare o sperimentare",
            ["Cheats with a key"] = "Trucchi con un tasto",
            ["Always active"] = "Sempre attivi",
            ["Walk through walls (No Clip)"] = "Attraversi i muri (No Clip)",
            ["The key makes Link walk through walls; press it again to stop."] =
                "Il tasto fa attraversare i muri a Link; premilo di nuovo per smettere.",
            ["Instant death (Kill Link)"] = "Morte istantanea (Uccidi Link)",
            ["The key kills Link at once, even with infinite life."] = "Il tasto uccide subito Link, anche con la vita infinita.",
            ["Fill hearts and magic"] = "Riempi al massimo cuori e magia",
            ["The key fills hearts and magic to the maximum. Holding Shift with it also gives bombs, arrows and rupees."] =
                "Il tasto carica cuori e magia fino al massimo. Tenendo premuto anche Shift dà pure bombe, frecce e rupie.",
            ["The key gives a small key if you have none."] = "Il tasto dà una chiave piccola se non ne hai.",
            ["While the key is held the game plays at an extremely fast speed. Always active."] = "Finché tieni premuto il tasto il gioco va velocissimo. Sempre attivo.",
            ["Instant kill (any enemy in one hit)"] = "Uccisione istantanea (qualsiasi nemico con un colpo)",
            ["Any hit that hurts an enemy kills it at once. Enemies that a weapon can't hurt stay unhurt."] =
                "Ogni colpo che ferisce un nemico lo uccide subito. I nemici che un'arma non può ferire restano illesi.",
            ["Infinite life"] = "Vita infinita",
            ["Hearts don't go down when Link is hit or falls into a pit."] = "I cuori non calano quando Link viene colpito o cade in una buca.",
            ["Infinite magic"] = "Magia infinita",
            ["Magic doesn't go down when used."] = "La magia non cala quando la usi.",
            ["Infinite rupees"] = "Rupie infinite",
            ["Rupees don't go down when spent."] = "Le rupie non calano quando le spendi.",
            ["Infinite bombs"] = "Bombe infinite",
            ["Bombs don't go down when used."] = "Le bombe non calano quando le usi.",
            ["Infinite arrows"] = "Frecce infinite",
            ["Arrows don't go down when shot."] = "Le frecce non calano quando le scocchi.",

            // Salvataggio
            ["Save file"] = "Salvataggio",
            ["Import a SNES save and edit the game files"] = "Importa un salvataggio SNES e modifica le partite",
            ["Achievements"] = "Obiettivi",
            ["Your trophies, valid for the whole game"] = "I tuoi trofei, validi per tutto il gioco",
            ["Story"] = "Storia",
            ["Items and equipment"] = "Strumenti ed equipaggiamento",
            ["Secrets and challenges"] = "Segreti e sfide",
            ["Turn on achievements"] = "Attiva obiettivi",
            ["The game unlocks achievements while you play and shows them here. Off by default. Once on, those already in your saves are unlocked without a notification."] = "Il gioco sblocca gli obiettivi mentre giochi e qui li vedi. Sono spenti di default. Una volta attivati, quelli già presenti nei tuoi salvataggi vengono sbloccati senza notifica.",
            ["Start the game once to see the achievements."] = "Avvia il gioco una volta per vedere gli obiettivi.",
            ["{0} of {1} unlocked"] = "{0} su {1} ottenuti",
            ["Achievements unlock while you play and stay even if you delete a game file. Those already in your saves count the first time the game starts."] = "Gli obiettivi si ottengono giocando e restano anche se cancelli una partita. Quelli già presenti nei tuoi salvataggi contano dal primo avvio del gioco.",
            ["Import save"] = "Importa salvataggio",
            ["SNES save (.srm)"] = "Salvataggio SNES (.srm)",
            ["Choose the save of a SNES emulator (.srm, A Link to the Past in English or Italian): it becomes the game's save (saves\\sram.dat) with its three game files. The previous one is copied to saves\\backup_import."] =
                "Scegli il salvataggio di un emulatore SNES (.srm, A Link to the Past in inglese o italiano): diventa il salvataggio del gioco (saves\\sram.dat) con le sue tre partite. Quello di prima viene copiato in saves\\backup_import.",
            ["Edit save"] = "Modifica salvataggio",
            ["Player name"] = "Nome del giocatore",
            ["Makes a copy of the current save, then opens the editor. With \"Restore save\" you go back to that copy."] =
                "Fa una copia del salvataggio attuale, poi apre l'editor. Con \"Ripristina salvataggio\" torni a quella copia.",
            ["Restore save"] = "Ripristina salvataggio",
            ["Copy made by \"Edit save\""] = "Copia fatta da \"Modifica salvataggio\"",
            ["Puts back the save as it was when you last pressed \"Edit save\" (game files and quick saves)."] =
                "Rimette il salvataggio com'era l'ultima volta che hai premuto \"Modifica salvataggio\" (partite e salvataggi rapidi).",
            ["Saved games"] = "Partite",
            ["The three game files of the title screen, read from saves\\sram.dat."] = "Le tre partite della schermata iniziale, lette da saves\\sram.dat.",
            ["The quick saves (menu slots, F1 - F10) keep their own copy of the game files: importing and editing update them too, so loading one doesn't bring back the old save. Close the game first."] =
                "I salvataggi rapidi (slot del menu, F1 - F10) hanno una loro copia delle partite: importando e modificando si aggiornano anche quelli, così caricarne uno non riporta il salvataggio di prima. Chiudi prima il gioco.",
            ["No save yet: start a game first, or import one."] = "Ancora nessun salvataggio: inizia una partita o importane uno.",
            ["{0} hearts"] = "{0} cuori",
            ["(empty)"] = "(vuota)",
            ["Copy of {0}"] = "Copia del {0}",
            ["No copy yet"] = "Ancora nessuna copia",
            ["Close the game before changing the save."] = "Chiudi il gioco prima di cambiare il salvataggio.",
            ["SNES save"] = "Salvataggio SNES",
            ["All files"] = "Tutti i file",
            ["This file is not an A Link to the Past save: it is smaller than 8 KB."] =
                "Questo file non è un salvataggio di A Link to the Past: è più piccolo di 8 KB.",
            ["No game file was found in this save (it may be empty or from another game).\n\nDo you want to import it anyway?"] =
                "In questo salvataggio non c'è nessuna partita (potrebbe essere vuoto o di un altro gioco).\n\nVuoi importarlo lo stesso?",
            ["The current save will be replaced (a copy goes to saves\\backup_import).\n\nDo you want to continue?"] =
                "Il salvataggio attuale verrà sostituito (una copia va in saves\\backup_import).\n\nVuoi continuare?",
            ["Save imported. Choose the game file on the title screen."] = "Salvataggio importato. Scegli la partita nella schermata iniziale.",
            ["Unable to import the save:"] = "Impossibile importare il salvataggio:",
            ["There is no game file to edit: start a game first, or import a save."] =
                "Non c'è nessuna partita da modificare: inizia una partita o importa un salvataggio.",
            ["Unable to make a copy of the save:"] = "Impossibile fare una copia del salvataggio:",
            ["The save will go back to the copy of {0}.\n\nDo you want to continue?"] =
                "Il salvataggio tornerà alla copia del {0}.\n\nVuoi continuare?",
            ["Unable to restore the save:"] = "Impossibile ripristinare il salvataggio:",
            ["The game files of the title screen (saves\\sram.dat)"] = "Le partite della schermata iniziale (saves\\sram.dat)",
            ["Game file"] = "Partita",
            ["Space"] = "Spazio",
            ["You can type letters, numbers and spaces. The Link icon takes two boxes."] =
                "Puoi scrivere lettere, numeri e spazi. L'icona di Link occupa due caselle.",
            ["The name can't be empty."] = "Il nome non può essere vuoto.",
            ["Unable to write the save:"] = "Impossibile scrivere il salvataggio:",
            // Editor del salvataggio
            ["Inventory"] = "Inventario",
            ["Pieces of heart"] = "Frammenti di cuore",
            ["Player"] = "Giocatore",
            ["Link icon"] = "Icona di Link",
            ["Puts the Link icon in the name: it takes two boxes, as in the game."] = "Mette l'icona di Link nel nome: occupa due caselle, come nel gioco.",
            ["Progression"] = "Avanzamento",
            ["Part of the story the game file is in: it decides, among other things, where Link can start."] =
                "Punto della storia in cui si trova la partita: decide, tra l'altro, da dove può ripartire Link.",
            ["Part 1: Equipment"] = "Parte 1: l'equipaggiamento",
            ["Part 2: Rescuing Zelda"] = "Parte 2: salvare Zelda",
            ["Part 3: The 3 Pendants of Virtue"] = "Parte 3: i tre Amuleti",
            ["Part 4: The 7 Crystals"] = "Parte 4: i sette Cristalli",
            ["Save count"] = "Conteggio",
            ["Saves and deaths of the game file so far."] = "Salvataggi e morti della partita fino a ora.",
            ["Total count"] = "Conteggio totale",
            ["Total of saves and deaths shown at the end of the game."] = "Totale di salvataggi e morti mostrato alla fine del gioco.",
            ["Life and magic"] = "Vita e magia",
            ["Heart containers"] = "Contenitori di cuore",
            ["Maximum hearts (3 to 20)."] = "Cuori massimi (da 3 a 20).",
            ["Hearts"] = "Cuori",
            ["Hearts when the game file starts."] = "Cuori alla ripresa della partita.",
            ["Pieces of heart collected towards the next heart container (4 make a container)."] =
                "Frammenti raccolti verso il prossimo contenitore (4 fanno un contenitore).",
            ["Magic"] = "Magia",
            ["Magic meter: 128 is full."] = "Barra della magia: 128 è piena.",
            ["Magic upgrade"] = "Consumo di magia",
            ["Normal"] = "Normale",
            ["Half magic"] = "Metà magia",
            ["Magic consumption normal or halved by the bat."] =
                "Consumo di magia normale o dimezzato dal pipistrello.",
            ["Rupees"] = "Rupie",
            ["Rupees of the game file (999, or 9999 with the Larger wallet option)."] = "Rupie della partita: fino a 999, o fino a 9999 se nel launcher è accesa l'opzione Borsa più grande (Strumenti).",
            ["Rupees in the fountain"] = "Rupie nella fonte",
            ["Rupees already thrown into the fountain of the Lake Hylia fairy."] = "Rupie già gettate nella fonte della fata del Lago Hylia.",
            ["Hookshot"] = "Arpione",
            ["Fire Rod"] = "Bacchetta del Fuoco",
            ["Ice Rod"] = "Bacchetta del Ghiaccio",
            ["Bombos Medallion"] = "Medaglione della Fiamma",
            ["Ether Medallion"] = "Medaglione dell'Etere",
            ["Quake Medallion"] = "Medaglione Sisma",
            ["Lamp"] = "Lanterna",
            ["Magic Hammer"] = "Martello Magico",
            ["Bug-Catching Net"] = "Retino per Farfalle",
            ["Book of Mudora"] = "Libro di Mudora",
            ["Cane of Somaria"] = "Bastone di Somaria",
            ["Cane of Byrna"] = "Bastone di Byrna",
            ["Magic Cape"] = "Mantello Magico",
            ["Magic Mirror"] = "Specchio Magico",
            ["Pegasus Boots"] = "Calzari di Pegaso",
            ["Zora's Flippers"] = "Pinne di Zora",
            ["Moon Pearl"] = "Perla Lunare",
            ["Pendants and crystals"] = "Amuleti e cristalli",
            ["Pendant of Courage"] = "Amuleto del Coraggio",
            ["Pendant of Power"] = "Amuleto della Forza",
            ["Pendant of Wisdom"] = "Amuleto della Saggezza",
            ["Crystal"] = "Cristallo",
            ["Equipment"] = "Equipaggiamento",
            ["Sword"] = "Spada",
            ["Fighter's Sword"] = "Spada del Guerriero",
            ["Master Sword"] = "Spada Suprema",
            ["Tempered Sword"] = "Spada Temprata",
            ["Golden Sword"] = "Spada d'Oro",
            ["Shield"] = "Scudo",
            ["Fighter's Shield"] = "Scudo del Guerriero",
            ["Red Shield"] = "Scudo Rosso",
            ["Mirror Shield"] = "Scudo Specchio",
            ["Tunic"] = "Corazza",
            ["Green Tunic"] = "Abiti Verdi",
            ["Blue Mail"] = "Corazza Blu",
            ["Red Mail"] = "Corazza Rossa",
            ["Glove"] = "Guanti",
            ["Power Glove"] = "Guanti della Forza",
            ["Titan's Mitt"] = "Bracciali del Titano",
            ["Bow"] = "Arco",
            ["Bow & Arrows"] = "Arco e frecce",
            ["Bow & Silver Arrows"] = "Arco e frecce d'argento",
            ["Boomerang"] = "Boomerang",
            ["Magical Boomerang"] = "Boomerang Magico",
            ["Mushroom / Magic Powder"] = "Fungo / Polvere Magica",
            ["Mushroom"] = "Fungo",
            ["Magic Powder"] = "Polvere Magica",
            ["Shovel / Flute"] = "Pala / Ocarina",
            ["Shovel"] = "Pala",
            ["Flute"] = "Ocarina",
            ["Flute with Bird"] = "Ocarina con l'uccello",
            ["With the extended inventory the flute also keeps the shovel."] = "Con l'inventario esteso l'ocarina tiene anche la pala.",
            ["Bombs and arrows"] = "Bombe e frecce",
            ["Up to"] = "Fino a",
            ["Bombs"] = "Bombe",
            ["Arrows"] = "Frecce",
            ["Bombs held and the most the bag can hold."] =
                "Bombe che hai e quante ne può tenere la borsa.",
            ["Arrows held and the most the quiver can hold."] =
                "Frecce che hai e quante ne può tenere la faretra.",
            ["Bottles"] = "Ampolle",
            ["Content of the bottles: \"-\" means no bottle."] = "Contenuto delle ampolle: \"-\" vuol dire nessuna ampolla.",
            ["Empty bottle"] = "Ampolla vuota",
            ["Gold Medicine (option off)"] = "Pozione d'oro (opzione spenta)",
            ["Content of the bottles: \"-\" means no bottle. The Gold Medicine can be chosen only with the Gold Medicine option on (Items)."] =
                "Contenuto delle ampolle: \"-\" vuol dire nessuna ampolla. La Pozione d'oro si può scegliere solo con l'opzione Pozione d'oro accesa (Strumenti).",
            ["Life Medicine"] = "Pozione Vita",
            ["Magic Medicine"] = "Pozione Magica",
            ["Cure-All Medicine"] = "Pozione Curatutto",
            ["Faerie"] = "Fata",
            ["Bee"] = "Ape",
            ["Good Bee"] = "Ape d'oro",
            ["Map"] = "Mappa",
            ["Compass"] = "Bussola",
            ["Big Key"] = "Chiave grande",
            ["Boss"] = "Boss",
            ["Small keys"] = "Chiavi",
            ["Heart Container"] = "Contenitore di cuore",
            ["Agahnim defeated"] = "Agahnim sconfitto",
            ["The dungeon map has been found."] = "La mappa del labirinto è stata trovata.",
            ["The dungeon compass has been found."] = "La bussola del labirinto è stata trovata.",
            ["The big key has been found."] = "La chiave grande è stata trovata.",
            ["The boss's heart container has been taken."] = "Il portacuori del boss è stato preso.",
            ["Agahnim has been defeated here."] = "Agahnim è stato sconfitto qui.",
            ["Small keys held for this dungeon."] = "Chiavi piccole che hai per questo labirinto.",
            ["Saves and deaths in this dungeon, counted for the end of the game."] = "Salvataggi e morti in questo labirinto, contati per la fine del gioco.",
            ["Hyrule Castle"] = "Castello di Hyrule",
            ["Eastern Palace"] = "Palazzo dell'Est",
            ["Desert Palace"] = "Castello di Sabbia",
            ["Tower of Hera"] = "Torre sul Monte",
            ["Agahnim's Tower"] = "Sala superiore del castello",
            ["Palace of Darkness (Level 1)"] = "Palazzo Cupo (livello 1)",
            ["Swamp Palace (Level 2)"] = "Dedalo d'Acqua (livello 2)",
            ["Skull Woods (Level 3)"] = "Bosco d'Ossa (livello 3)",
            ["Thieves' Town (Level 4)"] = "Tana dei Ladroni (livello 4)",
            ["Ice Palace (Level 5)"] = "Forte Ghiaccio (livello 5)",
            ["Misery Mire (Level 6)"] = "Malapalude (livello 6)",
            ["Turtle Rock (Level 7)"] = "Rocca Tartaruga (livello 7)",
            ["Ganon's Tower (Level 8)"] = "Torre di Ganon (livello 8)",
            ["Light World"] = "Mondo della Luce",
            ["Death Mountain and Lake Hylia"] = "Monte Morte e Lago Hylia",
            ["Dark World"] = "Mondo delle Tenebre",
            ["On: the piece of heart has already been taken. This doesn't change the pieces counted in General."] =
                "Acceso: il frammento di cuore è già stato preso. Non cambia i frammenti contati in Generale.",
            ["Lost Woods: in the thieves' hideout"] = "Bosco Perduto: nel covo dei ladri",
            ["Kakariko Village: in a well"] = "Villaggio Calbarico: in un pozzo",
            ["Kakariko Village: in the house with the grass roof"] = "Villaggio Calbarico: nella casa col tetto d'erba",
            ["South of Kakariko Village: race mini-game won"] = "A sud del Villaggio Calbarico: gara vinta",
            ["Sanctuary: in a cave above a pile of rocks"] = "Santuario: in una grotta sopra un mucchio di massi",
            ["Graveyard: in a cave"] = "Cimitero: in una grotta",
            ["Lumberjacks' house: in a cave under a tree"] = "Casa dei taglialegna: in una grotta sotto un albero",
            ["Great Swamp: in the water near the ruins"] = "Grande Palude: nell'acqua vicino alle rovine",
            ["Desert of Mystery: in a secret room near Aginah"] = "Deserto Mistero: in una stanza segreta vicino ad Aginah",
            ["Desert of Mystery: on a ledge left of the Desert Palace"] = "Deserto Mistero: su una sporgenza a sinistra del Castello di Sabbia",
            ["Desert of Mystery: in a cave in the north-east corner"] = "Deserto Mistero: in una grotta nell'angolo a nord-est",
            ["Zora's Waterfall: at the end of a path near a fence"] = "Cascate di Zora: in fondo a un sentiero vicino a uno steccato",
            ["Foot of Death Mountain: on a ledge near a signpost"] = "Ai piedi del Monte Morte: su una sporgenza vicino a un cartello",
            ["Death Mountain: in a cave near a telepathy tile"] = "Monte Morte: in una grotta vicino a una piastrella della telepatia",
            ["Death Mountain: at the top of the mountain"] = "Monte Morte: in cima alla montagna",
            ["Death Mountain: in a cave guarded by 4 green Goriyas"] = "Monte Morte: in una grotta sorvegliata da 4 Goriya verdi",
            ["Spectacle Rock: at the top"] = "Roccia Belvedere: in cima",
            ["Pyramid of Power: on a ledge right of the pyramid"] = "Piramide: su una sporgenza a destra della piramide",
            ["Lake Hylia: on an island"] = "Lago Hylia: su un'isola",
            ["South of the Haunted Grove: in a cave on the plateau"] = "A sud del Bosco Infestato: in una grotta sull'altopiano",
            ["Treasure Field: dug up in the mini-game"] = "Campo dei tesori: dissotterrato nel minigioco",
            ["Village of Outcasts: treasure chest mini-game"] = "Villaggio dei Reietti: minigioco dei forzieri",
            ["Stake Garden: in a secret cave"] = "Giardino dei paletti: in una grotta segreta",
            ["Swamp of Evil: inside the left head"] = "Malapalude: dentro la testa di sinistra",
            ["Items"] = "Strumenti",
            ["Audio"] = "Audio",
            ["Controls"] = "Controlli",
            ["Advanced"] = "Avanzate",
            ["Window, rendering and performance"] = "Finestra, rendering e prestazioni",
            ["Screen, HD look, style and effects"] = "Schermo, aspetto HD, stile ed effetti",
            ["Window, rendering, performance and language"] = "Finestra, rendering, prestazioni e lingua",
            ["HUD, maps and dialogue"] = "HUD, mappe e dialoghi",
            ["Difficulty, how the world moves, travel, dungeons, saves and fixes"] = "Difficoltà, come si muove il mondo, viaggi, labirinti, salvataggi e correzioni",
            ["Difficulty"] = "Difficoltà",
            ["Hero Mode"] = "Modalità eroica",
            ["In Hero Mode, enemies and traps hit twice as hard and no heart will come to your rescue. Only a true hero will reach the end!"] =
                "Nella modalità eroica nemici e trappole colpiscono il doppio e nessun cuore verrà in tuo soccorso. Solo un vero eroe arriverà alla fine!",
            ["Screen"] = "Schermo",
            ["Style and colors"] = "Stile e colori",
            ["Music and sounds"] = "Musica e suoni",
            ["Playing"] = "Partita",
            ["Window and volume"] = "Finestra e volume",
            ["How the world moves, what the screen shows, dialogue and saves"] =
                "Come si muove il mondo, cosa mostra lo schermo, dialoghi e salvataggi",
            ["Items, weapons and how they act on the world"] = "Strumenti, armi e come interagiscono col mondo",
            ["Sound output and MSU music"] = "Uscita audio e musica MSU",
            ["Keyboard and controller buttons"] = "Tasti della tastiera e del controller",
            ["Compatibility, custom files and maintenance"] = "Compatibilità, file personalizzati e manutenzione",
            ["Move the mouse over an option to read what it does."] = "Passa il mouse su un'opzione per leggere cosa fa.",
            ["Search"] = "Cerca",
            ["Search the options by name: the results appear while you type."] = "Cerca le opzioni per nome: i risultati compaiono mentre scrivi.",
            ["No options found"] = "Nessuna opzione trovata",
            ["option found"] = "opzione trovata",
            ["options found"] = "opzioni trovate",
            ["Click a box and press the key or button to assign. Hover over an item for details."] =
                "Fai clic su una casella e premi il tasto o il pulsante da assegnare. Passa il mouse su una voce per i dettagli.",
            ["Window"] = "Finestra",
            ["Image"] = "Immagine",
            ["HD look"] = "Aspetto HD",
            ["World and transitions"] = "Mondo e transizioni",
            ["Dialogue"] = "Dialoghi",
            ["Interface"] = "Interfaccia",
            ["Maps"] = "Mappe",
            ["Saves and convenience"] = "Salvataggi e comodità",
            ["Item selection"] = "Selezione degli strumenti",
            ["Movement and travel"] = "Movimento e viaggi",
            ["World and items"] = "Mondo e strumenti",
            ["Output"] = "Uscita",
            ["MSU music"] = "Musica MSU",
            ["Compatibility"] = "Compatibilità",
            ["Maintenance"] = "Manutenzione",
            ["Custom files"] = "File personalizzati",
            ["Display mode"] = "Modalità schermo",
            ["Width × height"] = "Larghezza × altezza",
            ["Window scaling"] = "Scala della finestra",
            ["Render method"] = "Metodo di rendering",
            ["SDL (Default)"] = "SDL (predefinito)",
            ["Aspect ratio"] = "Proporzioni",
            ["Speed"] = "Velocità",
            ["Language"] = "Lingua",
            ["Resume where you left off"] = "Riprendi da dove avevi lasciato",
            ["Saves the game state when you quit and reloads it at the next start."] =
                "Salva lo stato del gioco quando esci e lo ricarica al prossimo avvio.",
            ["Frequency"] = "Frequenza",
            ["Buffer"] = "Buffer",
            ["Channels"] = "Canali",
            ["Folder"] = "Cartella",
            ["Default settings"] = "Impostazioni predefinite",
            ["Game files"] = "File del gioco",
            ["Rebuild"] = "Ricompila",
            ["List on the wiki"] = "Elenco su wiki",
            ["What the fixes change, on the Zelda3 HD wiki."] = "Cosa cambiano le correzioni, sul wiki di Zelda3 HD.",
            ["Shaders you can download"] = "Shader che puoi scaricare",
            ["Dutch"] = "Olandese",
            ["English (EU)"] = "Inglese (EU)",
            ["English (Redux)"] = "Inglese (Redux)",
            ["English (US)"] = "Inglese (US)",
            ["French (CA)"] = "Francese (CA)",
            ["French (EU)"] = "Francese (EU)",
            ["German"] = "Tedesco",
            ["Polish"] = "Polacco",
            ["Portuguese"] = "Portoghese",
            ["Spanish"] = "Spagnolo",
            ["Swedish"] = "Svedese",
            ["Windowed: the game plays within a window at your aspect ratio and window scaling. Borderless: fullscreen without changing the screen mode. Fullscreen: exclusive fullscreen mode."] =
                "Finestra: il gioco sta in una finestra con le proporzioni e la scala scelte. Senza bordi: schermo intero senza cambiare la modalità dello schermo. Esclusivo: schermo intero esclusivo.",
            ["Auto resizes the window to match the selected aspect ratio; Custom uses the width and height below."] =
                "Automatica adatta la finestra alle proporzioni scelte; Personalizzata usa larghezza e altezza qui sotto.",
            ["Window size in pixels when Window size is Custom."] = "Dimensione della finestra in pixel quando è Personalizzata.",
            ["Size of the game window when not fullscreen: 1 = 100%, 2 = 200%, 3 = 300%..."] =
                "Grandezza della finestra del gioco quando non è a schermo intero: 1 = 100%, 2 = 200%, 3 = 300%...",
            ["Rendering software used. SDL-software rendering may give better performance on Raspberry Pi. Shaders need OpenGL: choosing SDL turns them off."] =
                "Il sistema di rendering usato. SDL-Software può andare meglio su Raspberry Pi. Gli shader richiedono OpenGL: scegliendo SDL si spengono.",
            ["Language of the dialogue. Other languages need a ROM of that version; the launcher is in Italian when the dialogue is."] =
                "Lingua dei dialoghi. Le altre lingue richiedono una ROM di quella versione; il launcher è in italiano quando lo sono i dialoghi.",
            ["Mono: uniform audio output across all speakers. Stereo: outputs audio to the left or right speakers based where the sound is generated on screen."] =
                "Mono: lo stesso suono da tutti gli altoparlanti. Stereo: il suono esce a sinistra o a destra secondo dove nasce sullo schermo.",
            ["Enable MSU support for audio.\n\nSupports MSU or MSU Deluxe in PCM or OPUZ format."] =
                "Attiva la musica MSU.\n\nSupporta MSU e MSU Deluxe in formato PCM o OPUZ.",
            ["Reset all settings to their default values. The keys are reset in Controls."] =
                "Riporta tutte le impostazioni ai valori predefiniti. I tasti si ripristinano in Controlli.",
            ["Downloads the latest version, puts back the game files changed by hand (it asks first) and rebuilds zelda3.exe. Settings and saves are kept."] =
                "Scarica l'ultima versione, rimette i file del gioco modificati a mano (prima chiede) e ricompila zelda3.exe. Impostazioni e salvataggi restano.",
            ["The game will be downloaded again if there is a newer version, the game files changed by hand will be put back and zelda3.exe will be rebuilt.\n\nSettings and saves are kept; the changes made here are saved first.\n\nDo you want to continue?"] =
                "Se c'è una versione più recente il gioco viene scaricato di nuovo, i file del gioco modificati a mano vengono rimessi com'erano e zelda3.exe viene ricompilato.\n\nImpostazioni e salvataggi restano; le modifiche fatte qui vengono salvate prima.\n\nVuoi continuare?",

            // Titoli dei messaggi
            ["No ROM"] = "Nessuna ROM",
            ["Launcher update"] = "Aggiornamento del launcher",
            ["Downloading the new launcher..."] = "Scaricamento del nuovo launcher...",
            ["Installing the new launcher..."] = "Installazione del nuovo launcher...",
            ["Local changes"] = "Modifiche locali",
            ["Invalid Input"] = "Tasto non valido",
            ["Key already used"] = "Tasto già usato",
            ["Save Changes"] = "Salva modifiche",
            ["Confirmation"] = "Conferma",
            ["Invalid ROM Hash"] = "Hash della ROM non valido",
            ["No Connection"] = "Nessuna connessione",
            ["Corrupted Settings"] = "Impostazioni danneggiate",
            ["Italian"] = "Italiano",
            ["Symlink Creation Failed"] = "Collegamento simbolico non creato",
            ["Invalid File Type"] = "Tipo di file non valido",
            ["No MSU Files Found"] = "Nessun file MSU trovato",
            ["MSU Folder Not Used"] = "Cartella MSU non usata",
            ["MSU Folder Not Replaced"] = "Cartella MSU non sostituita",
            ["The selected folder contains the game folder. Choose the folder that contains only the MSU files."] =
                "La cartella scelta contiene la cartella del gioco. Scegli la cartella che contiene solo i file MSU.",
            ["The folder zelda3\\msu already contains files, so it was not replaced. Put the MSU files in that folder and choose it, or empty it and save again."] =
                "La cartella zelda3\\msu contiene già dei file e non è stata sostituita. Metti lì i file MSU e scegli quella cartella, oppure svuotala e salva di nuovo.",

            // Lingua del launcher, finestre dei messaggi, errori del gioco
            ["Launcher language"] = "Lingua del launcher",
            ["Language of the launcher's windows. The first time it is the language of Windows."] =
                "Lingua delle finestre del launcher. La prima volta è quella di Windows.",
            ["Language of the dialogue. Other languages need a ROM of that version."] =
                "Lingua dei dialoghi. Le altre lingue richiedono una ROM di quella versione.",
            ["Yes"] = "Sì",
            ["No"] = "No",
            ["Retry"] = "Riprova",
            ["Version {0}"] = "Versione {0}",
            ["What's new!"] = "Novità!",
            ["The {0} key is already used by {1}.\n\nThe previous key stays: take the key away from the other command first."] =
                "Il tasto {0} è già usato da {1}.\n\nResta il tasto di prima: togli prima il tasto all'altro comando.",
            ["The {0} key is utilized by zelda3.exe's replay/savestate functionality and thus cannot be used for other inputs."] =
                "Il tasto {0} serve ai replay e ai salvataggi rapidi di zelda3.exe e non si può usare per altro.",
            ["The sprite was not found. Check that it has not been moved, renamed or deleted."] =
                "Lo sprite non è stato trovato. Verificare che non sia stato spostato, rinominato o eliminato.",
            ["The sprite is not valid."] = "Lo sprite non è valido.",
            ["Link's classic look will be used."] = "Verrà usato l'aspetto classico di Link.",
            ["The game did not start because the game data file (zelda3_assets.dat) is missing."] =
                "Il gioco non è partito perché manca il file dei dati del gioco (zelda3_assets.dat).",
            ["The game did not start because the game data file (zelda3_assets.dat) does not belong to this version of the game."] =
                "Il gioco non è partito perché il file dei dati del gioco (zelda3_assets.dat) non è di questa versione del gioco.",
            ["The game did not start because the game data file (zelda3_assets.dat) is damaged."] =
                "Il gioco non è partito perché il file dei dati del gioco (zelda3_assets.dat) è danneggiato.",
            ["Do you want to make it again now from the ROM?"] = "Vuoi ricrearlo adesso dalla ROM?",
            ["The game did not start because the graphics card of this computer does not support OpenGL 3.3, which the OpenGL video output needs.\n\nDo you want to switch to the SDL video output? The game works the same, but without shaders and without the 3D Triforce and Crystals."] =
                "Il gioco non è partito perché la scheda video di questo computer non supporta OpenGL 3.3, che serve all'uscita video OpenGL.\n\nVuoi passare all'uscita video SDL? Il gioco funziona lo stesso, ma senza gli shader e senza la Triforza e i Cristalli in 3D.",
            ["Video output set to SDL. Press Play to start the game."] = "Uscita video impostata su SDL. Premi Gioca per avviare il gioco.",
            ["The game closed because the quick save you loaded is damaged.\n\nYour normal game files have not been touched. To replace the quick save, just save again in the same slot."] =
                "Il gioco si è chiuso perché il salvataggio rapido che hai caricato è danneggiato.\n\nLe partite normali non sono state toccate. Per sostituire il salvataggio rapido basta salvare di nuovo nello stesso posto.",
            ["Game data made again. Press Play to start the game."] = "Dati del gioco ricreati. Premi Gioca per avviare il gioco.",
        };

        // Frasi dei messaggi composti (le piu' lunghe per prime)
        private static readonly (string, string)[] kSentences = new (string, string)[]
        {
            ("Error occurred while launching Zelda 3.", "Errore durante l'avvio di Zelda 3."),
            ("Error occurred while downloding pip.", "Errore durante il download di pip."),
            ("Error occurred while installing/updating dependencies.", "Errore durante l'installazione delle dipendenze."),
            ("Error occurred while extracting resources.", "Errore durante l'estrazione delle risorse."),
            ("Error occurred while building executable.", "Errore durante la compilazione dell'eseguibile."),
            ("Error occurred while creating the Italian font.", "Errore durante la creazione del font italiano."),
            ("Error occurred while generating language files.", "Errore durante la creazione dei file della lingua."),
            ("Error occurred while extracting dialog.", "Errore durante l'estrazione dei dialoghi."),
            ("Please refer to ", "Consulta "),
            (" for further details.", " per i dettagli."),
            ("No ROM provided. Process cancelled.", "Nessuna ROM indicata. Operazione annullata."),
            ("The zelda3 folder contains local changes to the source files.", "La cartella zelda3 contiene modifiche locali ai sorgenti."),
            (" will reset the source files to the original repository and these changes will be lost.",
                " riporterà i sorgenti allo stato del repository originale e queste modifiche andranno perse."),
            ("Do you want to continue?", "Vuoi continuare?"),
            ("The Shift keys are not recognized by zelda3.exe and thus cannot be used.", "I tasti Shift non sono riconosciuti da zelda3.exe e non si possono usare."),
            ("The Control keys are not recognized by zelda3.exe and thus cannot be used.", "I tasti Ctrl non sono riconosciuti da zelda3.exe e non si possono usare."),
            ("The Alt keys are not recognized by zelda3.exe and thus cannot be used.", "I tasti Alt non sono riconosciuti da zelda3.exe e non si possono usare."),
            ("The function keys are utilized by zelda3.exe's replay/savestate functionality and thus cannot be used for other inputs.",
                "I tasti funzione servono ai replay e ai salvataggi rapidi di zelda3.exe e non si possono usare per altro."),
            ("The number keys are utilized by zelda3.exe's replay/savestate functionality and thus cannot be used for other inputs.",
                "I tasti numerici servono ai replay e ai salvataggi rapidi di zelda3.exe e non si possono usare per altro."),
            (" key is utilized by zelda3.exe's replay/savestate functionality and thus cannot be used for other inputs.",
                " serve ai replay e ai salvataggi rapidi di zelda3.exe e non si può usare per altro."),
            ("Do you want to save your changes to ", "Vuoi salvare le modifiche alle impostazioni "),
            (" settings?", "?"),
            ("The changes that you have made will not be saved.", "Le modifiche fatte non verranno salvate."),
            ("Do you wish to continue?", "Vuoi continuare?"),
            ("ROM hash is not valid for the ", "L'hash della ROM non è valido per la versione "),
            (" version.", "."),
            ("The hash of the file selected is ", "L'hash del file scelto è "),
            ("The correct hash is ", "L'hash corretto è "),
            ("Would you like to select another?", "Vuoi sceglierne un'altra?"),
            ("Unable to connect to the internet.", "Impossibile collegarsi a internet."),
            ("Unable to download the faster zelda3.exe.", "Impossibile scaricare lo zelda3.exe più veloce."),
            ("Please ensure you have a stable internet connection before updating your repository.", "Controlla la connessione prima di aggiornare il repository."),
            ("Please ensure you have a stable internet connection before downloading TCC files.", "Controlla la connessione prima di scaricare TCC."),
            ("INI file is corrupted and preventing the settings menu from loading.", "Il file INI è danneggiato e impedisce di aprire le impostazioni."),
            ("Do you want to restore to default settings?", "Vuoi ripristinare le impostazioni predefinite?"),
            ("INI backup file is corrupted and preventing the settings menu from loading.", "La copia di sicurezza del file INI è danneggiata e impedisce di aprire le impostazioni."),
            ("Do you want to download a clean copy from the zelda3 repository?", "Vuoi scaricare una copia pulita dal repository zelda3?"),
            ("The Italian translation (assets\\dialogue_it.txt) was not found.", "La traduzione italiana (assets\\dialogue_it.txt) non è stata trovata."),
            ("A ROM of the ", "Serve una ROM della versione "),
            (" version is required to extract the dialogue and unique font.", " per estrarre i dialoghi e il font."),
            ("Would you like to select one now?", "Vuoi sceglierla ora?"),
            ("This will reset the INI file immediately and cannot be reversed.", "Il file INI verrà ripristinato subito e non si potrà tornare indietro."),
            ("Your INI backup file is missing and you are unable to connect to the internet to download a fresh copy.",
                "Manca la copia di sicurezza del file INI e non è possibile scaricarne una nuova da internet."),
            ("Please ensure you have a stable internet connection before attempting to reset settings.", "Controlla la connessione prima di ripristinare le impostazioni."),
            ("Unable to find the default zelda3.ini and unable to connect to the internet to download it.",
                "Il file zelda3.ini predefinito non si trova e non è possibile scaricarlo da internet."),
            ("Unable to update the game:", "Impossibile aggiornare il gioco:"),
            ("Unable to download the game:", "Impossibile scaricare il gioco:"),
            ("A symlink could not be created.", "Non è stato possibile creare il collegamento simbolico."),
            ("It could be due to a lack of privileges, so running as administrator could allow for symlink creation. ",
                "Potrebbero mancare i permessi: avviando il launcher come amministratore il collegamento potrebbe riuscire. "),
            ("If you are already running the launcher as an administrator, your problem is likely filesystem related and cannot be avoided.",
                "Se il launcher è già avviato come amministratore, il problema dipende probabilmente dal file system e non si può evitare."),
            ("At this point, you can copy the files instead of creating a symlink, but this will take up more space on your drive. ",
                "Puoi copiare i file invece di creare il collegamento, ma occuperanno più spazio sul disco. "),
            ("Alternatively, you can choose to not copy the files over and the MSU directory setting will not be saved at which point you can restart the launcher as administrator and attempt again.",
                "Oppure puoi non copiarli: la cartella MSU non verrà salvata e potrai riavviare il launcher come amministratore e riprovare."),
            ("Would you like to copy the files instead?", "Vuoi copiare i file?"),
            ("Selected file must be of the .zspr format.", "Il file scelto deve essere in formato .zspr."),
            ("Selected file must be of the .glsl or .glslp formats.", "Il file scelto deve essere in formato .glsl o .glslp."),
            ("No MSU files were found in the selected directory. Please verify the correct folder was selected and that the proper .pcm or .opuz files are available.",
                "Nella cartella scelta non ci sono file MSU. Controlla di aver scelto la cartella giusta e che contenga i file .pcm o .opuz."),
            ("Shift+F1 - F10: Saves savestate/replay", "Shift+F1 - F10: salva salvataggio rapido/replay"),
            ("F1 - F10: Load savestates/replays", "F1 - F10: carica salvataggi rapidi/replay"),
            ("Ctrl: When held while loading a savestate, the game replays itself up to point of the savestate rather than immediately load the savestate.",
                "Ctrl: tenuto premuto mentre carichi un salvataggio rapido, il gioco ripercorre il replay fino a quel punto invece di caricarlo subito."),
            ("A new version of the launcher is available (", "È disponibile una nuova versione del launcher ("),
            (", you have ", ", tu hai la "),
            ("Do you want to open the download page?", "Vuoi aprire la pagina per scaricarla?"),
            ("Do you want to update now? The launcher downloads it, restarts by itself and keeps your settings, the game and the saves.",
                "Vuoi aggiornarlo adesso? Il launcher la scarica, si riavvia da solo e tiene le tue impostazioni, il gioco e i salvataggi."),
            ("The launcher has been updated: close it and start it again.", "Il launcher è stato aggiornato: chiudilo e avvialo di nuovo."),
            ("The launcher could not be updated. Your launcher is unchanged.", "Non è stato possibile aggiornare il launcher. Il tuo launcher è rimasto com'era."),
            ("Extracting ", "Estrazione di "),
            (" to ", " in "),
        }.OrderByDescending(p => p.Item1.Length).ToArray();
    }
}
