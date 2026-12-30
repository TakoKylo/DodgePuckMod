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
            listener.Subscribe<PuckSpawned>(message => { if (dressed) BallView.Dress(message.Puck); });
            Wire.StateChanged += Refresh;
            Wire.StateChanged += OutOnScoreboard.Refresh;
            Wire.StateChanged += SuddenDeathClock.Refresh;
            Wire.Happened += OnHappened;
            Runner.Ticked += CourtView.Tick;
            Runner.Ticked += CourtMap.Tick;
            Runner.Ticked += Hud.Tick;
            Runner.Ticked += Sounds.Tick;
            Runner.LateTicked += TeamCamera.Tick;
            Runner.LateTicked += SuddenDeathClock.Tick;
            level = Object.FindAnyObjectByType<Level>();
            Sounds.Load();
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
            Ball.Clean();
            Gym.Clean();
            Look.Clean();
        }

        private static void Refresh()
        {
            Arena.Is(level);
            if (!Wire.State.Active || !level)
            {
                Undress();
                return;
            }
            CourtView.Show(level, Wire.State.Court);
            if (dressed) return;
            dressed = true;
            Ball.SpareFromSilhouettes(true);
            foreach (var puck in PuckRegistry.GetPucks()) BallView.Dress(puck);
            PositionSpots.Redraw();
        }

        private static void Undress()
        {
            if (dressed) PositionSpots.Redraw();
            dressed = false;
            CourtView.Hide();
            BallView.UndressAll();
            Ball.SpareFromSilhouettes(false);
        }

        private static void OnHappened(GameEvent happening)
        {
            Hud.Report(happening);
            if (happening.What != Happening.Hit && happening.What != Happening.HarmlessHit) return;
            Knocks.Note($"{happening.What}: at {happening.Where:F1}");
            var me = PlayerRegistry.LocalPlayer;
            bool counts = happening.What == Happening.Hit, mine = me && me.NetworkObjectId == happening.Subject;
            // Whoever threw it should hear it from across the court. For whoever it puts out it is two of them at
            // once, the loudest there is.
            for (int i = 0; i < (mine && counts ? 2 : 1); i++) Sounds.Play("hit", happening.Where, counts ? 1f : 0.4f, 10f, 1f, 60, mine);
        }
    }
}
