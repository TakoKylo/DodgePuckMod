using SkiaSharp;

/// <summary>Everything printed, painted or pinned up in the gym.</summary>
static class Art
{
    static readonly SKColor Navy = new(34, 52, 104), Red = new(150, 34, 38), Gold = new(214, 164, 46), Cream = new(236, 229, 208), Ink = new(30, 32, 38), Paper = new(238, 236, 228);

    public static Atlas Print()
    {
        var a = new Atlas(2048);

        // ---- felt banners, 1.5 m x 2.6 m. The point at the bottom is cut by the model. ----
        Banner(a, "banner1", "DODGEBALL", Navy, Gold, Cream, (c, w) =>
        {
            Atlas.Text(c, "CITY", "Graduate", new SKRect(60, 104, w - 60, 150), Cream);
            Atlas.Text(c, "CHAMPIONS", "Graduate", new SKRect(34, 162, w - 34, 200), Cream);
            Atlas.Text(c, "1994", "Graduate", new SKRect(44, 224, w - 44, 300), Gold);
        });
        Banner(a, "banner2", "DODGEBALL", Red, Cream, Cream, (c, w) =>
        {
            Atlas.Text(c, "REGIONAL", "Graduate", new SKRect(36, 104, w - 36, 142), Cream);
            Atlas.Text(c, "FINALISTS", "Graduate", new SKRect(36, 154, w - 36, 192), Cream);
            Atlas.Text(c, "1999", "Graduate", new SKRect(44, 220, w - 44, 296), Cream);
        });
        Banner(a, "banner3", "DODGEBALL", Cream, Navy, Navy, (c, w) =>
        {
            Atlas.Text(c, "LEAGUE", "Graduate", new SKRect(50, 100, w - 50, 140), Navy);
            Atlas.Text(c, "CHAMPIONS", "Graduate", new SKRect(34, 150, w - 34, 184), Navy);
            // Years were sewn on as they were won, and not by the same person.
            Atlas.Write(c, "2003", "Graduate", w / 2f, 232, 40, Red, SKTextAlign.Center);
            Atlas.Write(c, "2004", "Graduate", w / 2f + 2, 275, 40, Red, SKTextAlign.Center);
            c.Save(); c.RotateDegrees(-2.2f, w / 2f, 318);
            Atlas.Write(c, "2008", "Graduate", w / 2f - 3, 319, 41, Navy, SKTextAlign.Center);
            c.Restore();
        });
        Banner(a, "banner4", "SPORTS DAY", Gold, Navy, Navy, (c, w) =>
        {
            Atlas.Text(c, "TUG OF WAR", "Graduate", new SKRect(32, 104, w - 32, 142), Navy);
            Atlas.Text(c, "3RD", "Graduate", new SKRect(62, 162, w - 62, 238), Navy);
            Atlas.Text(c, "PLACE 2011", "Graduate", new SKRect(40, 262, w - 40, 296), Navy);
        });
        Banner(a, "banner5", "DODGEBALL", Navy, Cream, Gold, (c, w) =>
        {
            Atlas.Text(c, "UNDEFEATED", "Graduate", new SKRect(30, 106, w - 30, 142), Cream);
            Atlas.Text(c, "14-0", "Graduate", new SKRect(40, 166, w - 40, 236), Gold);
            Atlas.Text(c, "SEASON 2016", "Graduate", new SKRect(36, 262, w - 36, 294), Cream);
        });
        Banner(a, "banner6", "DODGEBALL", Red, Gold, Gold, (c, w) =>
        {
            Atlas.Text(c, "CITY", "Graduate", new SKRect(60, 104, w - 60, 150), Gold);
            Atlas.Text(c, "CHAMPIONS", "Graduate", new SKRect(34, 162, w - 34, 200), Gold);
            Atlas.Text(c, "2022", "Graduate", new SKRect(44, 224, w - 44, 300), Cream);
        });

        // ---- hand-painted paper, hung on the railing ----
        PaperBanner(a, "paper1", new SKColor(242, 240, 232), c =>
        {
            Atlas.Text(c, "GO BLUE!", "Marker", new SKRect(60, 26, 560, 168), new SKColor(30, 62, 150));
            Brush(c, new SKColor(30, 62, 150), 10, 74, 176, 300, 186, 548, 172);
            BallDrawing(c, 640, 96, 56, true);
        });
        PaperBanner(a, "paper2", new SKColor(244, 226, 150), c =>
        {
            BallDrawing(c, 78, 98, 50, true);
            Atlas.Text(c, "LET'S GO RED", "Marker", new SKRect(150, 34, 690, 158), new SKColor(168, 28, 34));
            Brush(c, new SKColor(168, 28, 34), 8, 170, 172, 420, 180, 676, 168);
        });
        PaperBanner(a, "paper3", new SKColor(196, 164, 118), c =>
        {
            Atlas.Text(c, "DODGE THIS", "Marker", new SKRect(40, 34, 520, 160), new SKColor(244, 242, 236));
            BallDrawing(c, 660, 94, 48, true);
            foreach (int k in new[] { 0, 1, 2 }) Brush(c, new SKColor(244, 242, 236), 6, 590 - k * 3, 62 + k * 30, 572, 62 + k * 31, 548 + k * 4, 62 + k * 32);
        });

        // ---- signs ----
        a.Add("exit", 220, 104, (c, w, h) =>
        {
            c.Clear(new SKColor(246, 244, 238));
            Atlas.Text(c, "EXIT", "BarlowBold", new SKRect(26, 20, w - 26, h - 20), new SKColor(214, 24, 20));
        });
        a.Add("skates", 330, 226, (c, w, h) =>
        {
            c.Clear(new SKColor(244, 243, 236));
            using var edge = Atlas.Line(new SKColor(186, 32, 32), 9); c.DrawRoundRect(12, 12, w - 24, h - 24, 14, 14, edge);
            Atlas.Text(c, "NO SKATES", "BarlowBold", new SKRect(36, 38, w - 36, 104), new SKColor(186, 32, 32));
            Atlas.Text(c, "ON THE GYM FLOOR", "BarlowBold", new SKRect(36, 122, w - 36, 152), Ink);
            Atlas.Text(c, "THIS MEANS YOU", "BarlowMedium", new SKRect(76, 168, w - 76, 188), Ink);
            Screws(c, w, h, 24); Atlas.Grain(c, w, h, 5, 0.07f, 0.008f);
        });
        a.Add("rules", 300, 424, (c, w, h) =>
        {
            c.Clear(new SKColor(242, 240, 232));
            using (var top = Atlas.Fill(Navy)) c.DrawRect(0, 0, w, 76, top);
            Atlas.Text(c, "GYM RULES", "BarlowBold", new SKRect(24, 20, w - 24, 58), Cream);
            string[] rules = ["1. Clean shoes only", "2. No food, no drinks, no gum", "3. Hit means out. Be honest", "4. Throw below the shoulders", "5. No hanging on the rims", "6. Put the balls back", "7. The teacher is always right"];
            for (int i = 0; i < rules.Length; i++) Atlas.Write(c, rules[i], "BarlowMedium", 24, 116 + i * 40, 20, Ink);
            // Someone had something to add.
            c.Save(); c.RotateDegrees(-4, 150, 400);
            Atlas.Write(c, "8. have fun", "Marker", 30, 405, 21, new SKColor(38, 66, 160));
            c.Restore();
            Screws(c, w, h, 14); Atlas.Grain(c, w, h, 6, 0.07f, 0.008f);
        });
        a.Add("tryouts", 260, 360, (c, w, h) =>
        {
            c.Clear(new SKColor(206, 60, 46));
            using (var sun = Atlas.Fill(new SKColor(240, 186, 70))) c.DrawCircle(w / 2f, 214, 84, sun);
            BallDrawing(c, w / 2f, 214, 58);
            Atlas.Text(c, "DODGEBALL", "Slab", new SKRect(18, 22, w - 18, 64), Cream);
            Atlas.Text(c, "TRYOUTS", "Slab", new SKRect(42, 76, w - 42, 116), Cream);
            Atlas.Text(c, "TUESDAY 3:30", "BarlowBold", new SKRect(28, 304, w - 28, 330), Cream);
            Atlas.Grain(c, w, h, 7, 0.07f, 0.008f);
        });
        a.Add("notices", 560, 360, NoticeBoard);
        a.Add("tally", 360, 250, (c, w, h) =>
        {
            c.Clear(new SKColor(240, 243, 244));
            using (var smear = Atlas.Fill(new SKColor(120, 140, 170, 22))) { c.Save(); c.RotateDegrees(-9); c.DrawOval(150, 190, 150, 26, smear); c.DrawOval(80, 110, 90, 18, smear); c.Restore(); }
            var blue = new SKColor(28, 60, 160); var red = new SKColor(190, 30, 34);
            Atlas.Write(c, "BLUE", "Marker", 30, 58, 38, blue); Atlas.Write(c, "RED", "Marker", 216, 58, 38, red);
            using (var line = Atlas.Line(Ink, 4)) { c.DrawLine(180, 22, 176, 206, line); c.DrawLine(22, 72, 338, 68, line); }
            Tally(c, 36, 92, 9, blue); Tally(c, 206, 92, 8, red);
            Atlas.Write(c, "next: winner stays on", "Marker", 30, 232, 17, Ink);
        });
        a.Add("equipment", 260, 64, (c, w, h) => { c.Clear(Navy); Atlas.Text(c, "EQUIPMENT ROOM", "BarlowBold", new SKRect(20, 18, w - 20, h - 18), Cream); Atlas.Grain(c, w, h, 8, 0.07f, 0.008f); });
        a.Add("lockers", 260, 64, (c, w, h) => { c.Clear(Navy); Atlas.Text(c, "LOCKER ROOMS", "BarlowBold", new SKRect(20, 18, w - 20, h - 18), Cream); Atlas.Grain(c, w, h, 9, 0.07f, 0.008f); });
        a.Add("push", 120, 40, (c, w, h) => { c.Clear(new SKColor(176, 180, 184)); Atlas.Text(c, "PUSH", "BarlowBold", new SKRect(20, 9, w - 20, h - 9), Ink); });
        a.Add("aid", 96, 96, (c, w, h) =>
        {
            c.Clear(new SKColor(240, 240, 236)); using var green = Atlas.Fill(new SKColor(22, 120, 66));
            c.DrawRoundRect(5, 5, w - 10, h - 10, 8, 8, green); using var white = Atlas.Fill(new SKColor(240, 240, 236));
            c.DrawRect(40, 20, 16, 56, white); c.DrawRect(20, 40, 56, 16, white);
        });
        a.Add("fire", 96, 96, (c, w, h) =>
        {
            c.Clear(new SKColor(196, 26, 24)); using var white = Atlas.Fill(new SKColor(244, 240, 236));
            c.DrawRoundRect(36, 30, 24, 50, 7, 7, white); c.DrawRect(42, 18, 12, 14, white);
            using var hose = Atlas.Line(new SKColor(244, 240, 236), 5); using var path = new SKPath(); path.MoveTo(50, 22); path.CubicTo(78, 20, 74, 40, 72, 58); c.DrawPath(path, hose);
        });

        // ---- things with a face ----
        a.Add("clock", 256, 256, (c, w, h) =>
        {
            c.Clear(new SKColor(240, 239, 232));
            using var ink = Atlas.Line(Ink, 3); ink.StrokeCap = SKStrokeCap.Butt; using var thick = Atlas.Line(Ink, 7); thick.StrokeCap = SKStrokeCap.Butt;
            for (int i = 0; i < 60; i++)
            {
                double t = Math.PI * 2 * i / 60; float x = (float)Math.Sin(t), y = -(float)Math.Cos(t);
                c.DrawLine(128 + x * 118, 128 + y * 118, 128 + x * (i % 5 == 0 ? 104 : 111), 128 + y * (i % 5 == 0 ? 104 : 111), i % 5 == 0 ? thick : ink);
            }
            for (int i = 1; i <= 12; i++)
            {
                double t = Math.PI * 2 * i / 12; float x = 128 + (float)Math.Sin(t) * 84, y = 128 - (float)Math.Cos(t) * 84;
                Atlas.Text(c, i.ToString(), "BarlowBold", new SKRect(x - 20, y - 14, x + 20, y + 14), Ink, 34);
            }
            Atlas.Write(c, "SCHOOL TIME CO.", "BarlowMedium", 128, 172, 10, new SKColor(90, 90, 90), SKTextAlign.Center);
        });
        a.Add("backboard", 512, 300, (c, w, h) =>
        {
            c.Clear(new SKColor(238, 238, 232));
            using var line = Atlas.Line(new SKColor(182, 40, 34), 15); line.StrokeJoin = SKStrokeJoin.Miter;
            c.DrawRect(12, 12, w - 24, h - 24, line);
            c.DrawRect(w / 2f - 83, 118, 166, 128, line);
            Marks(c, w, h, 31, 46, new SKColor(110, 80, 60));
            Atlas.Grain(c, w, h, 10, 0.07f, 0.008f);
        });
        a.Add("flip", 300, 170, (c, w, h) =>
        {
            c.Clear(new SKColor(36, 38, 44));
            void Card(float x, string s, SKColor back) { using var fill = Atlas.Fill(back); c.DrawRoundRect(x, 24, 58, 112, 4, 4, fill); Atlas.Text(c, s, "BarlowBold", new SKRect(x + 6, 40, x + 52, 120), Cream, 92); using var fold = Atlas.Line(new SKColor(0, 0, 0, 90), 2); c.DrawLine(x, 80, x + 58, 80, fold); }
            Card(16, "0", Navy); Card(80, "9", Navy); Card(162, "0", Red); Card(226, "8", Red);
            Atlas.Text(c, "HOME", "BarlowBold", new SKRect(40, 144, 116, 160), Cream); Atlas.Text(c, "GUEST", "BarlowBold", new SKRect(186, 144, 262, 160), Cream);
        });
        a.Add("grille", 128, 128, (c, w, h) =>
        {
            c.Clear(new SKColor(182, 184, 184)); using var dark = Atlas.Fill(new SKColor(40, 42, 46)); using var lit = Atlas.Fill(new SKColor(206, 208, 208));
            for (int i = 0; i < 9; i++) { c.DrawRect(12, 13 + i * 11.5f, w - 24, 7f, dark); c.DrawRect(12, 20 + i * 11.5f, w - 24, 2f, lit); }
        });
        a.Add("tape", 128, 40, (c, w, h) =>
        {
            c.Clear(new SKColor(150, 153, 156)); using var thread = Atlas.Line(new SKColor(128, 131, 135), 1);
            for (int i = 0; i < 32; i++) c.DrawLine(i * 4, 0, i * 4, h, thread);
            for (int i = 0; i < 6; i++) c.DrawLine(0, i * 7 + 3, w, i * 7 + 4, thread);
            Atlas.Grain(c, w, h, 12, 0.6f, 0.05f);
        });
        a.Add("switch", 40, 40, (c, w, h) => { c.Clear(new SKColor(226, 224, 214)); using var line = Atlas.Line(new SKColor(150, 148, 140), 2); c.DrawRect(5, 5, w - 10, h - 10, line); c.DrawLine(20, 5, 20, 35, line); });
        a.Add("cooler", 64, 64, (c, w, h) => { c.Clear(new SKColor(52, 56, 62)); using var line = Atlas.Line(new SKColor(88, 94, 100), 2); for (int i = 0; i < 9; i++) c.DrawLine(6, 8 + i * 6, w - 6, 8 + i * 6, line); });
        Console.WriteLine($"print atlas {a.Used:P0} used");
        return a;
    }

    public static Letters Painted()
    {
        var l = new Letters(2048, 512);
        foreach (var letter in "DOGEBAL") l.Add(letter.ToString(), letter.ToString(), "Graduate", 190);
        l.Add("five", "DODGE \u00b7 DUCK \u00b7 DIP \u00b7 DIVE \u00b7 DODGE", "Graduate", 104, 0.03f);
        l.Add("blue", "BLUE", "Graduate", 140, 0.06f);
        l.Add("red", "RED", "Graduate", 140, 0.06f);
        return l;
    }

    static void Banner(Atlas a, string name, string heading, SKColor cloth, SKColor border, SKColor title, Action<SKCanvas, float> rest) => a.Add(name, 240, 416, (c, w, h) =>
    {
        c.Clear(cloth);
        using var path = new SKPath();
        path.MoveTo(11, 11); path.LineTo(w - 11, 11); path.LineTo(w - 11, 349); path.LineTo(w / 2f, 401); path.LineTo(11, 349); path.Close();
        using (var line = Atlas.Line(border, 8)) { line.StrokeJoin = SKStrokeJoin.Miter; c.DrawPath(path, line); }
        Atlas.Text(c, heading, "Graduate", new SKRect(28, 40, w - 28, 74), title);
        using (var rule = Atlas.Fill(border)) c.DrawRect(40, 85, w - 80, 4, rule);
        rest(c, w);
        Atlas.Grain(c, w, h, name[^1], 0.08f, 0.006f);
    });

    static void PaperBanner(Atlas a, string name, SKColor paper, Action<SKCanvas> draw) => a.Add(name, 736, 200, (c, w, h) =>
    {
        c.Clear(paper);
        draw(c);
        Atlas.Grain(c, w, h, name[^1], 0.1f, 0.005f);
        // It was folded.
        using var fold = Atlas.Line(new SKColor(0, 0, 0, 20), 2); using var lit = Atlas.Line(new SKColor(255, 255, 255, 60), 2);
        foreach (float x in new[] { 184f, 368f, 552f }) { c.DrawLine(x, 0, x + 1, h, fold); c.DrawLine(x + 2, 0, x + 3, h, lit); }
    });

    static void Brush(SKCanvas c, SKColor color, float width, float x0, float y0, float x1, float y1, float x2, float y2)
    {
        using var pen = Atlas.Line(color, width); using var path = new SKPath();
        path.MoveTo(x0, y0); path.QuadTo(x1, y1, x2, y2); c.DrawPath(path, pen);
        pen.StrokeWidth = width * 0.4f; using var again = new SKPath(); again.MoveTo(x0 + 12, y0 + width * 0.8f); again.QuadTo(x1, y1 + width, x2 - 20, y2 + width * 0.7f); c.DrawPath(again, pen);
    }

    /// <summary>A dodgeball as someone would paint it.</summary>
    /// <summary>The ball. Brushed: as someone paints it on paper, without weave and seam.</summary>
    static void BallDrawing(SKCanvas c, float x, float y, float r, bool brushed = false)
    {
        using var red = Atlas.Fill(new SKColor(186, 44, 36)); using var line = Atlas.Line(new SKColor(44, 30, 30), r * 0.09f); using var shine = Atlas.Line(new SKColor(244, 214, 200), r * 0.1f);
        c.DrawCircle(x, y, r, red); c.DrawCircle(x + r * 0.02f, y - r * 0.01f, r, line);
        if (brushed)
        {
            c.DrawArc(SKRect.Create(x - r * 0.66f, y - r * 0.66f, r * 1.32f, r * 1.32f), 190, 62, false, shine);
            return;
        }
        using var weave = Atlas.Line(new SKColor(120, 22, 20), r * 0.055f);
        c.Save(); using var round = new SKPath(); round.AddCircle(x, y, r * 0.93f); c.ClipPath(round, antialias: true);
        for (int i = -2; i <= 2; i++) for (int j = -2; j <= 2; j++) for (int k = -1; k <= 1; k++)
        {
            float cx = x + i * r * 0.42f, cy = y + j * r * 0.42f, d = k * r * 0.11f, l = r * 0.13f;
            if (((i + j) & 1) == 0) c.DrawLine(cx - l, cy + d, cx + l, cy + d, weave); else c.DrawLine(cx + d, cy - l, cx + d, cy + l, weave);
        }
        c.Restore();
        using var seam = new SKPath(); seam.MoveTo(x - r * 0.98f, y + r * 0.12f); seam.QuadTo(x, y + r * 0.42f, x + r * 0.98f, y + r * 0.08f); c.DrawPath(seam, line);
        c.DrawArc(SKRect.Create(x - r * 0.72f, y - r * 0.72f, r * 1.44f, r * 1.44f), 195, 50, false, shine);
    }

    static void Screws(SKCanvas c, float w, float h, float inset)
    {
        using var head = Atlas.Fill(new SKColor(150, 150, 146)); using var slot = Atlas.Line(new SKColor(90, 90, 88), 1.5f);
        foreach (var (x, y) in new[] { (inset, inset), (w - inset, inset), (inset, h - inset), (w - inset, h - inset) }) { c.DrawCircle(x, y, 4, head); c.DrawLine(x - 2.5f, y - 1, x + 2.5f, y + 1, slot); }
    }

    static void Marks(SKCanvas c, float w, float h, int seed, int count, SKColor color)
    {
        for (int i = 0; i < count; i++)
        {
            float x = Model.Random(seed, i) * w, y = h * 0.15f + Model.Random(seed + 1, i) * h * 0.8f, r = 12 + Model.Random(seed + 2, i) * 16;
            using var mark = Atlas.Fill(color.WithAlpha((byte)(6 + 14 * Model.Random(seed + 3, i)))); mark.MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 5);
            c.DrawOval(x, y, r, r * 0.85f, mark);
        }
    }

    static void Tally(SKCanvas c, float x, float y, int n, SKColor color)
    {
        using var pen = Atlas.Line(color, 5);
        for (int i = 0; i < n; i++)
        {
            int group = i / 5, k = i % 5; float gx = x + (group % 2) * 66, gy = y + group / 2 * 56;
            float j = Model.Random(i, (int)x) * 5 - 2;
            if (k < 4) c.DrawLine(gx + k * 12 + j, gy + j, gx + k * 12 - 2, gy + 40 + j, pen); else c.DrawLine(gx - 8, gy + 34, gx + 46, gy + 6, pen);
        }
    }

    static void NoticeBoard(SKCanvas c, float w, float h)
    {
        // Cork: dots of a few browns.
        c.Clear(new SKColor(186, 138, 88));
        for (int i = 0; i < 9000; i++)
        {
            float x = Model.Random(i, 71) * w, y = Model.Random(i, 72) * h, r = 0.8f + 2.2f * Model.Random(i, 73); int t = (int)(Model.Random(i, 74) * 3);
            using var dot = Atlas.Fill(t == 0 ? new SKColor(150, 104, 62) : t == 1 ? new SKColor(206, 160, 108) : new SKColor(170, 122, 74)); c.DrawOval(x, y, r, r * 0.7f, dot);
        }
        void Sheet(float x, float y, float sw, float sh, float turn, SKColor color, SKColor pin, Action draw)
        {
            c.Save(); c.Translate(x, y); c.RotateDegrees(turn);
            using (var shadow = Atlas.Fill(new SKColor(0, 0, 0, 70))) { shadow.MaskFilter = SKMaskFilter.CreateBlur(SKBlurStyle.Normal, 3); c.DrawRect(3, 4, sw, sh, shadow); }
            using (var fill = Atlas.Fill(color)) c.DrawRect(0, 0, sw, sh, fill);
            draw();
            using (var head = Atlas.Fill(pin)) c.DrawCircle(sw / 2f, 7, 4.5f, head);
            c.Restore();
        }
        void Text(float x, float y, float width, int lines, int seed) { using var pen = Atlas.Line(new SKColor(70, 72, 80, 190), 2); for (int i = 0; i < lines; i++) c.DrawLine(x, y + i * 8, x + width * (0.55f + 0.45f * Model.Random(seed, i)), y + i * 8, pen); }
        Sheet(26, 26, 118, 158, -2, Paper, new SKColor(200, 40, 40), () => { Atlas.Write(c, "SCHEDULE", "BarlowBold", 59, 32, 21, Navy, SKTextAlign.Center); using var pen = Atlas.Line(new SKColor(90, 92, 100), 1.5f); for (int i = 0; i <= 6; i++) c.DrawLine(10, 44 + i * 17, 108, 44 + i * 17, pen); for (int i = 0; i <= 3; i++) c.DrawLine(10 + i * 32.7f, 44, 10 + i * 32.7f, 146, pen); });
        Sheet(166, 34, 104, 74, 3, new SKColor(250, 232, 120), new SKColor(40, 90, 190), () => { Atlas.Write(c, "LOST:", "Marker", 10, 30, 19, Ink); Atlas.Write(c, "1 left shoe", "Marker", 10, 56, 15, Ink); });
        Sheet(162, 128, 126, 168, 1, new SKColor(206, 60, 46), new SKColor(240, 200, 60), () => { Atlas.Text(c, "TRYOUTS", "Slab", new SKRect(10, 18, 116, 42), Cream); BallDrawing(c, 63, 92, 36); Atlas.Text(c, "TUE 3:30", "BarlowBold", new SKRect(24, 140, 102, 156), Cream); });
        Sheet(308, 24, 112, 146, -1, Paper, new SKColor(40, 140, 70), () => { Atlas.Write(c, "SIGN UP", "BarlowBold", 56, 32, 21, Red, SKTextAlign.Center); string[] names = ["Moe", "Pat", "Sam", "Alex", "Jo", "Kim"]; for (int i = 0; i < 6; i++) { Atlas.Write(c, names[i], "Marker", 16 + 3 * Model.Random(i, 5), 56 + i * 15, 12, new SKColor(40, 60, (byte)(120 + 20 * i))); using var pen = Atlas.Line(new SKColor(120, 120, 126), 1); c.DrawLine(12, 59 + i * 15, 100, 59 + i * 15, pen); } });
        Sheet(436, 40, 98, 126, 4, new SKColor(196, 222, 236), new SKColor(200, 40, 40), () => Text(12, 30, 74, 11, 3));
        Sheet(28, 206, 116, 128, 2, new SKColor(222, 236, 206), new SKColor(230, 150, 40), () => { Atlas.Write(c, "BAKE SALE", "BarlowBold", 58, 34, 20, Ink, SKTextAlign.Center); Text(14, 52, 88, 8, 9); });
        Sheet(308, 192, 132, 96, -3, Paper, new SKColor(200, 40, 40), () => { Atlas.Write(c, "FOUND:", "Marker", 12, 34, 19, Red); Atlas.Write(c, "1 right shoe", "Marker", 12, 64, 16, Ink); });
        Sheet(452, 190, 84, 138, -2, new SKColor(246, 214, 220), new SKColor(40, 90, 190), () => Text(10, 28, 64, 12, 14));
        Sheet(316, 300, 112, 42, 2, new SKColor(250, 232, 120), new SKColor(40, 140, 70), () => Atlas.Write(c, "gym closed fri", "Marker", 9, 28, 13, Ink));
    }
}
