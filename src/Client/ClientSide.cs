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
        private static Game dressed;        // for which of the games
        private static bool serve;          // the ball waits for one

        public static void Start()
        {
            listener = new EventListener();
            listener.Subscribe<LevelSpawned>(message => { level = message.Level; Refresh(); });
            listener.Subscribe<LevelDespawned>(message => { level = null; Refresh(); });
            listener.Subscribe<PuckSpawned>(message => { if (dressed != Game.None && Playing.Either) BallView.Dress(message.Puck); });
            Wire.StateChanged += Refresh;
            Wire.StateChanged += OutOnScoreboard.Refresh;
            Wire.StateChanged += ClockWords.Refresh;
            Wire.Happened += OnHappened;
            VolleyWire.StateChanged += Refresh;
            VolleyWire.StateChanged += ClockWords.Refresh;
            VolleyWire.StateChanged += BlowForServe;
            VolleyWire.Happened += OnHappened;
            Runner.Ticked += CourtView.Tick;
            Runner.Ticked += CourtMap.Tick;
            Runner.Ticked += Hud.Tick;
            Runner.Ticked += Sounds.Tick;
            Runner.LateTicked += CourtMap.LateTick;
            Runner.LateTicked += TeamCamera.Tick;
            Runner.LateTicked += ClockWords.Tick;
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
            Wire.StateChanged -= ClockWords.Refresh;
            Wire.Happened -= OnHappened;
            VolleyWire.StateChanged -= Refresh;
            VolleyWire.StateChanged -= ClockWords.Refresh;
            VolleyWire.StateChanged -= BlowForServe;
            VolleyWire.Happened -= OnHappened;
            Undress();
            TeamCamera.Stop();
            CourtMap.Restore();
            Hud.Remove();
            OutOnScoreboard.Restore();
            ClockWords.Restore();
            Sounds.Clean();
            Landing.Clean();
            Ball.Clean();
            VolleyView.Clean();
            Gym.Clean();
            Look.Clean();
        }

        private static void Refresh()
        {
            Arena.Is(level);
            if (!level || !Playing.Either)
            {
                Undress();
                return;
            }
            CourtView.Show(level);
            if (dressed == Playing.Now) return;
            BallView.UndressAll();
            dressed = Playing.Now;
            Ball.SpareFromSilhouettes(true);
            foreach (var puck in PuckRegistry.GetPucks()) BallView.Dress(puck);
            PositionSpots.Redraw();
        }

        /// <summary>At once, and all of it: the next mode may be another mod's, which takes the arena as it finds it.</summary>
        private static void Undress()
        {
            if (dressed != Game.None)
            {
                PositionSpots.PutBack();
                PositionSpots.Redraw();
            }
            dressed = Game.None;
            if (!level) Hud.Leave();
            CourtMap.Restore();
            CourtView.Hide();
            BallView.UndressAll();
            Ball.SpareFromSilhouettes(false);
        }

        private static void OnHappened(GameEvent happening)
        {
            DodgeHud.Report(happening);
            if (happening.What != Happening.Hit && happening.What != Happening.HarmlessHit) return;
            Knocks.Note($"{happening.What}: at {happening.Where:F1}");
            var me = PlayerRegistry.LocalPlayer;
            bool counts = happening.What == Happening.Hit, mine = me && me.NetworkObjectId == happening.Subject;
            // Whoever threw it should hear it from across the court. For whoever it puts out it is two of them at
            // once, the loudest there is.
            for (int i = 0; i < (mine && counts ? 2 : 1); i++) Sounds.Play("hit", happening.Where, counts ? 1f : 0.4f, 10f, 1f, 60, mine);
        }

        private static void OnHappened(VolleyEvent happening)
        {
            VolleyHud.Report(happening);
            Blow("whistle");
        }

        /// <summary>Whoever serves may do so from now on.</summary>
        private static void BlowForServe()
        {
            bool waits = VolleyWire.State.Serves != PlayerTeam.None;
            if (waits && !serve) Blow("serve");
            serve = waits;
        }

        /// <summary>The umpire's whistle: from the chair beside the net.</summary>
        private static void Blow(string how) =>
            Sounds.Play(how, Arena.ToWorld(new Vector3(VolleyWire.State.Court.HalfWidth + 1f, 2.2f, 0f)), 0.45f, 12f, 1f, 60);
    }
}
