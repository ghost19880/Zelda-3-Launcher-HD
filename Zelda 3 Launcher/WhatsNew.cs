using System.Reflection;

namespace Zelda_3_Launcher
{
    // "What's new!": the first time a new version of the launcher is opened,
    // the changes of that version (and of any version skipped since the last
    // one opened) are shown once. The last version opened is kept in
    // launcher_version.txt next to the launcher. A first installation shows
    // nothing (no file and no game downloaded yet): it only writes the file.
    internal static class WhatsNew
    {
        private const string VersionFile = "launcher_version.txt";

        // Newest first: version, changes in English, changes in Italian.
        // Add an entry for every release.
        private static readonly (string version, string en, string it)[] kChanges =
        {
            ("1.9.6",
             "• Light and dark mode: the launcher follows Windows, also while it is open, or the mode chosen in General > Launcher.\n" +
             "• Keys of the map zoom (+ and -) in Controls, also in the game's Esc menu.\n" +
             "• The controller buttons chosen for the commands (Reset game, Pause, Rewind, cheats...) now work in the game.\n" +
             "• A download that stops no longer freezes the launcher, and the old files stay until the new ones are complete.\n" +
             "• If the game closes because of an error, the launcher says so.\n" +
             "• French (CA) no longer asks for the ROM every time.\n" +
             "• Faster updates: only what is missing is downloaded.\n" +
             "• Miscellaneous bug fixes and improvements.",
             "• Modalità chiara e scura: il launcher segue Windows, anche mentre è aperto, oppure la modalità scelta in Generale > Launcher.\n" +
             "• Tasti dello zoom della mappa (+ e -) in Controlli, anche nel menu Esc del gioco.\n" +
             "• I pulsanti del controller scelti per i comandi (Riavvia il gioco, Pausa, Riavvolgi, trucchi...) ora funzionano nel gioco.\n" +
             "• Un download che si ferma non blocca più il launcher, e i file vecchi restano finché i nuovi non sono completi.\n" +
             "• Se il gioco si chiude per un errore, il launcher lo dice.\n" +
             "• Francese (CA) non chiede più la ROM ogni volta.\n" +
             "• Aggiornamenti più veloci: si scarica solo quello che manca.\n" +
             "• Correzioni di errori e miglioramenti vari."),
            ("1.9.5",
             "• The launcher is 40% smaller.\n" +
             "• Miscellaneous bug fixes and improvements.",
             "• Launcher più leggero del 40%.\n" +
             "• Correzioni di errori e miglioramenti vari."),
            ("1.9.4",
             "• The launcher is in five languages: English, Italian, French, German and Spanish. The first time it uses the language of Windows, then the one chosen in General > Language > Launcher language; it no longer follows the language of the dialogue.",
             "• Il launcher è in cinque lingue: italiano, inglese, francese, tedesco e spagnolo. La prima volta usa la lingua di Windows, poi quella scelta in Generale > Lingua > Lingua del launcher; non segue più la lingua dei dialoghi."),
            ("1.9.3",
             "• New option Palace of the Four Sword (Interface > Maps): the extra dungeon of the GBA version. Turning it on also turns on Sword and items as on GBA (It is required to complete the dungeon), which goes off again with the palace if it was off before.\n" +
             "• Palace 6 as on GBA is now called Ice Palace as on GBA, with the name of the dungeon.\n" +
             "• MSU volume is back (Audio > MSU music, also in the game's Esc menu): the volume of the MSU music only, on top of Volume. Thanks to arcadematicas.\n" +
             "• A new settings file no longer starts with the volume at 0.",
             "• Nuova opzione Palazzo Quadrispada (Interfaccia > Mappe): il labirinto in più della versione GBA. Attivandolo si attiva anche Spada e strumenti come su GBA (è necessario per completare il dungeon), che si spegne di nuovo col palazzo se prima era spento.\n" +
             "• Palazzo 6 come su GBA ora si chiama Forte Ghiaccio come su GBA, col nome del labirinto.\n" +
             "• Torna il Volume MSU (Audio > Musica MSU, anche nel menu Esc del gioco): il volume della sola musica MSU, in aggiunta a Volume. Grazie ad arcadematicas.\n" +
             "• Un file delle impostazioni nuovo non parte più col volume a 0."),
            ("1.9.1",
             "• New option Hero Mode (Gameplay > Difficulty): no heart refills from enemies, bushes, pots, rocks and rooms, and enemies and traps hit twice as hard.\n" +
             "• A Link sprite that is missing or not valid is no longer dropped silently: a window says so and the classic Link is used.\n" +
             "• Game errors in the launcher window: missing or damaged game data (with the offer to make it again from the ROM), a graphics card without OpenGL 3.3 (with the offer to switch to SDL) and a damaged quick save.",
             "• Nuova opzione Modalità eroica (Gioco > Difficoltà): niente cuori da nemici, cespugli, vasi, rocce e stanze, e nemici e trappole colpiscono il doppio.\n" +
             "• Uno sprite di Link mancante o non valido non viene più ignorato in silenzio: una finestra lo dice e si usa il Link classico.\n" +
             "• Errori del gioco nella finestra del launcher: dati del gioco mancanti o rovinati (con la proposta di rifarli dalla ROM), scheda video senza OpenGL 3.3 (con la proposta di passare a SDL) e salvataggio rapido rovinato."),
            ("1.9.0",
             "• New Achievements page, off by default (Turn on achievements): story, dungeons and bosses, items, secrets and challenges, with the day you got them. They are valid for the whole game, and those already in your saves count from the first start. The ones of an option appear only when it is on.",
             "• Nuova pagina Obiettivi, spenti di default (Attiva obiettivi): storia, labirinti e boss, strumenti, segreti e sfide, con il giorno in cui li hai presi. Valgono per tutto il gioco, e quelli già presenti nei tuoi salvataggi contano dal primo avvio. Quelli legati a un'opzione compaiono solo se è attiva."),
            ("1.8.4",
             "• New option Dark World shops as on GBA (Interface > Maps): the ruined house of the Village of Outcasts is a shop with a Bee, a fairy and the Golden Bee; the shop of the Red Shield sells the Fighter's Shield in place of the Bee.\n" +
             "• The title in Italian is now \"La Triforza delle Dee\".",
             "• Nuova opzione Negozi del Mondo delle Tenebre come su GBA (Interfaccia > Mappe): la casa in rovina del Villaggio dei Reietti è un negozio con un'Ape, una fata e l'Ape d'oro; il negozio dello Scudo Rosso vende lo Scudo del Guerriero al posto dell'Ape.\n" +
             "• Il titolo in italiano ora è \"La Triforza delle Dee\"."),
            ("1.8.3",
             "• Search the options by name with the magnifying glass next to the title: the results appear while you type.\n" +
             "• New options: VSync (General > Performance) and Mute, which disables the other audio options.\n" +
             "• One volume for the game and the MSU music.\n" +
             "• Game in Spanish on the first start when Windows is in Spanish.\n" +
             "• LB and RB also with the keyboard keys for LT and RT; the R of Resume no longer shown as RB.\n" +
             "• Languages in alphabetical order, aspect ratios from the narrowest.\n" +
             "• The MSU folder chosen is never deleted.\n" +
             "• Toggle renderer is now Switch PPU, and it does nothing while the wide screen or the HD effects are on.\n" +
             "• Music as in A Link Between Worlds disabled while the MSU has both of its songs.",
             "• Ricerca delle opzioni per nome con la lente accanto al titolo: i risultati compaiono mentre scrivi.\n" +
             "• Nuove opzioni: VSync (Generale > Prestazioni) e Muto, che disattiva le altre opzioni audio.\n" +
             "• Un solo volume per il gioco e la musica MSU.\n" +
             "• Gioco in spagnolo al primo avvio se Windows è in spagnolo.\n" +
             "• LB e RB anche coi tasti della tastiera per LT e RT.\n" +
             "• Lingue in ordine alfabetico, formati dello schermo dal più stretto.\n" +
             "• La cartella MSU scelta non viene mai cancellata.\n" +
             "• Cambia renderer ora si chiama Cambia PPU e non fa niente con lo schermo largo o gli effetti HD accesi.\n" +
             "• Musiche come A Link Between Worlds disattivate se la MSU ha tutti e due i suoi brani.\n" +
             "• La seconda pagina del menu strumenti moderno ora si chiama Avventura."),
            ("1.8.2",
             "• Drawings of the connected Xbox, PlayStation or Switch Pro controller, with its button names (LB/LT, L1/L2, L/ZL); the keyboard uses the Switch Pro one.\n" +
             "• LT and RT can be assigned on keyboard (Y and U at first) and controller; an SNES-style controller has no LT and RT.\n" +
             "• Switch items with LT and RT together with L and R buttons for items, with a controller that has LT and RT or keyboard keys for them.\n" +
             "• A keyboard key already used by another command is refused; a controller button moves to the last command chosen.\n" +
             "• A controller connected or disconnected while the launcher is open is detected.\n" +
             "• Settings reorganized: new Interface tab (HUD, maps, dialogue), Language in General.\n" +
             "• New pixel-art icons: the Triforce for the launcher, a sword for the game.",
             "• Disegni del controller collegato Xbox, PlayStation o Switch Pro, coi nomi dei suoi tasti (LB/LT, L1/L2, L/ZL); la tastiera usa quello dello Switch Pro.\n" +
             "• LT e RT assegnabili su tastiera (all'inizio Y e U) e controller; il controller classico non ha LT e RT.\n" +
             "• Cambio strumenti con LT e RT insieme ai tasti L e R per gli strumenti, con un controller che ha LT e RT o coi loro tasti sulla tastiera.\n" +
             "• Un tasto della tastiera già usato da un altro comando viene rifiutato; un pulsante del controller passa all'ultimo comando scelto.\n" +
             "• Il controller collegato o staccato a launcher aperto viene rilevato.\n" +
             "• Impostazioni riordinate: nuova scheda Interfaccia (HUD, mappe, dialoghi), Lingua in Generale.\n" +
             "• Nuove icone in pixel art: la Triforza per il launcher, una spada per il gioco."),
            ("1.8.1",
             "• The launcher updates itself: it downloads the new version, restarts and keeps settings, game and saves.\n" +
             "• Controller drawn like the SNES pad, with the button colours of the game for the language.\n" +
             "• New options: Music as in A Link Between Worlds (Audio) and 3D Triforce and crystals (Graphics, split from Enhanced Mode7).\n" +
             "• Dive with the flippers and Cancel bird travel are now part of Sword and items as on GBA.\n" +
             "• Information windows and scroll bars consistent with the interface.",
             "• Il launcher si aggiorna da solo: scarica la nuova versione, si riavvia e tiene impostazioni, gioco e salvataggi.\n" +
             "• Controller disegnato come quello del SNES, con i colori dei tasti del gioco per la lingua.\n" +
             "• Nuove opzioni: Musiche come A Link Between Worlds (Audio) e Triforza e cristalli in 3D (Grafica, separata da Mode7 migliorato).\n" +
             "• Immersione con le pinne e Annulla viaggio uccello ora fanno parte di Spada e strumenti come su GBA.\n" +
             "• Finestre informative e barre di scorrimento coerenti con l'interfaccia."),
        };

        // The changes in French, German and Spanish, from 1.9.4 (the older ones
        // are shown in English)
        private static readonly Dictionary<string, (string fr, string de, string es)> kOther = new()
        {
            ["1.9.6"] = (
                "• Mode clair et mode sombre : le launcher suit Windows, même pendant qu'il est ouvert, ou le mode choisi dans Général > Launcher.\n" +
                "• Touches du zoom de la carte (+ et -) dans Commandes, aussi dans le menu Échap du jeu.\n" +
                "• Les boutons de la manette choisis pour les commandes (Redémarrer le jeu, Pause, Rembobiner, triches...) fonctionnent maintenant dans le jeu.\n" +
                "• Un téléchargement qui s'arrête ne bloque plus le launcher, et les anciens fichiers restent jusqu'à ce que les nouveaux soient complets.\n" +
                "• Si le jeu se ferme à cause d'une erreur, le launcher le signale.\n" +
                "• Français (CA) ne demande plus la ROM à chaque fois.\n" +
                "• Mises à jour plus rapides : seul ce qui manque est téléchargé.\n" +
                "• Corrections de bugs et améliorations diverses.",
                "• Heller und dunkler Modus: Der Launcher folgt Windows, auch während er geöffnet ist, oder dem unter Allgemein > Launcher gewählten Modus.\n" +
                "• Tasten für den Kartenzoom (+ und -) unter Steuerung, auch im Esc-Menü des Spiels.\n" +
                "• Die für die Befehle gewählten Controller-Knöpfe (Spiel neu starten, Pause, Zurückspulen, Cheats...) funktionieren jetzt im Spiel.\n" +
                "• Ein Download, der stehen bleibt, blockiert den Launcher nicht mehr, und die alten Dateien bleiben, bis die neuen vollständig sind.\n" +
                "• Wenn sich das Spiel wegen eines Fehlers schließt, meldet es der Launcher.\n" +
                "• Französisch (CA) fragt nicht mehr jedes Mal nach der ROM.\n" +
                "• Schnellere Updates: Es wird nur geladen, was fehlt.\n" +
                "• Verschiedene Fehlerbehebungen und Verbesserungen.",
                "• Modo claro y modo oscuro: el launcher sigue a Windows, también mientras está abierto, o el modo elegido en General > Launcher.\n" +
                "• Teclas del zoom del mapa (+ y -) en Controles, también en el menú Esc del juego.\n" +
                "• Los botones del mando elegidos para los comandos (Reiniciar el juego, Pausa, Rebobinar, trucos...) ahora funcionan en el juego.\n" +
                "• Una descarga que se detiene ya no bloquea el launcher, y los archivos antiguos se quedan hasta que los nuevos estén completos.\n" +
                "• Si el juego se cierra por un error, el launcher lo avisa.\n" +
                "• Francés (CA) ya no pide la ROM cada vez.\n" +
                "• Actualizaciones más rápidas: solo se descarga lo que falta.\n" +
                "• Correcciones de errores y mejoras varias."),
            ["1.9.5"] = (
                "• Launcher 40 % plus léger.\n• Corrections de bugs et améliorations diverses.",
                "• Der Launcher ist 40 % kleiner.\n• Verschiedene Fehlerbehebungen und Verbesserungen.",
                "• Launcher un 40 % más ligero.\n• Correcciones de errores y mejoras varias."),
            ["1.9.4"] = (
                "• Le launcher est disponible en cinq langues : anglais, italien, français, allemand et espagnol. La première fois, il utilise la langue de Windows, puis celle choisie dans Général > Langue > Langue du launcher ; il ne suit plus la langue des dialogues.",
                "• Den Launcher gibt es in fünf Sprachen: Englisch, Italienisch, Französisch, Deutsch und Spanisch. Beim ersten Start nutzt er die Sprache von Windows, danach die unter Allgemein > Sprache > Sprache des Launchers gewählte; er folgt nicht mehr der Sprache der Dialoge.",
                "• El launcher está en cinco idiomas: inglés, italiano, francés, alemán y español. La primera vez usa el idioma de Windows y después el elegido en General > Idioma > Idioma del launcher; ya no sigue el idioma de los diálogos."),
        };

        private static string Text((string version, string en, string it) c)
        {
            if (Lang.Code == "it") return c.it;
            if (!kOther.TryGetValue(c.version, out var o)) return c.en;
            return Lang.Code switch { "fr" => o.fr, "de" => o.de, "es" => o.es, _ => c.en };
        }

        public static void ShowOnce()
        {
            try
            {
                var path = Path.Combine(AppContext.BaseDirectory, VersionFile);
                var current = Assembly.GetExecutingAssembly().GetName().Version ?? new Version(0, 0);
                Version? last = null;
                if (File.Exists(path) && Version.TryParse(File.ReadAllText(path).Trim(), out var v))
                    last = v;
                File.WriteAllText(path, current.ToString(3));
                // a first installation: nothing to tell (versions before this
                // file existed had the game already downloaded)
                if (last == null && !Directory.Exists(Program.repoDir))
                    return;
                var news = kChanges
                    .Where(c => Version.Parse(c.version) <= Trim(current) && (last == null || Version.Parse(c.version) > Trim(last)))
                    .ToList();
                if (news.Count == 0)
                    return;
                var text = string.Join("\n\n", news.Select(c =>
                    (news.Count > 1 ? Lang.F("Version {0}", c.version) + "\n" : "") + Text(c)));
                DarkMessage.Show(text, Lang.T("What's new!"), MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch
            {
            }
        }

        private static Version Trim(Version v) => new(v.Major, v.Minor, Math.Max(0, v.Build));
    }
}
