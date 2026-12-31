using System;

namespace Dodgeball
{
    /// <summary>What there is around the court, apart from the floor.</summary>
    [Flags]
    internal enum Wall : byte
    {
        None = 0,
        Side = 1,
        Back = 2,
        Roof = 4,
    }

    /// <summary>
    /// What a ball has met since a stick last had it, and when that makes it out. The server decides with this, its bots
    /// and the ring on everybody's floor look ahead with it.
    ///
    /// Out are the ceiling and the back wall of the others. A serve may come off one side wall and nothing else on its
    /// way; as long as it is on its own side whoever serves can still have it once more. In a rally a ball that has been at two walls may not go over the net until somebody else has had it.
    /// </summary>
    internal struct Course
    {
        /// <summary>Whose ball it is: whoever had it last pays for it if it is out. Nobody's before the serve.</summary>
        public PlayerTeam By;

        /// <summary>It comes straight from the serve.</summary>
        public bool Serve;

        /// <summary>How many walls it has been at.</summary>
        public byte Walls;

        /// <summary>A serve that has been at the back wall behind whoever serves. Like that it may not go over.</summary>
        public bool OffBack;

        /// <summary>It gets to one, on this side of the net. True if that is out.</summary>
        public bool Meets(in VolleyCourt court, Wall wall, float z, out VolleyNews how)
        {
            how = default;
            if (By == PlayerTeam.None) return false;
            if (wall == Wall.Roof)
            {
                how = VolleyNews.Ceiling;
                return court.CeilingIsOut;
            }
            if (Walls < byte.MaxValue) Walls++;
            bool own = z * Court.Side(By) > 0f;
            if (wall == Wall.Back && court.BackWallIsOut)
            {
                how = VolleyNews.BackWall;
                if (!own) return true;
                OffBack |= Serve;
            }
            else how = VolleyNews.TwoWalls;
            return Serve && !own && Walls > 1;
        }

        /// <summary>It gets over the net, to this side. True if it may not.</summary>
        public bool Crosses(float z, out VolleyNews how)
        {
            how = OffBack ? VolleyNews.BackWall : VolleyNews.TwoWalls;
            if (By == PlayerTeam.None || z * Court.Side(By) > 0f) return false;
            if (OffBack || Walls > 1) return true;
            // Only the serve has to be careful over there as well.
            if (!Serve) Walls = 0;
            return false;
        }
    }
}
