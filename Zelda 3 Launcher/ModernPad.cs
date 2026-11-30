using System.Drawing.Drawing2D;

namespace Zelda_3_Launcher
{
    // The modern controllers on the Controller side (a controller with LT and
    // RT connected): Xbox, PlayStation (DualSense) and Switch Pro, drawn from
    // scratch with paths. Outline, positions, sizes and colours were measured
    // on front photos (ModernPadShapes.cs); logos are left out. Same frame as
    // the SNES drawing (440 wide, the boxes on the sides); the lines go to the
    // button each box holds
    internal partial class ControllerView
    {
        // Photo pixels -> drawing: the controller 222 high from y 16, centred
        private sealed class PhotoMap
        {
            private readonly float s, cx, top, ox, oy;
            public PhotoMap(short[] outline, float ox, float oy)
            {
                float minX = float.MaxValue, maxX = float.MinValue, minY = float.MaxValue, maxY = float.MinValue;
                for (int i = 0; i < outline.Length; i += 2)
                {
                    minX = Math.Min(minX, outline[i]); maxX = Math.Max(maxX, outline[i]);
                    minY = Math.Min(minY, outline[i + 1]); maxY = Math.Max(maxY, outline[i + 1]);
                }
                s = Math.Min(222f / (maxY - minY), 430f / (maxX - minX));
                cx = (minX + maxX) / 2; top = minY;
                this.ox = ox; this.oy = oy;
            }
            public PointF P(float x, float y) => new(ox + 220 + (x - cx) * s, oy + 16 + (y - top) * s);
            public float L(float r) => r * s;
            public RectangleF C(float x, float y, float r) { var p = P(x, y); return new(p.X - r * s, p.Y - r * s, 2 * r * s, 2 * r * s); }
            public RectangleF R(float x, float y, float w, float h) { var p = P(x, y); return new(p.X, p.Y, w * s, h * s); }
            public PointF[] Pts(params float[] xy) => Enumerable.Range(0, xy.Length / 2).Select(i => P(xy[2 * i], xy[2 * i + 1])).ToArray();
            public GraphicsPath Outline(short[] o)
            {
                var path = new GraphicsPath();
                path.AddClosedCurve(Enumerable.Range(0, o.Length / 2).Select(i => P(o[2 * i], o[2 * i + 1])).ToArray(), 0.25f);
                return path;
            }
        }

        private static Color Hex(int rgb) => Color.FromArgb(rgb >> 16 & 255, rgb >> 8 & 255, rgb & 255);

        // Where each pad button is, in the photo: point and radius
        private static (float x, float y, float r) PhotoButton(MyController.Family f, string key)
        {
            var k = key.ToLowerInvariant();
            switch (f)
            {
                case MyController.Family.PlayStation:
                    return k switch
                    {
                        "y" => (1215, 177, 48), "b" => (1325, 287, 48), "a" => (1215, 395, 48), "x" => (1105, 287, 48),
                        "dpadup" => (285, 215, 0), "dpaddown" => (285, 359, 0), "dpadleft" => (213, 287, 0), "dpadright" => (357, 287, 0),
                        "back" => (400, 122, 17), "start" => (1100, 122, 17), "guide" => (750, 478, 28),
                        "l3" => (510, 490, 60), "r3" => (990, 490, 60),
                        "lb" or "l1" => (282, 30, 0), "rb" or "r1" => (1215, 30, 0),
                        _ => (750, 300, 0),
                    };
                case MyController.Family.Nintendo:
                    // SDL names Nintendo buttons by their label: A is on the right
                    return k switch
                    {
                        "x" => (1175, 497, 57), "a" => (1292, 597, 57), "b" => (1175, 700, 57), "y" => (1058, 597, 57),
                        "dpadup" => (588, 727, 0), "dpaddown" => (588, 877, 0), "dpadleft" => (513, 802, 0), "dpadright" => (663, 802, 0),
                        "back" => (622, 483, 32), "start" => (972, 483, 32), "guide" => (885, 598, 33),
                        "l3" => (400, 598, 60), "r3" => (972, 805, 60),
                        "lb" or "l1" => (400, 335, 0), "rb" or "r1" => (1200, 335, 0),
                        _ => (800, 700, 0),
                    };
                default:
                    return k switch
                    {
                        "y" => (1122, 182, 50), "b" => (1220, 280, 50), "a" => (1122, 377, 50), "x" => (1022, 277, 50),
                        "dpadup" => (560, 437, 0), "dpaddown" => (560, 587, 0), "dpadleft" => (485, 512, 0), "dpadright" => (635, 512, 0),
                        "back" => (645, 275, 33), "start" => (855, 275, 33), "guide" => (750, 135, 57),
                        "l3" => (380, 275, 55), "r3" => (940, 490, 55),
                        "lb" or "l1" => (370, 50, 0), "rb" or "r1" => (1130, 50, 0),
                        _ => (750, 300, 0),
                    };
            }
        }

        private static short[] OutlineOf(MyController.Family f) => f switch
        {
            MyController.Family.PlayStation => kPlayStationOutline,
            MyController.Family.Nintendo => kSwitchOutline,
            _ => kXboxOutline,
        };

        private void PaintModern(Graphics g, MyController.Family f)
        {
            float ox = PadLeft, oy = kTop;
            var outline = OutlineOf(f);
            var m = new PhotoMap(outline, ox, oy);
            using var body = m.Outline(outline);
            var bounds = body.GetBounds();

            // LT and RT floating above the shoulders, as on the SNES drawing
            var (lbx, _, _) = PhotoButton(f, "lb");
            var (rbx, _, _) = PhotoButton(f, "rb");
            float trigL = m.P(lbx, 0).X - ox - kTrigW / 2, trigR = m.P(rbx, 0).X - ox - kTrigW / 2;
            var (tabFill, tabText) = f switch
            {
                MyController.Family.PlayStation => (Hex(0x1a1d26), Hex(0xd0d3da)),
                MyController.Family.Nintendo => (Hex(0xd9dadc), Hex(0x3a3c40)),
                _ => (Hex(0x3f3f3f), Hex(0xc8c8c8)),
            };
            // keyboard: the names of the boxes (LT/RT), on the controller its own
            foreach (var (x, name) in new[] { (trigL, padMode ? MyController.PadLabel("LT") : "LT"), (trigR, padMode ? MyController.PadLabel("RT") : "RT") })
            {
                const float rt = 13, rb = 5;
                using var path = new GraphicsPath();
                var r = new RectangleF(ox + x, oy + kTrigY, kTrigW, kTrigH);
                path.AddArc(r.Left, r.Top, 2 * rt, 2 * rt, 180, 90);
                path.AddArc(r.Right - 2 * rt, r.Top, 2 * rt, 2 * rt, 270, 90);
                path.AddArc(r.Right - 2 * rb, r.Bottom - 2 * rb, 2 * rb, 2 * rb, 0, 90);
                path.AddArc(r.Left, r.Bottom - 2 * rb, 2 * rb, 2 * rb, 90, 90);
                path.CloseFigure();
                using var fill = new LinearGradientBrush(r, ControlPaint.Light(tabFill, 0.15f), tabFill, 90f);
                g.FillPath(fill, path);
                using var pen = new Pen(Color.FromArgb(120, Color.Black), 1.2f);
                g.DrawPath(pen, path);
                TextRenderer.DrawText(g, name, Theme.Bold, Rectangle.Round(r), tabText,
                    TextFormatFlags.HorizontalCenter | TextFormatFlags.VerticalCenter | TextFormatFlags.NoPadding);
            }

            switch (f)
            {
                case MyController.Family.PlayStation: PaintDualSense(g, m, body, bounds); break;
                case MyController.Family.Nintendo: PaintSwitchPro(g, m, body, bounds); break;
                default: PaintXbox(g, m, body, bounds); break;
            }

            // Lines from the boxes to the button of their function, fixed
            // whatever key or button the box holds (only its text changes); a
            // box with nothing has no line. Controller: the default buttons of
            // zelda3.ini (SNES A = east button); keyboard on the Switch Pro
            // drawing: the letters, which sit where the SNES has them
            string[] function = padMode
                ? new[] { "DpadUp", "DpadDown", "DpadLeft", "DpadRight", "Back", "Start", "B", "A", "Y", "X", "Lb", "Rb" }
                : new[] { "DpadUp", "DpadDown", "DpadLeft", "DpadRight", "Back", "Start", "A", "B", "X", "Y", "Lb", "Rb" };
            var boxes = Enumerable.Range(0, 6).SelectMany(row => new[] { (Chips[kLeft[row]], Lang.T(Names[kLeft[row]]), true, function[kLeft[row]]),
                (Chips[kRight[row]], Lang.T(Names[kRight[row]]), false, function[kRight[row]]) })
                .Concat(new[] { (LT, LT.Caption, true, "LT"), (RT, RT.Caption, false, "RT") });
            var dots = new List<(PointF p, KeyChip chip)>();
            foreach (var (chip, text, left, own) in boxes)
            {
                var start = new PointF(left ? chip.Right + 2 : chip.Left - 2, chip.Top + chip.Height / 2f);
                var elbow = new PointF(left ? ox + 14 : ox + kPadW - 14, start.Y);
                if (!chip.Visible) continue;
                var key = chip.Key.Trim().Length == 0 ? "" : own.ToLowerInvariant();
                if (key.Length == 0)
                {
                    DrawLead(g, chip, Array.Empty<PointF>(), text, left);
                    continue;
                }
                PointF end;
                if (key is "lt" or "rt")
                    end = key == "lt" ? new PointF(ox + trigL, oy + kTrigY + kTrigH / 2) : new PointF(ox + trigR + kTrigW, oy + kTrigY + kTrigH / 2);
                else
                {
                    var (bx, by, br) = PhotoButton(f, key);
                    var center = m.P(bx, by);
                    float radius = m.L(br), dx = elbow.X - center.X, dy = elbow.Y - center.Y, len = MathF.Max(1, MathF.Sqrt(dx * dx + dy * dy));
                    end = new PointF(center.X + dx / len * radius, center.Y + dy / len * radius);
                }
                DrawLead(g, chip, new[] { start, elbow, end }, text, left);
                dots.Add((end, chip));
            }
            foreach (var (p, chip) in dots)
            {
                bool lit = chip == hot || chip.Hot;
                using var dot = new SolidBrush(lit ? Theme.AccentLight : Theme.Text);
                using var ring = new Pen(Theme.Back, 1.5f);
                g.FillEllipse(dot, p.X - 3.5f, p.Y - 3.5f, 7, 7);
                g.DrawEllipse(ring, p.X - 3.5f, p.Y - 3.5f, 7, 7);
            }
        }

        // Vertical gradient through several colours
        private static LinearGradientBrush Vertical(RectangleF r, params (float at, int rgb)[] stops)
        {
            var b = new LinearGradientBrush(new RectangleF(r.X, r.Y - 1, r.Width, r.Height + 2), Color.Black, Color.Black, 90f);
            b.InterpolationColors = new ColorBlend { Positions = stops.Select(s => s.at).ToArray(), Colors = stops.Select(s => Hex(s.rgb)).ToArray() };
            return b;
        }

        // Round button lit from the top left: centre colour, edge colour
        private static void Disc(Graphics g, RectangleF r, int centre, int edge)
        {
            using var path = new GraphicsPath();
            path.AddEllipse(r);
            using var b = new PathGradientBrush(path)
            {
                CenterPoint = new PointF(r.X + r.Width * 0.42f, r.Y + r.Height * 0.38f),
                CenterColor = Hex(centre), SurroundColors = new[] { Hex(edge) },
            };
            g.FillPath(b, path);
        }

        private static void Ring(Graphics g, RectangleF r, Color c, float width)
        {
            using var pen = new Pen(c, width);
            g.DrawEllipse(pen, r);
        }

        private static GraphicsPath RoundRect(RectangleF r, float radius)
        {
            var p = new GraphicsPath();
            float d = Math.Min(2 * radius, Math.Min(r.Width, r.Height));
            p.AddArc(r.X, r.Y, d, d, 180, 90);
            p.AddArc(r.Right - d, r.Y, d, d, 270, 90);
            p.AddArc(r.Right - d, r.Bottom - d, d, d, 0, 90);
            p.AddArc(r.X, r.Bottom - d, d, d, 90, 90);
            p.CloseFigure();
            return p;
        }

        // A plus-shaped D-pad: arms of half length a and width w (photo units)
        private static GraphicsPath Cross(PhotoMap m, float cx, float cy, float a, float w, float round)
        {
            var p = new GraphicsPath { FillMode = FillMode.Winding };
            p.AddPath(RoundRect(m.R(cx - a, cy - w / 2, 2 * a, w), m.L(round)), false);
            p.AddPath(RoundRect(m.R(cx - w / 2, cy - a, w, 2 * a), m.L(round)), false);
            return p;
        }

        private static void Letter(Graphics g, string t, RectangleF r, Color c, float px, FontStyle style)
        {
            using var font = new Font("Segoe UI", px, style, GraphicsUnit.Pixel);
            using var b = new SolidBrush(c);
            using var sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center };
            g.TextRenderingHint = System.Drawing.Text.TextRenderingHint.AntiAliasGridFit;
            g.DrawString(t, font, b, new RectangleF(r.X, r.Y + px * 0.04f, r.Width, r.Height), sf);
        }

        // ---- Xbox -------------------------------------------------------------
        private static void PaintXbox(Graphics g, PhotoMap m, GraphicsPath body, RectangleF bounds)
        {
            // shoulders: the whole outline in their grey, then the body over it
            using (var b = Vertical(bounds, (0, 0x4a4a4a), (1, 0x2a2a2a))) g.FillPath(b, body);
            var clip = g.Clip;
            g.SetClip(body, CombineMode.Intersect);
            using (var front = new GraphicsPath())
            {
                front.AddCurve(m.Pts(150, 175, 230, 125, 300, 92, 400, 60, 500, 37, 600, 33, 750, 32, 900, 33, 1000, 37, 1100, 60, 1200, 92, 1270, 125, 1350, 175));
                front.AddLines(m.Pts(1600, 1200, -100, 1200));
                front.CloseFigure();
                using var b = Vertical(bounds, (0, 0x505050), (0.25f, 0x3c3c3c), (0.6f, 0x2c2c2c), (1, 0x1a1a1a));
                g.FillPath(b, front);
                using var edge = new Pen(Color.FromArgb(90, Color.Black), m.L(4));
                g.DrawPath(edge, front);
            }
            g.Clip = clip;
            using (var pen = new Pen(Hex(0x0c0c0c), 1.4f)) g.DrawPath(pen, body);

            // sticks: dark socket, knurled ring, concave cap
            foreach (var (x, y) in new[] { (380f, 275f), (940f, 490f) })
            {
                Disc(g, m.C(x, y, 102), 0x202020, 0x0c0c0c);
                Disc(g, m.C(x, y, 84), 0x5a5a5a, 0x3a3a3a);
                using (var knurl = new Pen(Hex(0x2a2a2a), m.L(12)) { DashPattern = new[] { 0.35f, 0.35f } })
                    g.DrawEllipse(knurl, m.C(x, y, 74));
                Disc(g, m.C(x, y, 58), 0x2f2f2f, 0x474747);
                Ring(g, m.C(x, y, 58), Color.FromArgb(110, Color.Black), 1f);
            }

            // D-pad in its round well
            Disc(g, m.C(560, 512, 116), 0x1c1c1c, 0x2e2e2e);
            Ring(g, m.C(560, 512, 116), Hex(0x4a4a4a), m.L(6));
            using (var cross = Cross(m, 560, 512, 106, 78, 10))
            {
                using var b = Vertical(m.R(454, 406, 212, 212), (0, 0x3a3a3a), (1, 0x1e1e1e));
                g.FillPath(b, cross);
                using var pen = new Pen(Hex(0x101010), 1f);
                g.DrawPath(pen, cross);
            }
            using (var hub = new SolidBrush(Hex(0x323232))) g.FillRectangle(hub, m.R(521, 473, 78, 78));

            // View, Menu and Share
            foreach (var (x, y) in new[] { (645f, 275f), (855f, 275f) })
            {
                Disc(g, m.C(x, y, 34), 0x3c3c3c, 0x1e1e1e);
                Ring(g, m.C(x, y, 34), Hex(0x0e0e0e), 1f);
            }
            using (var share = RoundRect(m.R(708, 333, 84, 46), m.L(23)))
            {
                using var b = Vertical(m.R(708, 333, 84, 46), (0, 0x3c3c3c), (1, 0x1e1e1e));
                g.FillPath(b, share);
                using var pen = new Pen(Hex(0x0e0e0e), 1f);
                g.DrawPath(pen, share);
            }
            using (var ink = new Pen(Hex(0xd0d0d0), Math.Max(1f, m.L(4))))
            {
                g.DrawRectangle(ink, Rectangle.Round(m.R(628, 260, 20, 16)));  // View: two windows
                g.DrawRectangle(ink, Rectangle.Round(m.R(640, 272, 20, 16)));
                for (int i = -1; i <= 1; i++)  // Menu: three lines
                    g.DrawLine(ink, m.P(840, 275 + i * 9), m.P(870, 275 + i * 9));
                g.DrawLines(ink, m.Pts(735, 350, 735, 365, 765, 365, 765, 350));  // Share: tray and arrow
                g.DrawLine(ink, m.P(750, 343), m.P(750, 358));
                g.DrawLines(ink, m.Pts(744, 349, 750, 343, 756, 349));
            }

            // Guide button: white, no logo
            Disc(g, m.C(750, 135, 58), 0xffffff, 0xd2d2d2);
            Ring(g, m.C(750, 135, 58), Hex(0x1a1a1a), 1.2f);

            // A B X Y: glossy black with coloured letters
            foreach (var (x, y, t, c) in new[] { (1122f, 182f, "Y", 0xe2d01c), (1220f, 280f, "B", 0xe0282e), (1022f, 277f, "X", 0x12a0ea), (1122f, 377f, "A", 0x5cbf3c) })
            {
                Disc(g, m.C(x, y, 52), 0x2c2c2c, 0x080808);
                Ring(g, m.C(x, y, 52), Hex(0x4a4a4a), 1f);
                using (var shine = new SolidBrush(Color.FromArgb(40, Color.White)))
                    g.FillEllipse(shine, m.R(x - 30, y - 44, 44, 22));
                Letter(g, t, m.C(x, y, 52), Hex(c), m.L(72), FontStyle.Bold);
            }
        }

        // ---- PlayStation (DualSense) -------------------------------------------
        private static void PaintDualSense(Graphics g, PhotoMap m, GraphicsPath body, RectangleF bounds)
        {
            using (var b = Vertical(bounds, (0, 0xf4f6fb), (0.45f, 0xe6e9f1), (1, 0xc6cad6))) g.FillPath(b, body);
            var clip = g.Clip;
            g.SetClip(body, CombineMode.Intersect);
            // shoulders L1/R1, black, behind the white shell
            foreach (bool left in new[] { true, false })
            {
                float[] pts = { 165, -10, 400, -10, 400, 42, 300, 58, 185, 74, 165, 74 };
                if (!left) for (int i = 0; i < pts.Length; i += 2) pts[i] = 1500 - pts[i];
                using var path = new GraphicsPath();
                path.AddPolygon(m.Pts(pts));
                using var b = Vertical(m.R(165, -10, 235, 84), (0, 0x3a3e48), (0.4f, 0x1a1d26), (1, 0x101218));
                g.FillPath(b, path);
            }
            // black middle around the sticks, down the inner side of the grips
            using (var plate = new GraphicsPath())
            {
                plate.AddLine(m.P(455, 328), m.P(1045, 328));
                plate.AddCurve(m.Pts(1045, 328, 1110, 400, 1170, 500, 1222, 620, 1262, 750, 1292, 880, 1312, 1010));
                plate.AddLine(m.P(1312, 1010), m.P(188, 1010));
                plate.AddCurve(m.Pts(188, 1010, 208, 880, 238, 750, 278, 620, 330, 500, 390, 400, 455, 328));
                plate.CloseFigure();
                using var b = Vertical(m.R(188, 328, 1124, 682), (0, 0x2a2d36), (0.3f, 0x1b1d24), (1, 0x101116));
                g.FillPath(b, plate);
            }
            g.Clip = clip;
            using (var pen = new Pen(Hex(0x9ea3ae), 1.3f)) g.DrawPath(pen, body);

            // touchpad, with the blue light along its sides
            using (var pad = new GraphicsPath())
            {
                pad.AddLine(m.P(452, 36), m.P(1048, 36));
                pad.AddLine(m.P(1048, 36), m.P(1000, 300));
                pad.AddArc(m.C(965, 300, 35), 0, 90);
                pad.AddLine(m.P(965, 335), m.P(535, 335));
                pad.AddArc(m.C(535, 300, 35), 90, 90);
                pad.CloseFigure();
                using var b = Vertical(m.R(452, 36, 596, 299), (0, 0xf3f5fa), (1, 0xdadde6));
                g.FillPath(b, pad);
                using var pen = new Pen(Hex(0xb4b8c3), 1f);
                g.DrawPath(pen, pad);
            }
            foreach (var pts in new[] { m.Pts(446, 48, 470, 180, 492, 300, 512, 330), m.Pts(1054, 48, 1030, 180, 1008, 300, 988, 330) })
            {
                using var glow = new Pen(Color.FromArgb(70, 0x3a, 0x6c, 0xff), m.L(24)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                g.DrawCurve(glow, pts);
                using var light = new Pen(Hex(0x1f55f5), m.L(9)) { StartCap = LineCap.Round, EndCap = LineCap.Round };
                g.DrawCurve(light, pts);
            }

            // Create and Options: small upright pills, with their marks above
            foreach (var x in new[] { 400f, 1100f })
            {
                using var pill = RoundRect(m.R(x - 18, 90, 36, 66), m.L(18));
                using var b = Vertical(m.R(x - 18, 90, 36, 66), (0, 0xffffff), (1, 0xdfe2ea));
                g.FillPath(b, pill);
                using var pen = new Pen(Hex(0x8e939e), 1f);
                g.DrawPath(pen, pill);
            }
            using (var ink = new Pen(Hex(0x8e939e), Math.Max(1f, m.L(4))))
            {
                g.DrawLine(ink, m.P(395, 62), m.P(395, 76));  // Create: rays
                g.DrawLine(ink, m.P(383, 66), m.P(388, 77));
                g.DrawLine(ink, m.P(407, 66), m.P(402, 77));
                for (int i = 0; i < 3; i++) g.DrawLine(ink, m.P(1094, 62 + i * 7), m.P(1112, 62 + i * 7));  // Options
            }

            // D-pad: four separate buttons pointed towards the middle
            for (int dir = 0; dir < 4; dir++)
            {
                using var arm = new GraphicsPath();
                arm.AddLines(m.Pts(250, 158, 320, 158, 332, 170, 332, 232, 285, 270, 238, 232, 238, 170));
                arm.CloseFigure();
                using var rot = new Matrix();
                rot.RotateAt(dir * 90, m.P(285, 287));
                arm.Transform(rot);
                using var b = new SolidBrush(Hex(0xe9ecf2));
                g.FillPath(b, arm);
                using var pen = new Pen(Hex(0x9ea2ac), 1.2f) { LineJoin = LineJoin.Round };
                g.DrawPath(pen, arm);
                using var tri = new GraphicsPath();
                tri.AddPolygon(m.Pts(285, 188, 294, 201, 276, 201));
                tri.Transform(rot);
                using var tb = new SolidBrush(Hex(0x8e929c));
                g.FillPath(tb, tri);
            }

            // sticks: black socket, textured cap
            foreach (var x in new[] { 510f, 990f })
            {
                Disc(g, m.C(x, 490, 96), 0x15171c, 0x0b0c0f);
                Disc(g, m.C(x, 490, 86), 0x343844, 0x1f2229);
                using (var knurl = new Pen(Hex(0x22252d), m.L(16)) { DashPattern = new[] { 0.3f, 0.3f } })
                    g.DrawEllipse(knurl, m.C(x, 490, 74));
                Disc(g, m.C(x, 490, 58), 0x262a33, 0x30343e);
            }
            // speaker holes, the PS button (no logo) and the mute button
            using (var hole = new SolidBrush(Hex(0x06070a)))
            {
                for (int i = 0; i < 6; i++) g.FillEllipse(hole, m.C(692 + i * 23, 381, 6));
                for (int i = 0; i < 5; i++) g.FillEllipse(hole, m.C(704 + i * 23, 405, 6));
            }
            Disc(g, m.C(750, 478, 30), 0x2a2d36, 0x15171c);
            Ring(g, m.C(750, 478, 30), Hex(0x3a3e48), 1f);
            using (var mic = RoundRect(m.R(713, 561, 74, 19), m.L(9)))
            {
                using var b = new SolidBrush(Hex(0x3b3f49));
                g.FillPath(b, mic);
                using var pen = new Pen(Hex(0x8a8f9a), 1f);
                g.DrawPath(pen, mic);
            }

            // triangle, circle, cross, square: white buttons, grey symbols
            foreach (var (x, y, sym) in new[] { (1215f, 177f, 0), (1325f, 287f, 1), (1215f, 395f, 2), (1105f, 287f, 3) })
            {
                Disc(g, m.C(x, y, 49), 0xfdfdff, 0xdadde5);
                Ring(g, m.C(x, y, 49), Hex(0x8a8e98), 1.2f);
                using var pen = new Pen(Hex(0x9fa3ad), Math.Max(1.2f, m.L(5))) { LineJoin = LineJoin.Round };
                switch (sym)
                {
                    case 0: g.DrawPolygon(pen, m.Pts(x, y - 28, x + 27, y + 18, x - 27, y + 18)); break;
                    case 1: g.DrawEllipse(pen, m.C(x, y, 27)); break;
                    case 2: g.DrawLine(pen, m.P(x - 22, y - 22), m.P(x + 22, y + 22)); g.DrawLine(pen, m.P(x + 22, y - 22), m.P(x - 22, y + 22)); break;
                    default: g.DrawRectangle(pen, Rectangle.Round(m.R(x - 23, y - 23, 46, 46))); break;
                }
            }
        }

        // ---- Switch Pro ---------------------------------------------------------
        private static void PaintSwitchPro(Graphics g, PhotoMap m, GraphicsPath body, RectangleF bounds)
        {
            // light shoulders over the whole top, then the dark body over them
            using (var b = Vertical(bounds, (0, 0xe6e7e9), (0.2f, 0xcfd0d3), (1, 0xb8b9bc))) g.FillPath(b, body);
            var clip = g.Clip;
            g.SetClip(body, CombineMode.Intersect);
            using (var front = new GraphicsPath())
            {
                front.AddCurve(m.Pts(150, 520, 210, 430, 260, 380, 330, 348, 450, 330, 600, 322, 800, 320, 1000, 322, 1150, 330, 1270, 348, 1340, 380, 1390, 430, 1450, 520));
                front.AddLines(m.Pts(1700, 1400, -100, 1400));
                front.CloseFigure();
                using var b = Vertical(m.R(0, 320, 1600, 1000), (0, 0x6a6e74), (0.06f, 0x44474c), (0.35f, 0x34363a), (1, 0x232427));
                g.FillPath(b, front);
            }
            g.Clip = clip;
            using (var pen = new Pen(Hex(0x161719), 1.4f)) g.DrawPath(pen, body);
            // seam of the front plate
            using (var seam = new Pen(Color.FromArgb(150, 0x1a, 0x1b, 0x1e), 1f))
                g.DrawCurve(seam, m.Pts(212, 440, 218, 620, 250, 780, 320, 900, 440, 975, 800, 982, 1160, 975, 1280, 900, 1350, 780, 1382, 620, 1388, 440));

            // sticks: wide socket, light ring, grey cap
            foreach (var (x, y) in new[] { (400f, 598f), (972f, 805f) })
            {
                Disc(g, m.C(x, y, 120), 0x38393d, 0x26272a);
                Ring(g, m.C(x, y, 120), Color.FromArgb(120, Color.Black), 1f);
                Disc(g, m.C(x, y, 94), 0x2a2b2e, 0x1d1e21);
                Ring(g, m.C(x, y, 88), Hex(0x8a8e93), Math.Max(1f, m.L(7)));
                Disc(g, m.C(x, y, 74), 0x4a4e52, 0x35383b);
            }

            // D-pad on its raised base, with small arrows
            using (var plateCross = Cross(m, 588, 802, 120, 116, 16))
            {
                using var b = new SolidBrush(Hex(0x1f2023));
                g.FillPath(b, plateCross);
            }
            using (var cross = Cross(m, 588, 802, 110, 98, 12))
            {
                using var b = Vertical(m.R(478, 692, 220, 220), (0, 0x47494e), (1, 0x2f3034));
                g.FillPath(b, cross);
                using var pen = new Pen(Hex(0x18191b), 1f);
                g.DrawPath(pen, cross);
            }
            using (var arrow = new SolidBrush(Hex(0x9a9da2)))
            {
                g.FillPolygon(arrow, m.Pts(588, 724, 597, 738, 579, 738));
                g.FillPolygon(arrow, m.Pts(588, 880, 597, 866, 579, 866));
                g.FillPolygon(arrow, m.Pts(510, 802, 524, 793, 524, 811));
                g.FillPolygon(arrow, m.Pts(666, 802, 652, 793, 652, 811));
            }

            // - and +, Home, Capture and the C button
            foreach (var x in new[] { 622f, 972f })
            {
                Disc(g, m.C(x, 483, 33), 0x55595d, 0x3a3d40);
                Ring(g, m.C(x, 483, 33), Hex(0x1d1e21), 1f);
            }
            using (var ink = new Pen(Hex(0x111214), Math.Max(1.4f, m.L(7))))
            {
                g.DrawLine(ink, m.P(608, 483), m.P(636, 483));
                g.DrawLine(ink, m.P(958, 483), m.P(986, 483));
                g.DrawLine(ink, m.P(972, 469), m.P(972, 497));
            }
            Disc(g, m.C(885, 598, 34), 0x2c2e32, 0x18191c);
            Ring(g, m.C(885, 598, 34), Hex(0x55585d), 1f);
            using (var house = new SolidBrush(Hex(0x8d9095)))
                g.FillPolygon(house, m.Pts(885, 580, 902, 596, 897, 596, 897, 614, 873, 614, 873, 596, 868, 596));
            foreach (var (x, y, c) in new[] { (710f, 600f, false), (798f, 912f, true) })
            {
                using var sq = RoundRect(m.R(x - 30, y - 30, 60, 60), m.L(8));
                using var b = Vertical(m.R(x - 30, y - 30, 60, 60), (0, 0x3a3c40), (1, 0x26272a));
                g.FillPath(b, sq);
                using var pen = new Pen(Hex(0x55585d), 1f);
                g.DrawPath(pen, sq);
                if (c) Letter(g, "C", m.C(x, y, 30), Hex(0x8d9095), m.L(40), FontStyle.Bold);
                else Ring(g, m.C(x, y, 15), Hex(0x55585d), 1f);
            }

            // X A B Y: grey buttons with thin light letters
            foreach (var (x, y, t) in new[] { (1175f, 497f, "X"), (1292f, 597f, "A"), (1175f, 700f, "B"), (1058f, 597f, "Y") })
            {
                Disc(g, m.C(x, y, 58), 0x50545a, 0x35383c);
                Ring(g, m.C(x, y, 58), Hex(0x1c1d20), 1.2f);
                Letter(g, t, m.C(x, y, 58), Hex(0xb9bcc1), m.L(58), FontStyle.Regular);
            }
        }

        // A line from a box to its button and the name beside the box
        private void DrawLead(Graphics g, KeyChip chip, PointF[] line, string text, bool left)
        {
            bool lit = chip == hot || chip.Hot;
            if (line.Length >= 2)
            {
                using (var under = new Pen(Theme.Back, lit ? 4f : 3f) { LineJoin = LineJoin.Round })
                    g.DrawLines(under, line);
                using (var pen = new Pen(lit ? Theme.Accent : Theme.Muted, lit ? 1.6f : 1.2f) { LineJoin = LineJoin.Round })
                    g.DrawLines(pen, line);
            }
            var size = TextRenderer.MeasureText(text, Theme.Body);
            var at = left ? new Point(chip.Left - 10 - size.Width, chip.Top + (chip.Height - size.Height) / 2)
                : new Point(chip.Right + 10, chip.Top + (chip.Height - size.Height) / 2);
            TextRenderer.DrawText(g, text, Theme.Body, at, lit ? Theme.Text : Theme.Muted);
        }
    }
}
