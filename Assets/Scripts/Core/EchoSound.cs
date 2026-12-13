using System;
using UnityEngine;

namespace EchoIslands
{
    internal enum Cue
    {
        Hover, Click, Grass, Stone, Jump, Land, Spring, Gravity, Glass, Break, Tick,
        Checkpoint, Dusk, Dawn, Death, Rebirth, Pickup, Offer, Crossing, Arrival, Victory
    }

    // Music shares a single DSP timeline. A change of world only moves the fader,
    // so even a reversed cast preserves the current bar of the score.
    public sealed class EchoSound : MonoBehaviour
    {
        static EchoSound live;
        readonly AudioClip[] sounds = new AudioClip[(int)Cue.Victory+1];
        readonly AudioSource[] voices = new AudioSource[10];
        AudioSource light, dark;
        WorldState world;
        float music, effects, blend, gain;
        int next;
        bool menu = true;

        AudioSource Source()
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = 0f;
            source.dopplerLevel = 0f;
            source.bypassReverbZones = true;
            return source;
        }

        void Awake()
        {
            live = this;
            light = Source();
            dark = Source();
            for (int i=0;i<voices.Length;i++) voices[i] = Source();
            foreach (var clip in Resources.LoadAll<AudioClip>("EchoAudio"))
            {
                if (clip.name == "Daybreak") light.clip = clip;
                else if (clip.name == "Nightfall") dark.clip = clip;
                else if (Enum.TryParse(clip.name,out Cue cue)) sounds[(int)cue] = clip;
            }
            RefreshVolumes();
            world = WorldState.Instance;
            if (world != null) world.TransitionStarted += Shift;
            double start = AudioSettings.dspTime+.15;
            StartStem(light,start);
            StartStem(dark,start);
        }

        static void StartStem(AudioSource track,double start)
        {
            if (track.clip == null) return;
            track.loop = true;
            track.priority = 16;
            track.volume = 0f;
            track.PlayScheduled(start);
        }

        void Update()
        {
            float dt = Time.unscaledDeltaTime;
            float target = menu ? .18f : world != null ? world.blend : 0f;
            blend = Mathf.MoveTowards(blend,target,dt*1.95f);
            gain = Mathf.MoveTowards(gain,music*(menu ? .78f : .52f),dt*.68f);
            light.volume = gain*Mathf.Cos(blend*Mathf.PI*.5f);
            dark.volume = gain*Mathf.Sin(blend*Mathf.PI*.5f);
        }

        internal static void RefreshVolumes()
        {
            AudioListener.volume = Mathf.Clamp01(PlayerPrefs.GetFloat("echo_volume",.85f));
            if (live == null) return;
            live.music = Mathf.Clamp01(PlayerPrefs.GetFloat("echo_music",.56f));
            live.effects = Mathf.Clamp01(PlayerPrefs.GetFloat("echo_sfx",.88f));
            foreach (var source in live.voices) source.volume = live.effects;
        }

        internal static void Menu(bool active)
        {
            if (live == null) return;
            live.menu = active;
            if (active) foreach (var source in live.voices) source.Stop();
        }

        void Shift(WorldKind target) => Play(target == WorldKind.Dark ? Cue.Dusk : Cue.Dawn,.58f);

        internal static void Play(Cue cue,float gain=1f,float pitch=1f)
        {
            if (live == null || live.effects <= 0f) return;
            var clip = live.sounds[(int)cue];
            if (clip == null) return;
            var source = live.voices[live.next];
            live.next = (live.next+1)%live.voices.Length;
            source.Stop();
            source.pitch = pitch;
            source.PlayOneShot(clip,gain);
        }

        void OnDestroy()
        {
            if (world != null) world.TransitionStarted -= Shift;
            if (live == this) live = null;
        }
    }
}
