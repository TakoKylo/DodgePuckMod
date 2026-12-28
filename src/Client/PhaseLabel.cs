using HarmonyLib;

namespace Dodgeball
{
    /// <summary>The scoreboard's words for what is going on: rounds, not periods. Sudden death is where the time is, see <see cref="SuddenDeathClock"/>.</summary>
    [HarmonyPatch(typeof(GameplayUtils), nameof(GameplayUtils.GetHumanizedGamePhase))]
    internal static class PhaseLabel
    {
        private static void Postfix(GamePhase phase, int period, bool isOvertime, ref string __result)
        {
            if (!Wire.State.Active) return;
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
    }
}
