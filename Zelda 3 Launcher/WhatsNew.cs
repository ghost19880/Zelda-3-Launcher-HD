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
                    (news.Count > 1 ? (Lang.Italian ? "Versione " : "Version ") + c.version + "\n" : "") + (Lang.Italian ? c.it : c.en)));
                DarkMessage.Show(text, Lang.Italian ? "Novità!" : "What's new!", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch
            {
            }
        }

        private static Version Trim(Version v) => new(v.Major, v.Minor, Math.Max(0, v.Build));
    }
}
