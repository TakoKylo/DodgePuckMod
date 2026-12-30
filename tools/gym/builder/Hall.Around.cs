using System.Numerics;
using static Model;

/// <summary>What stands around the court: the teams' benches along it, and a corner each for hunger, gymnastics, equipment and the caretaker. The bleachers take |z| under 32.</summary>
sealed partial class Hall
{
    void Around()
    {
        Aisles(); Snacks(); Gymnastics(); Equipment(); Caretaker();
    }

    /// <summary>A group that stands on the floor at (x, z), its user looking towards "away" and then turned.</summary>
    void Stood(string name, float x, float z, Vector3 away, float turn, float middle, Action what) => Put(x, z, away, turn, () => Group(name, P(0f, middle, 0f), () => Twice(what)));

    // ---- along the court ----

    void Aisles()
    {
        // Two benches to a team on either side, and what the teams have brought
        foreach (int s in Two) foreach (int e in Two) foreach (int far in new[] { 0, 1 })
        {
            int seed = (s + 1) * 4 + (e + 1) * 2 + far; float z = e * (far == 0 ? 9.1f : 21.4f) + 0.5f * (R(seed, 1) - 0.5f); var team = e > 0 ? Rgb(36, 74, 170) : Rgb(176, 36, 40);
            Stood($"bench {seed}", s * 24.75f, z, X * s, 2f * (R(seed, 2) - 0.5f), 0.4f, () => TeamBenchWith(seed, team));
        }
        // The score is kept here. Whoever keeps it sits with the back to the crowd
        // (between two posts of the net, or one would stand right in front of it; the same goes for the camera)
        Put(-24.95f, -2.86f, X, 0f, ScorersTable);
        Stood("flip score", -24.6f, 2.45f, -X, -8f, 1f, FlipScore);
        Stood("water west", -24.7f, 3.5f, -X, 0f, 0.6f, () => { WaterCooler(); In(Move(0.62f, 0f, 0.05f), () => Bin(true, 2)); });
        Stood("water east", 24.75f, -4.9f, X, 4f, 0.6f, () => { WaterCooler(); In(Move(-0.64f, 0f, 0.05f), () => Bin(true, 5)); });
        Put(24.9f, 2.2f, -X, 0f, CameraPlace);
        Stood("plan", 24.9f, -14.9f, X, 14f, 0.9f, TacticBoard); Stood("plan west", -24.9f, 14.9f, -X, -12f, 0.9f, TacticBoard);
        Stood("rack east", 24.5f, 15.6f, X, 0f, 0.7f, () => BallRack(31)); Stood("rack west", -24.5f, -15.4f, -X, 0f, 0.7f, () => BallRack(32));
        Stood("towels", -24.8f, 27.6f, -X, 6f, 0.6f, () => TowelCart(3)); Stood("lost ball", 24.9f, 28.9f, X, 0f, 0.3f, () => { Loose(Ball.Kind.Dodge, 0f, 0f, 0f, 3); });
        Stood("cones west", -24.6f, -28.4f, -X, 0f, 0.3f, () => { ConeStack(6, 8); In(Move(0.45f, 0f, 0.1f), () => Markers(9, 4)); });
    }

    /// <summary>A bench with somebody's things on it, under it and over its rail. Not the same twice.</summary>
    void TeamBenchWith(int seed, Vector4 team)
    {
        const float length = 4.2f; TeamBench(length); var other = Rgb(44, 48, 56); float seat = 0.4385f;
        In(Turn(8f) * Move(-1.35f + 0.3f * R(seed, 3), 0f, -0.55f), () => SportsBag(team, seed % 2 == 0, seed)); Fine(() =>
        {
            In(Move(-1.62f, 0f, 0.199f), () => HangingTowel(0.8245f, Snowy, seed, 0.4f, 0.0345f)); In(Move(1.5f, seat + 0.012f, 0.02f), () => Towels(4, seed)); In(Turn(20f) * Move(0.55f, 0f, -0.42f), () => BottleCarrier(team));
            for (int k = 0; k < 4; k++) if (R(seed + k, 5) > 0.35f) { int n = k; In(Move(-0.55f + 0.21f * k, seat + 0.012f, 0.04f * R(seed + k, 6)), () => { if (n % 2 == 0) SportsBottle(n == 0 ? team : other, n == 0 ? "bibs" : "s club"); else WaterBottle(0.3f + 0.6f * R(seed, 7)); }); }
            In(Turn(-14f) * Move(1.25f, 0f, -0.5f), () => { Sneaker(Snowy, team, 1); In(Turn(31f) * Move(0.16f, 0f, 0.05f), () => Sneaker(Snowy, team, -1)); });
        });
        if (seed % 2 == 1) In(Turn(5f) * Move(0.6f, seat + 0.012f, -0.048f), () => Rucksack(seed % 3 == 0 ? Rgb(36, 118, 92) : Rgb(206, 120, 30), seed)); else In(Turn(30f) * Move(0.7f, seat + 0.012f, -0.02f), () => { if (seed % 4 == 0) FirstAid(); else Loose(Ball.Kind.Dodge, 0f, 0f, 0f, seed); });
        Fine(() => { if (seed % 4 == 2) In(Turn(-140f) * Move(1.85f, 0f, -0.85f), () => FoamHandLying(team)); In(Move(2.35f, 0f, -0.3f), () => Crumpled(V(0f, 0.026f, 0f), 0.03f, seed, Snowy)); });
    }

    /// <summary>Clean towels on wheels, and a basket for the others.</summary>
    void TowelCart(int seed)
    {
        On(Mat.Steel, Rgb(178, 182, 188)); foreach (int a in Two) foreach (int b in Two) { Bar(V(a * 0.42f, 0.13f, b * 0.24f), V(a * 0.42f, 0.98f, b * 0.24f), 0.0125f, 10); Castor(a * 0.42f, b * 0.24f, a * 40f + b * 25f, b > 0, 0.85f); On(Mat.Steel, Rgb(178, 182, 188)); }
        foreach (float y in new[] { 0.2f, 0.58f, 0.95f }) { foreach (int b in Two) Bar(V(-0.42f, y, b * 0.24f), V(0.42f, y, b * 0.24f), 0.009f, 8); foreach (int a in Two) Bar(V(a * 0.42f, y, -0.24f), V(a * 0.42f, y, 0.24f), 0.009f, 8); On(Mat.Paint, Rgb(226, 226, 222)); Plate(0f, 0f, 0.82f, 0.46f, 0.01f, y - 0.004f, y + 0.008f, 0.002f); On(Mat.Steel, Rgb(178, 182, 188)); }
        In(Move(-0.2f, 0.5875f, 0f), () => Towels(8, seed)); In(Move(0.2f, 0.5875f, 0.01f), () => Towels(6, seed + 1)); In(Move(-0.18f, 0.9575f, 0f), () => Towels(5, seed + 2)); Fine(() => { In(Move(0.22f, 0.2075f, 0f), () => Towels(5, seed + 4)); In(Move(0.2f, 0.9585f, 0.04f), () => FirstAid()); In(Move(-0.22f, 0.208f, 0.02f), () => { In(Move(-0.08f, 0f, 0f), () => PaperRoll()); In(Move(0.07f, 0f, 0.03f), () => PaperRoll()); }); });
        In(Move(1.0f, 0f, 0.02f), () =>
        {
            // A wire basket, full of the used ones
            On(Mat.Paint, Rgb(60, 92, 160)); Loft(Rounded(1f, 1f, 0.2f, 4), 3, t => (V(0f, 0.02f + 0.56f * t, 0f), X * (0.42f + 0.1f * t), Z * -(0.38f + 0.08f * t)), false); On(Mat.Paint, Rgb(60, 92, 160)); Pipe(0.012f, 8, true, Rounded(0.525f, 0.465f, 0.1f, 5).Select(q => V(q.X, 0.58f, q.Y)).ToArray()); On(Mat.Cloth, Rgb(214, 214, 208));
            m.Sheet(Few(16), Few(14), (u, v) => { float a = 2f * u - 1f, b = 2f * v - 1f, p = MathF.Max(0f, MathF.Abs(a) - 0.6f) / 0.4f, q = MathF.Max(0f, MathF.Abs(b) - 0.6f) / 0.4f, k = p > 0f && q > 0f ? MathF.Max(p, q) / MathF.Sqrt(p * p + q * q) : 1f; /* round corners, like the basket's */ if (k < 1f) { a = MathF.Sign(a) * (0.6f + 0.4f * p * k); b = MathF.Sign(b) * (0.6f + 0.4f * q * k); } return P(a * 0.246f, 0.545f + 0.02f * (1f - a * a) * (1f - b * b) * MathF.Sin(u * 13f + v * 9f + seed), b * 0.217f); }, Vector2.One * 1.5f, D(Y));
            Heap(-0.105f, 0.575f, 0.05f, 0.12f, 0.095f, 0.13f, 11); On(Mat.Cloth, Rgb(60, 110, 190)); Heap(0.115f, 0.565f, 0.075f, 0.11f, 0.085f, 0.105f, 12); On(Mat.Cloth, Rgb(236, 196, 90)); Heap(0.075f, 0.57f, -0.09f, 0.13f, 0.08f, 0.09f, 13); On(Mat.Cloth, Rgb(214, 214, 208)); Heap(0.02f, 0.625f, 0.01f, 0.115f, 0.075f, 0.1f, 14);
        });
        In(Move(1.0f, 0f, -0.2125f), () => HangingTowel(0.594f, Rgb(210, 214, 220), seed, 0.3f, 0.032f, 0.16f));
    }

    // ---- where one eats ----

    void Snacks()
    {
        const float z = HL + 0.12f;
        Put(32.45f, 41.25f, X, 0f, DuckStop);
        Stood("fountain", 23.65f, z, Z, 0f, 0.9f, () => { Fountain(); In(Move(0.62f, 1.7f, 0f), () => { Plate3("s knees", 0.3f); }); });
        Stood("trophies", 25.75f, z, Z, 0f, 1.3f, () => TrophyCase(4)); Stood("cola", 27.65f, z - 0.05f, Z, 0f, 1f, ColaMachine); Stood("snack machine", 28.82f, z - 0.05f, Z, 0f, 1f, () => SnackMachine(3));
        Stood("exit snacks", 30.75f, z, Z, 0f, 1.4f, () => { ExitDoor(false); In(Move(-0.98f, 0f, -0.35f), () => Bin(false, 7)); In(Move(1.02f, 0f, 0f), Extinguisher); In(Move(1.02f, 1.86f, 0f), () => Plate3("plan", 0.36f)); });
        Stood("crates", 33.05f, 45.05f, X, 0f, 0.6f, () => { In(Move(0f, 0f, 0.1f), () => { BottleCrate(Rgb(196, 40, 36), 3); In(Move(0.01f, 0.2705f, 0f), () => BottleCrate(Rgb(196, 40, 36), 4)); In(Turn(4f) * Move(0f, 0.541f, 0.01f), () => BottleCrate(Rgb(36, 80, 180), 5, false)); }); In(Turn(-3f) * Move(0.62f, 0f, 0.12f), () => { CardBox(0.52f, 0.4f, 0.4f, "s fragile", 5); In(Turn(7f) * Move(0.02f, 0.4f, 0f), () => CardBox(0.44f, 0.3f, 0.34f, null, 6)); }); });
        // Tables to stand at
        int t = 0; foreach (var (x, zz, turn) in new[] { (27.5f, 41.7f, 20f), (25.4f, 38.3f, 130f), (28.3f, 36.3f, 250f) }) { int n = t++; Stood($"table {n + 1}", x, zz, X, turn, 0.8f, () => { StandingTable(); Fine(() => Leftovers(n)); if (n == 1) In(Turn(70f) * Move(-0.62f, 0f, 0.1f), () => Stool(Crimson)); }); }
        Stood("east wall north", HX, 34.2f, X, 0f, 1.2f, () => { Radiator(1.8f); In(Move(-1.35f, 1.72f, 0f), () => Poster("duck")); In(Move(1.35f, 1.72f, 0f), () => Poster("play")); In(Move(0f, 2.75f, 0f), () => SignPlate("snacks", 1.3f)); In(Move(1.75f, 0f, -0.3f), () => Bin(true, 9)); In(Move(0.98f, 2.66f, 0f), () => Plate3("wifi", 0.3f)); });
        Stood("television", HX, 37.55f, X, 0f, 2.5f, () => In(Move(0f, 2.52f, 0f), () => Television("monitor replay", 1.06f)));
        Stood("popcorn on the floor", 30.1f, 40.4f, X, 0f, 0.1f, () => Fine(() => { for (int k = 0; k < 26; k++) Kernel(V(-0.9f + 2.2f * R(k, 5), 0.008f, -0.5f + 0.95f * R(k, 6)), 0.0095f, k); In(Turn(70f) * Move(-1.3f, 0f, -0.4f), () => CartonLying(9)); }));
        // Above the sign and the duck on it, from the column to the railing
        Bunting("snacks", new(33.33f, 5.5f, 36.6f), new(24.7f, 4.865f, 45.87f), 0.5f, 32, 1); Bunting("snacks 2", new(33.33f, 5.5f, 36.6f), new(29.0f, 4.865f, 45.87f), 0.3f, 26, 2);
    }

    /// <summary>What nobody has cleared off a table.</summary>
    void Leftovers(int seed)
    {
        const float y = 1.082f; if (seed == 0) { Put_(-0.2f, y, -0.12f, 20f, () => Carton(true, 4)); Put_(0.05f, y, -0.24f, 0f, () => Can("can b")); }
        else if (seed == 1) { Put_(-0.22f, y, -0.08f, -15f, () => HotDog(true)); Put_(0.26f, y, 0.0f, 0f, () => Can("can")); Put_(0.05f, y, -0.27f, 90f, () => In(Roll(90f) * Move(0f, 0.0269f, 0f), () => Can("can c"))); }
        else { Put_(-0.24f, y, -0.05f, 0f, () => Carton(false, 6)); Put_(0.22f, y, -0.02f, 30f, () => Doughnut(Rgb(240, 130, 170), true, 14)); Put_(0.13f, y, -0.25f, 0f, Milk); }
    }

    /// <summary>A line of small flags between two points, hanging through by "sag".</summary>
    void Bunting(string name, Vector3 from, Vector3 to, float sag, int flags, int seed)
    {
        Vector3 At(float t) => Vector3.Lerp(from, to, t) - Y * (sag * 4f * t * (1f - t)); var along = Vector3.Normalize(new Vector3(to.X - from.X, 0f, to.Z - from.Z)); var n = Vector3.Cross(Y, along);
        Within(Matrix4x4.Identity, () => Group("bunting " + name, At(0.5f), () => Twice(() =>
        {
            On(Mat.Cloth, Snowy); Pipe(0.0035f, 4, false, Enumerable.Range(0, 25).Select(k => At(k / 24f)).ToArray()); Vector4[] c = [Rgb(40, 76, 176), Rgb(248, 196, 40), Rgb(196, 36, 38), Rgb(240, 238, 230)]; m.Split = 0f;
            for (int k = 0; k < flags; k++)
            {
                float t0 = (k + 0.14f) / flags, t1 = (k + 0.86f) / flags, sway = 0.05f * (R(seed, k) - 0.5f); Vector3 a = At(t0), b = At(t1), tip = At((t0 + t1) / 2f) - Y * 0.27f + n * sway * 2f, mid = At((t0 + t1) / 2f) - Y * 0.1f + n * (sway + 0.012f); On(Mat.Cloth, Vary(c[k % 4], seed, k, 0.06f));
                foreach (int s in Two) { Corner C(Vector3 p, float u, float v) => new(p, Vector3.Normalize(n * s + along * (0.35f * (u - 0.5f) * s)), new Vector2(u, v)); m.Three(C(a, 0f, 1f), C(mid, 0.5f, 0.6f), C(b, 1f, 1f), n * s); m.Three(C(a, 0f, 1f), C(tip, 0.5f, 0f), C(mid, 0.5f, 0.6f), n * s); m.Three(C(mid, 0.5f, 0.6f), C(tip, 0.5f, 0f), C(b, 1f, 1f), n * s); }
            }
        })));
    }

    // ---- where one falls ----

    void Gymnastics()
    {
        const float z = HL + 0.12f; int n = 0;
        foreach (float at in new[] { 34.05f, 39.1f, 43.4f }) { int k = n++; Stood($"wall bars {k + 1}", -HX, at, -X, 0f, 1.6f, () => { WallBars(4, 20 + k, 3.05f); if (k == 1) Fine(() => In(Move(0.7f, 2.671f, -0.075f), () => HangingTowel(0f, Rgb(200, 40, 44), 7, 0.3f))); }); Stood($"wall bar mats {k + 1}", -HX + 0.95f, at, -X, 0f, 0.1f, () => { foreach (int s in Two) In(Move(s * 0.93f, 0f, 0f), () => FloorMat(0f, s > 0 ? MatBlue : Rgb(40, 86, 172), 0.06f, 1.84f, 1.2f)); }); }
        // A run-up, a springboard, the box, and something soft
        Stood("vault", -27.7f, 40.2f, Z, 0f, 0.6f, () => VaultingBox(3)); Stood("springboard", -27.7f, 38.75f, Z, 2f, 0.1f, Springboard); Stood("landing", -27.7f, 42.5f, Z, 0f, 0.2f, () => { CrashMat(Rgb(40, 82, 170), 2.4f, 1.7f); In(Move(0f, 0f, 1.75f), () => CrashMat(Rgb(176, 42, 44), 2.4f, 1.7f)); });
        Stood("parallel bars", -30.2f, 35.6f, X, 1f, 1f, () => { foreach (int s in Two) In(Move(s * 1f, 0f, 0f), () => FloorMat(0f, MatBlue, 0.05f, 1.98f, 1.6f)); In(Move(0f, 0.05f, 0f), ParallelBars); });
        Stood("beam", -24.7f, 36.6f, X, -1f, 0.3f, LowBeam); Stood("buck", -24.6f, 41.6f, X, 12f, 0.7f, Buck); Stood("trampoline", -24.4f, 43.9f, Z, 8f, 0.3f, Trampoline); Stood("mat pile", -30.9f, 38.75f, X, 3f, 0.3f, () => MatPile(6, 4));
        Stood("chalk", -28.6f, 34.0f, Z, 0f, 0.5f, () => { ChalkBowl(); In(Turn(-18f) * Move(0.46f, 0f, 0.06f), () => { CardBox(0.36f, 0.2f, 0.24f, "chalk", 35); In(Turn(9f) * Move(0.01f, 0.2f, 0f), () => CardBox(0.36f, 0.2f, 0.24f, "chalk", 36)); }); });
        Stood("ropes", -25.05f, z, Z, 0f, 1.7f, () => { In(Move(0f, 1.95f, 0f), () => RopeBoard(3)); In(Move(1.35f, 1.72f, 0f), () => Poster("five")); }); Stood("hoops", -26.75f, z, Z, 0f, 1.7f, () => { In(Move(0f, 2.05f, 0f), () => Hoops(7, 2)); });
        Stood("medicine balls", -28.6f, z - 0.3f, Z, 0f, 0.6f, () => MedicineBalls(5)); Stood("rolled mats", -30.4f, z - 0.32f, Z, 0f, 0.5f, () => { for (int k = 0; k < 3; k++) { int i = k; In(Turn(8f * i) * Move(-0.46f + 0.46f * k, 0f, -0.04f * (k % 2)), () => MatRollUp(i == 1 ? Rgb(60, 140, 90) : MatBlue)); } });
        Stood("grille gym", -32.4f, z, Z, 0f, 1.6f, () => { Radiator(1.3f); In(Move(0f, 2.9f, 0f), () => Grille(0.8f, 0.5f)); });
        // From the roof: rings, and ropes to climb
        Within(Move(-28.6f, 0f, LampZ(8)), () => { Group("rings", P(0f, 3f, 0f), () => Twice(() => Rings(12.02f, 2.55f))); });
        Within(Move(0f, 0f, 44.55f), () =>
        {
            On(Mat.Paint, Steel); m.Split = 0f; Strip(V(-32.7f, 11.9f, 0f), V(-26.4f, 11.9f, 0f), 0.08f, 0.12f, 0.004f); foreach (float x in new[] { -32.4f, -29.55f, -26.7f }) Bar(V(x, 11.96f, 0f), V(x, 13.1f, 0f), 0.02f, 8);
            for (int k = 0; k < 4; k++) { int i = k; float x = -31.85f + 1.45f * k; Group("climbing rope " + (k + 1), P(x, 2.6f, 0f), () => Twice(() => { On(Mat.Paint, Dark); Block(x - 0.05f, 11.76f, -0.05f, x + 0.05f, 11.97f, 0.05f, 0.008f); In(Move(x, 0f, 0f), () => ClimbingRope(11.86f, 0.42f, 0.09f * (i - 1.4f))); })); }
        });
        Stood("balls gym", -25.9f, 34.2f, Z, 0f, 0.2f, () => { Loose(Ball.Kind.Dodge, 0f, 0f, 0f, 41); Loose(Ball.Kind.Volley, 3.01f, 0f, 0.8f, 42); });
    }

    /// <summary>A bowl of chalk on a stand, and where hands have been.</summary>
    void ChalkBowl()
    {
        On(Mat.Steel, Rgb(150, 154, 160)); for (int k = 0; k < 3; k++) { float a = k * MathF.Tau / 3f; Bar(V(0.21f * MathF.Cos(a), 0.02f, 0.21f * MathF.Sin(a)), V(0.13f * MathF.Cos(a), 0.72f, 0.13f * MathF.Sin(a)), 0.011f, 8); } Pipe(0.009f, 8, true, Enumerable.Range(0, 24).Select(k => V(0.165f * MathF.Cos(k * MathF.Tau / 24f), 0.4f, 0.165f * MathF.Sin(k * MathF.Tau / 24f))).ToArray()); On(Mat.Steel, Rgb(196, 200, 204)); Turned(0f, 0.72f, 0f, 30, V(0f, 0f), V(0.12f, 0f), V(0.2f, 0.06f), V(0.23f, 0.12f), V(0.236f, 0.125f), V(0.226f, 0.122f), V(0.195f, 0.066f), V(0f, 0.05f)); On(Mat.Paint, Rgb(250, 250, 248, 0.1f)); Turned(0f, 0.72f, 0f, 24, V(0.198f, 0.066f), V(0.1f, 0.086f), V(0f, 0.078f));
        Fine(() => { for (int k = 0; k < 4; k++) In(Turn(70f * k) * Tip(12f) * Move(0.07f * MathF.Cos(k * 1.7f), 0.8f, 0.07f * MathF.Sin(k * 1.7f)), () => { On(Mat.Paint, Rgb(248, 248, 246, 0.1f)); Block(-0.028f, 0f, -0.02f, 0.028f, 0.034f, 0.02f, 0.005f); }); });
    }

    // ---- where everything comes from ----

    void Equipment()
    {
        const float z = -HL - 0.12f;
        Stood("ball cage", 29.6f, -42.2f, X, -16f, 0.8f, () => BallCage(3)); Stood("table tennis", 24.6f, z + 0.4f, -Z, 0f, 0.9f, () => { TableTennis(); In(Move(1.15f, 0f, 0.1f), () => { StickTub(6); }); });
        Stood("ball rack", 27.3f, z + 0.3f, -Z, 0f, 0.8f, () => BallRack(6)); Stood("lockers red", 30.9f, z, -Z, 0f, 1.1f, () => { Lockers(9, 12, Rgb(60, 84, 128)); In(Move(1.2f, 1.92f, -0.23f), () => SportsBag(Rgb(120, 124, 130), false, 6)); In(Move(-1.5f, 1.35f, -0.4875f), () => Paper("notice found", 0.2f, 3)); In(Move(-0.37f, 1.42f, -0.4875f), () => Paper("notice sign up", 0.21f, 4)); });
        Stood("unicycle", 33.25f, -35.0f, X, 0f, 0.7f, () => { In(Move(-0.35f, 0f, 0.0f), Unicycle); In(Move(0.75f, 0f, -0.1f), () => ScooterBoards(5, 3)); }); Stood("mat trolley", 29.7f, -33.9f, X, 84f, 0.8f, () => MatTrolley(4));
        Stood("cones", 26.2f, -37.2f, X, 0f, 0.3f, () => { ConeStack(8, 1); In(Move(0.5f, 0f, 0.16f), () => ConeStack(4, 2)); In(Move(-0.7f, 0f, 0.3f), () => Cone(Rgb(236, 98, 24, 1.2f))); In(Tip(110f) * Turn(50f) * Move(-1.25f, 0.1186f, -0.2f), () => Cone(Rgb(236, 98, 24, 1.2f))); Markers(10, 6); });
        Stood("pump", 26.9f, -39.9f, X, 25f, 0.3f, () => { Pump(); Loose(Ball.Kind.Dodge, 0.55f, 0f, 0.12f, 51); In(Move(1.1f, 0f, -0.15f), () => FlatBall(Rgb(178, 34, 34))); Loose(Ball.Kind.Basket, -0.5f, 0f, 0.3f, 53); });
        Stood("racks east", HX, -44.2f, X, 0f, 1.6f, () => { In(Move(0f, 1.72f, 0f), () => Poster("ball")); In(Move(0.55f, 0f, -0.35f), () => VolleyPost(false)); });
        Stood("benches", 24.35f, -34.2f, X, 2f, 0.4f, () => { GymBench(3.6f); In(Roll(180f) * Move(0f, 0.681f, 0.01f), () => GymBench(3.6f)); Fine(() => In(Turn(50f) * Move(0.5f, 0.3856f, -0.065f), () => Whistle())); });
        Stood("loose east", 24.0f, -41.4f, X, 0f, 0.2f, () => Loose(Ball.Kind.Dodge, 0f, 0f, 0f, 61));
        // Hockey was the last thing played here
        Stood("sticks", HX, -33.2f, X, 0f, 0.8f, () => { for (int k = 0; k < 4; k++) { int i = k; In(Tip(19.5f) * Move(-0.5f + 0.24f * k, 0.0038f, -0.5f), () => Stick(i % 2 == 0 ? Rgb(36, 38, 44) : Rgb(208, 164, 100), i == 1 ? Snowy : Coal, i % 2 == 0 ? 1 : -1, i % 2 == 1)); } });
    }

    // ---- who keeps it all going ----

    void Caretaker()
    {
        const float z = -HL - 0.12f;
        Stood("power", -HX, -39.4f, -X, 0f, 1.3f, () => { Power(); In(Move(1.55f, 0f, 0f), Breakers); On(Mat.Paint, Pale); foreach (var (x, y) in new[] { (-0.4f, 2.3f), (-0.2f, 2.3f), (0.3f, 2.3f), (1.55f, 1.85f) }) { Bar(V(x, y, -0.05f), V(x, 3.56f, -0.05f), 0.014f, 8); } Block(-0.55f, 3.5f, -0.09f, 1.7f, 3.6f, -0.004f, 0.004f); });
        Stood("television red", -HX, -37.72f, -X, 0f, 2.5f, () => In(Move(0f, 2.52f, 0f), () => Television("score today", 1.06f)));
        Stood("to do", -HX, -42.7f, -X, 0f, 1.5f, () => { In(Move(0f, 1.62f, 0f), IceReport); In(Move(0f, 0f, -0.42f), Workbench); });
        Stood("cleaning cart", -31.4f, -40.4f, -X, 24f, 0.6f, CleaningCart); Stood("mop", -29.7f, -41.7f, -X, -30f, 0.6f, () => MopBucket(true)); Stood("polisher", -27.6f, -43.9f, -Z, 20f, 0.6f, Polisher);
        Stood("broom", -31.0f, z, -Z, 0f, 0.8f, () => { In(Move(0f, 0f, -0.36f), WideBroom); In(Move(0.8f, 0.125f, -0.24f), () => In(Tip(9.3f), () => Mop(1.4f))); In(Move(-0.62f, 0f, -0.3f), () => Bucket(Rgb(196, 50, 40))); });
        Stood("exit caretaker", -28.9f, z, -Z, 0f, 1.4f, () => { ExitDoor(true); In(Move(1.05f, 0f, 0f), Extinguisher); In(Move(1.05f, 1.86f, 0f), () => Plate3("plan", 0.36f)); In(Move(-0.95f, 1.5f, 0f), AidBox); In(Move(-1.42f, 1.62f, 0f), () => Plate3("eyes", 0.27f)); });
        Stood("net", -25.6f, z, -Z, 0f, 1.6f, () => { In(Move(0f, 1.95f, 0f), NetRoll); In(Move(-0.45f, 0f, -0.45f), () => VolleyPost(true)); In(Move(0.45f, 0f, -0.5f), () => VolleyPost(false)); });
        Stood("grille caretaker", -23.6f, z, -Z, 0f, 1.6f, () => { In(Move(0f, 2.9f, 0f), () => Grille(0.8f, 0.5f)); In(Move(0f, 1.72f, 0f), () => Poster("dance")); });
        // The wall is being painted. Has been for a while
        Stood("painting", -HX, -34.1f, -X, 0f, 1.4f, Painting); Stood("chairs", -26.3f, -35.2f, -X, 80f, 0.6f, () => ChairTrolley(3)); Stood("ladder", -HX + 1.06f, -32.52f, -X, 0f, 2.2f, Ladder);
        Stood("mats west", -25.0f, -38.9f, -X, 4f, 0.4f, () => MatPile(8, 7)); Stood("flight cases", -24.3f, -42.4f, -X, -5f, 0.5f, () => { FlightCase(1.0f, 0.62f, 0.62f, Rgb(36, 40, 52), 5, "sound"); In(Turn(3f) * Move(0.02f, 0.76f, 0f), () => FlightCase(0.8f, 0.4f, 0.55f, Rgb(120, 34, 36), 6, "cables", false)); });
        Stood("loose west", -27.4f, -37.0f, -X, 0f, 0.2f, () => Loose(Ball.Kind.Dodge, 0f, 0f, 0f, 62));
    }

    /// <summary>A bench to repair things on: a vice, tools on a board, a chair that has lost a leg.</summary>
    void Workbench()
    {
        const float w = 0.95f, h = 0.88f, d = 0.32f; On(Mat.Wood, Rgb(176, 134, 84)); Block(-w, h - 0.05f, -d, w, h, d, 0.005f); Block(-w + 0.08f, 0.2f, -d + 0.05f, w - 0.08f, 0.225f, d - 0.05f, 0.003f); foreach (int s in Two) foreach (int e in Two) Block(s * (w - 0.05f) - 0.035f, 0f, e * (d - 0.05f) - 0.035f, s * (w - 0.05f) + 0.035f, h - 0.05f, e * (d - 0.05f) + 0.035f, 0.004f); Block(-w + 0.08f, h - 0.15f, -d + 0.03f, w - 0.08f, h - 0.05f, -d + 0.05f, 0.002f);
        In(Move(-0.62f, h, -0.12f), () => { On(Mat.Paint, Rgb(36, 92, 150, 1.2f)); Block(-0.06f, 0f, -0.05f, 0.06f, 0.05f, 0.09f, 0.008f); Block(-0.045f, 0.05f, -0.03f, 0.045f, 0.13f, 0.02f, 0.006f); Block(-0.045f, 0.05f, -0.1f, 0.045f, 0.13f, -0.062f, 0.006f); On(Mat.Steel, Plated); Bar(V(0f, 0.07f, -0.16f), V(0f, 0.07f, 0.04f), 0.011f, 10); Bar(V(-0.07f, 0.07f, -0.155f), V(0.07f, 0.07f, -0.155f), 0.005f, 8); Block(-0.045f, 0.105f, -0.062f, 0.045f, 0.133f, -0.058f); Block(-0.045f, 0.105f, -0.032f, 0.045f, 0.133f, -0.028f); });
        In(Turn(-12f) * Move(0.45f, h, 0.02f), Toolbox); Fine(() =>
        {
            Put_(-0.2f, h, -0.1f, 10f, () => Mug("mug rock", Navy)); Put_(0.02f, h, 0.05f, 0f, () => SprayBottle("cleaner a", Rgb(60, 130, 210))); Put_(-0.05f, h, -0.2f, 40f, () => Tape(Rgb(40, 40, 44))); Put_(0.16f, h, -0.2f, -20f, () => Tape(Rgb(220, 190, 40)));
            In(Turn(16f) * Move(-0.35f, h, -0.2f), () => { On(Mat.Wood, Oak); Turned(V(-0.13f, 0.013f, 0f), X, 10, V(0f, 0f), V(0.012f, 0.004f), V(0.014f, 0.05f), V(0.01f, 0.13f), V(0.01f, 0.25f)); On(Mat.Steel, Plated); Block(0.115f, 0f, -0.055f, 0.145f, 0.028f, 0.035f, 0.004f); Turned(V(0.13f, 0.014f, -0.055f), -Z, 12, V(0.012f, 0f), V(0.017f, 0.006f), V(0.017f, 0.02f), V(0f, 0.022f)); });
        });
        In(Move(-0.45f, 0.225f, 0.02f), () => PaintCans(5)); Fine(() => In(Move(0.35f, 0.225f, 0f), () => CardBox(0.45f, 0.26f, 0.36f, "s b", 9)));
    }

    /// <summary>A patch of new colour, with the marks of the roller, a cloth on the floor, steps, cans, and a warning.</summary>
    void Painting()
    {
        var fresh = Rgb(74, 108, 158, 1.5f); On(Mat.Paint, fresh); m.Split = 0f;
        for (int k = 0; k < 7; k++) { float x = -1.05f + 0.235f * k, y0 = 0.32f + 0.35f * R(k, 5), y1 = 2.12f - 0.28f * R(k, 6) + (k == 6 ? -0.7f : 0f); On(Mat.Paint, Vary(fresh, k, 9, 0.04f)); Upright([V(x, y0 + 0.03f), V(x + 0.12f, y0), V(x + 0.245f, y0 + 0.04f), V(x + 0.245f, y1 - 0.02f), V(x + 0.13f, y1 + 0.015f), V(x, y1 - 0.03f)], -0.0022f - 0.0002f * k, -0.0018f - 0.0002f * k, 0f, false); }
        On(Mat.Cloth, Rgb(206, 200, 184)); m.Sheet(Few(22), Few(12), (u, v) => { float x = (u - 0.5f) * 2.9f, z = -0.04f - v * 1.25f; return P(x + 0.04f * MathF.Sin(v * 9f), 0.006f + 0.012f * (1f + MathF.Sin(u * 21f + v * 6f)) * (0.4f + 0.6f * MathF.Sin(v * 8f + u * 3f) * MathF.Sin(v * 8f + u * 3f)), z + 0.04f * MathF.Sin(u * 11f)); }, new Vector2(4f, 2f), D(Y));
        Fine(() => { On(Mat.Paint, fresh); foreach (var (x, z, r) in new[] { (-0.3f, -0.6f, 0.05f), (0.1f, -0.85f, 0.03f), (-0.5f, -0.9f, 0.024f), (0.32f, -0.42f, 0.04f), (0.5f, -1.0f, 0.02f) }) Turned(x, 0.031f, z, 14, V(r, 0f), V(r * 0.9f, 0.0012f), V(0f, 0.0016f)); In(Roll(-3f) * Move(1.02f, 1.62f, -0.004f), () => Front("wet paint", 0f, 0f, 0f, 0.3f)); In(Move(0.98f, 1.95f, 0f), () => { In(Roll(2f), () => { On(Mat.Paint, fresh); }); }); });
        In(Turn(24f) * Move(0.55f, 0.02f, -0.62f), StepLadder); In(Move(-0.85f, 0.02f, -0.75f), () => PaintCans(2)); In(Turn(-30f) * Move(-0.1f, 0.02f, -0.6f), () => RollerTray(fresh)); In(Tip(12f) * Move(-1.35f, 0.02f, -0.34f), () => { On(Mat.Wood, Maple); Bar(V(0f, 0f, 0f), V(0f, 1.5f, 0f), 0.011f, 8); In(Move(0f, 1.5f, 0f), () => Roller(fresh)); });
    }

    /// <summary>Paint in a tray, and the roller that lies in it.</summary>
    void RollerTray(Vector4 color)
    {
        On(Mat.Paint, Rgb(44, 46, 52)); foreach (int s in Two) { Cut([V(-0.19f, 0.004f), V(0.19f, 0.046f), V(0.19f, 0.07f), V(-0.19f, 0.086f)], P(s * 0.15f, 0f, 0f), D(-Z), D(Y), D(X), -0.003f, 0.003f, 0f, true, true); Block(s * 0.125f - 0.012f, 0f, -0.188f, s * 0.125f + 0.012f, 0.05f, -0.174f, 0.002f); } Strip(V(-0.153f, 0.045f, 0.19f), V(0.153f, 0.045f, 0.19f), 0.006f, 0.082f, 0.002f); Strip(V(-0.153f, 0.058f, -0.19f), V(0.153f, 0.058f, -0.19f), 0.006f, 0.024f, 0.002f); m.BothSides(() => m.Flat(P(-0.15f, 0.055f, -0.19f), P(0.15f, 0.055f, -0.19f), P(0.15f, 0.012f, 0.19f), P(-0.15f, 0.012f, 0.19f), D(Y))); On(Mat.Paint, color); m.Flat(P(-0.146f, 0.04f, -0.03f), P(-0.146f, 0.04f, 0.187f), P(0.146f, 0.04f, 0.187f), P(0.146f, 0.04f, -0.03f), D(Y)); In(Tip(97.7f) * Move(0.02f, 0.077f, -0.1336f), () => Roller(color));
    }

    /// <summary>A roller, its handle downwards from the origin.</summary>
    void Roller(Vector4 color) { On(Mat.Paint, Rgb(220, 90, 30)); Turned(0f, -0.13f, 0f, 12, V(0f, 0f), V(0.012f, 0.004f), V(0.0145f, 0.05f), V(0.011f, 0.13f), V(0f, 0.134f)); On(Mat.Steel, Plated); Pipe(0.0035f, 7, false, V(0f, 0f, 0f), V(0f, 0.05f, 0f), V(0.1f, 0.085f, 0f), V(0.13f, 0.1f, 0f), V(0.13f, 0.15f, 0f), V(0.115f, 0.155f, 0f), V(-0.1f, 0.155f, 0f)); On(Mat.Cloth, color); Turned(V(-0.11f, 0.155f, 0f), X, 18, Soft(0.006f, V(0f, 0f), V(0.024f, 0f), V(0.024f, 0.22f), V(0f, 0.22f))); }

    /// <summary>Steps of aluminium that stand by themselves, a tray at their top.</summary>
    void StepLadder()
    {
        const float high = 1.42f; On(Mat.Steel, Alu); foreach (int s in Two) { Strip(V(s * 0.22f, 0f, -0.42f), V(s * 0.17f, high, 0f), 0.026f, 0.06f, 0.002f); Strip(V(s * 0.21f, 0f, 0.4f), V(s * 0.16f, high - 0.04f, 0.04f), 0.02f, 0.035f, 0.002f); On(Mat.Rubber, Coal); Block(s * 0.22f - 0.02f, 0f, -0.46f, s * 0.22f + 0.02f, 0.03f, -0.385f, 0.004f); Block(s * 0.21f - 0.016f, 0f, 0.375f, s * 0.21f + 0.016f, 0.03f, 0.42f, 0.004f); On(Mat.Steel, Alu); }
        for (int k = 1; k < 6; k++) { float t = k * 0.235f / high, x = 0.22f - 0.05f * t, z = -0.42f * (1f - t); On(Mat.Steel, Alu); Block(-x, high * t - 0.012f, z - 0.045f, x, high * t + 0.012f, z + 0.045f, 0.003f); float y = high * t; Fine(() => { On(Mat.Rubber, Rgb(40, 42, 46)); for (int j = 0; j < 5; j++) Block(-x + 0.03f, y + 0.012f, z - 0.034f + j * 0.016f, x - 0.03f, y + 0.0135f, z - 0.027f + j * 0.016f, 0f, Side.All & ~Side.Bottom); }); }
        On(Mat.Paint, Rgb(196, 40, 36)); Block(-0.2f, high - 0.02f, -0.075f, 0.2f, high + 0.022f, 0.11f, 0.01f); On(Mat.Steel, Alu); foreach (int s in Two) Strip(V(s * 0.196f, 0.62f, -0.225f), V(s * 0.19f, 0.6f, 0.245f), 0.004f, 0.016f, 0f); Strip(V(-0.19f, 0.34f, 0.315f), V(0.19f, 0.34f, 0.315f), 0.03f, 0.02f, 0.002f); Fine(() => { In(Turn(80f) * Move(-0.05f, high + 0.022f, 0.02f), () => { On(Mat.Paint, White); Turned(0f, 0f, 0f, 18, V(0f, 0f), V(0.055f, 0.002f), V(0.06f, 0.09f), V(0.057f, 0.09f), V(0.053f, 0.06f), V(0f, 0.06f)); }); });
    }
}
