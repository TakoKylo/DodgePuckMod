using HarmonyLib;

namespace Dodgeball
{
    /// <summary>
    /// The scoreboard's words for what is going on: rounds or rallies, not periods. Sudden death is where the time is, see
    /// <see cref="ClockWords"/>.
    /// </summary>
    [HarmonyPatch(typeof(GameplayUtils), nameof(GameplayUtils.GetHumanizedGamePhase))]
    internal static class PhaseLabel
    {
        private static void Postfix(GamePhase phase, int period, bool isOvertime, ref string __result)
        {
            if (Playing.Volleyball) Volleyball(phase, period, ref __result);
            if (!Playing.Dodgeball) return;
            switch (phase)
            {
                case GamePhase.FaceOff:
                    __result = "GET READY";
                    break;
                case GamePhase.Play:
                    __result = "ROUND " + period;
                    break;
                case GamePhase.BlueScore:
                case GamePhase.RedScore:
                    __result = "ROUND WON";
                    break;
                case GamePhase.Intermission:
                    __result = "ROUND DRAWN";
                    break;
            }
        }

        private static void Volleyball(GamePhase phase, int period, ref string result)
        {
            var state = VolleyWire.State;
            switch (phase)
            {
                case GamePhase.FaceOff:
                    result = "GET READY";
                    break;
                case GamePhase.Play:
                    result = state.Serves == PlayerTeam.None ? "RALLY " + period : state.MatchPoint ? "MATCH POINT" : state.Serves == PlayerTeam.Blue ? "BLUE SERVES" : "RED SERVES";
                    break;
                case GamePhase.BlueScore:
                case GamePhase.RedScore:
                    result = "POINT";
                    break;
            }
        }
    }
}
