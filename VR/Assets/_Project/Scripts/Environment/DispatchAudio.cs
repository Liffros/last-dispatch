using System.Collections.Generic;
using FirefighterVR.Core;
using FirefighterVR.Interactions;
using FirefighterVR.Player;
using UnityEngine;

namespace FirefighterVR.Environment
{
    internal sealed class DispatchAudio : MonoBehaviour
    {
        private const string MusicKey = "Dispatch.Music", EffectsKey = "Dispatch.Effects";
        private readonly Dictionary<string, AudioClip> clips = new();
        private readonly List<(AudioSource source, float gain)> world = new();
        private MissionManager mission;
        private VRPlayerRig rig;
        private AudioSource music, ui, radio, voice, fire, spark, cough, boots, companion, breath;
        private Vector3 previous, partnerPrevious;
        private float walked, followed, coughAt, background = 1f;
        private bool paused, found, escort, extinguished, retreat, safe, entered;
        private string pending;
        public bool Briefing;
        public float Music { get; private set; }
        public float Effects { get; private set; }

        public void Configure(MissionManager manager, VRPlayerRig player)
        {
            mission = manager;
            rig = player;
            Music = PlayerPrefs.GetFloat(MusicKey, .6f);
            Effects = PlayerPrefs.GetFloat(EffectsKey, .8f);
            foreach (var clip in Resources.LoadAll<AudioClip>("DispatchAudio")) clips[clip.name] = clip;
            music = Source(transform, false);
            ui = Source(transform, false);
            mission.RadioReceived += Signal;
        }

        private static AudioSource Source(Transform node, bool spatial)
        {
            var source = node.gameObject.AddComponent<AudioSource>();
            source.playOnAwake = false;
            source.spatialBlend = spatial ? 1f : 0f;
            source.dopplerLevel = 0f;
            source.minDistance = 1.65f;
            source.maxDistance = 16f;
            return source;
        }

        public AudioSource Track(Transform node, float gain, string loop = null, bool spatial = true)
        {
            var source = Source(node, spatial);
            world.Add((source, gain));
            source.volume = Effects * gain;
            if (loop != null)
            {
                source.loop = true;
                source.clip = clips[loop];
                source.Play();
            }
            return source;
        }

        public void Begin(Transform level, Transform partner, Transform landing)
        {
            world.Clear();
            paused = found = escort = extinguished = retreat = safe = entered = false;
            walked = followed = 0f;
            background = 1f;
            previous = rig.transform.position;
            partnerPrevious = partner.position;
            coughAt = 2f;
            cough = spark = null;
            pending = "VoiceReady";
            radio = Track(level, .34f, null, false);
            Signal();
            voice = Track(level, .86f, null, false);
            boots = Track(level, .39f, null, false);
            companion = Track(partner, .30f);
            breath = Track(level, .105f, "Breath", false);
            Track(landing, .28f, "Landing");
            Track(landing, .13f, "Siren");
            Track(landing, .083f, "Alarm");
        }

        public void Incident(Transform origin, bool electrical)
        {
            fire = Track(origin, .50f, "Fire");
            if (electrical) spark = Track(origin, .43f, "Spark");
        }

        public void Victim(Transform person) => cough = Track(person, .56f);

        public void Equipment(FireExtinguisher item)
        {
            var metal = Track(item.transform, .48f);
            item.onGrab.AddListener(() => metal.PlayOneShot(clips["Pick"]));
            item.onRelease.AddListener(() => metal.PlayOneShot(clips["Drop"]));
            var stream = Track(item.transform, .34f);
            stream.clip = clips["Spray"];
            stream.loop = true;
            item.gameObject.AddComponent<EquipmentSound>().Bind(item, stream, metal, clips["Pin"], mission);
        }

        public void Adjust(bool score, int step)
        {
            if (score) Music = Mathf.Clamp01(Music + step * .1f);
            else Effects = Mathf.Clamp01(Effects + step * .1f);
            PlayerPrefs.SetFloat(score ? MusicKey : EffectsKey, score ? Music : Effects);
            PlayerPrefs.Save();
            foreach (var (source, gain) in world)
                if (source) source.volume = gain * Effects;
        }

        public void Click() => ui.PlayOneShot(clips["Click"], .32f * Effects);

        private void Signal()
        {
            if (radio && radio.isActiveAndEnabled && !radio.isPlaying) radio.PlayOneShot(clips["Radio"]);
        }

        public void Follow()
        {
            if (!entered) pending = "VoiceFollow";
            entered = true;
        }

        private void Step(AudioSource source, ref Vector3 last, ref float distance, bool player)
        {
            var position = player ? rig.transform.position : source.transform.position;
            float delta = Vector3.Distance(last, position);
            last = position;
            if (delta > 1f) return;
            distance += delta;
            if (distance < .81f) return;
            distance -= .81f;
            source.pitch = .92f + .15f * Mathf.PingPong(Time.time * 1.43f, 1f);
            source.PlayOneShot(clips["Boot"]);
            source.PlayOneShot(clips["Cloth"], .34f);
        }

        private void Update()
        {
            string cue = mission.Phase switch
            {
                MissionPhase.Menu => Briefing ? "Brief" : "Menu",
                MissionPhase.Completed => "Win",
                MissionPhase.Failed => "Loss",
                _ => mission.Withdrawing ? "Tension" : null
            };
            var clip = cue == null ? null : clips[cue];
            if (music.clip != clip)
            {
                music.Stop();
                music.clip = clip;
                music.loop = mission.InMission || mission.Phase == MissionPhase.Menu;
                if (clip) music.Play();
            }
            music.volume = Music * (mission.InMission ? .17f : .38f);
            if (!mission.InMission)
            {
                foreach (var (source, _) in world) if (source) source.Stop();
                world.Clear();
                return;
            }
            if (paused != (Time.timeScale == 0f))
            {
                paused = !paused;
                foreach (var (source, _) in world)
                    if (source) { if (paused) source.Pause(); else source.UnPause(); }
                if (paused) music.Pause(); else music.UnPause();
            }
            if (paused) return;

            Step(boots, ref previous, ref walked, true);
            Step(companion, ref partnerPrevious, ref followed, false);
            // Leave room for short radio messages even next to the fire.
            float mix = Mathf.MoveTowards(background, voice.isPlaying ? .42f : 1f, Time.deltaTime * 3f);
            if (mix != background)
            {
                background = mix;
                foreach (var (source, gain) in world)
                    if (source && source != radio && source != voice) source.volume = Effects * gain * background;
            }
            fire.volume = Effects * background * .50f * (1f - mission.FireProgress);
            if (mission.FireOut && fire.isPlaying) fire.Stop();
            if (spark && (mission.PowerDisconnected || mission.FireOut) && spark.isPlaying) spark.Stop();
            breath.volume = Effects * background * (.105f + .17f * mission.SmokeLevel);
            if (cough && !mission.VictimSaved && mission.Elapsed >= coughAt)
            {
                cough.PlayOneShot(clips["Cough"]);
                coughAt = mission.Elapsed + 9f + Mathf.PingPong(mission.Elapsed, 5f);
            }
            if (!found && mission.VictimFound) { found = true; pending = "VoiceRescue"; }
            if (!extinguished && mission.FireOut) { extinguished = true; pending = "VoiceOut"; }
            if (!escort && mission.EscortingToAssembly) { escort = true; pending = "VoiceEscort"; }
            if (!retreat && mission.MustReturn)
            {
                retreat = true;
                pending = mission.Withdrawing ? "VoiceSmoke" : "VoiceReturn";
            }
            if (!safe && (retreat || mission.EscortingToAssembly) && companion.transform.position.z > 2.85f)
            {
                safe = true;
                pending = "VoiceSafe";
            }
            if (!mission.EscortingToAssembly && !retreat) safe = false;
            if (pending != null && !voice.isPlaying && !radio.isPlaying && mission.Elapsed > .65f)
            {
                Signal();
                voice.clip = clips[pending];
                voice.PlayDelayed(.32f);
                pending = null;
            }
        }

        private void OnDestroy()
        {
            if (mission) mission.RadioReceived -= Signal;
        }
    }
}
