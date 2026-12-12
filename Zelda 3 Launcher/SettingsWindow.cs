using System.Diagnostics;
using System.Runtime.InteropServices;
using IniParser.Model;

namespace Zelda_3_Launcher
{
    // Cosa chiede di fare la finestra delle impostazioni quando si chiude
    public enum SettingsRequest { None, Rebuild }

    // Tutte le impostazioni in una finestra: schede a sinistra, riquadri con gli
    // interruttori, la descrizione dell'opzione sotto il mouse in fondo.
    // Legge e scrive zelda3.ini; i tasti li legge e li scrive KeyBindings.
    public class SettingsWindow : Form
    {
        // Opzione si/no: sezione, chiave, testo, spiegazione, commento nell'ini.
        // Hd: migliorie HD (0/1, toccate da "Attiva/Disattiva tutto"); le altre
        // sono opzioni del gioco originale e si riscrivono solo se cambiano.
        // From: chiave (nella stessa sezione) dell'opzione da cui questa e' stata
        // divisa; se nell'ini manca, la voce parte con quel valore
        private record BoolOption(string Section, string Key, string Text, string Tip, string Comment, bool Hd = true, string? From = null);

        private static readonly BoolOption
            HdText = new("Graphics", "HdText", "Sharp dialogue text",
                "Redraws the dialogue box on top of the shader so the letters stay sharp.",
                "Redraw the dialogue box sharp on top of the shader (1 = on)"),
            ModernText = new("Graphics", "ModernText", "Modern text",
                "Dialogues with light upright letters on a translucent dark band instead of the original box, with names coloured as in Ocarina of Time: items red, people blue, places green. It replaces the sharp text.",
                "Dialogues with modern text: light upright characters on a translucent dark band instead of the original box, names coloured as in Ocarina of Time (1 = on)"),
            HighRefresh = new("Graphics", "HighRefreshInterpolation", "Smoothness above 60 Hz",
                "On displays above 60 Hz, scrolling is interpolated in the extra frames. Nothing changes at 60 Hz.",
                "Displays above 60 Hz: scrolling is interpolated in the extra frames"),
            Lighting = new("Graphics", "DynamicLighting", "Dynamic lighting",
                "Glow around torches, fire and lava; dark rooms are lit only by burning flames.",
                "Dynamic lighting: glow around fire, dark rooms lit by the flames"),
            SoftIris = new("Graphics", "FxSoftIris", "Soft transition circle",
                "Soft edge on the circle transition when entering and leaving places.",
                "Soft edge on the circle transition (entering and leaving places)"),
            ButtonHints = new("Graphics", "FxButtonHints", "Button hints",
                "On-screen hints for the buttons in the inventory and on the maps. Wide screens only.",
                "On-screen hints for the buttons in the inventory and on the maps (wide aspect ratios only)"),
            FastTransitions = new("Features", "FastTransitions", "Fast transitions",
                "Moving between areas and rooms is quick and smooth: no loading pauses, Link keeps walking and the camera starts and stops gently.",
                "Quick and smooth transitions between areas and rooms: Link keeps walking"),
            ContinuousWorld = new("Features", "ContinuousWorld", "Continuous world",
                "Outdoors you see the neighbouring areas beyond the edge, the camera follows Link across it and the world remembers what you changed while you stay outdoors.",
                "Continuous world outdoors: neighbouring areas visible, the view follows Link across the edge"),
            ModernHud = new("Features", "ModernHud", "Modern HUD",
                "Hearts and magic top left, Y/A/B buttons top right with the item, the sword and what the A button does (Talk, Read, Open...), plus X, L and R when they are used for items; rupees and keys bottom left.",
                "Modern HUD: hearts and magic top left, Y/A/B buttons top right (and X, L, R when used for items), rupees and keys bottom left"),
            GbaHud = new("Features", "GbaHud", "GBA HUD",
                "Items on the right like on GBA: magic and counters on the left, hearts and item boxes on the right, at the screen edges. The X, L and R boxes sit next to Y.\n\nNot together with \"Modern HUD\": turning one on turns the other off.",
                "GBA HUD: magic and counters on the left, hearts and the item boxes (Y, X, L, R) on the right like on GBA"),
            ModernItems = new("Features", "ModernItemMenu", "Modern item menu",
                "The START menu in HD on two pages, Items and Quest, with the item names. L/R change page unless \"L and R buttons for items\" is on: then go past the edge onto the side arrow. It brings the extended inventory.",
                "Modern item menu: the START menu in HD on two pages, Items and Quest; Left/Right past the edge, or L/R when ItemOnLR is off, change page"),
            DungeonNames = new("Features", "DungeonNames", "Dungeon names",
                "When Link enters a dungeon from outside, its name appears in the middle of the screen like on GBA and disappears as soon as he moves.",
                "Dungeon name in the middle of the screen when entering from outside, like on GBA"),
            ExtendedInventory = new("Features", "ExtendedInventory", "Extended inventory",
                "The inventory has 6 columns like on GBA: four separate bottles, shovel and flute in separate slots.",
                "Extended inventory with 6 columns like on GBA: four separate bottles, shovel and flute separate"),
            ImprovedWorldMap = new("Features", "ImprovedWorldMap", "Improved map",
                "Place up to 24 stamps on the map with A so you don't forget anything. Hold B to scroll faster, press Y to go back to Link.",
                "Improved world map: up to 24 markers with A, Y centers on Link, hold B to scroll faster"),
            ImprovedDungeonMap = new("Features", "ImprovedDungeonMap", "Improved dungeon map",
                "Changing floor on the dungeon map is faster, and the dungeon's name is shown at the top.\n\nNot together with \"Modern dungeon map\": turning one on turns the other off.",
                "Improved dungeon map: faster floor change, dungeon name at the top"),
            ModernDungeonMap = new("Features", "ModernDungeonMap", "Modern dungeon map",
                "The dungeon map in HD like the modern item menu: floors, boss skull and dungeon items; with an item on X it is the third page of the menu. In the dungeons a small mini map in the bottom right corner shows where Link is.\n\nNot together with \"Improved dungeon map\": turning one on turns the other off.",
                "Modern dungeon map: the dungeon map in HD like the modern item menu, with the dungeon items; with ItemOnX it is the third page of that menu; in the dungeons a mini map in the bottom right corner shows where Link is"),
            // split from EnhancedMode7, which drew them before
            SharpTriforce = new("Graphics", "SharpTriforce", "3D Triforce and crystals",
                "With OpenGL on, the Triforce and the Crystals are drawn in 3D, sharp at the resolution of the window.",
                "3D Triforce and crystals: with OpenGL the Triforce and the crystals of the maidens are drawn in 3D, sharp at the resolution of the window", From: "EnhancedMode7"),
            AlbwMusic = new("Sound", "AlbwMusic", "Music as in A Link Between Worlds",
                "Zelda's Lullaby and the Death Mountain theme are longer, with the verses of the modern Zelda games.",
                "Music as in A Link Between Worlds: Zelda's Lullaby and the Death Mountain theme are longer, with the verses of the modern Zelda games"),
            ProgressiveMap = new("Features", "ProgressiveMap", "Progressive map",
                "The map starts covered by clouds and is uncovered area by area as Link visits it.",
                "Progressive map: the map starts hidden and is uncovered by the player, one area at a time, where Link walks"),
            // nella scheda Mappe (scelta dell'utente); chiave Fx: spenta senza la PPU ottimizzata
            PitDepth = new("Graphics", "FxPitDepth", "Room below in pits",
                "Dungeon pits show the room you fall into, darker and with depth, instead of the plain pattern.",
                "Dungeon pits show the room below, darker and with depth"),

            ItemOnX = new("Features", "ItemOnX", "X button for items",
                "In the item menu, hold X and pick an item (modern menu: cursor on it, then X): X will use it.\n\nWith an item on X, Select opens the map; to save and quit, press Select in the item menu. One item per button among Y, X, L and R.",
                "X button for items: hold X in the item menu to give it an item; with an item on X, Select opens the map", false, From: "ItemSwitchLR"),
            ItemSwitch = new("Features", "ItemSwitchLR", "Switch items with L and R",
                "L and R change the item of the Y button without opening the menu.",
                "L and R switch the item of the Y button without opening the menu", false),
            ItemOnLR = new("Features", "ItemOnLR", "L and R buttons for items",
                "In the item menu, hold L or R and pick an item (modern menu: cursor on it, then L or R): that button will use it. One item per button.",
                "L and R buttons for items: hold L or R in the item menu to give it an item", false, From: "ItemSwitchLR"),
            ItemSwitchLimit = new("Features", "ItemSwitchLRLimit", "Limit L/R switch to first 4 items",
                "Limit the items you will cycle through to just the first four items.",
                "L/R only cycle through the first four items", false),
            TurnWhileDashing = new("Features", "TurnWhileDashing", "Allow turning while dashing",
                "Allows you to turn when dashing with the Pegasus Boots, as in Ancient Stone Tablets.", "Allow turning while dashing", false),
            MirrorToDarkworld = new("Features", "MirrorToDarkworld", "Mirror teleports to Dark World",
                "Magic Mirror works in both directions.", "Magic Mirror works in both directions", false),
            SwordInteraction = new("Features", "SwordAndItemsInteraction", "Sword and items as on GBA",
                "Swords collect hearts and rupees, the stronger ones break signs and pots; arrows break pots, the hammer bushes and rocks; lamp and fire rod cut grass. Swimming, B dives; B cancels the bird travel. Always on inside the Palace of the Four Sword.",
                "Swords and items behave like on GBA and interact with the world; while swimming B makes Link dive, B cancels the bird travel", false),
            GbaDamage = new("Features", "GbaEnemyDamage", "Enemy damage as on GBA",
                "Enemies take the damage of the GBA version: some change with Ether, Bombos, Quake, the hookshot and the magic powder. Takes effect when the game starts.",
                "Enemy damage as on GBA (Ether, Bombos, Quake, hookshot, powder); applied when the game starts", From: "SwordAndItemsInteraction"),
            HurricaneSpin = new("Features", "HurricaneSpin", "Hurricane Spin",
                "As on GBA, once you have the Bug-Catching Net: hold the sword charge longer and the spin attack becomes a Hurricane Spin. Press B while spinning to spin again and move with the D-pad; each spin costs magic.",
                "Hurricane Spin as on GBA, once you have the Bug-Catching Net: hold the charge longer, press B while spinning to spin again (costs magic)", From: "SwordAndItemsInteraction"),
            FsaItems = new("Features", "FsaItems", "Items as in FSA",
                "Hold the button, as in Four Swords Adventures: the boomerang waits in mid-air, the bow charges a faster arrow, the rods keep a stream going (magic), the charged hammer hits twice as hard with a shock wave. Bomb fuses spark and smoke.",
                "Items as in Four Swords Adventures: holding the button the boomerang waits in mid-air, the bow charges a faster arrow, the Fire and Ice Rods keep a stream coming, the charged hammer hits twice as hard; the hammer blow sends out a shock wave, bomb fuses spark and smoke"),
            ItemsRefill = new("Features", "ItemsRefillResources", "Items refill resources",
                "Getting a magic item refills the magic meter, the Master Sword also the hearts; the Bow comes with 10 arrows.",
                "Getting a magic item refills the magic meter, the Master Sword also the hearts; the Bow comes with 10 arrows (as on GBA)", false),
            GoldPotion = new("Features", "GoldPotion", "Gold Medicine",
                "As in Ancient Stone Tablets, a fourth cauldron in the Magic Shop, 50 rupees, one medicine per day (resets at midnight). Refills life and magic, and for 10 minutes the Spin Attack recharges in half the time.",
                "Gold Medicine from BS Zelda: a fourth cauldron in the Magic Shop (50 rupees, one per day, resets at midnight); refills life and magic, and for 10 minutes the Spin Attack recharges in half the time", false),
            IcePalaceGba = new("Features", "IcePalaceGba", "Ice Palace as on GBA",
                "Changes the Ice Palace puzzle to match the GBA version.",
                "Ice Palace as on GBA: the block puzzle of the Ice Palace (rooms 0x9E and 0xBE) matches the GBA version", false),
            BurnFreeze = new("Features", "BurnAndFreezeInteraction", "Burn and freeze interaction",
                "The world physically reacts to fire and ice: the lamp, the rods, the bombs and the medallions burn or freeze bushes, grass and water; a bomb sets off the bombs near it. In the rain fire doesn't catch and bombs fizzle out.",
                "The world physically reacts to fire and ice: lamp, rods, bombs and medallions burn or freeze bushes, grass and water; no fire in the rain", false),
            StuckArrows = new("Features", "StuckArrows", "Arrows stuck in walls",
                "The arrows of Link and of the enemies stay stuck in walls instead of vanishing.",
                "Arrows of Link and of the enemies stuck in walls stay there instead of vanishing", From: "BurnAndFreezeInteraction"),
            EnchantedRocks = new("Features", "EnchantedRocks", "Enchanted rocks",
                "As on GBA, when Link enters an area, sometimes one small rock sparkles. Hit it with the sword for a few seconds: it drops rupees and then bombs.",
                "Enchanted rocks of the GBA version: a sparkling rock drops rupees and bombs when hit with the sword", false),
            LakeClearing = new("Features", "LakeClearing", "Map like A Link Between Worlds",
                "The map now has the shortcuts of Zelda: A Link Between Worlds.",
                "Map like A Link Between Worlds: the map has the shortcuts of Zelda: A Link Between Worlds", false),
            DarkWorldShopsGba = new("Features", "DarkWorldShopsGba", "Dark World shops as on GBA",
                "As on GBA, the ruined house of the Village of Outcasts is a shop that sells a Bee, a fairy and the Golden Bee. The shopkeeper sells the Golden Bee only after seeing one in Link's bottle. The shop of the Red Shield sells the Fighter's Shield in place of the Bee.",
                "Dark World shops as on GBA: the shop in the ruined house of the Village of Outcasts, the Fighter's Shield in the shop of the Red Shield", false),
            FourSwordsPalace = new("Features", "FourSwordsPalace", "Palace of the Four Sword",
                "The extra dungeon of the GBA version, with its doorway on the Pyramid. Inside it Sword and items as on GBA and Game changing bug fixes are always on, as needed to complete it; outside they are as you chose them.",
                "Palace of the Four Sword, the extra dungeon of the GBA version; inside it SwordAndItemsInteraction and GameChangingBugFixes are always on", false),
            HeroMode = new("Features", "HeroMode", "Hero Mode",
                "In Hero Mode, enemies and traps hit twice as hard and no heart will come to your rescue. Only a true hero will reach the end!",
                "Hero Mode: no heart refills from enemies, bushes, pots, rocks and rooms; enemies and moving traps hit twice as hard, falls as usual", false),
            AchievementsOn = new("Features", "Achievements", "Turn on achievements",
                "The game unlocks achievements while you play and shows them here. Off by default. Once on, those already in your saves are unlocked without a notification.",
                "Achievements (off by default): unlocked while playing, kept in saves/achievements.ini", false),
            MoreBombs = new("Features", "MoreActiveBombs", "More active bombs",
                "Can have 5 active bombs instead of 2.", "5 active bombs instead of 2", false),
            LargerWallet = new("Features", "CarryMoreRupees", "Larger wallet",
                "Can carry 9999 rupees.", "Carry up to 9999 rupees", false),
            BirdPoint9 = new("Features", "BirdTravelPoint9", "Bird travel point 9",
                "Adds the ninth bird travel point of the GBA version, on the eastern summit of Death Mountain. It appears once Turtle Rock is open.",
                "Ninth bird travel point on the eastern summit of Death Mountain", false),
            NoLowHealthBeep = new("Features", "DisableLowHealthBeep", "Disable low heart beep",
                "Disables the beeping when you are low health.", "No beep at low health", false),
            SaveHearts = new("Features", "SaveHeartsAndMagic", "Save hearts and magic state",
                "Save and quit remembers the hearts and magic you have instead of giving back the starting ones; on the file select, hearts that aren't full are shown.",
                "Save and quit remembers the current hearts and magic; unsaved hearts are black on the file select"),
            TriforceTitle = new("Graphics", "TriforceTitle", "Title \"Triforce of the Gods\"",
                "The title screen shows \"Triforce of the Gods\" instead of \"A Link to the Past\", like the Japanese title. The title is in the language of the dialogue: \"La Triforza delle Dee\", \"Trifuerza de los Dioses\", \"La Triforce des Dieux\", \"Triforce der Götter\".",
                "Title subtitle \"Triforce of the Gods\" (in the language of the dialogue) instead of \"A Link to the Past\""),
            SkipIntro = new("Features", "SkipIntroOnKeypress", "Skip intro with a key",
                "You can skip the intro as in the EUR version.", "Skip the intro with a key", false),
            MaxInYellow = new("Features", "ShowMaxItemsInYellow", "Indicate max resources",
                "Values will appear as yellow/orange when you have max resources (rupees, arrows, bombs).",
                "Show maxed rupees, arrows and bombs in yellow", false),
            MiscFixes = new("Features", "MiscBugFixes", "Miscellaneous minor fixes",
                "Small bugs of the original game fixed, without changing how it plays.", "Small bugs of the original game fixed", false),
            GameFixes = new("Features", "GameChangingBugFixes", "Game changing bug fixes",
                "Bugs of the original game fixed that change how it plays. Always on inside the Palace of the Four Sword.",
                "Bug fixes that change how the game plays (always on inside the Palace of the Four Sword)", false),
            GbaFixes = new("Features", "GbaMinorFixes", "Various GBA fixes",
                "The small fixes and differences of the GBA version.",
                "The small fixes and differences of the GBA version", false),
            BlondLink = new("Graphics", "BlondLink", "Blond Link",
                "Link with blond hair, as in the official artwork. Custom Link sprites can't be used while it is on.",
                "Blond Link as in the official artwork (custom Link sprites are turned off)", From: "OfficialArtwork");

        // Trucchi (sezione [Cheats]): tutti spenti in partenza, non toccati da
        // "Attiva/Disattiva tutto". Quelli con un tasto funzionano solo se accesi.
        private static readonly BoolOption
            CheatNoClip = new("Cheats", "NoClip", "Walk through walls (No Clip)",
                "The key makes Link walk through walls; press it again to stop.",
                "NoClip: walk through walls (key CheatWalkThroughWalls)", false),
            CheatKill = new("Cheats", "KillLink", "Instant death (Kill Link)",
                "The key kills Link at once, even with infinite life.",
                "KillLink: kill Link at once (key CheatKillLink)", false),
            CheatRefill = new("Cheats", "Refill", "Fill hearts and magic",
                "The key fills hearts and magic to the maximum. Holding Shift with it also gives bombs, arrows and rupees.",
                "Refill: fill hearts and magic (key CheatLife; CheatEquipment also bombs, arrows and rupees)", false),
            CheatKey = new("Cheats", "GiveKey", "Give one key",
                "The key gives a small key if you have none.",
                "GiveKey: one small key when you have none (key CheatKeys)", false),
            CheatOneHit = new("Cheats", "OneHitKill", "Instant kill (any enemy in one hit)",
                "Any hit that hurts an enemy kills it at once. Enemies that a weapon can't hurt stay unhurt.",
                "OneHitKill: any hit that does damage kills the enemy", false),
            CheatLife = new("Cheats", "InfiniteLife", "Infinite life",
                "Hearts don't go down when Link is hit or falls into a pit.",
                "InfiniteLife: hearts never go down", false),
            CheatMagic = new("Cheats", "InfiniteMagic", "Infinite magic",
                "Magic doesn't go down when used.",
                "InfiniteMagic: magic never goes down", false),
            CheatRupees = new("Cheats", "InfiniteRupees", "Infinite rupees",
                "Rupees don't go down when spent.",
                "InfiniteRupees: rupees never go down", false),
            CheatBombs = new("Cheats", "InfiniteBombs", "Infinite bombs",
                "Bombs don't go down when used.",
                "InfiniteBombs: bombs never go down", false),
            CheatArrows = new("Cheats", "InfiniteArrows", "Infinite arrows",
                "Arrows don't go down when shot.",
                "InfiniteArrows: arrows never go down", false);

        private static readonly BoolOption[] kEffects =
        {
            new("Graphics", "FxHeatAndFlames", "Heat and flames effect",
                "The heat makes the air shimmer and sparks rise from torches, braziers, fire and lava.",
                "Heat and flames: embers from torches, braziers, fire and lava, air shimmering above lava"),
            new("Graphics", "FxWindowRays", "Sun rays from windows",
                "Light shafts with floating dust in rooms with windows.",
                "Sun rays and dust from windows"),
            new("Graphics", "FxItemGlow", "Glow on received items",
                "Light rays behind the newly found item when Link holds it up.",
                "Ray glow when Link holds up an item"),
            new("Graphics", "FxRain", "Improved rain and lightning",
                "Denser rain with splashes; soft flashes instead of the quick flickers, at the same times (as on GBA with Fewer flashes (GBA)).",
                "Denser rain, splashes and soft lightning"),
            new("Graphics", "FxForestFog", "Improved fog",
                "The fog of the Lost Woods (before the Master Sword) and of the Skull Woods becomes soft drifting veils with depth, in the original shades: thicker in some places, thinner around Link.",
                "Lost Woods (before the Master Sword) and Skull Woods fog: layered, drifting fog with parallax, thicker in some places, thinner around Link"),
            new("Graphics", "FxWater", "Realistic water and waterfalls",
                "Water as in Four Swords Adventures: depth, foam along the shores and around rocks, moving surface; flowing waterfalls with mist.",
                "Water with depth, foam and moving surface; flowing waterfalls with mist"),
            new("Graphics", "FxWhirlpoolGlow", "Tell whirlpools from Zoras",
                "Teleport whirlpools give off magic sparkles.",
                "Teleport whirlpools give off magic sparkles (so they don't look like Zoras)"),
            new("Graphics", "FxMenuBlur", "Blur behind menus and dialogues",
                "The game is blurred and darkened behind the inventory and menus, and blurred inside dialogue boxes.",
                "Blurred, darker game behind the inventory and menus; blurred inside dialogue boxes"),
            new("Graphics", "FxSpriteShadows", "Shadows of characters and enemies",
                "Soft shadows under Link and enemies walking on the ground.",
                "Soft shadows under Link and walking enemies"),
            new("Graphics", "OfficialArtwork", "Official artwork look",
                "Colors closer to the official artwork: Agahnim in red with blue skin, King of Hyrule in red in the ending; the palaces' floor medallion shows the six-pointed star of the Japanese version.",
                "Red Agahnim, King of Hyrule in red, Japanese star on the palaces' floor medallion"),
            BlondLink,
        };

        // Lingue disponibili: testo nell'elenco, sigla per zelda3.ini, nome della ROM
        private static readonly (string text, string abbreviated, string full)[] kLanguages =
        {
            ("Dutch", "nl", "Dutch"),
            ("English (EU)", "en", "European"),
            ("English (Redux)", "redux", "Redux"),
            ("English (US)", "us", "English"),
            ("French (CA)", "fr-c", "French-Canadian"),
            ("French (EU)", "fr", "French"),
            ("German", "de", "German"),
            ("Italian", "it", "Italian"),
            ("Polish", "pl", "Polish"),
            ("Portuguese", "pt", "Portuguese"),
            ("Spanish", "es", "Spanish"),
            ("Swedish", "sv", "Swedish"),
        };

        private static readonly string[] kFrequencies = { "48000", "44100", "32000", "22050", "11025" };
        private static readonly string[] kSamples = { "512", "1024", "2048", "4096" };
        private static readonly string[] kMsuVersions = { "true", "deluxe", "opuz", "deluxe-opuz" };

        // Shader "Four Swords" incluso nel progetto (percorso relativo alla cartella zelda3)
        public const string FourSwordsShader = "shaders/foursword/foursword.glslp";

        public static bool IsFourSwordsShader(string? path) =>
            path != null && path.Trim().Replace('\\', '/').EndsWith(FourSwordsShader, StringComparison.OrdinalIgnoreCase);

        public SettingsRequest Request { get; private set; }

        // Pagine: voce nel menu, titolo, sottotitolo, due colonne di riquadri
        // (e, se c'e', un riquadro largo quanto la pagina sopra le colonne)
        private class Page
        {
            public string Title = "", Subtitle = "";
            public NavItem Nav = null!;
            public Panel Panel = null!;
            public Card? Wide;
            public readonly List<Card>[] Columns = { new(), new() };
        }

        private readonly List<Page> pages = new();
        private Page current = null!;
        private readonly Panel sidebar = new() { Dock = DockStyle.Left, Width = 196, BackColor = Theme.Side };
        private readonly Panel main = new() { Dock = DockStyle.Fill, BackColor = Theme.Back };
        private readonly Panel host = new() { Dock = DockStyle.Fill, BackColor = Theme.Back };
        private readonly Label title = new() { AutoSize = true, Font = Theme.Title, ForeColor = Color.White, Location = new Point(22, 14) };
        private readonly Label subtitle = new() { AutoSize = true, Font = Theme.Body, ForeColor = Theme.Muted, Location = new Point(24, 46) };
        private readonly DescBox desc = new() { Dock = DockStyle.Bottom };
        private Panel descHost = null!;
        private readonly Label note = new() { AutoSize = false, Font = Theme.Small, ForeColor = Theme.Muted, TextAlign = ContentAlignment.MiddleLeft, Text = "You can also change these in game (Esc)" };
        private readonly SlimProgress progressMSU = new() { Visible = false };
        private readonly FlatButton buttonAll = new() { Text = "Enable all", Width = 124 };
        private readonly FlatButton buttonNone = new() { Text = "Disable all", Width = 124 };
        private readonly FlatButton buttonCancel = new() { Text = "Cancel", Width = 104 };
        private readonly FlatButton buttonSave = new() { Text = "Save", Width = 112, Style = FlatButton.Kind.Primary };

        private readonly Dictionary<BoolOption, ToggleSwitch> options = new();

        // Ricerca: la lente in alto a destra apre il campo; i risultati sono le
        // righe vere delle pagine, spostate qui finche' la ricerca e' aperta
        private readonly SearchButton searchButton = new();
        private readonly InputBox searchInput = new() { Height = 36, Width = 0, Visible = false, Reveal = 0 };
        private readonly Panel searchPanel = new() { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Theme.Back, Visible = false };
        private readonly System.Windows.Forms.Timer searchDelay = new() { Interval = 120 };
        private readonly System.Windows.Forms.Timer searchGrow = new() { Interval = 10 };
        private readonly Stopwatch searchClock = new();
        private float searchFrom;
        private readonly List<(Control row, Card card, int index)> searchMoved = new();
        private readonly List<(Control c, Color back)> searchRecolored = new();
        private bool searchOpen, searchShown;
        private const int kSearchWidth = 300, kSearchMin = 24;
        private readonly List<(DarkComboBox combo, string[] items)> combos = new();
        private readonly KeyBindings keys = new();
        private Panel keysPage = null!, cheatsPage = null!, savePage = null!, achPage = null!;
        private Card[] achCards = null!;
        // cards hidden for now (the groups of achievements while they are off):
        // LayoutPage leaves them out
        private readonly HashSet<Card> hiddenCards = new();
        private FlatButton buttonRestoreSave = null!;
        private Label saveInfo = null!, backupInfo = null!;
        private bool loading = true, dirty, saved, failed, refilling, noTestRumble;

        // Cambio strumenti e tasti L e R per gli strumenti insieme solo con un
        // controller collegato: il cambio passa su LT e RT (come nel gioco),
        // only on a controller that has them (not an SNES-style one)
        private bool padTriggers;
        // or LT and RT have keyboard keys (Controls): the same as a controller
        private bool lr2Keys;
        private bool Lr2 => padTriggers || lr2Keys;
        // una volta sola, poco dopo l'avviso di Windows (WndProc): SDL nota il
        // controller con un attimo di ritardo
        private readonly System.Windows.Forms.Timer padTimer = new() { Interval = 500 };
        // checks left after a device change: a controller (Bluetooth above all)
        // can take a few seconds to be ready
        private int padChecks;
        private const string kSwitchTipNoPad =
            "L and R change the item of the Y button without opening the menu.\n\nWith an SNES-style controller not together with \"L and R buttons for items\"; with LT and RT (or keys for them) both can be on, switching with LT and RT.";
        private const string kSwitchTipPad =
            "L and R change the item of the Y button without opening the menu.\n\nController with LT and RT or keys for them: it can be on together with \"L and R buttons for items\", and then the items are switched with LT and RT.";
        private const string kSwitchTipLR2 =
            "LT and RT change the item of the Y button without opening the menu, while L and R hold items.\n\nOnly with a controller that has LT and RT or keyboard keys for them (Controls).";
        private const string kOnLRTipNoPad =
            "In the item menu, hold L or R and pick an item (modern menu: cursor on it, then L or R).\n\nWith an SNES-style controller not together with \"Switch items with L and R\"; with LT and RT (or keys for them) both can be on.";
        private const string kOnLRTipPad =
            "In the item menu, hold L or R and pick an item (modern menu: cursor on it, then L or R).\n\nWith LT and RT (or keys for them) and \"Switch items\" on, the items are switched with LT and RT.";
        private const string kLimitTipLR2 = "Limit the items you will cycle through with LT and RT to just the first four items.";

        // Controlli delle opzioni con una logica propria
        private ToggleSwitch fourSwords = null!, resume = null!, performance = null!, frameDelay = null!, vsync = null!, ppu = null!, albwMusic = null!,
            extendY = null!, stretch = null!, mode7 = null!, dimFlashes = null!, dimFlashesGba = null!,
            spriteLimit = null!, unchangedSprites = null!, noVisualFixes = null!,
            customLink = null!, customShader = null!, enableAudio = null!, mute = null!, enableMsu = null!, resumeMsu = null!;
        private DarkComboBox comboLinear = null!, comboTextSpeed = null!, comboRumble = null!, comboLanguage = null!, comboLauncherLanguage = null!, comboDisplay = null!,
            comboWindowSize = null!, comboRender = null!, comboAspect = null!, comboFrequency = null!,
            comboSamples = null!, comboChannels = null!, comboMsu = null!;
        private Stepper stepScale = null!, stepVolume = null!, stepMsuVolume = null!;
        private TextBox textWidth = null!, textHeight = null!, textLink = null!, textShader = null!, textMsu = null!;
        private FieldRow rowCustomSize = null!, rowLink = null!, rowShader = null!;
        private LinkPreview linkPreview = null!;
        private readonly List<Control> audioRows = new(), msuRows = new(), soundRows = new();

        public SettingsWindow()
        {
            Text = "Settings";
            Theme.Window(this);
            FormBorderStyle = FormBorderStyle.Sizable;
            MinimizeBox = false;
            StartPosition = FormStartPosition.CenterParent;
            ShowIcon = false;
            ShowInTaskbar = false;
            AutoScaleMode = AutoScaleMode.Dpi;
            // larga quanto basta per la scheda dei tasti
            ClientSize = new Size(1180, 700);
            MinimumSize = new Size(900, 600);
            KeyPreview = true;

            BuildFrame();
            BuildGeneral();
            BuildGraphics();
            BuildInterface();
            BuildGameplay();
            BuildItems();
            BuildAudio();
            BuildControls();
            BuildCheats();
            BuildSave();
            BuildAchievements();
            BuildAdvanced();

            Lang.Apply(this, null);
            RefillCombos();
            UpdateConnectedPad();

            try
            {
                ImportINI();
            }
            catch
            {
                var answer = Lang.Show("INI file is corrupted and preventing the settings menu from loading.\n\nDo you want to restore to default settings?", "Corrupted Settings", MessageBoxButtons.YesNo);
                if (answer == DialogResult.No) failed = true;
                else
                {
                    IniFile.RestoreDefaults(IniFile.UserIni);
                    try { ImportINI(); } catch { failed = true; }
                }
            }
            loading = false;
            // controller collegato o staccato mentre la finestra e' aperta
            padTimer.Tick += (s, e) =>
            {
                UpdateConnectedPad();
                ApplyItemSwitchRule();
                if (--padChecks <= 0) padTimer.Stop();
                else padTimer.Interval = 1500;
            };
            ShowPage(pages[0]);
        }

        protected override void OnLoad(EventArgs e)
        {
            base.OnLoad(e);
            // il fuoco sulla scheda, non sul primo elenco
            ActiveControl = current.Nav;
            if (failed)
            {
                saved = true;
                BeginInvoke(new MethodInvoker(Close));
            }
        }

        //
        // Struttura della finestra
        //

        private void BuildFrame()
        {
            var header = new Panel { Dock = DockStyle.Top, Height = 78, BackColor = Theme.Back };
            header.Controls.Add(title);
            header.Controls.Add(subtitle);
            header.Controls.Add(searchInput);
            header.Controls.Add(searchButton);
            header.Layout += (s, e) => PlaceSearch();

            descHost = new Panel { Dock = DockStyle.Bottom, Height = 88, BackColor = Theme.Back, Padding = new Padding(22, 12, 22, 0) };
            descHost.Controls.Add(desc);

            var footer = new Panel { Dock = DockStyle.Bottom, Height = 64, BackColor = Theme.Back };
            footer.Controls.AddRange(new Control[] { buttonAll, buttonNone, note, progressMSU, buttonCancel, buttonSave });
            footer.Layout += (s, e) =>
            {
                int y = 14;
                buttonAll.Location = new Point(22, y);
                buttonNone.Location = new Point(buttonAll.Right + 10, y);
                buttonSave.Location = new Point(footer.Width - 22 - buttonSave.Width, y);
                buttonCancel.Location = new Point(buttonSave.Left - 10 - buttonCancel.Width, y);
                note.SetBounds(buttonNone.Right + 16, y, Math.Max(0, buttonCancel.Left - buttonNone.Right - 28), 36);
                progressMSU.SetBounds(note.Left, y + 30, note.Width, 6);
            };

            host.Padding = new Padding(22, 0, 22, 0);

            // Ordine di aggiunta: prima chi riempie, poi i bordi
            main.Controls.Add(host);
            main.Controls.Add(descHost);
            main.Controls.Add(footer);
            main.Controls.Add(header);

            var side = new Label { Text = "Settings", AutoSize = true, Font = Theme.Big, ForeColor = Color.White, Location = new Point(18, 20) };
            sidebar.Controls.Add(side);
            sidebar.Paint += (s, e) =>
            {
                using var pen = new Pen(Theme.ButtonBack);
                e.Graphics.DrawLine(pen, sidebar.Width - 1, 0, sidebar.Width - 1, sidebar.Height);
            };
            sidebar.Layout += (s, e) =>
            {
                for (int i = 0; i < pages.Count; i++)
                {
                    var nav = pages[i].Nav;
                    bool last = i == pages.Count - 1;
                    nav.SetBounds(10, last ? sidebar.Height - 12 - nav.Height : 62 + i * 42, sidebar.Width - 21, nav.Height);
                }
            };

            Controls.Add(main);
            Controls.Add(sidebar);

            buttonAll.Click += (s, e) => SetAllHd(true);
            buttonNone.Click += (s, e) => SetAllHd(false);
            Hover(buttonAll, "Enable all", "Only the HD improvements: graphics, effects and gameplay.");
            Hover(buttonNone, "Disable all", "Only the HD improvements: graphics, effects and gameplay.");
            buttonSave.Click += (s, e) => Save();
            buttonCancel.Click += (s, e) => Close();
            CancelButton = buttonCancel;

            host.Resize += (s, e) =>
            {
                if (searchShown) RunSearch();
                else if (current != null) LayoutPage(current);
            };
            BuildSearch();
        }

        //
        // Ricerca delle opzioni
        //

        private void BuildSearch()
        {
            Theme.DarkScrollBars(searchPanel);
            host.Controls.Add(searchPanel);
            searchButton.Click += (s, e) => { if (searchOpen) CloseSearch(); else OpenSearch(); };
            Hover(searchButton, "Search", "Search the options by name: the results appear while you type.");
            // una ricerca per lettera, ma solo quando si smette un attimo di scrivere
            searchInput.Box.TextChanged += (s, e) => { searchDelay.Stop(); searchDelay.Start(); };
            searchDelay.Tick += (s, e) => { searchDelay.Stop(); RunSearch(); };
            // il campo si allarga verso sinistra all'apertura e si richiude alla chiusura
            // (a tempo, non a passi: morbido anche se un'attesa salta un giro)
            searchGrow.Tick += (s, e) =>
            {
                // spunta dalla lente gia' come piccolo rettangolo e sparisce quando
                // torna cosi' piccolo (mai un trattino sottile); parte piano,
                // accelera e frena alla fine
                int target = searchOpen ? kSearchWidth : kSearchMin;
                double t = Math.Min(1.0, searchClock.Elapsed.TotalMilliseconds / (searchOpen ? 240.0 : 160.0));
                double ease = t < 0.5 ? 4 * t * t * t : 1 - Math.Pow(-2 * t + 2, 3) / 2;
                searchInput.Reveal = (float)(searchFrom + (target - searchFrom) * ease);
                if (t >= 1)
                {
                    searchGrow.Stop();
                    if (searchOpen)
                    {
                        // il campo e il cursore solo a riquadro aperto
                        searchInput.Reveal = -1;
                        searchInput.HideText = false;
                        searchInput.Box.Focus();
                    }
                    else
                    {
                        searchInput.Visible = false;
                        searchInput.Accent = false;
                        searchInput.Reveal = 0;
                    }
                }
            };
        }

        private void AnimateSearch()
        {
            float now = searchInput.Visible ? (searchInput.Reveal < 0 ? kSearchWidth : searchInput.Reveal) : 0;
            searchFrom = searchOpen ? Math.Max(now, kSearchMin) : now;
            searchInput.HideText = true;
            if (searchInput.Box.Focused) searchButton.Focus();  // (un campo nascosto non tiene il fuoco)
            searchClock.Restart();
            searchGrow.Start();
        }

        private void PlaceSearch()
        {
            var header = searchButton.Parent;
            if (header == null) return;
            // in alto allineata alle maiuscole del titolo della pagina (non alla sua
            // casella, che ha spazio sopra le lettere), a destra sul bordo dei riquadri
            int right = header.Width - host.Padding.Right - SystemInformation.VerticalScrollBarWidth;
            var font = title.Font;
            var family = font.FontFamily;
            float px = font.SizeInPoints * DeviceDpi / 72f;
            float ascent = px * family.GetCellAscent(font.Style) / family.GetEmHeight(font.Style);
            int y = title.Top + (int)Math.Round(ascent - px * 0.70f);  // Segoe UI: maiuscole alte 0,70 em
            searchButton.Location = new Point(right - searchButton.Width, y);
            searchInput.SetBounds(searchButton.Left - 8 - kSearchWidth, y, kSearchWidth, searchButton.Height);
        }

        private void OpenSearch()
        {
            searchOpen = true;
            searchButton.Open = true;
            searchInput.Accent = true;
            searchInput.Visible = true;
            AnimateSearch();
            if (searchInput.Box.Text.Length > 0) RunSearch();
        }

        private void CloseSearch()
        {
            searchOpen = false;
            searchButton.Open = false;
            searchInput.Box.Text = "";
            AnimateSearch();
            ShowPage(current);
        }

        // Minuscole e senza accenti: "modalita" trova anche "Modalità"
        private static string SearchKey(string text)
        {
            var d = text.Normalize(System.Text.NormalizationForm.FormD);
            var sb = new System.Text.StringBuilder(d.Length);
            foreach (char ch in d)
                if (System.Globalization.CharUnicodeInfo.GetUnicodeCategory(ch) != System.Globalization.UnicodeCategory.NonSpacingMark)
                    sb.Append(ch);
            return sb.ToString().ToLowerInvariant();
        }

        private static string RowText(Control row) => row switch
        {
            ToggleSwitch t => t.Text,
            FieldRow f => f.Label.Text,
            _ => "",
        };

        // Le righe che contengono il testo (o tutte quelle di un riquadro col
        // nome cercato), raggruppate sotto il titolo del loro riquadro; in due
        // colonne: prima la sinistra dall'alto, finito lo spazio la destra
        private void RunSearch()
        {
            if (!searchOpen) return;
            // parole separate: ognuna deve esserci, anche a meta' ("swo" trova Sword)
            var words = SearchKey(searchInput.Box.Text).Split(' ', StringSplitOptions.RemoveEmptyEntries);
            if (words.Length == 0)
            {
                if (searchShown) ShowPage(current);
                return;
            }
            // le righe della ricerca precedente tornano nei loro riquadri prima
            // di cercare: altrimenti, scrivendo una lettera in piu', non si
            // ritroverebbero piu'
            if (searchShown) RestoreRows();
            var groups = new List<(Card card, List<(Control row, int index)> rows)>();
            foreach (var p in pages)
                foreach (var column in p.Columns)
                    foreach (var card in column)
                    {
                        // gli indici prima di spostare qualcosa: servono per rimetterle a posto
                        var all = card.Controls.Cast<Control>().ToList();
                        var cardKey = SearchKey(card.Text);
                        var rows = new List<(Control, int)>();
                        for (int i = 0; i < all.Count; i++)
                            if (RowText(all[i]).Length > 0 && words.All((cardKey + " " + SearchKey(RowText(all[i]))).Contains))
                                rows.Add((all[i], i));
                        if (rows.Count > 0) groups.Add((card, rows));
                    }

            searchPanel.SuspendLayout();
            foreach (var q2 in pages) { q2.Nav.Selected = false; q2.Panel.Visible = false; }
            searchPanel.Visible = true;
            searchShown = true;
            searchPanel.AutoScrollPosition = new Point(0, 0);
            const int gap = 14;
            int width = searchPanel.ClientSize.Width - SystemInformation.VerticalScrollBarWidth;
            int colW = (width - gap) / 2, height = searchPanel.ClientSize.Height;
            int col = 0, y = 0, count = 0;
            void Header(string text)
            {
                var h = new SearchHeader { Text = text };
                searchPanel.Controls.Add(h);
                h.SetBounds(col * (colW + gap) + 12, y, colW - 24, h.Height);
                y += h.Height;
            }
            foreach (var (card, rows) in groups)
            {
                // il titolo non resta da solo in fondo alla colonna
                if (col == 0 && y > 0 && y + 30 + rows[0].row.Height > height) { col = 1; y = 0; }
                Header(card.Text);
                foreach (var (row, index) in rows)
                {
                    if (col == 0 && y + row.Height > height)
                    {
                        col = 1; y = 0;
                        Header(card.Text);  // la continuazione ha di nuovo il suo titolo
                    }
                    searchMoved.Add((row, card, index));
                    Recolor(row);
                    searchPanel.Controls.Add(row);
                    row.SetBounds(col * (colW + gap) + 12, y, colW - 24, row.Height);
                    y += row.Height;
                    count++;
                }
                y += gap;
            }
            searchPanel.ResumeLayout();
            title.Text = Lang.T("Search");
            subtitle.Text = count == 0 ? Lang.T("No options found")
                : count + " " + Lang.T(count == 1 ? "option found" : "options found");
            desc.Show("", "Move the mouse over an option to read what it does.");
        }

        // Senza riquadro le righe stanno sul fondo della pagina
        private void Recolor(Control c)
        {
            if (c.BackColor == Theme.CardBack)
            {
                searchRecolored.Add((c, c.BackColor));
                c.BackColor = Theme.Back;
            }
            foreach (Control child in c.Controls) Recolor(child);
        }

        // Ogni riga torna nel suo riquadro, nella sua posizione
        private void RestoreRows()
        {
            foreach (var (row, card, index) in searchMoved.OrderBy(m => m.index))
            {
                card.Controls.Add(row);
                card.Controls.SetChildIndex(row, index);
            }
            foreach (var (c, back) in searchRecolored) c.BackColor = back;
            foreach (var h in searchPanel.Controls.OfType<SearchHeader>().ToList()) h.Dispose();
            foreach (var card in searchMoved.Select(m => m.card).Distinct()) card.PerformLayout();
            searchMoved.Clear();
            searchRecolored.Clear();
        }

        private void HideSearchResults()
        {
            if (!searchShown) return;
            RestoreRows();
            searchPanel.Visible = false;
            searchShown = false;
        }

        private Page AddPage(string nav, string subtitle)
        {
            var p = new Page { Title = nav, Subtitle = subtitle };
            p.Panel = new Panel { Dock = DockStyle.Fill, AutoScroll = true, BackColor = Theme.Back, Visible = false };
            Theme.DarkScrollBars(p.Panel);
            p.Nav = new NavItem { Text = nav };
            p.Nav.Click += (s, e) => ShowPage(p);
            host.Controls.Add(p.Panel);
            sidebar.Controls.Add(p.Nav);
            pages.Add(p);
            return p;
        }

        private void ShowPage(Page p)
        {
            HideSearchResults();
            // scegliendo una pagina la ricerca si chiude
            if (searchOpen && p != current)
            {
                searchOpen = false;
                searchButton.Open = false;
                searchInput.Box.Text = "";
                AnimateSearch();
            }
            current = p;
            foreach (var q in pages)
            {
                q.Nav.Selected = q == p;
                q.Panel.Visible = q == p;
            }
            keys.Cancel();
            if (p.Panel == keysPage || p.Panel == cheatsPage)
            {
                // legge il controller e zelda3.ini solo se si apre la scheda
                bool was = loading;
                loading = true;
                keys.EnsureLoaded();
                loading = was;
            }
            if (p.Panel == savePage) UpdateSaveInfo();
            title.Text = Lang.T(p.Title);
            subtitle.Text = Lang.T(p.Subtitle);
            desc.Show("", p.Panel == keysPage ? "Click a box and press the key or button to assign. Hover over an item for details."
                : "Move the mouse over an option to read what it does.");
            if (p.Panel == achPage) FillAchievements(p);
            LayoutPage(p);
        }

        // Two columns of cards, each always half of the page (also in a
        // larger window); the page scrolls when needed. The room of the
        // scroll bar is always kept, so the columns have the same width on
        // every page, with or without the bar
        private void LayoutPage(Page p)
        {
            const int gap = 14;
            var pos = p.Panel.AutoScrollPosition;
            int width = p.Panel.Width - SystemInformation.VerticalScrollBarWidth;
            int colW = (width - gap) / 2;
            int top = 0;
            if (p.Wide != null)
            {
                // il controller disegnato ha bisogno di spazio: sotto una certa larghezza la pagina scorre
                p.Wide.SetBounds(pos.X, pos.Y, Math.Max(width, 860), p.Wide.ContentHeight);
                top = p.Wide.Height + gap;
            }
            for (int c = 0; c < 2; c++)
            {
                int y = top;
                foreach (var card in p.Columns[c])
                {
                    if (hiddenCards.Contains(card)) continue;
                    card.SetBounds(c * (colW + gap) + pos.X, y + pos.Y, colW, card.ContentHeight);
                    y += card.Height + gap;
                }
            }
            // every card is as tall as its options: a short card stays short
            // (the columns are balanced by how the cards are placed)
        }

        private Card AddCard(Page p, int column, string text)
        {
            var c = new Card { Text = text };
            p.Panel.Controls.Add(c);
            p.Columns[column].Add(c);
            return c;
        }

        // La descrizione in fondo segue il mouse e lo stato attivo
        private void Hover(Control c, string text, string tip)
        {
            void Show(object? s, EventArgs e) => desc.Show(text, tip);
            c.MouseEnter += Show;
            c.GotFocus += Show;
            foreach (Control child in c.Controls) Hover(child, text, tip);
        }

        private ToggleSwitch Toggle(Card card, string text, string tip)
        {
            var t = new ToggleSwitch { Text = text, BackColor = Theme.CardBack };
            t.CheckedChanged += Changed;
            Hover(t, text, tip);
            card.Controls.Add(t);
            return t;
        }

        private ToggleSwitch Toggle(Card card, BoolOption o)
        {
            var t = Toggle(card, o.Text, o.Tip);
            options[o] = t;
            return t;
        }

        private FieldRow Field(Card card, string text, Control editor, string tip, bool stretch = false)
        {
            var row = new FieldRow(text, editor) { Stretch = stretch };
            Hover(row, text, tip);
            card.Controls.Add(row);
            return row;
        }

        private DarkComboBox Combo(Card card, string text, string[] items, string tip, int width = 230)
        {
            var c = new DarkComboBox { Width = width };
            combos.Add((c, items));
            c.SelectedIndexChanged += Changed;
            Field(card, text, c, tip);
            return c;
        }

        private Stepper Step(Card card, string text, int min, int max, int step, string tip)
        {
            var s = new Stepper { Minimum = min, Maximum = max, Step = step, BackColor = Theme.CardBack };
            s.ValueChanged += Changed;
            Field(card, text, s, tip);
            return s;
        }

        // Percorso di un file o di una cartella con il pulsante per sceglierlo
        private FieldRow PathField(Card card, string text, out TextBox box, string tip, Action<TextBox> browse)
        {
            var panel = new Panel { Height = 28, BackColor = Theme.CardBack };
            var input = new InputBox();
            var b = input.Box;
            var button = new FlatButton { Text = "...", Width = 34, Height = 28, Radius = 7, Font = Theme.Body };
            panel.Controls.Add(input);
            panel.Controls.Add(button);
            panel.Layout += (s, e) =>
            {
                button.Location = new Point(panel.Width - button.Width, 0);
                input.SetBounds(0, 0, Math.Max(10, button.Left - 6), panel.Height);
            };
            var box_ = b;
            button.Click += (s, e) => browse(box_);
            b.TextChanged += Changed;
            box = b;
            return Field(card, text, panel, tip, stretch: true);
        }

        private void Link(Card card, string text, string tip, params (string text, string url)[] links)
        {
            var panel = new Panel { Height = 30, BackColor = Theme.CardBack };
            int x = 8;
            var label = new Label { Text = text, AutoSize = true, ForeColor = Theme.Muted, Location = new Point(x, 7) };
            if (text.Length > 0) panel.Controls.Add(label);
            foreach (var (t, url) in links)
            {
                var l = new LinkLabel { Text = t, AutoSize = true, LinkColor = Theme.AccentLight, ActiveLinkColor = Color.White, VisitedLinkColor = Theme.AccentLight };
                l.LinkClicked += (s, e) => Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
                panel.Controls.Add(l);
            }
            // le posizioni dipendono dalla lingua
            panel.Layout += (s, e) =>
            {
                int px = 8;
                foreach (Control c in panel.Controls)
                {
                    c.Location = new Point(px, 7);
                    px += c.PreferredSize.Width + 8;
                }
            };
            Hover(panel, "", tip);
            card.Controls.Add(panel);
        }

        private void Changed(object? sender, EventArgs e)
        {
            if (!loading) dirty = true;
        }

        //
        // Pagine
        //

        private void BuildGeneral()
        {
            var p = AddPage("General", "Window, rendering, performance and language");

            var window = AddCard(p, 0, "Window");
            comboDisplay = Combo(window, "Display mode", new[] { "Windowed", "Borderless Fullscreen", "Fullscreen" },
                "Windowed: the game plays within a window at your aspect ratio and window scaling. Borderless: fullscreen without changing the screen mode. Fullscreen: exclusive fullscreen mode.");
            comboWindowSize = Combo(window, "Window size", new[] { "Auto", "Custom" },
                "Auto resizes the window to match the selected aspect ratio; Custom uses the width and height below.");
            var size = new Panel { Width = 200, Height = 28, BackColor = Theme.CardBack };
            var inputWidth = new InputBox { Width = 84, Location = new Point(0, 0) };
            var x = new FlatLabel { Text = "×", AutoSize = false, Width = 32, Height = 28, Location = new Point(84, 0), TextAlign = ContentAlignment.MiddleCenter, ForeColor = Theme.Muted };
            var inputHeight = new InputBox { Width = 84, Location = new Point(116, 0) };
            textWidth = inputWidth.Box;
            textHeight = inputHeight.Box;
            textWidth.TextAlign = textHeight.TextAlign = HorizontalAlignment.Right;
            size.Controls.AddRange(new Control[] { inputWidth, x, inputHeight });
            textWidth.TextChanged += Changed;
            textHeight.TextChanged += Changed;
            rowCustomSize = Field(window, "Width × height", size, "Window size in pixels when Window size is Custom.");
            stepScale = Step(window, "Window scaling", 1, 10, 1, "Size of the game window when not fullscreen: 1 = 100%, 2 = 200%, 3 = 300%...");
            comboWindowSize.SelectedIndexChanged += (s, e) => rowCustomSize.Enabled = comboWindowSize.SelectedIndex == 1;

            var perf = AddCard(p, 1, "Performance");
            comboRender = Combo(perf, "Render method", new[] { "SDL (Default)", "SDL-Software", "OpenGL" },
                "Rendering software used. SDL-software rendering may give better performance on Raspberry Pi. Shaders need OpenGL: choosing SDL turns them off.");
            comboRender.SelectedIndexChanged += (s, e) =>
            {
                // gli shader funzionano solo con OpenGL: scegliendo SDL si spengono
                if (!loading && comboRender.SelectedIndex != 2)
                    fourSwords.Checked = customShader.Checked = false;
                ApplySharpTriforceRule();
            };
            ppu = Toggle(perf, "Optimized SNES PPU", "Use an optimized SNES PPU implementation (potentially buggy).");
            ppu.CheckedChanged += (s, e) => ApplyRendererRule();
            frameDelay = Toggle(perf, "Disable frame delay", "Disable the SDL_Delay that happens on each frame (Gives slightly better performance if your display is set to exactly 60Hz).");
            vsync = Toggle(perf, "VSync", "Wait for the screen refresh when drawing, so the picture never tears. Turned off, the game still runs at 60 frames per second.");
            performance = Toggle(perf, "Performance in title", "Show current performance in window title.");

            // the language of the game, then the launcher's own
            var language = AddCard(p, 0, "Language");
            comboLanguage = Combo(language, "Language", kLanguages.Select(l => l.text).ToArray(),
                "Language of the dialogue. Other languages need a ROM of that version.");
            comboLanguage.SelectedIndexChanged += comboLanguage_Select;
            // its names in their own language; shown at once, kept with Save
            comboLauncherLanguage = Combo(language, "Launcher language", Lang.Languages.Select(l => l.name).ToArray(),
                "Language of the launcher's windows. The first time it is the language of Windows.");
            comboLauncherLanguage.SelectedIndexChanged += (s, e) =>
            {
                if (loading || refilling || comboLauncherLanguage.SelectedIndex < 0) return;
                var code = Lang.Languages[comboLauncherLanguage.SelectedIndex].code;
                if (code == Lang.Code) return;
                Lang.Code = code;
                Relocalize();
            };
            // the controller in the keys page has the button colours of the game
            // for that language (also while loading the ini)
            comboLanguage.SelectedIndexChanged += (s, e) =>
                keys.View.UsController = GetLanguage().abbreviated is "us" or "fr-c" or "redux";
        }

        private void BuildGraphics()
        {
            var p = AddPage("Graphics", "Screen, HD look, style and effects");

            var image = AddCard(p, 0, "Screen");
            comboAspect = Combo(image, "Aspect ratio", new[] { "Normal (4:3)", "Laptop / tablet (3:2)", "Widescreen (16:9)", "Steam Deck (16:10)", "Ultrawide (18:9)" },
                "This is the aspect ratio which the game will render. All aspect ratios other than Normal will result in black bars on the left and right in various scenarios.");
            extendY = Toggle(image, "Extend Y", "Displays 240 vertical lines rather than the default 224.");
            stretch = Toggle(image, "Stretch", "Stretches the graphics to take up the entire window/screen regardless of aspect ratio.");
            // 0 sharp, 1 soft, 2 soft + black page, 3 soft + white page (CRT beam)
            comboLinear = Combo(image, "Linear filtering", new[] { "Sharp", "Soft", "Black page", "White page (CRT)" },
                "Sharp: crisp pixels. Soft: linear filter. Black page: less motion blur (OpenGL, 100 Hz or more). White page: tube TV look with scanlines (OpenGL); from 100 Hz also the Blur Busters CRT beam.");

            var hd = AddCard(p, 0, "HD look");
            Toggle(hd, HighRefresh);
            Toggle(hd, Lighting);
            mode7 = Toggle(hd, "Enhanced Mode7", "Display the world map with higher resolution.");
            Toggle(hd, SharpTriforce);

            // colour and look choices, not effects
            var style = AddCard(p, 0, "Style and colors");
            fourSwords = Toggle(style, "Four Swords Adventures shader", "Painted look in the style of Four Swords Adventures (uses OpenGL). The HUD, text and characters stay sharp.");
            fourSwords.CheckedChanged += (s, e) =>
            {
                if (fourSwords.Checked) customShader.Checked = false;
                UpdateShaderState();
            };
            foreach (var o in kEffects.Where(o => o == BlondLink || o.Key == "OfficialArtwork")) Toggle(style, o);
            Toggle(style, TriforceTitle);

            var effects = AddCard(p, 1, "Effects");
            foreach (var o in kEffects.Where(o => o != BlondLink && o.Key != "OfficialArtwork")) Toggle(effects, o);
            Toggle(effects, PitDepth);
            // fewer flashes: next to rain and lightning, which they change (ApplyFlashRainRule)
            dimFlashes = Toggle(effects, "Fewer flashes (VC)", "Fewer flashes during gameplay, like on Virtual Console.");
            dimFlashesGba = Toggle(effects, "Fewer flashes (GBA)", "Fewer flashes like on GBA: no white strobing, the screen darkens gradually instead (Ether, Agahnim); hit enemies shake and turn grey instead of flashing; slower lightning.");
            // VC o GBA, non tutti e due
            dimFlashes.CheckedChanged += (s, e) => { if (dimFlashes.Checked) dimFlashesGba.Checked = false; ApplyFlashRainRule(); };
            dimFlashesGba.CheckedChanged += (s, e) => { if (dimFlashesGba.Checked) dimFlashes.Checked = false; ApplyFlashRainRule(); };
        }

        private void BuildInterface()
        {
            var p = AddPage("Interface", "HUD, maps and dialogue");

            var hud = AddCard(p, 0, "HUD");
            var modernHud = Toggle(hud, ModernHud);
            var gbaHud = Toggle(hud, GbaHud);
            // HUD moderno oppure HUD GBA: accesa una, l'altra si spegne
            modernHud.CheckedChanged += (s, e) => { if (modernHud.Checked) gbaHud.Checked = false; };
            gbaHud.CheckedChanged += (s, e) => { if (gbaHud.Checked) modernHud.Checked = false; };
            Toggle(hud, DungeonNames);
            Toggle(hud, ButtonHints);
            Toggle(hud, MaxInYellow);

            var maps = AddCard(p, 1, "Maps");
            Toggle(maps, ImprovedWorldMap);
            var improvedDungeon = Toggle(maps, ImprovedDungeonMap);
            var modernDungeon = Toggle(maps, ModernDungeonMap);
            // migliorata oppure moderna: accesa una, l'altra si spegne
            improvedDungeon.CheckedChanged += (s, e) => { if (improvedDungeon.Checked) modernDungeon.Checked = false; };
            modernDungeon.CheckedChanged += (s, e) => { if (modernDungeon.Checked) improvedDungeon.Checked = false; };
            Toggle(maps, ProgressiveMap);
            Toggle(maps, LakeClearing);
            Toggle(maps, DarkWorldShopsGba);
            // inside the palace the game keeps Sword and items as on GBA and the
            // game changing bug fixes on by itself (WantedFeatures)
            Toggle(maps, FourSwordsPalace);

            var dialogue = AddCard(p, 0, "Dialogue");
            comboTextSpeed = Combo(dialogue, "Speed", new[] { "Original", "Fast holding A or B", "Instant" },
                "How fast the dialogue text appears.");
            Toggle(dialogue, HdText);
            Toggle(dialogue, ModernText);
            // nitido o moderno, non tutti e due (nel gioco vince il moderno)
            options[HdText].CheckedChanged += (s, e) => { if (options[HdText].Checked) options[ModernText].Checked = false; };
            options[ModernText].CheckedChanged += (s, e) => { if (options[ModernText].Checked) options[HdText].Checked = false; };
        }

        private void BuildGameplay()
        {
            var p = AddPage("Gameplay", "Difficulty, how the world moves, travel, dungeons, saves and fixes");

            var difficulty = AddCard(p, 0, "Difficulty");
            Toggle(difficulty, HeroMode);

            var world = AddCard(p, 0, "World and transitions");
            Toggle(world, FastTransitions);
            Toggle(world, ContinuousWorld);
            Toggle(world, SoftIris);

            var travel = AddCard(p, 0, "Movement and travel");
            Toggle(travel, TurnWhileDashing);
            Toggle(travel, MirrorToDarkworld);
            Toggle(travel, BirdPoint9);

            var dungeons = AddCard(p, 0, "Dungeons");
            Toggle(dungeons, IcePalaceGba);

            var saves = AddCard(p, 1, "Saves and start");
            resume = Toggle(saves, "Resume where you left off", "Saves the game state when you quit and reloads it at the next start.");
            Toggle(saves, SkipIntro);
            Toggle(saves, SaveHearts);

            var fixes = AddCard(p, 1, "Bug fixes");
            Toggle(fixes, MiscFixes);
            Toggle(fixes, GameFixes);
            Toggle(fixes, GbaFixes);
            Link(fixes, "", "What the fixes change, on the Zelda3 HD wiki.",
                ("List on the wiki", "https://github.com/ghost19880/zelda3/wiki/Bug-fixes"));
        }

        private void BuildItems()
        {
            var p = AddPage("Items", "Items, weapons and how they act on the world");

            var selection = AddCard(p, 0, "Item selection");
            var onX = Toggle(selection, ItemOnX);
            var quick = Toggle(selection, ItemSwitch);
            var onLR = Toggle(selection, ItemOnLR);
            var limit = Toggle(selection, ItemSwitchLimit);
            Toggle(selection, ModernItems);
            Toggle(selection, ExtendedInventory);
            options[ModernItems].CheckedChanged += (s, e) => ApplyModernItemsRule();
            onX.CheckedChanged += (s, e) => ApplyItemSwitchRule();
            // cambio oggetti con L e R oppure tasti L e R per gli oggetti: accesa
            // una, l'altra si spegne; con un controller collegato tutte e due
            // (il cambio passa su LT e RT)
            quick.CheckedChanged += (s, e) => { if (quick.Checked && !Lr2 && !loading) onLR.Checked = false; ApplyItemSwitchRule(); };
            onLR.CheckedChanged += (s, e) => { if (onLR.Checked && !Lr2 && !loading) quick.Checked = false; ApplyItemSwitchRule(); };
            // descrizione secondo il controller e l'altra opzione
            HoverDynamic(quick, () => onLR.Checked && Lr2 ? ("Switch items with LT and RT", kSwitchTipLR2)
                : ("Switch items with L and R", Lr2 ? kSwitchTipPad : kSwitchTipNoPad));
            HoverDynamic(onLR, () => ("L and R buttons for items", Lr2 ? kOnLRTipPad : kOnLRTipNoPad));
            HoverDynamic(limit, () => onLR.Checked ? ("Limit LT/RT switch to first 4 items", kLimitTipLR2)
                : ("Limit L/R switch to first 4 items", ItemSwitchLimit.Tip));
            comboAspect.SelectedIndexChanged += (s, e) => ApplyAspectRule();

            var world = AddCard(p, 0, "World interaction");
            Toggle(world, SwordInteraction);
            Toggle(world, FsaItems);
            Toggle(world, BurnFreeze);
            Toggle(world, StuckArrows);
            Toggle(world, EnchantedRocks);

            var items = AddCard(p, 1, "Items and combat");
            Toggle(items, ItemsRefill);
            Toggle(items, GoldPotion);
            Toggle(items, GbaDamage);
            Toggle(items, HurricaneSpin);
            Toggle(items, MoreBombs);
            Toggle(items, LargerWallet);
        }

        private void BuildAudio()
        {
            var p = AddPage("Audio", "Sound output and MSU music");

            var output = AddCard(p, 0, "Output");
            mute = Toggle(output, "Mute", "Silences the game: music and sounds go on unheard, so they come back at the right point. The other audio options are disabled. It can also be changed in the game (Esc).");
            mute.CheckedChanged += (s, e) => UpdateAudioState();
            enableAudio = Toggle(output, "Enable audio", "Enable audio output by the game.");
            stepVolume = Step(output, "Volume", 0, 100, 5, "Volume of all the sound of the game, the MSU music included (0-100). The volume keys change it too while playing.");
            stepVolume.TypeStep = 1;  // a mano qualsiasi valore: il gioco legge un numero intero
            comboFrequency = Combo(output, "Frequency", kFrequencies, "DSP frequency in samples per second.");
            comboSamples = Combo(output, "Buffer", kSamples, "Audio buffer size in samples.");
            comboChannels = Combo(output, "Channels", new[] { "Mono", "Stereo" },
                "Mono: uniform audio output across all speakers. Stereo: outputs audio to the left or right speakers based where the sound is generated on screen.");
            foreach (Control c in output.Controls) if (c != enableAudio && c != mute) audioRows.Add(c);
            enableAudio.CheckedChanged += (s, e) => UpdateAudioState();

            var sounds = AddCard(p, 0, "Music and sounds");
            albwMusic = Toggle(sounds, AlbwMusic);
            soundRows.Add(albwMusic);
            soundRows.Add(Toggle(sounds, NoLowHealthBeep));

            var msu = AddCard(p, 1, "MSU music");
            enableMsu = Toggle(msu, "Enable MSU", "Enable MSU support for audio.\n\nSupports MSU or MSU Deluxe in PCM or OPUZ format.");
            comboMsu = Combo(msu, "MSU version", new[] { "MSU", "MSU Deluxe", "OPUZ", "OPUZ Deluxe" }, "Select the version of MSU you wish to use.");
            PathField(msu, "Folder", out textMsu, "Directory where MSU files are located.", BrowseMsu);
            stepMsuVolume = Step(msu, "MSU volume", 0, 100, 5, "Volume of the MSU music only (0-100), on top of Volume: the game's music and the sound effects keep Volume. It can also be changed in the game (Esc).");
            stepMsuVolume.TypeStep = 1;  // any value typed by hand: the game reads an integer
            resumeMsu = Toggle(msu, "Resume MSU", "Resume MSU music from the same point in the track when returning to an area.");
            foreach (Control c in msu.Controls) if (c != enableMsu) msuRows.Add(c);
            enableMsu.CheckedChanged += (s, e) => UpdateAudioState();
            comboMsu.SelectedIndexChanged += (s, e) => UpdateAudioState();
            textMsu.TextChanged += (s, e) => UpdateAudioState();
        }

        private void BuildControls()
        {
            var p = AddPage("Controls", "Keyboard and controller buttons");
            keysPage = p.Panel;
            keys.Status = (t, b) => desc.Show(t, b);
            keys.Lr2Changed += () => { lr2Keys = keys.KeyboardLr2; UpdateKeyboardShoulders(); ApplyItemSwitchRule(); };

            var pad = new Card { Text = "Controller" };
            pad.Controls.Add(keys.View);
            p.Panel.Controls.Add(pad);
            p.Wide = pad;
            Hover(keys.View.Input, "Input type", "Select the input type you want to configure. Controller can be chosen when one is connected.");
            Hover(keys.View.AssignAll, "Assign all", "Set each input sequentially (hit ESC to skip to the next input).");
            Hover(keys.View.Defaults, "Default keys", "Puts back the default keys of both keyboard and controller. They are saved with Save.");
            for (int i = 0; i < keys.View.Chips.Length; i++)
                Hover(keys.View.Chips[i], ControllerView.Names[i],
                    "Click the box and press the key, or the controller button if Controller is chosen above. Esc cancels; after 5 seconds the previous one stays.");
            Hover(keys.View.LT, "LT", "The triggers of modern controllers: L and R that never hold items. They change page in the modern item menu, zoom the world map and, when L and R hold items, switch the item of Y.\n\nAt first the triggers on the controller, Y and U on the keyboard; right click takes the key away.");
            Hover(keys.View.RT, "RT", "The triggers of modern controllers: L and R that never hold items. They change page in the modern item menu, zoom the world map and, when L and R hold items, switch the item of Y.\n\nAt first the triggers on the controller, Y and U on the keyboard; right click takes the key away.");

            var game = AddCard(p, 0, "Playing");
            KeyField(game, "Reset game", keys.Reset, "Reset the game.");
            KeyField(game, "Pause", keys.Pause, "Pause the game without opening the menu.");
            keys.Dim = Toggle(game, "Dim when paused", "If enabled, the game will dim when paused via the special pause key.");
            KeyField(game, "Rewind", keys.Rewind, "While the key is held the game goes back in time, as in the emulators, up to one minute; let go and it plays on from there.");
            comboRumble = Combo(game, "Controller rumble", new[] { "Off", "Light", "Medium", "Strong" },
                "Vibrates the controller as in Four Swords Adventures: bombs, damage, Pegasus Boots crashes, landings, hammer, medallions, boss defeats. Choosing a strength gives a test rumble.");
            // una vibrazione di prova con la forza scelta, come nel menu del gioco
            comboRumble.SelectedIndexChanged += (s, e) =>
            {
                if (!loading && !noTestRumble) MyController.TestRumble(comboRumble.SelectedIndex);
            };

            var windowKeys = AddCard(p, 0, "Window and volume");
            KeyField(windowKeys, "Increase window size", keys.WindowBigger, "Increase window scale by a factor of 1.");
            KeyField(windowKeys, "Decrease window size", keys.WindowSmaller, "Decrease window scale by a factor of 1.");
            KeyField(windowKeys, "Volume up", keys.VolumeUp, "Increases the volume output of the game.");
            KeyField(windowKeys, "Volume down", keys.VolumeDown, "Decreases the volume output of the game.");

            // i tasti dei trucchi sono nella scheda Trucchi
            var replays = AddCard(p, 1, "Replays");
            KeyField(replays, "Toggle replay speed", keys.ReplayTurbo, "Toggle between Turbo and regular speed of the replays.");
            KeyField(replays, "Stop replay", keys.StopReplay, "Stop the current replay in progress.");
            // i tasti fissi dei salvataggi rapidi e dei replay
            var note = new Label
            {
                AutoSize = false, Height = 78, Font = Theme.Small, ForeColor = Theme.Muted, BackColor = Theme.CardBack,
                Padding = new Padding(8, 6, 4, 0),
                Text = "F1 - F10: Load savestates/replays\nShift+F1 - F10: Saves savestate/replay\n" +
                    "Ctrl: When held while loading a savestate, the game replays itself up to point of the savestate rather than immediately load the savestate.",
            };
            Hover(note, "Replay controls", "The game has an integrated replay and savestate system; its controls are listed here.");
            replays.Controls.Add(note);

            // under the replays: the two columns end at about the same height
            var perf = AddCard(p, 1, "Performance");
            KeyField(perf, "Switch PPU", keys.Renderer, "Switches between the optimized SNES PPU and the original one while playing. Does nothing while the wide screen or the HD effects are on: they need the optimized one.");
            KeyField(perf, "Toggle FPS", keys.Fps, "Shows or hides the frames per second while playing.");
        }

        // Riga con la casella di un tasto del gioco
        private void KeyField(Card card, string text, KeyChip chip, string tip)
        {
            chip.Caption = text;
            Field(card, text, chip, tip);
        }

        private void BuildCheats()
        {
            var p = AddPage("Cheats", "Bend the rules to make things easier or to experiment");
            cheatsPage = p.Panel;

            var withKey = AddCard(p, 0, "Cheats with a key");
            CheatWithKey(withKey, CheatNoClip, keys.NoClip);
            CheatWithKey(withKey, CheatKill, keys.KillLink);
            CheatWithKey(withKey, CheatRefill, keys.Life);
            CheatWithKey(withKey, CheatKey, keys.Keys);
            // il turbo e sempre attivo: solo il tasto
            KeyField(withKey, "Turbo", keys.Turbo, "While the key is held the game plays at an extremely fast speed. Always active.");

            var always = AddCard(p, 1, "Always active");
            foreach (var o in new[] { CheatOneHit, CheatLife, CheatMagic, CheatRupees, CheatBombs, CheatArrows })
                Toggle(always, o);
        }

        // Riga con l'interruttore del trucco e, a destra, il suo tasto (usabile solo
        // con il trucco acceso)
        private void CheatWithKey(Card card, BoolOption o, KeyChip chip)
        {
            chip.Caption = o.Text;
            var row = new Panel { Height = 34, BackColor = Theme.CardBack };
            var t = new ToggleSwitch { Text = o.Text, BackColor = Theme.CardBack };
            t.CheckedChanged += Changed;
            t.CheckedChanged += (s, e) => chip.Enabled = t.Checked;
            options[o] = t;
            chip.Enabled = false;
            row.Controls.Add(t);
            row.Controls.Add(chip);
            row.Layout += (s, e) =>
            {
                chip.Location = new Point(row.Width - chip.Width - 2, (row.Height - chip.Height) / 2);
                t.SetBounds(0, 1, Math.Max(0, chip.Left - 8), 32);
            };
            Hover(t, o.Text, o.Tip);
            Hover(chip, o.Text, o.Tip);
            card.Controls.Add(row);
        }

        private void BuildSave()
        {
            var p = AddPage("Save file", "Import a SNES save and edit the game files");
            savePage = p.Panel;

            var import = AddCard(p, 0, "Import save");
            var buttonImport = new FlatButton { Text = "Import save", Width = 170, Height = 30 };
            buttonImport.Click += (s, e) => ImportSave();
            Field(import, "SNES save (.srm)", buttonImport,
                "Choose the save of a SNES emulator (.srm, A Link to the Past in English or Italian): it becomes the game's save (saves\\sram.dat) with its three game files. The previous one is copied to saves\\backup_import.");

            // altra funzione: riquadro a parte
            var edit = AddCard(p, 0, "Edit save");
            var buttonEdit = new FlatButton { Text = "Edit save", Width = 170, Height = 30, Style = FlatButton.Kind.Primary };
            buttonEdit.Click += (s, e) => EditSave();
            Field(edit, "Player name", buttonEdit,
                "Makes a copy of the current save, then opens the editor. With \"Restore save\" you go back to that copy.");
            buttonRestoreSave = new FlatButton { Text = "Restore save", Width = 170, Height = 30, Style = FlatButton.Kind.Danger };
            buttonRestoreSave.Click += (s, e) => RestoreSave();
            Field(edit, "Copy made by \"Edit save\"", buttonRestoreSave,
                "Puts back the save as it was when you last pressed \"Edit save\" (game files and quick saves).");
            backupInfo = new Label { AutoSize = false, Height = 26, Font = Theme.Small, ForeColor = Theme.Muted, BackColor = Theme.CardBack, Padding = new Padding(8, 4, 4, 0) };
            edit.Controls.Add(backupInfo);

            var files = AddCard(p, 1, "Saved games");
            saveInfo = new Label { AutoSize = false, Height = 120, Font = Theme.Body, ForeColor = Theme.Text, BackColor = Theme.CardBack, Padding = new Padding(8, 4, 4, 0) };
            Hover(saveInfo, "Saved games", "The three game files of the title screen, read from saves\\sram.dat.");
            files.Controls.Add(saveInfo);
            var note = new Label
            {
                AutoSize = false, Height = 96, Font = Theme.Small, ForeColor = Theme.Muted, BackColor = Theme.CardBack, Padding = new Padding(8, 6, 4, 0),
                Text = "The quick saves (menu slots, F1 - F10) keep their own copy of the game files: importing and editing update them too, " +
                    "so loading one doesn't bring back the old save. Close the game first.",
            };
            files.Controls.Add(note);
        }

        private void UpdateSaveInfo()
        {
            var sram = SaveFile.ReadSram();
            if (sram == null)
                saveInfo.Text = Lang.T("No save yet: start a game first, or import one.");
            else
            {
                var lines = new List<string>();
                for (int s = 0; s < 3; s++)
                    lines.Add(SaveFile.SlotValid(sram, s)
                        ? $"{s + 1}.  {SaveFile.NameText(SaveFile.ReadName(sram, s))}   ({string.Format(Lang.T("{0} hearts"), SaveFile.Hearts(sram, s))})"
                        : $"{s + 1}.  " + Lang.T("(empty)"));
                saveInfo.Text = string.Join("\n\n", lines);
            }
            buttonRestoreSave.Enabled = SaveFile.HasBackup;
            backupInfo.Text = SaveFile.HasBackup
                ? string.Format(Lang.T("Copy of {0}"), SaveFile.BackupTime.ToString("g"))
                : Lang.T("No copy yet");
        }

        private bool CheckGameClosed()
        {
            if (!SaveFile.GameRunning()) return true;
            Lang.Show("Close the game before changing the save.", "Save file", MessageBoxButtons.OK, MessageBoxIcon.Warning);
            return false;
        }

        private void ImportSave()
        {
            if (!CheckGameClosed()) return;
            using var dialog = new OpenFileDialog
            {
                Title = Lang.T("Import save"),
                Filter = Lang.T("SNES save") + " (*.srm)|*.srm|" + Lang.T("All files") + " (*.*)|*.*",
            };
            if (dialog.ShowDialog(this) != DialogResult.OK) return;
            try
            {
                var srm = File.ReadAllBytes(dialog.FileName);
                if (srm.Length < SaveFile.SramSize)
                {
                    Lang.Show("This file is not an A Link to the Past save: it is smaller than 8 KB.", "Import save", MessageBoxButtons.OK, MessageBoxIcon.Error);
                    return;
                }
                bool any = Enumerable.Range(0, 3).Any(s => SaveFile.SlotValid(srm, s));
                if (!any && Lang.Show("No game file was found in this save (it may be empty or from another game).\n\nDo you want to import it anyway?",
                        "Import save", MessageBoxButtons.YesNo, MessageBoxIcon.Warning, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                    return;
                if (File.Exists(SaveFile.SramPath) && Lang.Show("The current save will be replaced (a copy goes to saves\\backup_import).\n\nDo you want to continue?",
                        "Import save", MessageBoxButtons.YesNo, MessageBoxIcon.Question) != DialogResult.Yes)
                    return;
                Directory.CreateDirectory(SaveFile.SavesDir);
                if (File.Exists(SaveFile.SramPath)) SaveFile.Backup(SaveFile.ImportBackupDir);
                SaveFile.Import(srm);
                UpdateSaveInfo();
                Lang.Show("Save imported. Choose the game file on the title screen.", "Import save", MessageBoxButtons.OK, MessageBoxIcon.Information);
            }
            catch (Exception ex)
            {
                DarkMessage.Show(Lang.T("Unable to import the save:") + "\n\n" + ex.Message, Lang.T("Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void EditSave()
        {
            if (!CheckGameClosed()) return;
            var sram = SaveFile.ReadSram();
            if (sram == null || !Enumerable.Range(0, 3).Any(s => SaveFile.SlotValid(sram, s)))
            {
                Lang.Show("There is no game file to edit: start a game first, or import a save.", "Edit save", MessageBoxButtons.OK, MessageBoxIcon.Information);
                return;
            }
            try
            {
                SaveFile.BackupForEditor();
            }
            catch (Exception ex)
            {
                DarkMessage.Show(Lang.T("Unable to make a copy of the save:") + "\n\n" + ex.Message, Lang.T("Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            UpdateSaveInfo();
            using var editor = new SaveEditorForm(sram, options[GoldPotion].Checked, options[LargerWallet].Checked);
            editor.ShowDialog(this);
            UpdateSaveInfo();
        }

        private void RestoreSave()
        {
            if (!SaveFile.HasBackup || !CheckGameClosed()) return;
            if (Lang.Show(string.Format(Lang.T("The save will go back to the copy of {0}.\n\nDo you want to continue?"), SaveFile.BackupTime.ToString("g")),
                    "Restore save", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2) != DialogResult.Yes)
                return;
            try
            {
                SaveFile.RestoreBackup();
                UpdateSaveInfo();
            }
            catch (Exception ex)
            {
                DarkMessage.Show(Lang.T("Unable to restore the save:") + "\n\n" + ex.Message, Lang.T("Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
            }
        }

        private void BuildAchievements()
        {
            var p = AddPage("Achievements", "Your trophies, valid for the whole game");
            achPage = p.Panel;
            var on = AddCard(p, 0, "Achievements");
            // filled again and laid out again (as when the page opens): without the
            // layout the cards kept the height they had with the achievements off
            Toggle(on, AchievementsOn).CheckedChanged += (s, e) =>
            {
                if (current?.Panel != achPage) return;
                FillAchievements(current);
            };
            // the groups of the game (Group in achievements.ini)
            achCards = new[]
            {
                AddCard(p, 0, "Story"), AddCard(p, 1, "Dungeons"),
                AddCard(p, 0, "Items and equipment"), AddCard(p, 1, "Secrets and challenges"),
            };
        }

        [DllImport("user32.dll")]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);
        private const int WM_SETREDRAW = 0x000B;

        // Read again at every opening: the game may have unlocked some meanwhile.
        // The page is not drawn while its rows change and are laid out (page):
        // removed and added one by one, with a repaint each, the rows of the
        // other cards showed scrolled over each other, the same row many times
        private void FillAchievements(Page page)
        {
            bool redraw = achPage.IsHandleCreated;
            if (redraw) SendMessage(achPage.Handle, WM_SETREDRAW, IntPtr.Zero, IntPtr.Zero);
            foreach (var card in achCards) card.SuspendLayout();
            try
            {
                FillAchievementRows();
            }
            finally
            {
                foreach (var card in achCards) card.ResumeLayout(true);
                LayoutPage(page);
                if (redraw)
                {
                    SendMessage(achPage.Handle, WM_SETREDRAW, (IntPtr)1, IntPtr.Zero);
                    achPage.Invalidate(true);
                }
            }
        }

        private void FillAchievementRows()
        {
            foreach (var card in achCards)
            {
                var old = card.Controls.Cast<Control>().ToList();
                card.Controls.Clear();
                foreach (var c in old) c.Dispose();
            }
            var list = Achievements.Load();
            // with the achievements off only their switch is on the page
            bool on = options[AchievementsOn].Checked;
            foreach (var card in achCards)
            {
                card.Visible = on;
                if (on) hiddenCards.Remove(card);
                else hiddenCards.Add(card);
            }
            if (!on)
            {
                subtitle.Text = Lang.T("Your trophies, valid for the whole game");
            }
            else if (list == null)
            {
                achCards[0].Controls.Add(new Label
                {
                    AutoSize = false, Height = 40, Font = Theme.Body, ForeColor = Theme.Muted, BackColor = Theme.CardBack, Padding = new Padding(8, 8, 4, 0),
                    Text = Lang.T("Start the game once to see the achievements."),
                });
            }
            else
            {
                // those of an option that is off are not shown (nor counted)
                list = list.Where(e => e.Requires == "" ||
                    options.FirstOrDefault(o => o.Key.Key == e.Requires).Value?.Checked != false).ToList();
                foreach (var e in list)
                    achCards[Math.Clamp(e.Group, 0, achCards.Length - 1)].Controls.Add(new AchievementRow(e));
                subtitle.Text = string.Format(Lang.T("{0} of {1} unlocked"), list.Count(e => e.Unlocked != null), list.Count);
            }
            desc.Show("", "Achievements unlock while you play and stay even if you delete a game file. Those already in your saves count the first time the game starts.");
        }

        private void BuildAdvanced()
        {
            var p = AddPage("Advanced", "Compatibility, custom files and maintenance");

            var compat = AddCard(p, 0, "Compatibility");
            spriteLimit = Toggle(compat, "No sprite limit", "Remove the sprite limit per scan line.");
            unchangedSprites = Toggle(compat, "Unchanged sprites", "Avoid changing sprite spawn/die behavior. (Required for replay compatibility).");
            noVisualFixes = Toggle(compat, "No visual fixes", "Avoid fixing some graphics glitches. If enabled, memory compare will not work.");

            var maintenance = AddCard(p, 0, "Maintenance");
            var reset = new FlatButton { Text = "Reset", Width = 150, Height = 30, Style = FlatButton.Kind.Danger };
            reset.Click += (s, e) => ResetSettings();
            Field(maintenance, "Default settings", reset, "Reset all settings to their default values. The keys are reset in Controls.");
            var rebuild = new FlatButton { Text = "Rebuild", Width = 150, Height = 30 };
            rebuild.Click += (s, e) => RequestRebuild();
            Field(maintenance, "Game files", rebuild,
                "Downloads the latest version, puts back the game files changed by hand (it asks first) and rebuilds zelda3.exe. Settings and saves are kept.");

            var files = AddCard(p, 1, "Custom files");
            customLink = Toggle(files, "Custom Link sprites", "Enables custom ZSPR Link sprites. Not available with Blond Link (Graphics).");
            rowLink = PathField(files, "", out textLink, "The path where your .zspr file is located.", BrowseSprite);
            linkPreview = new LinkPreview();
            Hover(linkPreview, "", "Preview of the chosen sprite: Link standing in the four directions, then from the front with the Blue and Red Mail and as a bunny.");
            files.Controls.Add(linkPreview);
            textLink.TextChanged += (s, e) => linkPreview.Load(textLink.Text);
            // il riquadro si allunga solo quando c'e' uno sprite da mostrare
            linkPreview.SizeChanged += (s, e) => { files.PerformLayout(); if (current != null) LayoutPage(current); };
            Link(files, "", "Click here for some custom sprites you can download.",
                ("Custom Sprite Downloads", "https://snesrev.github.io/sprites-gfx/snes/zelda3/link/"));
            customShader = Toggle(files, "Use GLSL shader", "This will enable the use of GLSL shaders.\r\n\r\nThis is only supported by the OpenGL renderer.");
            rowShader = PathField(files, "", out textShader, "The path where your .glsl or .slslp file is located.", BrowseShader);
            Link(files, "", "Shaders you can download", ("Suggested Shaders", "https://github.com/snesrev/glsl-shaders"));
            customLink.CheckedChanged += (s, e) => ApplyBlondLinkRule();
            options[BlondLink].CheckedChanged += (s, e) => ApplyBlondLinkRule();
            customShader.CheckedChanged += (s, e) =>
            {
                if (customShader.Checked) fourSwords.Checked = false;
                UpdateShaderState();
            };
        }

        //
        // Stato dei controlli che dipendono da altri
        //

        private void UpdateShaderState()
        {
            rowShader.Enabled = customShader.Checked;
            // gli shader funzionano solo con OpenGL: accendendone uno si passa a OpenGL
            if (!loading && (fourSwords.Checked || customShader.Checked)) comboRender.SelectedIndex = 2;
        }

        private void UpdateAudioState()
        {
            // con Muto tutte le altre opzioni audio sono disattivate
            bool live = !mute.Checked, audio = live && enableAudio.Checked;
            enableAudio.Enabled = live;
            foreach (var c in audioRows) c.Enabled = audio;
            foreach (var c in soundRows) c.Enabled = live;
            // the A Link Between Worlds songs (13 and 25) change the game's music only:
            // with both played by the MSU the option does nothing (disabled); its value
            // counts again when the game's song plays (MSU off, file missing)
            if (albwMusic != null)
                albwMusic.Enabled = live && !(audio && enableMsu.Checked && MsuHasTrack(13) && MsuHasTrack(25));
            enableMsu.Enabled = audio;
            foreach (var c in msuRows) c.Enabled = audio && enableMsu.Checked;
            // con l'MSU la frequenza e' quella dei suoi file (i opuz a 48 kHz, i pcm
            // a 44,1 kHz): si mostra quella che si salvera' e non si puo' cambiare
            comboFrequency.Enabled = audio && !enableMsu.Checked;
            if (enableMsu.Checked)
                comboFrequency.SelectedIndex = Math.Max(0, comboMsu.SelectedIndex) >= 2 ? 0 : 1;
        }

        // Senza la PPU ottimizzata il vecchio renderer disegna solo 256 pixel (lo
        // schermo largo resterebbe nero ai lati) e la mappa del mondo a bassa
        // risoluzione: Mode 7 migliorato e rapporto d'aspetto largo si spengono.
        // Anche gli effetti HD, la fluidita' oltre i 60 Hz,
        // il mondo continuo e le transizioni rapide si spengono e non si possono
        // accendere: lavorano sull'immagine sapendo da quale strato viene ogni
        // pixel (HUD, sprite, acqua) e spostano la vista, cose che il vecchio
        // renderer non fa (lo stesso fa il gioco, ApplyConfigRules)
        private bool NeedsOptimizedPpu(BoolOption o) =>
            o.Key.StartsWith("Fx") || o == HighRefresh || o == Lighting || o == ContinuousWorld || o == FastTransitions;

        private void ApplyRendererRule()
        {
            bool on = ppu.Checked;
            mode7.Enabled = comboAspect.Enabled = on;
            if (!on)
            {
                mode7.Checked = false;
                comboAspect.SelectedIndex = 0;
            }
            foreach (var (o, t) in options)
            {
                if (!NeedsOptimizedPpu(o)) continue;
                t.Enabled = on;
                if (!on) t.Checked = false;
            }
            ApplyAspectRule();
            ApplyFlashRainRule();
            ApplySharpTriforceRule();
        }

        // The 3D Triforce is drawn by OpenGL over the optimized PPU's frame:
        // off and locked without either (like the shaders with SDL)
        private void ApplySharpTriforceRule()
        {
            if (ppu == null || comboRender == null || !options.TryGetValue(SharpTriforce, out var t)) return;
            bool on = ppu.Checked && comboRender.SelectedIndex == 2;
            t.Enabled = on;
            if (!on && !loading) t.Checked = false;
        }

        // Con meno flash VC niente pioggia e lampi migliorati: si spegne e non si
        // puo' accendere. Con meno flash GBA resta, e il lampo ha i tempi del GBA
        private void ApplyFlashRainRule()
        {
            if (dimFlashes == null || dimFlashesGba == null) return;
            var rainOpt = kEffects.First(o => o.Key == "FxRain");
            if (!options.TryGetValue(rainOpt, out var rain)) return;
            bool dim = dimFlashes.Checked;
            if (dim) rain.Checked = false;
            rain.Enabled = !dim && (ppu.Checked || !NeedsOptimizedPpu(rainOpt));
        }

        // I suggerimenti dei tasti stanno nelle fasce laterali dello schermo largo:
        // in 4:3 si spengono e non si possono accendere
        private void ApplyAspectRule()
        {
            bool wide = comboAspect.SelectedIndex != 0;
            options[ButtonHints].Enabled = wide;
            if (!wide)
                options[ButtonHints].Checked = false;
        }

        // L/R solo sui primi 4 oggetti senza il cambio oggetti con L e R si
        // spegne e non si puo' accendere
        // il menu oggetti moderno ha sempre l'inventario esteso: la casella si blocca
        private void ApplyModernItemsRule()
        {
            options[ExtendedInventory].Enabled = !options[ModernItems].Checked;
        }

        // Controller connected now: its triggers (the options for LT and RT) and
        // the names of its shoulders and triggers on screen
        private void UpdateConnectedPad()
        {
            MyController.Shown = MyController.PadFamily();
            padTriggers = MyController.PadHasTriggers();
            keys.View.SetConnectedPad(MyController.Shown != MyController.Family.None && !padTriggers);
            keys.PadPlugged(MyController.Shown != MyController.Family.None);
            desc.Invalidate();
        }

        // L and R called LB and RB (or as on the connected controller) in the
        // texts while the keyboard has a key on LT or RT
        private void UpdateKeyboardShoulders()
        {
            if (MyController.KeyboardShoulders == lr2Keys) return;
            MyController.KeyboardShoulders = lr2Keys;
            Invalidate(true);
        }

        private void ApplyItemSwitchRule()
        {
            var quickT = options[ItemSwitch];
            bool quick = quickT.Checked, onLR = options[ItemOnLR].Checked;
            // tutte e due accese e controller staccato: il cambio su LT e RT si
            // ferma (resta salvato) finche' non si ricollega
            quickT.Enabled = Lr2 || !(quick && onLR);
            options[ItemSwitchLimit].Enabled = quick && quickT.Enabled;
            if (!quick)
                options[ItemSwitchLimit].Checked = false;
            UpdateItemSwitchTexts();
        }

        // "LT e RT" al posto di "L e R" quando L e R tengono gli strumenti
        private void UpdateItemSwitchTexts()
        {
            bool lr2 = options[ItemOnLR].Checked;
            options[ItemSwitch].Text = MyController.TriggerText(Lang.T(lr2 ? "Switch items with LT and RT" : "Switch items with L and R"));
            options[ItemSwitchLimit].Text = MyController.TriggerText(Lang.T(lr2 ? "Limit LT/RT switch to first 4 items" : "Limit L/R switch to first 4 items"));
        }

        // Descrizione calcolata al passaggio del mouse (dopo quella fissa di Hover)
        private void HoverDynamic(Control c, Func<(string text, string tip)> get)
        {
            void Show(object? s, EventArgs e) { var (text, tip) = get(); desc.Show(text, tip); }
            c.MouseEnter += Show;
            c.GotFocus += Show;
            foreach (Control child in c.Controls) HoverDynamic(child, get);
        }

        // Link biondo ridisegna Link sopra quello originale: acceso lui, il Link
        // personalizzato si spegne e non si puo' scegliere
        private void ApplyBlondLinkRule()
        {
            bool blond = options[BlondLink].Checked;
            if (blond) customLink.Checked = false;
            customLink.Enabled = !blond;
            rowLink.Enabled = customLink.Checked;
            linkPreview.Enabled = customLink.Checked;
        }

        private void SetAllHd(bool on)
        {
            // gli effetti HD hanno bisogno della PPU ottimizzata
            if (on) ppu.Checked = true;
            foreach (var (o, t) in options)
                if (o.Hd) t.Checked = on;
            // HUD moderno e HUD GBA sono alternativi: "Attiva tutto" sceglie il moderno
            if (on) options[ModernHud].Checked = true;
            ApplyItemSwitchRule();
            ApplyModernItemsRule();
            ApplyAspectRule();
            ApplyFlashRainRule();
            fourSwords.Checked = on;
            ApplySharpTriforceRule();
            // "Attiva tutto" non fa la vibrazione di prova
            noTestRumble = true;
            if (on)
            {
                if (comboTextSpeed.SelectedIndex == 0) comboTextSpeed.SelectedIndex = 1;
                if (comboRumble.SelectedIndex == 0) comboRumble.SelectedIndex = 2;
            }
            else
            {
                comboTextSpeed.SelectedIndex = 0;
                comboRumble.SelectedIndex = 0;
            }
            noTestRumble = false;
        }

        // Elenchi tradotti nella lingua del launcher, senza perdere la scelta
        private void RefillCombos()
        {
            refilling = true;
            bool wasLoading = loading;
            loading = true;
            string? language = comboLanguage.SelectedIndex >= 0 ? GetLanguage().abbreviated : null;
            SortLanguages();
            foreach (var (c, items) in combos)
            {
                int i = c.SelectedIndex;
                c.Items.Clear();
                if (c == comboLanguage)
                {
                    c.Items.AddRange(languageOrder.Select(l => (object)Lang.T(kLanguages[l].text)).ToArray());
                    i = Array.FindIndex(languageOrder, l => kLanguages[l].abbreviated == language);
                }
                else
                    c.Items.AddRange(items.Select(t => (object)Lang.T(t)).ToArray());
                // valori dell'ini che l'elenco non ha (per esempio un buffer scritto a mano)
                if (c.Tag is string extra) c.Items.Add(extra);
                c.SelectedIndex = Math.Min(i, c.Items.Count - 1);
                // the same choice does not repaint by itself: the old text would stay
                c.Invalidate();
            }
            loading = wasLoading;
            refilling = false;
        }

        private void Relocalize()
        {
            Lang.Apply(this, null);
            UpdateItemSwitchTexts();
            keys.View.Invalidate();
            RefillCombos();
            Text = Lang.T("Settings");
            ShowPage(current);
        }

        //
        // Lettura e scrittura di zelda3.ini
        //

        // Valore di una chiave: se manca vale come nel gioco (spento / 0)
        private static int GetInt(IniData ini, string section, string key, int def)
        {
            var v = ini.Sections.ContainsSection(section) ? ini[section][key] : null;
            return int.TryParse(v?.Trim().TrimEnd('%'), out int n) ? n : def;
        }

        // Si/no come li scrive il launcher originale (1/0) o a mano (true, yes, on)
        private static bool GetBool(IniData ini, string section, string key)
        {
            var v = (ini.Sections.ContainsSection(section) ? ini[section][key] : null)?.Trim().ToLowerInvariant();
            if (int.TryParse(v, out int n)) return n != 0;
            return v == "true" || v == "yes" || v == "on";
        }

        private static string Get(IniData ini, string section, string key) =>
            (ini.Sections.ContainsSection(section) ? ini[section][key] : null)?.Trim() ?? "";

        private static void Set(IniData ini, string section, string key, string value, string? comment = null)
        {
            if (!ini.Sections.ContainsSection(section))
                ini.Sections.AddSection(section);
            var keys = ini[section];
            if (keys.ContainsKey(key))
            {
                keys[key] = value;
                return;
            }
            keys.AddKey(key, value);
            if (comment != null)
                keys.GetKeyData(key).Comments = new List<string> { " " + comment };
        }

        private static string Bit(bool b) => b ? "1" : "0";

        // Lingua letta da zelda3.ini (per tornarci se la scelta di un'altra non riesce)
        private string loadedLanguage = "us";

        private static int IndexOf(string[] items, string value)
        {
            for (int i = 0; i < items.Length; i++)
                if (string.Equals(items[i], value, StringComparison.OrdinalIgnoreCase)) return i;
            return -1;
        }

        private void ImportINI()
        {
            loading = true;
            var iniFile = IniFile.UserIni;

            // Ini mancante: si rimette quello predefinito
            if (!File.Exists(iniFile))
                IniFile.RestoreDefaults(iniFile);

            var ini = IniFile.Load(iniFile);
            lr2Keys = KeyBindings.HasKeyboardLr2(ini);
            UpdateKeyboardShoulders();

            foreach (var (o, t) in options)
            {
                if (o.From != null && Get(ini, o.Section, o.Key) == "")
                    t.Checked = GetBool(ini, o.Section, o.From);
                else
                    t.Checked = o.Hd ? GetInt(ini, o.Section, o.Key, 0) != 0 : GetBool(ini, o.Section, o.Key);
            }
            ApplyItemSwitchRule();
            ApplyModernItemsRule();
            // Sword and items as on GBA turned on by the palace (launcher 1.9.2
            // and 1.9.3): it goes back off, as the game does (ApplyConfigRules)
            if (GetBool(ini, "Features", "FourSwordsPalaceItems"))
                options[SwordInteraction].Checked = false;
            comboTextSpeed.SelectedIndex = Math.Clamp(GetInt(ini, "Features", "TextSpeed", 0), 0, 2);
            comboRumble.SelectedIndex = Math.Clamp(GetInt(ini, "Features", "Rumble", 0), 0, 3);

            // Generale
            resume.Checked = GetBool(ini, "General", "Autosave");
            performance.Checked = GetBool(ini, "General", "DisplayPerfInTitle");
            // on when the ini does not have it, as in the game
            vsync.Checked = Get(ini, "General", "VSync").Trim() == "" || GetBool(ini, "General", "VSync");
            frameDelay.Checked = GetBool(ini, "General", "DisableFrameDelay");

            unchangedSprites.Checked = noVisualFixes.Checked = extendY.Checked = false;
            comboAspect.SelectedIndex = 0;
            foreach (var item in Get(ini, "General", "ExtendedAspectRatio").Split(','))
            {
                switch (item.Trim())
                {
                    case "unchanged_sprites": unchangedSprites.Checked = true; break;
                    case "no_visual_fixes": noVisualFixes.Checked = true; break;
                    case "extend_y": extendY.Checked = true; break;
                    case "16:9": comboAspect.SelectedIndex = 2; break;
                    case "16:10": comboAspect.SelectedIndex = 3; break;
                    case "3:2": comboAspect.SelectedIndex = 1; break;
                    case "18:9": comboAspect.SelectedIndex = 4; break;
                    case "4:3": comboAspect.SelectedIndex = 0; break;
                }
            }
            // azzerare il rapporto d'aspetto qui sopra spegne i suggerimenti: si rileggono
            options[ButtonHints].Checked = GetInt(ini, ButtonHints.Section, ButtonHints.Key, 0) != 0;
            ApplyAspectRule();

            // La scelta caricata dall'ini non deve rigenerare i file della lingua
            loadedLanguage = Get(ini, "General", "Language").ToLowerInvariant();
            if (loadedLanguage == "") loadedLanguage = "us";
            SelectLanguage(loadedLanguage);
            comboLauncherLanguage.SelectedIndex = Math.Max(0, Array.FindIndex(Lang.Languages, l => l.code == Lang.Code));

            // Grafica
            var windowSize = Get(ini, "Graphics", "WindowSize");
            var resolution = windowSize.Split('x');
            if (!windowSize.Equals("Auto", StringComparison.OrdinalIgnoreCase) && resolution.Length == 2)
            {
                comboWindowSize.SelectedIndex = 1;
                textWidth.Text = resolution[0].Trim();
                textHeight.Text = resolution[1].Trim();
            }
            else
            {
                comboWindowSize.SelectedIndex = 0;
                textWidth.Text = textHeight.Text = "";
            }
            rowCustomSize.Enabled = comboWindowSize.SelectedIndex == 1;

            comboDisplay.SelectedIndex = Get(ini, "Graphics", "Fullscreen") switch { "1" => 1, "2" => 2, _ => 0 };
            stepScale.Value = Math.Clamp(GetInt(ini, "Graphics", "WindowScale", 2), 1, 10);
            ppu.Checked = GetBool(ini, "Graphics", "NewRenderer");
            mode7.Checked = GetBool(ini, "Graphics", "EnhancedMode7");
            ApplyRendererRule();
            stretch.Checked = GetBool(ini, "Graphics", "IgnoreAspectRatio");
            spriteLimit.Checked = GetBool(ini, "Graphics", "NoSpriteLimits");
            int linearMode = GetInt(ini, "Graphics", "LinearFiltering", -1);
            if (linearMode < 0) linearMode = GetBool(ini, "Graphics", "LinearFiltering") ? 1 : 0;
            comboLinear.SelectedIndex = Math.Clamp(linearMode, 0, 3);
            dimFlashesGba.Checked = GetBool(ini, "Graphics", "DimFlashesGba");
            dimFlashes.Checked = !dimFlashesGba.Checked && GetBool(ini, "Graphics", "DimFlashes");
            ApplyFlashRainRule();
            comboRender.SelectedIndex = Get(ini, "Graphics", "OutputMethod") switch { "SDL-Software" => 1, "OpenGL" => 2, _ => 0 };

            var link = ini.Sections.ContainsSection("Graphics") ? ini["Graphics"]["LinkGraphics"] : null;
            customLink.Checked = link != null;
            textLink.Text = link ?? "";
            ApplyBlondLinkRule();

            var shader = Get(ini, "Graphics", "Shader");
            fourSwords.Checked = IsFourSwordsShader(shader);
            customShader.Checked = shader != "" && !fourSwords.Checked;
            textShader.Text = customShader.Checked ? shader : "";
            UpdateShaderState();

            // Audio
            enableAudio.Checked = GetBool(ini, "Sound", "EnableAudio");
            mute.Checked = GetBool(ini, "Sound", "Mute");
            resumeMsu.Checked = GetBool(ini, "Sound", "ResumeMSU");
            textMsu.Text = Get(ini, "Sound", "MSUPath");
            comboChannels.SelectedIndex = Get(ini, "Sound", "AudioChannels") == "1" ? 0 : 1;
            int f = IndexOf(kFrequencies, Get(ini, "Sound", "AudioFreq"));
            comboFrequency.SelectedIndex = f >= 0 ? f : 1;
            var samples = Get(ini, "Sound", "AudioSamples");
            comboSamples.Tag = IndexOf(kSamples, samples) < 0 && int.TryParse(samples, out _) ? samples : null;
            RefillCombos();
            int sm = IndexOf(kSamples, samples);
            comboSamples.SelectedIndex = sm >= 0 ? sm : comboSamples.Tag != null ? kSamples.Length : 1;
            stepVolume.Value = Math.Clamp(GetInt(ini, "Sound", "Volume", 100), 0, 100);
            stepMsuVolume.Value = Math.Clamp(GetInt(ini, "Sound", "MSUVolume", 100), 0, 100);
            var msu = Get(ini, "Sound", "EnableMSU").ToLowerInvariant();
            enableMsu.Checked = msu != "false" && msu != "0" && msu != "";
            int mv = IndexOf(kMsuVersions, msu);
            comboMsu.SelectedIndex = mv >= 0 ? mv : 0;
            UpdateAudioState();

            dirty = false;
            loading = false;
        }

        private void SaveToINI()
        {
            var iniFile = IniFile.UserIni;
            var ini = IniFile.Load(iniFile);

            foreach (var (o, t) in options)
            {
                // le opzioni originali si riscrivono solo se cambiate, per non
                // trasformare in 1/0 un "true" scritto a mano
                if (o.Hd || t.Checked != GetBool(ini, o.Section, o.Key))
                    Set(ini, o.Section, o.Key, Bit(t.Checked), o.Comment);
            }
            ini["Features"].RemoveKey("FourSwordsPalaceItems");
            Set(ini, "Features", "TextSpeed", comboTextSpeed.SelectedIndex.ToString(),
                "Dialogue speed: 0 = original, 1 = fast holding A or B, 2 = instant");
            Set(ini, "Features", "Rumble", comboRumble.SelectedIndex.ToString(),
                "Controller rumble: 0 = off, 1 = light, 2 = medium, 3 = strong");

            // Generale
            Set(ini, "General", "Autosave", Bit(resume.Checked));
            Set(ini, "General", "DisplayPerfInTitle", Bit(performance.Checked));
            Set(ini, "General", "VSync", Bit(vsync.Checked));
            Set(ini, "General", "DisableFrameDelay", Bit(frameDelay.Checked));

            var ratio = comboAspect.SelectedIndex switch { 1 => "3:2", 2 => "16:9", 3 => "16:10", 4 => "18:9", _ => "4:3" };
            if (unchangedSprites.Checked) ratio += ", unchanged_sprites";
            if (noVisualFixes.Checked) ratio += ", no_visual_fixes";
            if (extendY.Checked) ratio += ", extend_y";
            Set(ini, "General", "ExtendedAspectRatio", ratio);

            // La lingua si scrive solo se e' stata scelta una lingua dell'elenco:
            // un valore che il launcher non conosce resta com'e'
            if (comboLanguage.SelectedIndex >= 0)
                Set(ini, "General", "Language", GetLanguage().abbreviated);

            // Grafica
            Set(ini, "Graphics", "WindowSize", comboWindowSize.SelectedIndex == 1 && int.TryParse(textWidth.Text, out _) && int.TryParse(textHeight.Text, out _)
                ? textWidth.Text.Trim() + "x" + textHeight.Text.Trim() : "Auto");
            Set(ini, "Graphics", "Fullscreen", comboDisplay.SelectedIndex switch { 1 => "1", 2 => "2", _ => "0" });
            Set(ini, "Graphics", "NewRenderer", Bit(ppu.Checked));
            Set(ini, "Graphics", "NoSpriteLimits", Bit(spriteLimit.Checked));
            Set(ini, "Graphics", "LinearFiltering", comboLinear.SelectedIndex.ToString());
            Set(ini, "Graphics", "EnhancedMode7", Bit(mode7.Checked));
            Set(ini, "Graphics", "IgnoreAspectRatio", Bit(stretch.Checked));
            Set(ini, "Graphics", "WindowScale", stepScale.Value.ToString());
            Set(ini, "Graphics", "DimFlashes", Bit(dimFlashes.Checked));
            Set(ini, "Graphics", "DimFlashesGba", Bit(dimFlashesGba.Checked));
            Set(ini, "Graphics", "OutputMethod", comboRender.SelectedIndex switch { 1 => "SDL-Software", 2 => "OpenGL", _ => "SDL" },
                "Output method: SDL, SDL-Software or OpenGL");

            if (customLink.Checked && File.Exists(textLink.Text))
            {
                if (ini["Graphics"]["LinkGraphics"] == null)
                {
                    ini["Graphics"].AddKey("LinkGraphics", textLink.Text);
                    ini["Graphics"].GetKeyData("LinkGraphics").Comments = new List<string>
                    {
                        @" Change the appearance of Link by loading a ZSPR file",
                        @" See all sprites here: https://snesrev.github.io/sprites-gfx/snes/zelda3/link/",
                        " Download the files with \"git clone https://github.com/snesrev/sprites-gfx.git\"",
                    };
                }
                else ini["Graphics"]["LinkGraphics"] = textLink.Text;
            }
            else if (ini["Graphics"]["LinkGraphics"] != null)
            {
                ini["Graphics"].RemoveKey("LinkGraphics");
            }

            // Lo shader vuole il rendering OpenGL (scelto sopra)
            // (un percorso dello shader Four Swords gia' scritto, anche completo, resta com'e')
            if (fourSwords.Checked)
            {
                if (!IsFourSwordsShader(Get(ini, "Graphics", "Shader")))
                    Set(ini, "Graphics", "Shader", FourSwordsShader, "GLSL shader (Four Swords look included with the HD improvements)");
            }
            else if (customShader.Checked && textShader.Text.Trim() != "")
                Set(ini, "Graphics", "Shader", textShader.Text.Trim());
            else
                Set(ini, "Graphics", "Shader", "");

            // Audio
            Set(ini, "Sound", "EnableAudio", Bit(enableAudio.Checked));
            Set(ini, "Sound", "Mute", Bit(mute.Checked), "Silences the game while it keeps running (music and sounds go on unheard)");
            Set(ini, "Sound", "AudioFreq", comboFrequency.SelectedIndex >= 0 ? kFrequencies[comboFrequency.SelectedIndex] : "44100");
            Set(ini, "Sound", "ResumeMSU", Bit(resumeMsu.Checked));
            Set(ini, "Sound", "Volume", stepVolume.Value.ToString(), "Volume of all the sound, the MSU music included (0-100)");
            Set(ini, "Sound", "MSUVolume", stepMsuVolume.Value.ToString(), "Volume of the MSU music only (0-100), on top of Volume: the game's music and the sound effects keep Volume");
            if (comboSamples.SelectedIndex >= 0 && comboSamples.SelectedIndex < kSamples.Length)
                Set(ini, "Sound", "AudioSamples", kSamples[comboSamples.SelectedIndex]);
            Set(ini, "Sound", "AudioChannels", comboChannels.SelectedIndex == 0 ? "1" : "2");

            CopyMsu(ini);

            if (enableMsu.Checked)
            {
                int v = Math.Max(0, comboMsu.SelectedIndex);
                Set(ini, "Sound", "EnableMSU", kMsuVersions[v]);
                // i file opuz sono a 48 kHz, i pcm a 44,1 kHz
                Set(ini, "Sound", "AudioFreq", v >= 2 ? "48000" : "44100");
            }
            else Set(ini, "Sound", "EnableMSU", "false");

            // braci e calore sopra la lava ora sono una sola opzione (FxHeatAndFlames)
            if (ini.Sections.ContainsSection("Graphics"))
                foreach (var old in new[] { "FxEmbers", "FxHeatHaze" })
                    if (ini["Graphics"].ContainsKey(old))
                        ini["Graphics"].RemoveKey(old);

            // opzione tolta dal gioco (la fa meglio il mondo continuo)
            if (ini.Sections.ContainsSection("Features") && ini["Features"].ContainsKey("ContinuousTransitions"))
                ini["Features"].RemoveKey("ContinuousTransitions");

            IniFile.Save(iniFile, ini);
        }

        // Una cartella MSU scelta fuori dal gioco diventa zelda3\msu (collegamento
        // simbolico, oppure copia dei file se il collegamento non si puo' creare)
        private void CopyMsu(IniData ini)
        {
            var source = textMsu.Text.Trim();
            if (source == "" || source.Split('/')[0].Equals("msu") || !Directory.Exists(source)) return;

            var MSUDir = Path.Combine(Program.repoDir, "msu");
            // percorsi completi, senza barra finale e senza badare alle maiuscole:
            // la stessa cartella scritta in un altro modo e' sempre la stessa
            static string Full(string p) => Path.TrimEndingDirectorySeparator(Path.GetFullPath(p));
            static bool Inside(string dir, string parent) =>
                dir.StartsWith(parent + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase);
            source = Full(source);
            MSUDir = Full(MSUDir);
            bool same = MSUDir.Equals(source, StringComparison.OrdinalIgnoreCase);
            var link = new DirectoryInfo(MSUDir);
            if (!same && link.LinkTarget != null)
            {
                // zelda3\msu e' gia' un collegamento proprio alla cartella scelta
                var target = Full(Path.Combine(Program.repoDir, link.LinkTarget));
                same = target.Equals(source, StringComparison.OrdinalIgnoreCase);
            }

            string prefixDir = MSUDir, iniDir = "msu/";
            if (same)
            {
                // nessun collegamento da fare: si legge solo il nome dei file
            }
            else if (Inside(source, MSUDir))
            {
                // una sottocartella di zelda3\msu: si usa da li'
                prefixDir = source;
                iniDir = "msu/" + Path.GetRelativePath(MSUDir, source).Replace('\\', '/') + "/";
            }
            else if (Inside(MSUDir, source))
            {
                Lang.Show("The selected folder contains the game folder. Choose the folder that contains only the MSU files.",
                    "MSU Folder Not Used", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                return;
            }
            else
            {
                // zelda3\msu si toglie solo se e' un collegamento o una cartella
                // vuota: una cartella con dei file non si cancella mai
                if (link.LinkTarget != null)
                    Directory.Delete(MSUDir, false);
                else if (link.Exists && link.EnumerateFileSystemInfos().Any())
                {
                    Lang.Show("The folder zelda3\\msu already contains files, so it was not replaced. " +
                        "Put the MSU files in that folder and choose it, or empty it and save again.",
                        "MSU Folder Not Replaced", MessageBoxButtons.OK, MessageBoxIcon.Warning);
                    return;
                }
                else if (link.Exists)
                    Directory.Delete(MSUDir, false);

                progressMSU.Maximum = Math.Max(1, Directory.EnumerateFiles(source, "*.*", SearchOption.AllDirectories).Count());
                progressMSU.Value = 0;
                progressMSU.Visible = true;
                note.Text = Lang.T("Copying MSU Files...");
                note.Refresh();
                try
                {
                    Directory.CreateSymbolicLink(MSUDir, source);
                }
                catch
                {
                    var answer = Lang.Show("A symlink could not be created.\n\n" +
                        "It could be due to a lack of privileges, so running as administrator could allow for symlink creation. " +
                        "If you are already running the launcher as an administrator, your problem is likely filesystem related and cannot be avoided.\n\n" +
                        "At this point, you can copy the files instead of creating a symlink, but this will take up more space on your drive. " +
                        "Alternatively, you can choose to not copy the files over and the MSU directory setting will not be saved at which point you can restart the launcher as administrator and attempt again.\n\n" +
                        "Would you like to copy the files instead?", "Symlink Creation Failed", MessageBoxButtons.YesNo, MessageBoxIcon.Warning);

                    if (answer == DialogResult.Yes)
                    {
                        Directory.CreateDirectory(MSUDir);
                        foreach (string dirPath in Directory.GetDirectories(source, "*", SearchOption.AllDirectories))
                            Directory.CreateDirectory(dirPath.Replace(source, MSUDir));
                        int copied = 0;
                        foreach (string newPath in Directory.GetFiles(source, "*.*", SearchOption.AllDirectories))
                        {
                            File.Copy(newPath, newPath.Replace(source, MSUDir), true);
                            progressMSU.Value = ++copied;
                            progressMSU.Refresh();
                        }
                    }
                }
            }

            if (Directory.Exists(prefixDir))
            {
                var files = Directory.EnumerateFiles(prefixDir, "*.pcm").Select(Path.GetFileName).ToList();
                if (files.Count == 0)
                    files = Directory.EnumerateFiles(prefixDir, "*.opuz").Select(Path.GetFileName).ToList();
                if (files.Count > 0)
                    Set(ini, "Sound", "MSUPath", iniDir + findMSUPrefix(files!));
            }

            progressMSU.Visible = false;
            note.Text = Lang.T("You can also change these in game (Esc)");
        }

        // The file of an MSU track, from the folder or the file prefix of the MSU field
        private bool MsuHasTrack(int track)
        {
            try
            {
                var text = textMsu.Text.Trim();
                if (text == "") return false;
                var ext = Math.Max(0, comboMsu.SelectedIndex) >= 2 ? "opuz" : "pcm";
                var full = Path.IsPathRooted(text) ? text : Path.Combine(Program.repoDir, text);
                if (!Directory.Exists(full))
                    return File.Exists(full + track + "." + ext);
                // a folder chosen in the launcher: files named <prefix><track>.<ext>
                var end = track + "." + ext;
                return Directory.EnumerateFiles(full, "*" + end).Select(Path.GetFileName)
                    .Any(n => n!.Length == end.Length || !char.IsDigit(n[n.Length - end.Length - 1]));
            }
            catch { return false; }
        }

        private static string findMSUPrefix(IList<string> files)
        {
            var length = files.Min(n => n.Length);
            var reference = files[0];
            var result = "";

            for (int i = 0; i < length; i++)
            {
                for (int j = i + 1; j <= length; j++)
                {
                    var substring = reference.Substring(i, j - i);
                    if (substring.Length > result.Length && files.All(n => n.Contains(substring))) result = substring;
                }
            }

            return result;
        }

        //
        // Salvataggio, chiusura, manutenzione
        //

        private bool Save()
        {
            Enabled = false;
            buttonSave.Text = Lang.T("Saving...");
            try
            {
                // I tasti per primi: riscrivono l'ini letto quando si e' aperta la scheda
                keys.Save();
                SaveToINI();
                Lang.Save(Lang.Code);
                saved = true;
                DialogResult = DialogResult.OK;
                Close();
                return true;
            }
            catch (Exception ex)
            {
                DarkMessage.Show(Lang.T("Unable to save zelda3.ini:\n\n") + ex.Message, Lang.T("Error"), MessageBoxButtons.OK, MessageBoxIcon.Error);
                return false;
            }
            finally
            {
                Enabled = true;
                buttonSave.Text = Lang.T("Save");
            }
        }

        // Mentre una casella aspetta il tasto, la tastiera va a lei (anche Esc, Tab e le frecce)
        protected override bool ProcessCmdKey(ref Message msg, Keys keyData)
        {
            if (keys.HandleKey(ref msg, keyData)) return true;
            // Esc chiude la ricerca, non le impostazioni
            if (keyData == Keys.Escape && searchOpen)
            {
                CloseSearch();
                return true;
            }
            return base.ProcessCmdKey(ref msg, keyData);
        }

        // Windows avvisa tutte le finestre quando un dispositivo viene attaccato
        // o staccato (WM_DEVICECHANGE, DBT_DEVNODES_CHANGED): solo allora si
        // ricontrolla il controller, niente controlli continui
        protected override void WndProc(ref Message m)
        {
            const int WM_DEVICECHANGE = 0x0219;
            if (m.Msg == WM_DEVICECHANGE && !loading)
            {
                padTimer.Stop();  // piu' avvisi di fila: un controllo solo
                padTimer.Interval = 500;
                padChecks = 3;
                padTimer.Start();
            }
            base.WndProc(ref m);
        }

        protected override void OnFormClosing(FormClosingEventArgs e)
        {
            padTimer.Stop();
            keys.Cancel();
            if (!saved && (dirty || keys.Changed))
            {
                var answer = Lang.Show("The changes that you have made will not be saved.\n\nDo you wish to continue?", "Confirmation", MessageBoxButtons.YesNo);
                if (answer == DialogResult.No) e.Cancel = true;
            }
            base.OnFormClosing(e);
        }

        private void ResetSettings()
        {
            var answer = Lang.Show("This will reset the INI file immediately and cannot be reversed.\n\nDo you wish to continue?", "Confirmation", MessageBoxButtons.YesNo);
            if (answer == DialogResult.No) return;

            // Si torna all'ini predefinito della versione installata
            if (IniFile.RestoreDefaults(IniFile.UserIni))
            {
                // i tasti hanno in memoria l'ini di prima: si rileggono
                keys.Reload();
                ImportINI();
                Lang.Load();
                Relocalize();
            }
        }

        private void RequestRebuild()
        {
            var answer = Lang.Show("The game will be downloaded again if there is a newer version, the game files changed by hand will be put back and zelda3.exe will be rebuilt.\n\n" +
                "Settings and saves are kept; the changes made here are saved first.\n\nDo you want to continue?",
                "Confirmation", MessageBoxButtons.YesNo, MessageBoxIcon.Question, MessageBoxDefaultButton.Button2);
            if (answer == DialogResult.No) return;
            Request = SettingsRequest.Rebuild;
            if (!Save()) Request = SettingsRequest.None;
        }

        private void BrowseSprite(TextBox box)
        {
            using var result = new OpenFileDialog { Filter = "ZSPR sprites (*.zspr)|*.zspr" };
            if (result.ShowDialog(this) != DialogResult.OK || result.FileName == "") return;
            if (!result.FileName.EndsWith(".zspr", StringComparison.OrdinalIgnoreCase))
            {
                Lang.Show("Selected file must be of the .zspr format.", "Invalid File Type", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            box.Text = result.FileName;
        }

        private void BrowseShader(TextBox box)
        {
            using var result = new OpenFileDialog { Filter = "Shaders (*.glsl, *glslp)|*.glsl;*.glslp" };
            if (result.ShowDialog(this) != DialogResult.OK || result.FileName == "") return;
            if (!result.FileName.EndsWith(".glsl", StringComparison.OrdinalIgnoreCase) && !result.FileName.EndsWith(".glslp", StringComparison.OrdinalIgnoreCase))
            {
                Lang.Show("Selected file must be of the .glsl or .glslp formats.", "Invalid File Type", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            box.Text = result.FileName;
        }

        private void BrowseMsu(TextBox box)
        {
            using var result = new FolderBrowserDialog();
            if (result.ShowDialog(this) != DialogResult.OK || string.IsNullOrEmpty(result.SelectedPath)) return;
            if (Directory.GetFiles(result.SelectedPath, "*.pcm").Length == 0 && Directory.GetFiles(result.SelectedPath, "*.opuz").Length == 0)
            {
                Lang.Show("No MSU files were found in the selected directory. Please verify the correct folder was selected and that the proper .pcm or .opuz files are available.", "No MSU Files Found", MessageBoxButtons.OK, MessageBoxIcon.Error);
                return;
            }
            box.Text = result.SelectedPath;
        }

        //
        // Lingua dei dialoghi
        //

        private void SelectLanguage(string abbreviated)
        {
            refilling = true;
            for (int i = 0; i < kLanguages.Length; i++)
                if (string.Equals(kLanguages[languageOrder[i]].abbreviated, abbreviated?.Trim(), StringComparison.OrdinalIgnoreCase))
                    comboLanguage.SelectedIndex = i;
            refilling = false;
        }

        private (string text, string abbreviated, string full) GetLanguage() =>
            comboLanguage.SelectedIndex >= 0 ? kLanguages[languageOrder[comboLanguage.SelectedIndex]] : kLanguages[3];

        // Lingue nell'elenco in ordine alfabetico dei nomi mostrati (cambia con la lingua del launcher)
        private int[] languageOrder = Enumerable.Range(0, kLanguages.Length).ToArray();

        private void SortLanguages()
        {
            var culture = Lang.Culture;
            languageOrder = Enumerable.Range(0, kLanguages.Length)
                .OrderBy(i => Lang.T(kLanguages[i].text), StringComparer.Create(culture, true)).ToArray();
        }

        private void comboLanguage_Select(object? sender, EventArgs e)
        {
            if (refilling || loading) return;
            var language = GetLanguage();
            if (language.abbreviated == "us") return;

            // L'italiano non esiste su ROM: i dialoghi vengono da assets/dialogue_it.txt
            // e il font con le lettere accentate si genera da quello inglese.
            if (language.abbreviated == "it")
            {
                var assets = Path.Combine(Program.repoDir, "assets");
                if (!File.Exists(Path.Combine(assets, "dialogue_it.txt")))
                    FetchItalianTranslation(Path.Combine(assets, "dialogue_it.txt"));
                if (!File.Exists(Path.Combine(assets, "dialogue_it.txt")))
                {
                    Lang.Show("The Italian translation (assets\\dialogue_it.txt) was not found.", "Italian",
                        MessageBoxButtons.OK, MessageBoxIcon.Information);
                    SelectLanguage("us");
                    return;
                }
                if (!File.Exists(Path.Combine(assets, "font_it.png")) &&
                    runProcess("cmd.exe", @"/C cd .\assets && .\python.exe make_font_it.py"))
                {
                    Lang.Show("Error occurred while creating the Italian font.\n\nPlease refer to " + Path.Combine(Program.currentDirectory, "zelda3.log") + " for further details.");
                    SelectLanguage("us");
                    return;
                }
                if (CompileLanguages())
                {
                    Lang.Show("Error occurred while generating language files.\n\nPlease refer to " + Path.Combine(Program.currentDirectory, "zelda3.log") + " for further details.");
                    SelectLanguage(loadedLanguage);
                }
                return;
            }

            if (!File.Exists(Path.Combine(Program.repoDir, "assets", "dialogue_" + language.abbreviated + ".txt")) &&
                !File.Exists(Path.Combine(Program.repoDir, "assets", "font_" + language.abbreviated + ".png")))
            {
                var answer = Lang.Show("A ROM of the " + language.text + " version is required to extract the dialogue and unique font.\n\n" +
                    "Would you like to select one now?", language.text + " ROM Required", MessageBoxButtons.YesNo, MessageBoxIcon.Question);

                if (answer == DialogResult.No)
                {
                    SelectLanguage("us");
                    return;
                }

                bool exit = false;
                using var result = new OpenFileDialog { Filter = "Zelda 3 ROM (*.sfc)|*.sfc" };
                while (!exit)
                {
                    if (result.ShowDialog(this) == DialogResult.OK)
                    {
                        using var pf = new progressForm();
                        var hashCheck = pf.checkHash(result.FileName, language.abbreviated);
                        if (hashCheck.success)
                        {
                            File.Copy(result.FileName, Path.Combine(Program.repoDir, language.full.ToLower() + ".sfc"), true);
                            exit = true;
                        }
                        else
                        {
                            answer = Lang.Show("ROM hash is not valid for the " + language.full + " version.\n\n" +
                                "The hash of the file selected is " + hashCheck.yourHash + ".\n\n" +
                                "The correct hash is " + hashCheck.hash + ".\n\n" +
                                "Would you like to select another?", "Invalid ROM Hash", MessageBoxButtons.YesNo, MessageBoxIcon.Error);
                            if (answer == DialogResult.No)
                            {
                                SelectLanguage("us");
                                return;
                            }
                        }
                    }
                    else
                    {
                        // nessuna ROM scelta: si torna alla lingua di prima
                        SelectLanguage(loadedLanguage);
                        return;
                    }
                }

                if (runProcess("cmd.exe", "/C cd .\\assets && .\\python.exe restool.py --extract-dialogue -r " + language.full.ToLower() + ".sfc"))
                {
                    Lang.Show("Error occurred while extracting dialog.\n\nPlease refer to " + Path.Combine(Program.currentDirectory, "zelda3.log") + " for further details.");
                    SelectLanguage(loadedLanguage);
                    return;
                }

                if (CompileLanguages())
                {
                    Lang.Show("Error occurred while generating language files.\n\nPlease refer to " + Path.Combine(Program.currentDirectory, "zelda3.log") + " for further details.");
                    SelectLanguage(loadedLanguage);
                }
            }
        }

        // Le risorse del gioco si compilano sempre con tutte le lingue pronte:
        // scegliendone una nuova (o annullando) non se ne perde nessuna.
        // true se c'e' stato un errore, come runProcess.
        private bool CompileLanguages()
        {
            var langs = IniFile.AvailableLanguages();
            if (langs.Length == 0) return false;
            return runProcess("cmd.exe", @"/C cd .\assets && .\python.exe restool.py --languages=" + string.Join(",", langs));
        }

        // La traduzione italiana sta in un repository a parte: si scarica la prima volta
        // (e a ogni aggiornamento, per le correzioni). Si scrive in un file a parte
        // e si sostituisce solo a download riuscito: senza connessione resta la
        // traduzione che c'era.
        internal static void FetchItalianTranslation(string destination)
        {
            var tmp = destination + ".tmp";
            try
            {
                var bytes = DownloadItalianTranslation();
                if (bytes == null) return;
                File.WriteAllBytes(tmp, bytes);
                File.Move(tmp, destination, true);
            }
            catch
            {
                if (File.Exists(tmp)) File.Delete(tmp);
            }
        }

        // La traduzione italiana attuale (da GitHub, o da un file locale se
        // Program.ItalianTranslation e' un percorso); null senza connessione
        internal static byte[]? DownloadItalianTranslation()
        {
            try
            {
                var source = Program.ItalianTranslation;
                byte[] bytes;
                if (source.StartsWith("http"))
                {
                    using var client = new HttpClient { Timeout = TimeSpan.FromSeconds(20) };
                    bytes = client.GetByteArrayAsync(source).Result;
                }
                else if (File.Exists(source))
                    bytes = File.ReadAllBytes(source);
                else
                    return null;
                return bytes.Length > 0 ? bytes : null;
            }
            catch
            {
                return null;
            }
        }

        public bool runProcess(string filename, string arguments)
        {
            var logFile = Program.currentDirectory + "\\zelda3.log";
            var fileInfo = new FileInfo(logFile);

            if (File.Exists(logFile) && fileInfo.Length > 51200)
            {
                var lines = File.ReadLines(logFile).Skip(10).ToArray();
                File.WriteAllLines(logFile, lines);
            }

            File.AppendAllText(logFile, "\n" + DateTime.Now.ToString() + "\n----------------------------\n");
            File.AppendAllText(logFile, "Executing via " + filename + ":\n " + arguments + "\n");

            var sInfo = new ProcessStartInfo
            {
                FileName = filename,
                Arguments = arguments,
                WorkingDirectory = Program.repoDir,
                RedirectStandardOutput = true,
                RedirectStandardError = true,
                UseShellExecute = false,
                CreateNoWindow = true,
            };

            using var process = new Process { StartInfo = sInfo };
            if (!IsHandleCreated) CreateHandle();

            process.OutputDataReceived += (s, e) => BeginInvoke(new MethodInvoker(() => File.AppendAllText(logFile, e.Data + "\n")));
            process.ErrorDataReceived += (s, e) => BeginInvoke(new MethodInvoker(() => File.AppendAllText(logFile, e.Data + "\n")));

            // Mentre lavora la finestra non accetta clic e tasti: un clic in attesa
            // cambierebbe un'altra scelta (per esempio la lingua) a meta' lavoro
            UseWaitCursor = true;
            bool wasEnabled = Enabled;
            Enabled = false;
            try
            {
                process.Start();
                process.BeginOutputReadLine();
                process.BeginErrorReadLine();
                while (!process.HasExited)
                {
                    Application.DoEvents();
                    Thread.Sleep(15);
                }
            }
            finally
            {
                Enabled = wasEnabled;
                UseWaitCursor = false;
            }

            if (process.ExitCode > 0) return true;

            File.AppendAllText(logFile, "\n");
            return false;
        }
    }
}
