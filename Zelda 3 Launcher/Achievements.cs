using System.Globalization;

namespace Zelda_3_Launcher
{
    // Obiettivi del gioco: li scrive zelda3 in saves\achievements.ini (elenco,
    // nomi nelle tre lingue e data di sblocco); qui si leggono soltanto
    internal static class Achievements
    {
        public class Entry
        {
            public string Key = "", NameIt = "", NameEn = "", TextIt = "", TextEn = "";
            // 0 story, 1 dungeons, 2 items and equipment, 3 secrets and challenges
            public int Group;
            // option of zelda3.ini the achievement needs ("" = none)
            public string Requires = "";
            public DateTime? Unlocked;
            public string Name => Lang.Italian ? NameIt : NameEn;
            public string Text => kHints.TryGetValue(Key, out var h) ? (Lang.Italian ? h.It : h.En) : Lang.Italian ? TextIt : TextEn;
        }

        // The secrets: here a hint of what to look for, not the way to get it
        // (the game's own text tells where and how, as a spoiler)
        private static readonly Dictionary<string, (string It, string En)> kHints = new()
        {
            ["hoarder_red"] = ("Qualcuno nascosto ai tuoi piedi custodisce una rupia rossa.", "Someone hiding at your feet keeps a red rupee."),
            ["portrait_rupees"] = ("Anche nelle case ci sono rupie in posti insoliti.", "Some houses hide rupees in unusual places."),
            ["mute_man"] = ("Non tutti quelli che tacciono sono muti.", "Not everyone who keeps quiet is mute."),
            ["grass_thief"] = ("Un piccolo ladro ha qualcosa per te, se riesci a trovarlo.", "A little thief has something for you, if you can find him."),
            ["secret_tip"] = ("Un favore fatto con discrezione viene ricompensato.", "A discreet favor gets rewarded."),
            ["granny_fairy"] = ("Una vecchina di Kakariko è più di quanto sembri.", "An old woman in Kakariko is more than she seems."),
            ["talking_hen"] = ("Una gallina ha una storia da raccontarti.", "A cucco has a story to tell you."),
            ["shield_upgrade"] = ("Uno scudo migliore non sempre si compra.", "A better shield is not always bought."),
            ["free_medicine"] = ("L'onestà a volte viene premiata.", "Honesty is sometimes rewarded."),
            ["statue_rupees"] = ("Le statue del sacerdote nascondono qualcosa.", "The priest's statues hide something."),
            ["kiki_mirror"] = ("Non tutti i compagni ti seguono ovunque.", "Not every companion follows you everywhere."),
            ["early_cape"] = ("Ottieni il Mantello Magico prima del previsto.", "Get the Magic Cape sooner than expected."),
            ["rock_rupees"] = ("Una strana statua nel Mondo delle Tenebre nasconde un tesoro.", "A strange statue in the Dark World hides a treasure."),
            ["gba_shop"] = ("Mostra qualcosa di raro a un negoziante delle Tenebre.", "Show something rare to a Dark World shopkeeper."),
            ["cucco_revenge"] = ("Scopri fin dove arriva la vendetta delle galline.", "Find out how far the cuccos' revenge goes."),
        };

        public static string FilePath => Path.Combine(SaveFile.SavesDir, "achievements.ini");

        // null: the game has not written the file yet
        public static List<Entry>? Load()
        {
            if (!File.Exists(FilePath)) return null;
            var list = new List<Entry>();
            Entry? cur = null;
            foreach (var raw in File.ReadAllLines(FilePath))
            {
                var line = raw.Trim();
                if (line.Length == 0 || line[0] == ';') continue;
                if (line[0] == '[' && line.EndsWith("]"))
                {
                    cur = new Entry { Key = line[1..^1] };
                    list.Add(cur);
                    continue;
                }
                int eq = line.IndexOf('=');
                if (cur == null || eq < 0) continue;
                var key = line[..eq].Trim();
                var value = line[(eq + 1)..].Trim();
                switch (key)
                {
                    case "Unlocked":
                        if (DateTime.TryParseExact(value, "yyyy-MM-dd HH:mm", CultureInfo.InvariantCulture, DateTimeStyles.None, out var d))
                            cur.Unlocked = d;
                        break;
                    case "Group": int.TryParse(value, out cur.Group); break;
                    case "Requires": cur.Requires = value; break;
                    case "NameIt": cur.NameIt = value; break;
                    case "NameEn": cur.NameEn = value; break;
                    case "TextIt": cur.TextIt = value; break;
                    case "TextEn": cur.TextEn = value; break;
                }
            }
            return list;
        }
    }

    // One achievement: the trophy (gold when unlocked), name, description
    // and the day it was unlocked
    internal class AchievementRow : Control
    {
        // the same trophy as the game's card (hd_menu.c): 1 outline, 2 gold, 3 light
        private static readonly string[] kTrophy =
        {
            "..11111111111..",
            "111322222222111",
            "1.13222222221.1",
            "1.13222222221.1",
            "1..132222221..1",
            ".1.132222221.1.",
            "..11322222211..",
            "....1322221....",
            ".....13221.....",
            "......121......",
            "......121......",
            ".....12221.....",
            "....1322221....",
            "...111111111...",
            "...132222221...",
            "...111111111...",
        };
        private static readonly Color[] kGold = { Color.Empty, Color.FromArgb(0x58, 0x30, 0x10), Color.FromArgb(0xd8, 0xa0, 0x20), Color.FromArgb(0xf8, 0xe8, 0xa0) };
        private static readonly Color[] kGray = { Color.Empty, Color.FromArgb(0x2a, 0x32, 0x44), Color.FromArgb(0x44, 0x4e, 0x64), Color.FromArgb(0x55, 0x60, 0x78) };

        private readonly Achievements.Entry entry;

        public AchievementRow(Achievements.Entry e)
        {
            entry = e;
            SetStyle(ControlStyles.UserPaint | ControlStyles.AllPaintingInWmPaint | ControlStyles.OptimizedDoubleBuffer | ControlStyles.ResizeRedraw, true);
            BackColor = Theme.CardBack;
            // room for the name and two lines of description, the same for every
            // row (also when the description takes one line)
            Height = kTextTop + 2 * LineHeight + 8;
        }

        private const int kTextTop = 27;  // the description, under the name
        private static int LineHeight => TextRenderer.MeasureText("Ag", Theme.Small).Height;

        protected override void OnPaint(PaintEventArgs e)
        {
            var g = e.Graphics;
            g.Clear(BackColor);
            bool got = entry.Unlocked != null;
            var colors = got ? kGold : kGray;
            const int px = 2;
            int ty = (Height - kTrophy.Length * px) / 2;
            for (int r = 0; r < kTrophy.Length; r++)
                for (int c = 0; c < kTrophy[r].Length; c++)
                    if (kTrophy[r][c] != '.')
                    {
                        using var b = new SolidBrush(colors[kTrophy[r][c] - '0']);
                        g.FillRectangle(b, 6 + c * px, ty + r * px, px, px);
                    }
            int x = 6 + 15 * px + 12;
            string date = got ? entry.Unlocked!.Value.ToString("d") : "";
            int dw = date.Length > 0 ? TextRenderer.MeasureText(date, Theme.Small).Width + 8 : 0;
            var flags = TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix | TextFormatFlags.SingleLine;
            TextRenderer.DrawText(g, entry.Name, Theme.Bold, new Rectangle(x, 7, Width - x - dw, 20), got ? Theme.Text : Theme.Faint, flags);
            // up to two lines (the texts are written to fit them at the smallest window)
            var wrap = TextFormatFlags.WordBreak | TextFormatFlags.TextBoxControl | TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix;
            TextRenderer.DrawText(g, entry.Text, Theme.Small, new Rectangle(x, kTextTop, Width - x - 4, 2 * LineHeight), got ? Theme.Muted : Theme.Faint, wrap);
            if (dw > 0)
                TextRenderer.DrawText(g, date, Theme.Small, new Rectangle(Width - dw, 9, dw, 18), Theme.Gold, flags | TextFormatFlags.Right);
        }
    }
}
