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
            ["positions"] = "player and puck start positions, goals",
            ["dodge"] = "mode, phase, score, who is out, back line, every player and ball",
            ["style"] = "[name filter] meshes (vertices, triangles) and material values of the arena",
            ["throw"] = "x y z vx vy vz: a ball thrown by the player from there, at that velocity",
            ["layers"] = "the layers that matter here, what they collide with, and a skater's mass properties",
            ["claim"] = "position name: the player asks for that position on their team, as the position screen does",
            ["corner"] = "distance to the boards from the centre, every 5 degrees",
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
                case "positions": DumpPositions(); break;
                case "dodge": DumpGame(); break;
                case "style": DumpStyle(args.Length > 0 ? args[0] : "Level"); break;
                case "throw": Throw(player, args.Select(a => float.Parse(a, CultureInfo.InvariantCulture)).ToArray()); break;
                case "layers": DumpLayers(player); break;
                case "claim": EventManager.Trigger(new PlayerPositionClaimRequested(player, PlayerRegistry.GetPlayerPosition(player.Team, args[0]))); break;
                case "corner": DumpBoards(); break;
                default: Log.Warn("unknown debug action " + name); break;
            }
        }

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
                        .Append(collider.isTrigger ? " trigger" : "").Append(' ').Append(Describe(collider.bounds));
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
                    .Append(" include=").Append(c.includeLayers.value).Append(" exclude=").Append(c.excludeLayers.value);
            if (t.TryGetComponent<Rigidbody>(out var rb))
                line.Append(" | mass=").Append(rb.mass).Append(" drag=").Append(rb.linearDamping).Append(" angDrag=").Append(rb.angularDamping).Append(" mode=").Append(rb.collisionDetectionMode);
            Log.Info(line.ToString());
            for (int i = 0; i < t.childCount; i++) DumpTree(t.GetChild(i), depth + 1);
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
            Log.Info($"standing blue={mode.Standing(PlayerTeam.Blue)} red={mode.Standing(PlayerTeam.Red)} backLine={mode.BackLineNow:F1} "
                + $"waiting blue=[{string.Join(",", mode.WaitingFor(PlayerTeam.Blue).Select(p => p.OwnerClientId))}] red=[{string.Join(",", mode.WaitingFor(PlayerTeam.Red).Select(p => p.OwnerClientId))}]" + tag);
            foreach (var p in PlayerRegistry.GetPlayers())
            {
                var body = p.PlayerBody;
                Log.Info($"player {p.OwnerClientId} {p.Team} {p.Role} {p.Phase} g={p.Goals} a={p.Assists}" + (!body ? " (no body)" :
                    $" pos={body.transform.position} speed={body.Rigidbody.linearVelocity.magnitude:F1} up={body.Upwardness:F2} slipped={body.HasSlipped} fallen={body.HasFallen} balance={body.KeepUpright.Balance:F2} grounded={body.IsGrounded} out={mode.IsOut(p)}") + tag);
            }
            foreach (var puck in PuckRegistry.GetPucks())
                Log.Info($"ball {puck.NetworkObjectId} pos={puck.transform.position} speed={puck.Rigidbody.linearVelocity.magnitude:F1}" + tag);
        }

        private static void Throw(Player player, float[] v)
        {
            EventManager.Trigger(new PuckSpawnRequested(new Vector3(v[0], v[1], v[2]), Quaternion.identity, false, puck =>
            {
                EventManager.Trigger(new PuckTouched(puck, player, true));
                puck.Rigidbody.linearVelocity = new Vector3(v[3], v[4], v[5]);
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

        private static string Describe(Bounds b) => $"c=({b.center.x:F2},{b.center.y:F2},{b.center.z:F2}) s=({b.size.x:F2},{b.size.y:F2},{b.size.z:F2})";
    }
}
