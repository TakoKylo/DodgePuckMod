using System;
using System.IO;
using UnityEngine;

namespace Dodgeball
{
    /// <summary>Opens the files with the things that come ready made: the gym and the ball.</summary>
    internal static class Bundle
    {
        /// <summary>Null, with a line in the log, if the file is missing or damaged.</summary>
        public static AssetBundle Open(string folder, string file)
        {
            string path = Find(folder, file);
            return path == null ? null : AssetBundle.LoadFromFile(path);
        }

        /// <summary>Where a file is. Null, with a line in the log, if it is missing or damaged.</summary>
        public static string Find(string folder, string file)
        {
            string path = Plugin.File(folder, file);
            if (IsWhole(path)) return path;
            Log.Warn("nothing there, or a damaged file, at " + path);
            return null;
        }

        /// <summary>
        /// Whether the file is there with all of its bytes. One that was cut off, by a full disk for instance,
        /// would take the whole game down.
        /// </summary>
        private static bool IsWhole(string path)
        {
            try
            {
                using var file = File.OpenRead(path);
                var start = new byte[80];
                if (file.Read(start, 0, 64) < 64) return false;
                // "UnityFS", a number, two names that end with a zero, and then how long the file is
                int at = 12;
                for (int name = 0; name < 2; name++) at = Array.IndexOf(start, (byte)0, at) + 1;
                long length = 0;
                for (int i = 0; i < 8; i++) length = length << 8 | start[at + i];
                return length == file.Length;
            }
            catch (IOException)
            {
                return false;
            }
        }
    }
}
