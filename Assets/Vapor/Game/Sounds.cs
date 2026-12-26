using System;
using UnityEngine;

namespace VaporStore
{
    /// Every sound is generated in code, so the prototype needs no audio files.
    public sealed class Sounds : MonoBehaviour
    {
        const int Rate = 44100;
        static readonly int[] Scale = { 0, 2, 4, 7, 9, 12, 14, 16, 19, 21, 24 };
        AudioSource[] voices;
        int next;
        AudioClip pop, thud, pick, chime, tick;

        void Awake()
        {
            voices = new AudioSource[16];
            for (int i = 0; i < voices.Length; i++) voices[i] = gameObject.AddComponent<AudioSource>();
            pop = Make("Pop", .13f, t => Mathf.Sin(2 * Mathf.PI * (420 * t + 1.6f * (1 - Mathf.Exp(-60 * t)))) * Mathf.Exp(-32 * t));
            thud = Make("Thud", .22f, t => (Mathf.Sin(2 * Mathf.PI * 85 * t) + .4f * (Mathf.PerlinNoise(t * 3000, 0) - .5f)) * Mathf.Exp(-22 * t));
            pick = Make("Pick", .12f, t => Mathf.Sin(2 * Mathf.PI * (260 * t + 900 * t * t)) * Mathf.Exp(-20 * t));
            tick = Make("Tick", .03f, t => Mathf.Sin(2 * Mathf.PI * 1900 * t) * Mathf.Exp(-160 * t));
            chime = Make("Chime", .9f, t => (Mathf.Sin(2 * Mathf.PI * 523 * t) + .4f * Mathf.Sin(2 * Mathf.PI * 1046 * t)) * Mathf.Exp(-5 * t));
        }

        static AudioClip Make(string name, float seconds, Func<float, float> wave)
        {
            var d = new float[(int)(Rate * seconds)];
            for (int i = 0; i < d.Length; i++)
                d[i] = wave((float)i / Rate) * Mathf.Min(1, i / 90f) * Mathf.Min(1, (d.Length - i) / 400f);
            var c = AudioClip.Create(name, d.Length, 1, Rate, false);
            c.SetData(d, 0);
            return c;
        }

        void Play(AudioClip c, float volume, float semitones, float delay = 0)
        {
            var v = voices[next++ % voices.Length];
            v.clip = c; v.volume = volume; v.pitch = Mathf.Pow(2, semitones / 12);
            v.PlayDelayed(delay);
        }

        public void Pop(float fill, bool quiet) => Play(pop, quiet ? .1f : .5f, Scale[Mathf.Clamp(Mathf.RoundToInt(fill * (Scale.Length - 1)), 0, Scale.Length - 1)]);
        public void Heavy() => Play(thud, .7f, -9);
        public void ReelTick(float tension) => Play(tick, .16f, tension * 12);
        public void Pick() => Play(pick, .4f, 0);
        public void Buy() { int[] n = { 7, 12, 19 }; for (int i = 0; i < n.Length; i++) Play(chime, .25f, n[i], i * .06f); }
        public void No() => Play(thud, .3f, 7);
        public void BoardDone() { for (int i = 0; i < 3; i++) Play(chime, .22f, i * 4 - (i == 2 ? 1 : 0), i * .07f); }
        public void SectionDone() { int[] n = { 0, 4, 7, 12, 16, 19 }; for (int i = 0; i < n.Length; i++) Play(chime, .3f, n[i], .25f + i * .11f); }
    }
}
