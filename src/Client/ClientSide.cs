using UnityEngine;

namespace Dodgeball
{
    /// <summary>
    /// Everything you see and hear: the gym, the balls, the sounds and the screen. All of it follows the
    /// state the server sends, so it comes and goes with the mode and leaves hockey as it was.
    /// </summary>
    internal static class ClientSide
    {
        private static EventListener listener;
        private static Level level;
        private static bool dressed;

        public static void Start()
        {
            listener = new EventListener();
            listener.Subscribe<LevelSpawned>(message => { level = message.Level; Refresh(); });
            listener.Subscribe<LevelDespawned>(message => { level = null; Refresh(); });
            listener.Subscribe<PuckSpawned>(message => { if (dressed) Dress(message.Puck); });
            Wire.StateChanged += Refresh;
            Wire.StateChanged += OutOnScoreboard.Refresh;
            Wire.StateChanged += SuddenDeathClock.Refresh;
            Wire.Happened += OnHappened;
            Runner.Ticked += CourtView.Tick;
            Runner.Ticked += CourtMap.Tick;
            Runner.Ticked += Hud.Tick;
            Runner.LateTicked += TeamCamera.Tick;
            Runner.LateTicked += SuddenDeathClock.Tick;
            level = Object.FindAnyObjectByType<Level>();
            Runner.Run(Sounds.Load());
        }

        public static void Stop()
        {
            if (listener == null) return;
            listener.Dispose();
            listener = null;
            Wire.StateChanged -= Refresh;
            Wire.StateChanged -= OutOnScoreboard.Refresh;
            Wire.StateChanged -= SuddenDeathClock.Refresh;
            Wire.Happened -= OnHappened;
            Undress();
            TeamCamera.Stop();
            CourtMap.Restore();
            Hud.Remove();
            OutOnScoreboard.Restore();
            SuddenDeathClock.Restore();
            Sounds.Clean();
            BallView.Clean();
            Look.Clean();
        }

        private static void Refresh()
        {
            if (!Wire.State.Active || !level)
            {
                Undress();
                return;
            }
            CourtView.Show(level, Wire.State.Court);
            if (dressed) return;
            dressed = true;
            foreach (var puck in PuckRegistry.GetPucks()) Dress(puck);
            PositionSpots.Redraw();
        }

        private static void Dress(Puck puck)
        {
            BallView.Dress(puck);
            Sounds.SwapKnocks(puck);
        }

        private static void Undress()
        {
            if (dressed) PositionSpots.Redraw();
            dressed = false;
            CourtView.Hide();
            BallView.UndressAll();
            Sounds.RestoreKnocks();
        }

        private static void OnHappened(GameEvent happening)
        {
            Hud.Report(happening);
            if (happening.What == Happening.Hit) Sounds.PlayHit(happening.Where, 1f);
            else if (happening.What == Happening.HarmlessHit) Sounds.PlayHit(happening.Where, 0.45f);
        }
    }
}
