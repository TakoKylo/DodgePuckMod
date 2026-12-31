using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Text;
using HarmonyLib;
using Unity.Netcode;
using UnityEngine;

namespace Dodgeball
{
    /// <summary>Debug tools for the Agent-TestKit server bridge. Found by name; nothing here runs in normal play.</summary>
    public static class AgentTestHooks
    {
        public static string Build() => typeof(AgentTestHooks).Assembly.GetName().Version.ToString();

        public static string Mode() => GameModes.Current;

        public static bool IsAdmin(Player player) => PlayerUtils.HasPermission(player, PlayerPermission.Moderator);

        /// <summary>Test server only: staff until it restarts.</summary>
        public static void GrantAdmin(Player player) =>
            ((NetworkVariable<bool>)AccessTools.Field(typeof(Player), "isServerAdmin").GetValue(player)).Value = true;

        public static object DebugActions() => new Dictionary<string, string>
        {
            ["scene"] = "[name filter] every scene object with a renderer, collider or light: path, layer, components, world bounds",
            ["puck"] = "components, layers and colliders of the first puck",
            ["stick"] = "components, layers and colliders of the player's stick",
            ["positions"] = "player and puck start positions, goals",
            ["dodge"] = "mode, phase, score, who is out, back line, every player and ball",
            ["style"] = "[name filter] meshes (vertices, triangles) and material values of the arena",
            ["throw"] = "x y z vx vy vz: a ball thrown by the player from there, at that velocity",
            ["follow"] = "x y z vx vy vz [and the same for a second ball]: tells everything the first one touches for a second",
            ["touch"] = "[seconds, speed, after]: the player gets a stick on the ball that was thrown last, keeps it there that long, and it goes on that much slower (0.5 is half). With after: that many seconds after it next comes down to the floor",
            ["tidy"] = "takes all balls away",
            ["early"] = "/command [arguments]: the player types it as someone in the game does, so that it runs right before a physics step",
            ["swing"] = "pitch from to seconds [blade x y z lift]: a real shot, the player swings their stick at a ball in front of them",
            ["shots"] = "seconds [seed]: the player shoots with their stick, every time differently, and it says what each ball does after it",
            ["carry"] = "pitch yaw: the player holds their stick like that and gets a ball on it",
            ["block"] = "seconds [seed, how often with a ball on their stick]: the other team shoots at the player, who holds or moves their stick differently every time, and it says what each ball touched and whether it counted",
            ["paths"] = "seconds: each time a ball gets to somebody, everything it touched in the three seconds before",
            ["listen"] = "seconds [every so many updates]: whether a client would hear every knock of the balls, and against what",
            ["check"] = "from now on says of every hit whether the ball had bounced, going by how it moved",
            ["checked"] = "how many there were so far",
            ["storm"] = "seconds [shots per second, seed]: all kinds of shots at everyone",
            ["lines"] = "the clock and where the lines are",
            ["rest"] = "watches the balls for a second and says how much each moves",
            ["layers"] = "the layers that matter here, what they collide with, and a skater's mass properties",
            ["claim"] = "position name: the player asks for that position on their team, as the position screen does",
            ["corner"] = "distance to the boards from the centre, every 5 degrees",
            ["watch"] = "the player, a bot that is out, gets the camera a person would",
            ["safe"] = "where the player would come back in now, and what is near it",
            ["volley"] = "how the game of volleyball stands, every player and ball, in the court's own coordinates",
            ["hit"] = "vx vy vz: the player hits the volleyball in play, and it goes off like that",
            ["put"] = "x y z vx vy vz: the volleyball in play is there now and flies like that",
            ["fly"] = "x y z vx vy vz [seconds]: follows a volleyball from there, and says where it was planned to be",
            ["balls"] = "seconds [seed, how]: the player plays volleyballs that come down in front of them with their real stick (how: 1 waits on the floor, 2 holds it under the ball, 3 swings)",
            ["serves"] = "seconds [seed, how]: everybody serves with their real stick, when it is their turn (how: 1 from the floor, 2 popped up first, 3 from right on top of it)",
            ["contacts"] = "[stop]: from now on says of every step in which a stick has a volleyball how it came, how the physics sent it off and how it left",
            ["misses"] = "from now on says of every volleyball that comes down how far everybody was from it",
            ["run"] = "angle [1 to sprint]: how far the player gets that way from standing still, every half second",
            ["trace"] = "seconds: where the volleyball and every bot are, and what they are up to",
            ["team"] = "blue | red | spectator | none: the player goes to the screen for the teams and picks that one, or stays there",
            ["seats"] = "the mode, everybody's team, position and phase, and what of the modes in the gym is still there",
            ["falls"] = "[stop]: from now on says of everybody who is tipped over how they stood step by step, and what their body and stick touched",
            ["outline"] = "[mesh name] corners of one of the rink's meshes in the +x +z quarter, and its heights",
        };

        public static void RunDebug(Player player, string name, string[] args)
        {
            switch (name)
            {
                case "scene": DumpScene(args.Length > 0 ? args[0] : null); break;
                case "puck":
                    var puck = PuckRegistry.GetPuck();
                    if (puck) DumpTree(puck.transform, 0); else Log.Info("no puck");
                    break;
                case "stick":
                    if (player.Stick) DumpTree(player.Stick.transform, 0);
                    break;
                case "positions": DumpPositions(); break;
                case "dodge": DumpGame(); break;
                case "style": DumpStyle(args.Length > 0 ? args[0] : "Level"); break;
                case "throw": Throw(player, Numbers(args)); break;
                case "follow":
                    var shot = Numbers(args);
                    if (shot.Length >= 12) Throw(player, shot.Skip(6).ToArray());
                    Throw(player, shot, ball => Runner.Run(ShotChecks.Follow(ball, 1f)));
                    break;
                case "touch":
                    if (!thrown) break;
                    var hold = Numbers(args);
                    var touched = thrown;
                    void Touch()
                    {
                        Log.Info($"touched the ball at {touched.transform.position} doing {touched.VelocityBeforeCollisions.magnitude:F1}");
                        if (hold.Length > 1) touched.Rigidbody.linearVelocity *= hold[1];
                        Runner.Run(KeepStickOn(touched, player, hold.Length > 0 ? hold[0] : 0f));
                    }
                    if (hold.Length > 2) Runner.Run(AfterFloor(touched, hold[2], Touch));
                    else Touch();
                    break;
                case "tidy":
                    foreach (var ball in PuckRegistry.GetPucks().ToList()) EventManager.Trigger(new PuckDespawnRequested(ball));
                    break;
                case "early": TypeEarly(player, args); break;
                case "swing":
                    var v = Numbers(args);
                    float Number(int i, float otherwise) => i < v.Length ? v[i] : otherwise;
                    Runner.Run(ShotChecks.Swing(player, v[0], v[1], v[2], v[3], (int)Number(4, 0f), new Vector3(Number(5, 0f), Number(6, 0f), Number(7, 1.6f)), Number(8, 0f)));
                    break;
                case "shots":
                    var shots = Numbers(args);
                    Runner.Run(ShotChecks.Shots(player, shots[0], shots.Length > 1 ? (int)shots[1] : 1));
                    break;
                case "carry":
                    var pose = Numbers(args);
                    player.PlayerInput.StickRaycastOriginAngleInput.ServerValue = new Vector2(pose[0], pose[1]);
                    Runner.Run(GiveBall(player));
                    break;
                case "block":
                    var block = Numbers(args);
                    Runner.Run(ShotChecks.Block(player, block[0], block.Length > 1 ? (int)block[1] : 1, block.Length > 2 ? block[2] : 0f));
                    break;
                case "paths": Runner.Run(ShotChecks.Paths(Numbers(args)[0])); break;
                case "listen":
                    var listen = Numbers(args);
                    Runner.Run(ShotChecks.Listen(listen[0], listen.Length > 1 ? (int)listen[1] : 1));
                    break;
                case "check": ShotChecks.Watch(); break;
                case "checked": ShotChecks.Sum(); break;
                case "storm":
                    var storm = Numbers(args);
                    Runner.Run(ShotChecks.Storm(storm[0], storm.Length > 1 ? (int)storm[1] : 8, storm.Length > 2 ? (int)storm[2] : 1));
                    break;
                case "lines":
                    if (GameModes.Selected is DodgeballGameMode running && running.IsInitialized)
                        Log.Info($"{Managers.Game.Phase} overtime={Managers.Game.IsOvertime} left={Managers.Game.SecondsUntilPhaseExpires:F2} ticking={Managers.Game.IsTicking} back={running.AreaNow.Back:F2} side={running.AreaNow.Side:F2} corner={running.AreaNow.Corner:F2} circle={running.AreaNow.IsCircle} standing={running.Standing(PlayerTeam.Blue)}-{running.Standing(PlayerTeam.Red)}");
                    break;
                case "rest": Runner.Run(WatchBalls()); break;
                case "layers": DumpLayers(player); break;
                case "claim": EventManager.Trigger(new PlayerPositionClaimRequested(player, PlayerRegistry.GetPlayerPosition(player.Team, args[0]))); break;
                case "corner": DumpBoards(); break;
                case "watch": player.Server_SetGameState(PlayerPhase.Spectate); break;
                case "safe": DumpSafePlace(player); break;
                case "volley": VolleyChecks.Dump(); break;
                case "hit":
                    var hit = Numbers(args);
                    VolleyChecks.Hit(player, new Vector3(hit[0], hit[1], hit[2]));
                    break;
                case "put":
                    var put = Numbers(args);
                    VolleyChecks.Put(new Vector3(put[0], put[1], put[2]), new Vector3(put[3], put[4], put[5]));
                    break;
                case "fly":
                    var fly = Numbers(args);
                    Runner.Run(VolleyChecks.Follow(new Vector3(fly[0], fly[1], fly[2]), new Vector3(fly[3], fly[4], fly[5]), fly.Length > 6 ? fly[6] : 3f));
                    break;
                case "balls":
                    var balls = Numbers(args);
                    Runner.Run(VolleyChecks.Balls(player, balls[0], balls.Length > 1 ? (int)balls[1] : 1, balls.Length > 2 ? (int)balls[2] : 0));
                    break;
                case "misses": VolleyChecks.Misses(); break;
                case "serves": Runner.Run(VolleyChecks.Serves(Numbers(args)[0], args.Length > 1 ? (int)Numbers(args)[1] : 1, args.Length > 2 ? (int)Numbers(args)[2] : 1)); break;
                case "contacts": VolleyChecks.Contacts(args.Length == 0 || args[0] != "stop"); break;
                case "run":
                    var run = Numbers(args);
                    Runner.Run(VolleyChecks.Run(player, run[0], run.Length > 1 && run[1] > 0f));
                    break;
                case "trace": Runner.Run(VolleyChecks.Trace(Numbers(args)[0])); break;
                case "team":
                    // The screen for it comes up first, and that is what gives their position back.
                    EventManager.Trigger(new PlayerTeamSelectRequested(player));
                    var team = (PlayerTeam)System.Enum.Parse(typeof(PlayerTeam), args[0], true);
                    if (team != PlayerTeam.None) Runner.NextFrame(() => EventManager.Trigger(new PlayerTeamChangeRequested(player, team)));
                    break;
                case "seats": DumpSeats(); break;
                case "falls": if (args.Length > 0) FallChecks.Stop(); else FallChecks.Watch(); break;
                case "outline": DumpOutline(args.Length > 0 ? args[0] : "Collider Barrier"); break;
                default: Log.Warn("unknown debug action " + name); break;
            }
        }

        /// <summary>
        /// What the server is sent over the network runs before the physics step of that frame, and what
        /// comes in over the test bridge after it. For balls that are taken away and put back that matters:
        /// the old ones are only gone at the end of the frame.
        /// </summary>
        private static void TypeEarly(Player player, string[] words)
        {
            void Type(float deltaTime)
            {
                PhysicsManager.OnBeforeSimulate -= Type;
                EventManager.Trigger(new ChatCommandReceived(player.OwnerClientId, words[0].ToLower(), words.Skip(1).ToArray()));
                FallChecks.Look();
            }
            PhysicsManager.OnBeforeSimulate += Type;
        }

        private static float[] Numbers(string[] args) => args.Select(a => float.Parse(a, CultureInfo.InvariantCulture)).ToArray();

        private static void DumpScene(string filter)
        {
            foreach (var root in Object.FindObjectsByType<Transform>(FindObjectsInactive.Include)
                         .Where(t => t.parent == null).OrderBy(t => t.name))
                DumpScenery(root, root.name, filter);
        }

        private static void DumpScenery(Transform t, string path, string filter)
        {
            var renderer = t.GetComponent<Renderer>();
            var collider = t.GetComponent<Collider>();
            var light = t.GetComponent<Light>();
            if ((renderer || collider || light) && (filter == null || path.IndexOf(filter, System.StringComparison.OrdinalIgnoreCase) >= 0))
            {
                var line = new StringBuilder(path).Append(" | ").Append(LayerMask.LayerToName(t.gameObject.layer))
                    .Append(t.gameObject.activeInHierarchy ? "" : " (inactive)");
                if (renderer)
                    line.Append(" | ").Append(renderer.GetType().Name).Append(renderer.enabled ? "" : " (off)")
                        .Append(" static=").Append(renderer.isPartOfStaticBatch)
                        .Append(" mat=").Append(string.Join(",", renderer.sharedMaterials.Select(m => m ? m.name + "<" + m.shader.name + ">" : "null")))
                        .Append(' ').Append(Describe(renderer.bounds));
                if (collider)
                    line.Append(" | ").Append(collider.GetType().Name).Append(collider.enabled ? "" : " (off)")
                        .Append(collider.isTrigger ? " trigger" : "").Append(' ').Append(Describe(collider.bounds)).Append(' ').Append(DescribeTouch(collider));
                if (light) line.Append(" | Light ").Append(light.type).Append(" i=").Append(light.intensity).Append(" pos=").Append(light.transform.position).Append(" range=").Append(light.range).Append(" baked=").Append(light.bakingOutput.lightmapBakeType).Append(" shadows=").Append(light.shadows);
                Log.Info(line.ToString());
            }
            for (int i = 0; i < t.childCount; i++) DumpScenery(t.GetChild(i), path + "/" + t.GetChild(i).name, filter);
        }

        private static void DumpTree(Transform t, int depth)
        {
            var line = new StringBuilder(new string(' ', depth * 2)).Append(t.name).Append(" [").Append(LayerMask.LayerToName(t.gameObject.layer)).Append("] ")
                .Append(string.Join(", ", t.GetComponents<Component>().Select(c => c ? c.GetType().Name : "missing")));
            foreach (var c in t.GetComponents<Collider>())
                line.Append(" | ").Append(c.GetType().Name).Append(c.enabled ? "" : " (off)").Append(c.isTrigger ? " trigger" : "")
                    .Append(' ').Append(Describe(c.bounds)).Append(" phys=").Append(c.sharedMaterial ? c.sharedMaterial.name + " b=" + c.sharedMaterial.bounciness + " f=" + c.sharedMaterial.dynamicFriction : "none")
                    .Append(" include=").Append(c.includeLayers.value).Append(" exclude=").Append(c.excludeLayers.value).Append(" priority=").Append(c.layerOverridePriority);
            if (t.TryGetComponent<Rigidbody>(out var rb))
                line.Append(" | mass=").Append(rb.mass).Append(" drag=").Append(rb.linearDamping).Append(" angDrag=").Append(rb.angularDamping).Append(" mode=").Append(rb.collisionDetectionMode);
            Log.Info(line.ToString());
            for (int i = 0; i < t.childCount; i++) DumpTree(t.GetChild(i), depth + 1);
        }

        private static void DumpSeats()
        {
            string tag = " #" + ++dumps;
            Log.Info($"seats mode={GameModes.Current} configured={Managers.Server.ServerConfig?.gameMode} phase={Managers.Game.Phase} timescale={Time.timeScale} walls={Object.FindObjectsByType<Transform>(FindObjectsInactive.Exclude).Count(t => t.name.StartsWith("Volleyball "))} "
                + $"legs={PlayerRegistry.GetPlayers().Count(p => p.PlayerBody && p.PlayerBody.transform.Find(BallBody.LegsName))} volleyballs={PuckRegistry.GetPucks().Count(p => p.GetComponent<VolleyBall>())} dodgeballs={PuckRegistry.GetPucks().Count(p => p.GetComponent<Flight>())} pucks={PuckRegistry.GetPucks().Count} "
                + $"told={(Wire.State.Active ? "dodgeball" : "")}{(VolleyWire.State.Active ? "volleyball" : "")}{(Wire.State.Active || VolleyWire.State.Active ? "" : "none")}" + tag);
            foreach (var p in PlayerRegistry.GetPlayers())
                Log.Info($"seat {p.OwnerClientId} {p.Team} {p.Role} {(p.PlayerPosition ? p.PlayerPosition.Name.ToString() : "none")} {p.Phase} body={(bool)p.PlayerBody}"
                    + (p.PlayerBody ? $" at={Arena.ToCourt(p.PlayerBody.transform.position):F1}" : "") + $" leaves={p.Stick && p.Stick.GetComponentsInChildren<Collider>(true).Any(c => c.layerOverridePriority > 1)}"
                    + (p.TryGetComponent<BotInputDriver>(out var driver) ? $" brain={AccessTools.Field(typeof(BotInputDriver), "brain").GetValue(driver)?.GetType().Name}" : "") + tag);
        }

        private static void DumpPositions()
        {
            foreach (var p in PlayerRegistry.GetPlayerPositions())
                Log.Info($"{p.Team} {p.Name} role={p.Role} pos={p.transform.position} yaw={p.transform.eulerAngles.y:F0}");
            foreach (var p in PuckRegistry.GetPuckPositions())
                Log.Info($"puck phase={p.Phase} pos={p.transform.position}");
            foreach (var team in new[] { PlayerTeam.Blue, PlayerTeam.Red })
                if (GoalRegistry.GetGoal(team) is { } goal)
                    Log.Info($"{team} goal pos={goal.transform.position} yaw={goal.transform.eulerAngles.y:F0} mouth={Describe(goal.MouthBounds)}");
        }


        private static int dumps;

        private static void DumpGame()
        {
            var game = Managers.Game;
            string tag = " #" + ++dumps;   // the game drops log lines that repeat within a second
            var mode = GameModes.Selected as DodgeballGameMode;
            Log.Info($"mode={GameModes.Current} phase={game.Phase} tick={game.Tick} round={game.Period} score={game.BlueScore}-{game.RedScore} overtime={game.IsOvertime} balls={PuckRegistry.GetPucks().Count}" + tag);
            if (mode == null || !mode.IsInitialized) return;
            Log.Info($"standing blue={mode.Standing(PlayerTeam.Blue)} red={mode.Standing(PlayerTeam.Red)} backLine={mode.AreaNow.Back:F1} sideLine={mode.AreaNow.Side:F1} "
                + $"waiting blue=[{string.Join(",", mode.WaitingFor(PlayerTeam.Blue).Select(p => p.OwnerClientId))}] red=[{string.Join(",", mode.WaitingFor(PlayerTeam.Red).Select(p => p.OwnerClientId))}]" + tag);
            foreach (var p in PlayerRegistry.GetPlayers())
            {
                var body = p.PlayerBody;
                Log.Info($"player {p.OwnerClientId} {p.Team} {p.Role} {p.Phase} g={p.Goals} a={p.Assists} out={mode.IsOut(p)}" + (!body ? " (no body)" :
                    $" pos={body.transform.position} speed={body.Rigidbody.linearVelocity.magnitude:F1} up={body.Upwardness:F2} slipped={body.HasSlipped} fallen={body.HasFallen} balance={body.KeepUpright.Balance:F2} grounded={body.IsGrounded}")
                    + (p.SpectatorCamera ? $" camera={p.SpectatorCamera.transform.position} looking={p.SpectatorCamera.transform.forward}" : "") + tag);
            }
            foreach (var puck in PuckRegistry.GetPucks())
                Log.Info($"ball {puck.NetworkObjectId} pos={puck.transform.position} speed={puck.Rigidbody.linearVelocity.magnitude:F1}" + tag);
        }

        private static void DumpSafePlace(Player player)
        {
            if (!(GameModes.Selected is DodgeballGameMode mode) || !player.PlayerPosition) return;
            var watch = System.Diagnostics.Stopwatch.StartNew();
            var at = SafePlace.Find(player, player.PlayerPosition.transform.position, mode.AreaNow);
            double ms = watch.Elapsed.TotalMilliseconds;
            float To(Vector3 other) => Vector3.ProjectOnPlane(other - at, Vector3.up).magnitude;
            var others = PlayerRegistry.GetPlayers().Where(p => p != player && p.PlayerBody).ToList();
            var foes = others.Where(p => p.Team != player.Team).ToList();
            Log.Info($"safe at {at} start={player.PlayerPosition.transform.position} outside={mode.AreaNow.Outside(Arena.ToCourt(at)):F1} body={(others.Count > 0 ? others.Min(p => To(p.PlayerBody.transform.position)) : 99f):F1} "
                + $"foe={(foes.Count > 0 ? foes.Min(p => To(p.PlayerBody.transform.position)) : 99f):F1} ball={PuckRegistry.GetPucks().Select(p => To(p.transform.position)).DefaultIfEmpty(99f).Min():F1} took={ms:F2}ms #{++dumps}");
        }

        private static System.Collections.IEnumerator WatchBalls()
        {
            var balls = PuckRegistry.GetPucks().ToList();
            var low = balls.Select(b => b.transform.position).ToArray();
            var high = low.ToArray();
            var up = new float[balls.Count];
            var spin = new float[balls.Count];
            int steps = 0;
            for (float until = Time.time + 1f; Time.time < until; steps++)
            {
                yield return new WaitForFixedUpdate();
                for (int i = 0; i < balls.Count; i++)
                {
                    if (!balls[i]) continue;
                    low[i] = Vector3.Min(low[i], balls[i].transform.position);
                    high[i] = Vector3.Max(high[i], balls[i].transform.position);
                    up[i] = Mathf.Max(up[i], Mathf.Abs(balls[i].Rigidbody.linearVelocity.y));
                    spin[i] = Mathf.Max(spin[i], balls[i].Rigidbody.angularVelocity.magnitude);
                }
            }
            Log.Info($"watched {steps} steps, bounce threshold {Physics.bounceThreshold}, sleep threshold {Physics.sleepThreshold}, contact offset {Physics.defaultContactOffset}, gravity {Physics.gravity.y}");
            for (int i = 0; i < balls.Count; i++)
                if (balls[i]) Log.Info($"ball {i} moved {((high[i] - low[i]) * 1000f).ToString("F1")} mm, lowest {low[i].y:F4}, up to {up[i]:F3} m/s up or down, spin {spin[i]:F2}, asleep={balls[i].Rigidbody.IsSleeping()} grounded={balls[i].IsGrounded}");
        }

        private static System.Collections.IEnumerator KeepStickOn(Puck ball, Player player, float seconds)
        {
            float until = Time.fixedTime + seconds;
            do
            {
                if (ball) Flight.Throw(ball, player, ball.Rigidbody.linearVelocity);
                yield return new WaitForFixedUpdate();
            }
            while (Time.fixedTime < until);
        }

        /// <summary>When it turns round at the floor, and then so much later. A touch counts from the next step on.</summary>
        private static System.Collections.IEnumerator AfterFloor(Puck ball, float seconds, System.Action then)
        {
            float landed = -1f, speed = 0f;
            while (landed < 0f || Time.fixedTime - landed < seconds - 0.015f)
            {
                yield return new WaitForFixedUpdate();
                if (!ball) yield break;
                if (landed < 0f && speed < 0f && ball.Rigidbody.linearVelocity.y >= 0f) landed = Time.fixedTime;
                speed = ball.Rigidbody.linearVelocity.y;
            }
            then();
        }

        private static System.Collections.IEnumerator GiveBall(Player player)
        {
            yield return new WaitForSeconds(0.5f);
            if (player && player.Stick)
                EventManager.Trigger(new PuckSpawnRequested(ShotChecks.AtBlade(player), Quaternion.identity, false, null));
        }

        private static Puck thrown;

        private static void Throw(Player player, float[] v, System.Action<Puck> then = null)
        {
            EventManager.Trigger(new PuckSpawnRequested(new Vector3(v[0], v[1], v[2]), Quaternion.identity, false, puck =>
            {
                thrown = puck;
                Flight.Throw(puck, player, new Vector3(v[3], v[4], v[5]));
                ShotChecks.Thrown(puck, player);
                then?.Invoke(puck);
            }));
        }

        private static void DumpLayers(Player player)
        {
            var names = new[] { "Puck", "Player", "Player Mesh", "Stick", "Ice", "Boards", "Goal Post", "Goal Net", "Goal Player Collider", "Puck Trigger", "Goal Trigger", "Goal Frame" };
            foreach (var a in names)
                Log.Info($"{a} ({LayerMask.NameToLayer(a)}) hits: " + string.Join(", ", Enumerable.Range(0, 32)
                    .Where(b => LayerMask.LayerToName(b) != "" && !Physics.GetIgnoreLayerCollision(LayerMask.NameToLayer(a), b)).Select(LayerMask.LayerToName)));
            var body = player ? player.PlayerBody : null;
            if (!body) return;
            var rb = body.Rigidbody;
            Log.Info($"body mass={rb.mass} inertia={rb.inertiaTensor.ToString("F4")} centre={rb.centerOfMass.ToString("F4")}");
            DumpTree(body.transform, 0);
        }

        private static void DumpBoards()
        {
            for (int angle = 0; angle <= 90; angle += 5)
            {
                var direction = Quaternion.Euler(0f, angle, 0f) * Vector3.right;
                if (Physics.Raycast(new Vector3(0f, 1f, 0f), direction, out var hit, 100f, LayerMask.GetMask("Boards")))
                    Log.Info($"{angle}: x={hit.point.x:F2} z={hit.point.z:F2}");
            }
        }

        private static void DumpOutline(string name)
        {
            var part = Object.FindAnyObjectByType<Level>().transform.Find("Rink/rink/" + name);
            var points = part.GetComponent<MeshFilter>().sharedMesh.vertices.Select(v => part.TransformPoint(v)).ToList();
            Log.Info($"{name} heights: " + string.Join(" ", points.Select(p => p.y.ToString("F3")).Distinct().OrderBy(y => y)));
            foreach (var p in points.Where(p => p.x >= -0.01f && p.z >= -0.01f).Select(p => $"{p.x:F3} {p.z:F3}").Distinct()
                         .OrderBy(t => Mathf.Atan2(float.Parse(t.Split(' ')[1]), float.Parse(t.Split(' ')[0]))))
                Log.Info(p);
        }

        private static void DumpStyle(string filter)
        {
            var level = Object.FindAnyObjectByType<Level>();
            var materials = new HashSet<Material>();
            foreach (var renderer in level.GetComponentsInChildren<Renderer>(true))
            {
                string path = renderer.name;
                for (var t = renderer.transform.parent; t && t != level.transform; t = t.parent) path = t.name + "/" + path;
                if (("Level/" + path).IndexOf(filter, System.StringComparison.OrdinalIgnoreCase) < 0) continue;
                var mesh = renderer.TryGetComponent<MeshFilter>(out var f) ? f.sharedMesh : null;
                Log.Info($"mesh {path} | " + (mesh ? $"{mesh.name} v={mesh.vertexCount} sub={mesh.subMeshCount} readable={mesh.isReadable} t={(mesh.isReadable ? mesh.triangles.Length / 3 : -1)}" : "none")
                    + " | " + string.Join(",", renderer.sharedMaterials.Select(m => m ? m.name : "null")));
                foreach (var m in renderer.sharedMaterials) if (m) materials.Add(m);
            }
            foreach (var m in materials)
                Log.Info($"material {m.name} | " + string.Join(" ", m.GetPropertyNames(MaterialPropertyType.Vector).Where(n => n.Contains("olor")).Select(n => n + "=" + m.GetVector(n)))
                    + " | " + string.Join(" ", m.GetPropertyNames(MaterialPropertyType.Float).Where(n => n is "_Smoothness" or "_Metallic" or "_Surface" or "_BumpScale" or "_Cutoff" or "_AlphaClip").Select(n => n + "=" + m.GetFloat(n)))
                    + " | " + string.Join(" ", m.GetPropertyNames(MaterialPropertyType.Texture).Where(n => m.GetTexture(n)).Select(n => $"{n}={m.GetTexture(n).name}({m.GetTexture(n).width}x{m.GetTexture(n).height}) x{m.GetTextureScale(n)}")));
        }

        /// <summary>What decides how things bounce off it and what it means to them.</summary>
        private static string DescribeTouch(Collider c)
        {
            var m = c.sharedMaterial;
            return $"tag={c.tag} phys=" + (m ? $"{m.name} b={m.bounciness} f={m.dynamicFriction}/{m.staticFriction} combine={m.bounceCombine}/{m.frictionCombine}" : "none")
                + $" include={c.includeLayers.value} exclude={c.excludeLayers.value} offset={c.contactOffset} with=" + string.Join(",", c.GetComponents<Component>().Where(x => !(x is Transform) && !(x is Collider)).Select(x => x.GetType().Name));
        }

        private static string Describe(Bounds b) => $"c=({b.center.x:F2},{b.center.y:F2},{b.center.z:F2}) s=({b.size.x:F2},{b.size.y:F2},{b.size.z:F2})";
    }
}
