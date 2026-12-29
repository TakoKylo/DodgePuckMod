using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using UnityEngine;
using UnityEngine.Audio;
using Object = UnityEngine.Object;
using Random = UnityEngine.Random;

namespace Dodgeball
{
    /// <summary>
    /// The recordings in the folder sounds, and what plays them. A file is called after its set with a number
    /// behind it (floor-1.wav, floor-2.wav): one of the set is picked each time, never the same twice in a row.
    /// </summary>
    internal static class Sounds
    {
        private const int Voices = 24;

        // Only 32 sounds can be heard at once, and every player and ball has some that go on all the time, mostly
        // silent. With more than that a new one has to wait for a place, and only about one gets it every frame: the
        // thump of a hit came up to 0.2 s late. So this many voices always keep a place, by playing nothing.
        private const int Kept = 6;

        private sealed class Set
        {
            public AudioClip[] Clips;
            public int Last = -1;

            public AudioClip Next()
            {
                int next = Random.Range(0, Clips.Length - (Last < 0 || Clips.Length == 1 ? 0 : 1));
                if (Last >= 0 && Clips.Length > 1 && next >= Last) next++;
                Last = next;
                return Clips[next];
            }
        }

        private static readonly Dictionary<string, Set> sets = new Dictionary<string, Set>();
        private static readonly List<AudioSource> voices = new List<AudioSource>();     // the first ones keep a place
        private static AudioClip nothing;

        /// <summary>The puck's own, for the same volume slider as everything else in the game.</summary>
        public static AudioMixerGroup Mixer { get; set; }

        public static bool Loaded => sets.Count > 0;

        public static void Load()
        {
            AudioSettings.OnAudioConfigurationChanged += Restarted;
            ReadAll();
        }

        /// <summary>
        /// There is another device, a headset for instance. Unity has started its audio anew, and of clips that
        /// don't come from the game's own files nothing is left then. Neither is the volume the player has set:
        /// without that a hit would be at its loudest.
        /// </summary>
        private static void Restarted(bool otherDevice)
        {
            Drop();
            ReadAll();
            var volumes = Managers.Audio ? Managers.Audio.Mixer : null;
            volumes?.SetGlobalVolume(SettingsManager.GlobalVolume);
            volumes?.SetGameVolume(SettingsManager.GameVolume);
        }

        private static void ReadAll()
        {
            string folder = Path.GetDirectoryName(Plugin.File("sounds", "x"));
            if (!Directory.Exists(folder))
            {
                Log.Warn("no sounds at " + folder);
                return;
            }
            var clips = new List<AudioClip>();
            foreach (var path in Directory.GetFiles(folder, "*.wav").OrderBy(path => path, StringComparer.Ordinal))
            {
                try { clips.Add(Read(path)); }
                catch (Exception e) { Log.Warn($"could not read {Path.GetFileName(path)}: {e.Message}"); }
            }
            foreach (var set in clips.GroupBy(clip => clip.name.Substring(0, Math.Max(0, clip.name.LastIndexOf('-')))))
                sets[set.Key] = new Set { Clips = set.ToArray() };
        }

        /// <summary>A WAV with 16 bits. Not an MP3: those begin with some silence, and a knock has to come at once.</summary>
        private static AudioClip Read(string path)
        {
            using var reader = new BinaryReader(File.OpenRead(path));
            string Name() => new string(reader.ReadChars(4));
            if (Name() != "RIFF" || reader.ReadInt32() < 0 || Name() != "WAVE") throw new InvalidDataException("not a WAV");
            int channels = 0, rate = 0;
            while (reader.BaseStream.Position + 8 <= reader.BaseStream.Length)
            {
                string part = Name();
                int size = reader.ReadInt32();
                long next = reader.BaseStream.Position + size + size % 2;
                if (part == "fmt ")
                {
                    int kind = reader.ReadInt16();
                    channels = reader.ReadInt16();
                    rate = reader.ReadInt32();
                    reader.ReadInt32();
                    reader.ReadInt16();
                    if (kind != 1 || reader.ReadInt16() != 16) throw new InvalidDataException("only plain 16 bit");
                }
                else if (part == "data" && channels > 0)
                {
                    var bytes = reader.ReadBytes(size);
                    var samples = new float[bytes.Length / 2];
                    for (int i = 0; i < samples.Length; i++) samples[i] = BitConverter.ToInt16(bytes, 2 * i) / 32768f;
                    var clip = AudioClip.Create(Path.GetFileNameWithoutExtension(path), samples.Length / channels, channels, rate, false);
                    clip.SetData(samples, 0);
                    return clip;
                }
                reader.BaseStream.Position = next;
            }
            throw new InvalidDataException("nothing in it");
        }

        /// <summary>Every frame. In the other modes the places are the game's.</summary>
        public static void Tick()
        {
            bool on = Loaded && Wire.State.Active;
            if (!on && !nothing) return;
            voices.RemoveAll(voice => !voice);
            if (!on)
            {
                foreach (var voice in voices) voice.Stop();
                Object.Destroy(nothing);
                nothing = null;
                return;
            }
            if (!nothing)
            {
                nothing = AudioClip.Create("nothing", 4800, 1, 48000, false);
                nothing.SetData(new float[4800], 0);
            }
            while (voices.Count < Kept) Make();
            for (int i = 0; i < Kept; i++)
            {
                var voice = voices[i];
                if (voice.isPlaying) continue;
                voice.clip = nothing;
                voice.loop = true;
                // Loud, as far as the game can tell, or the place would go to something else.
                voice.volume = 1f;
                voice.spatialBlend = 0f;
                voice.outputAudioMixerGroup = Mixer;
                voice.Play();
            }
        }

        /// <summary>One of a set, at a place. Up to <paramref name="near"/> metres away it has its full volume, twice as far half of that.</summary>
        /// <param name="inside">It isn't out there but happens to the player: straight into both ears.</param>
        public static void Play(string set, Vector3 where, float volume, float near = 5f, float pitch = 1f, int priority = 128, bool inside = false)
        {
            if (sets.TryGetValue(set, out var from)) Play(from.Next(), where, volume, near, pitch, priority, inside);
        }

        public static void Play(AudioClip clip, Vector3 where, float volume, float near, float pitch, int priority, bool inside = false)
        {
            var voice = Free();
            voice.transform.position = where;
            voice.clip = clip;
            voice.loop = false;
            voice.volume = Mathf.Clamp01(volume);
            voice.pitch = pitch * Random.Range(0.96f, 1.04f);
            voice.minDistance = near;
            voice.spatialBlend = inside ? 0f : 1f;
            voice.priority = priority;
            voice.outputAudioMixerGroup = Mixer;
            voice.Play();
        }

        private static AudioSource Free()
        {
            voices.RemoveAll(voice => !voice);
            bool Waits(AudioSource voice) => nothing && voice.clip == nothing;
            var free = voices.FirstOrDefault(voice => Waits(voice) && !voice.isVirtual) ?? voices.FirstOrDefault(voice => Waits(voice) || !voice.isPlaying);
            if (free) return free;
            return voices.Count < Voices ? Make() : voices.OrderBy(voice => voice.clip.length - voice.time).First();
        }

        private static AudioSource Make()
        {
            var made = new GameObject("Dodgeball Sound") { hideFlags = HideFlags.HideAndDontSave }.AddComponent<AudioSource>();
            Object.DontDestroyOnLoad(made.gameObject);
            made.playOnAwake = false;
            made.dopplerLevel = 0f;
            made.rolloffMode = AudioRolloffMode.Logarithmic;
            made.maxDistance = 120f;
            voices.Add(made);
            return made;
        }

        private static void Drop()
        {
            foreach (var clip in sets.Values.SelectMany(set => set.Clips))
                if (clip) Object.Destroy(clip);
            sets.Clear();
            if (nothing) Object.Destroy(nothing);
            nothing = null;
        }

        public static void Clean()
        {
            AudioSettings.OnAudioConfigurationChanged -= Restarted;
            foreach (var voice in voices)
                if (voice) Object.Destroy(voice.gameObject);
            voices.Clear();
            Drop();
            Mixer = null;
        }
    }
}
