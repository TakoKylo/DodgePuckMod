using System.Linq;
using UnityEngine;
using UnityEngine.UIElements;

namespace Dodgeball
{
    /// <summary>What the parts on the screen are put together from, and how players and teams are written there.</summary>
    internal static class HudKit
    {
        public const int NameSize = 13, SmallSize = 11, TitleSize = 15, DetailSize = 12;
        public const float DotSize = 9f, DotGap = 2f;
        private const int LongestName = 16;

        public static readonly Color Warning = new Color(1f, 0.83f, 0.3f);
        public static readonly Color Quiet = new Color(0.85f, 0.86f, 0.88f);

        // ---- words ----

        public static string Ordinal(int n)
        {
            string ending = n % 100 / 10 == 1 ? "th" : n % 10 == 1 ? "st" : n % 10 == 2 ? "nd" : n % 10 == 3 ? "rd" : "th";
            return n + ending;
        }

        public static string Capital(string text) => char.ToUpper(text[0]) + text.Substring(1);

        public static Player Find(ulong id) => id == 0 ? null : PlayerRegistry.GetPlayers().FirstOrDefault(p => p.NetworkObjectId == id);

        /// <summary>Without the number, unless the name is hidden and that is all there is to tell them apart.</summary>
        public static string NameOf(Player player)
        {
            if (!player) return "SOMEONE";
            string name = PlayerUtils.IsIdentityHidden(player.SteamId) ? PlayerUtils.GetDisplayName(player) : player.Username;
            if (name.Length > LongestName) name = name.Substring(0, char.IsHighSurrogate(name[LongestName - 3]) ? LongestName - 4 : LongestName - 2).TrimEnd() + "..";
            return Inked(name.ToUpper(), player.Team);
        }

        /// <summary>The team's colour, but lighter: names have to be readable on thin glass over a brown floor and a red wall.</summary>
        public static Color Ink(PlayerTeam team)
        {
            Color.RGBToHSV(PlayerUtils.GetTeamColor(team), out float hue, out float saturation, out _);
            return Color.HSVToRGB(hue, saturation * 0.7f, 1f);
        }

        public static string Inked(string text, PlayerTeam team) => StringUtils.WrapInColor(text, "#" + ColorUtility.ToHtmlStringRGB(Ink(team)));

        // ---- parts ----

        public static void IgnoreMouse(VisualElement part)
        {
            part.pickingMode = PickingMode.Ignore;
            foreach (var element in part.Query<VisualElement>().ToList()) element.pickingMode = PickingMode.Ignore;
        }

        /// <summary>A row across the whole screen with its content in the middle.</summary>
        public static VisualElement Centred(VisualElement parent)
        {
            var row = Row();
            row.style.position = Position.Absolute;
            row.style.left = row.style.right = 0;
            row.style.justifyContent = Justify.Center;
            parent.Add(row);
            return row;
        }

        public static void Show(VisualElement element, bool on) => element.style.display = on ? DisplayStyle.Flex : DisplayStyle.None;

        public static VisualElement Row()
        {
            var row = new VisualElement { pickingMode = PickingMode.Ignore };
            row.style.flexDirection = FlexDirection.Row;
            row.style.alignItems = Align.Center;
            return row;
        }

        public static Label Text(VisualElement panel, int size)
        {
            var label = Glass.Label(panel, "", size);
            panel.Add(label);
            return label;
        }

        public static VisualElement Dot(float size, Color color, bool filled)
        {
            var dot = new VisualElement { pickingMode = PickingMode.Ignore };
            dot.style.width = dot.style.height = size;
            Round(dot, size / 2f);
            dot.style.backgroundColor = filled ? color : new Color(0f, 0f, 0f, 0.45f);
            var edge = filled ? new Color(1f, 1f, 1f, 0.85f) : new Color(color.r, color.g, color.b, 0.7f);
            dot.style.borderTopColor = dot.style.borderBottomColor = dot.style.borderLeftColor = dot.style.borderRightColor = edge;
            dot.style.borderTopWidth = dot.style.borderBottomWidth = dot.style.borderLeftWidth = dot.style.borderRightWidth = 1;
            return dot;
        }

        private static void Round(VisualElement element, float radius) =>
            element.style.borderTopLeftRadius = element.style.borderTopRightRadius = element.style.borderBottomLeftRadius = element.style.borderBottomRightRadius = radius;

        public static void Stretch(VisualElement element)
        {
            element.style.position = Position.Absolute;
            element.style.left = element.style.right = element.style.top = element.style.bottom = 0;
        }

        /// <summary>
        /// Two rows of dots under the scoreboard, one for each team, on one glass. Both are as wide as the longer one, so
        /// that the gap between them is in the middle of the screen.
        /// </summary>
        public static VisualElement TeamDots(VisualElement root, out VisualElement blue, out VisualElement red)
        {
            var dots = Centred(root);
            dots.style.top = 118;
            var glass = Glass.Panel(out var outer, 4, 8);
            glass.style.borderLeftWidth = 0;    // a stripe on one side only would push the rest over
            blue = Row();
            red = Row();
            blue.style.marginRight = red.style.marginLeft = 6;
            blue.style.justifyContent = Justify.FlexEnd;
            var both = Row();
            both.Add(blue);
            both.Add(red);
            glass.Add(both);
            dots.Add(outer);
            return dots;
        }

        /// <summary>One of those rows. The dots that are filled are the ones next to the middle.</summary>
        public static void Fill(VisualElement row, PlayerTeam team, int filled, int all, float wide)
        {
            row.Clear();
            row.style.width = wide;
            for (int i = 0; i < all; i++)
            {
                var dot = Dot(DotSize, PlayerUtils.GetTeamColor(team), team == PlayerTeam.Blue ? all - 1 - i < filled : i < filled);
                dot.style.marginLeft = dot.style.marginRight = DotGap;
                row.Add(dot);
            }
        }
    }
}
