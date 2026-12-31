namespace Dodgeball
{
    /// <summary>How somebody went out, in words. The kill feed, the chat and the server's log all use these.</summary>
    internal static class Words
    {
        /// <summary>Short, like "headshot off the wall". After a bounce off a player it still needs their name.</summary>
        public static string How(GameEvent happening)
        {
            switch (happening.What)
            {
                case Happening.Hit: return Shot(happening.Part) + Off(happening.Off);
                case Happening.TippedIn: return "tipped in";
                case Happening.CrossedCentre: return "crossed the centre line";
                case Happening.CrossedBackLine: return "crossed the back line";
                case Happening.CrossedSideLine: return "crossed the side line";
                case Happening.LeftCircle: return "left the circle";
                case Happening.CaughtByZone: return "caught by the zone";
                default: return "";
            }
        }

        /// <summary>At the start of a sentence.</summary>
        public static string Number(int number) => number switch
        {
            1 => "One",
            2 => "Two",
            3 => "Three",
            4 => "Four",
            5 => "Five",
            _ => number.ToString(),
        };

        private static string Shot(BodyPart part)
        {
            switch (part)
            {
                case BodyPart.Head: return "headshot";
                case BodyPart.Body: return "body shot";
                case BodyPart.Legs: return "leg shot";
                default: return "hit";
            }
        }

        private static string Off(Bounce bounce)
        {
            switch (bounce)
            {
                case Bounce.Floor: return " on the bounce";
                case Bounce.Wall: return " off the wall";
                case Bounce.Ball: return " off a ball";
                case Bounce.Goal: return " off the goal";
                case Bounce.Player: return " off";
                default: return "";
            }
        }
    }
}
