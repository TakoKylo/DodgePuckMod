using UnityEngine;

namespace Dodgeball
{
    /// <summary>What the bots of both modes have in common: they skate the way the game's own do, but know how to stop.</summary>
    internal abstract class GymBot : BotBrain
    {
        private const float Braking = 3.5f;     // m/s²

        protected static void Brake(Player me, PlayerBody body) =>
            me.PlayerInput.StopInput.ServerValue = Vector3.ProjectOnPlane(body.Rigidbody.linearVelocity, Vector3.up).sqrMagnitude > 0.04f;

        /// <summary>How far it goes on from here with the brakes on.</summary>
        protected static float Glide(Vector3 velocity) => velocity.sqrMagnitude / (2f * Braking);

        /// <summary>Forwards, or backwards when it is behind: a turn on the way would take it over a line.</summary>
        /// <param name="hurry">Sprints, and turns on the way. It has walls around it, and no lines.</param>
        protected static void Skate(BotInputDriver driver, PlayerBody body, Vector3 way, bool hurry = false)
        {
            float ahead = Vector3.Angle(body.transform.forward, way);
            if (ahead < (hurry ? 110f : 60f)) driver.MoveToward(body.transform.position + way, hurry);
            else if (ahead < 120f) driver.HoldFacing(body.transform.position + way);
            else
            {
                var input = driver.Player.PlayerInput;
                float turn = Vector3.SignedAngle(body.transform.forward, -way, Vector3.up);
                input.MoveInput.ServerValue = new Vector2(Mathf.Clamp(turn / 45f, -1f, 1f), -1f);
                input.SprintInput.ServerValue = false;
                input.StopInput.ServerValue = false;
            }
        }
    }
}
