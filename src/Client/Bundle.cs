using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using Object = UnityEngine.Object;

namespace Dodgeball
{
    /// <summary>
    /// What came out of such files, down to the last picture, to free it all later. The files themselves are closed as
    /// soon as everything is out: left open, they would take as much memory again.
    /// </summary>
    internal sealed class Unpacked
    {
        private readonly HashSet<Object> all = new HashSet<Object>();

        public void Add(GameObject made)
        {
            all.Add(made);
            foreach (var part in made.GetComponentsInChildren<MeshRenderer>(true))
            {
                all.Add(part.GetComponent<MeshFilter>().sharedMesh);
                if (part.sharedMaterial) Add(part.sharedMaterial);
            }
        }

        public void Add(Material material)
        {
            if (!all.Add(material)) return;
            all.Add(material.shader);
            foreach (int picture in material.GetTexturePropertyNameIDs()) all.Add(material.GetTexture(picture));
        }

        public void Free()
        {
            foreach (var thing in all)
                if (thing) Object.DestroyImmediate(thing, true);
            all.Clear();
        }
    }

    /// <summary>Opens the files with the things that come ready made: the gym, the balls and the volleyball court.</summary>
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
