using System.Collections;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HarmonyLib;
using UnityEngine;
using UnityEngine.Networking;

namespace Dodgeball
{
    /// <summary>The thump of a ball on a player, and the bounce that replaces the puck's knock on the ice and boards.</summary>
    internal static class Sounds
    {
        // On the puck. The game plays a random clip of the list, by its number.
        private static readonly string[] Knocks = { "Sounds/Hit Ice", "Sounds/Hit Boards" };
        private static readonly AccessTools.FieldRef<SynchronizedAudio, List<AudioClip>> ClipsOf =
            AccessTools.FieldRefAccess<SynchronizedAudio, List<AudioClip>>("audioClips");

        private static readonly Dictionary<SynchronizedAudio, List<AudioClip>> originals = new Dictionary<SynchronizedAudio, List<AudioClip>>();
        private static AudioClip hit, bounce;
        private static AudioSource template;

        public static IEnumerator Load()
        {
            yield return Load("hit.mp3", clip => hit = clip);
            yield return Load("bounce.mp3", clip => bounce = clip);
            // Balls that were already there.
            if (Wire.State.Active)
                foreach (var puck in PuckRegistry.GetPucks()) SwapKnocks(puck);
        }

        private static IEnumerator Load(string file, System.Action<AudioClip> done)
        {
            string path = Plugin.File("sounds", file);
            if (!File.Exists(path))
            {
                Log.Warn("no sound file at " + path);
                yield break;
            }
            using var request = UnityWebRequestMultimedia.GetAudioClip(new System.Uri(path).AbsoluteUri, AudioType.MPEG);
            yield return request.SendWebRequest();
            if (request.result != UnityWebRequest.Result.Success) Log.Warn($"could not load {file}: {request.error}");
            else done(DownloadHandlerAudioClip.GetContent(request));
        }

        public static void SwapKnocks(Puck puck)
        {
            if (!bounce || !puck) return;
            foreach (var path in Knocks)
            {
                var place = puck.transform.Find(path);
                if (!place || !place.TryGetComponent<SynchronizedAudio>(out var audio) || originals.ContainsKey(audio)) continue;
                if (!template) template = place.GetComponent<AudioSource>();
                var clips = ClipsOf(audio);
                originals[audio] = clips;
                ClipsOf(audio) = Enumerable.Repeat(bounce, clips.Count).ToList();
            }
        }

        public static void RestoreKnocks()
        {
            foreach (var entry in originals)
                if (entry.Key) ClipsOf(entry.Key) = entry.Value;
            originals.Clear();
        }

        public static void PlayHit(Vector3 where, float volume)
        {
            if (!hit) return;
            var place = new GameObject("Dodgeball Hit") { hideFlags = HideFlags.HideAndDontSave };
            place.transform.position = where;
            var source = place.AddComponent<AudioSource>();
            source.clip = hit;
            source.volume = volume;
            source.pitch = Random.Range(0.94f, 1.06f);
            source.spatialBlend = 1f;
            source.minDistance = 4f;
            source.maxDistance = 60f;
            // Through the same volume slider as the puck's own sounds.
            if (template) source.outputAudioMixerGroup = template.outputAudioMixerGroup;
            source.Play();
            Object.Destroy(place, hit.length / source.pitch + 0.1f);
        }

        public static void Clean()
        {
            RestoreKnocks();
            if (hit) Object.Destroy(hit);
            if (bounce) Object.Destroy(bounce);
            hit = bounce = null;
        }
    }
}
