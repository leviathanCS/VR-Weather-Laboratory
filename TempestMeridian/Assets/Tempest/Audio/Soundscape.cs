using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using UnityEngine;

namespace Tempest
{
    /// <summary>Spatial city, weather and machinery synthesized in memory.</summary>
    public sealed partial class Soundscape : MonoBehaviour
    {
        readonly Dictionary<string, AudioClip> clips = new Dictionary<string, AudioClip>();
        readonly List<AudioSource> speakers = new List<AudioSource>();
        readonly ConcurrentQueue<KeyValuePair<string, float[]>> ready = new ConcurrentQueue<KeyValuePair<string, float[]>>();
        readonly System.Random random = new System.Random(771);
        AudioSource music;
        float musicGain;
        public void SetMusic(int level)
        {
            musicGain=level==2?0f:level==1?.36f:.185f;
            if(musicGain==0)music.volume=0;
        }

        AudioSource streets, track, drizzle, breeze, flakes, river, storm, funnel;
        AudioSource birds, bell, sky, horn, switches, signal, motor, starter, contactor;
        AudioSource steps, plumbing, linkage, flow;
        AudioSource door, vent, emergency, supply, manifold, discharge;
        float nextLink, nextStep;
        bool rightFoot;
        CancellationTokenSource cancellation;
        Task generator;
        bool muted, running, boosting;
        float shaft, pressure, burst;
        float nextBird = 1.4f, nextBell = 3.2f, nextHorn = 7.8f;

        public void Build()
        {
            if (cancellation != null) return;
            cancellation = new CancellationTokenSource();
            // The worker touches only plain managed samples. Unity objects stay on the main thread.
            var token = cancellation.Token;
            var queue = ready;
            generator = Task.Run(() =>
            {
                foreach (string key in SoundDesign.Ambience)
                {
                    if (token.IsCancellationRequested) return;
                    queue.Enqueue(new KeyValuePair<string, float[]>(key, SoundDesign.Render(key)));
                }
            }, token);

            // One streamed stereo bed across all rooms. Keep heavy weather and
            // mechanical alarms in the foreground without restarting on travel.
            music = Speaker("Evening Current");
            music.volume = 0;
            music.loop = true;
            music.priority = 90;
            music.clip = Resources.Load<AudioClip>("EveningCurrent");
            if(music.clip)music.Play();
            switches = Speaker("Switches");
            signal = Speaker("Chimes");
            contactor = Speaker("Power relays");
            motor = Speaker("Generator motor", 1f);
            starter = Speaker("Generator clutch", .75f);
            motor.transform.position = starter.transform.position = new Vector3(0, 1.98f, -5.76f);
            motor.minDistance = starter.minDistance = 1.7f;
            motor.maxDistance = starter.maxDistance = 10.5f;
            steps = Speaker("Steel deck");
            plumbing = Speaker("Pump and pipe fittings", .68f);
            plumbing.transform.position = new Vector3(-6.73f,1.35f,-1.7f);
            flow = Speaker("Water intake", .72f);
            flow.transform.position = new Vector3(-7.57f,1.34f,-1.61f);
            linkage = Speaker("Mechanical linkage");
            emergency=Speaker("Emergency signal");
            emergency.priority=25;
            supply=Speaker("Electrical bus");
            discharge=Speaker("Discharge valve",.31f);
            discharge.transform.position=new Vector3(0,1.29f,-1.69f);
            discharge.priority=45;
            manifold=Speaker("Pressure manifold",.87f);
            manifold.transform.position=new Vector3(-3.2f,2.88f,-.65f);
            manifold.minDistance=2.3f;
            manifold.maxDistance=14f;
            door=Speaker("Pneumatic hatch",.94f);
            vent=Speaker("Steam release",1f);
            door.minDistance=vent.minDistance=1.5f;
            door.maxDistance=vent.maxDistance=7.8f;
            sky = Speaker("Lightning", .72f);
            birds = Speaker("Swifts", 1f);
            bell = Speaker("Tram bell", 1f);
            horn = Speaker("Traffic", 1f);
            track = Speaker("Tram wheels", 1f);
            streets = Speaker("Streets", .6f);
            streets.transform.position = new Vector3(1f, 1f, 9f);
            drizzle = Speaker("Rain");
            breeze = Speaker("Wind");
            flakes = Speaker("Snow");
            river = Speaker("High water", .5f);
            river.transform.position = new Vector3(-2f, .8f, 6f);
            storm = Speaker("Storm");
            funnel = Speaker("Vortex", .55f);
            funnel.transform.position = new Vector3(-3f, 3f, 9f);
            RoomSpeakers();
            foreach (string key in SoundDesign.Controls)
                Load(key, SoundDesign.Render(key));
        }

        AudioSource Speaker(string title, float spatial = 0f)
        {
            var speaker = new GameObject(title).AddComponent<AudioSource>();
            speaker.transform.SetParent(transform, false);
            speaker.playOnAwake = false;
            speaker.spatialBlend = spatial;
            speaker.rolloffMode = AudioRolloffMode.Linear;
            speaker.minDistance = 3f;
            speaker.maxDistance = 24f;
            speaker.dopplerLevel = 0f;
            speaker.mute = muted;
            speakers.Add(speaker);
            return speaker;
        }

        void Load(string key, float[] data)
        {
            var clip = AudioClip.Create(key, data.Length, 1, SoundDesign.Rate, false);
            clip.SetData(data, 0);
            clips.Add(key, clip);
            AudioSource loop = key switch
            {
                "city" => streets, "track" => track, "rain" => drizzle, "wind" => breeze,
                "snow" => flakes, "flood" => river, "storm" => storm, "tornado" => funnel, "motor" => motor,
                "pipes" => manifold,
                "tableFan"=>tableFan, "condenser"=>coolingFan, "embers"=>fire,
                _ => null
            };
            if (loop == null) return;
            loop.volume = 0;
            loop.loop = true;
            loop.clip = clip;
            loop.Play();
        }

        public void Factory(bool powered, bool charging)
        {
            running = powered;
            boosting = charging;
        }

        internal void Pressure(float water,float peak)
        {
            pressure=water;
            burst=peak;
        }

        public void Tick(float dt, Vector3 tramPosition, float rain, float wind, float snow,
                         float sun, float thunder, float flood, float tornado)
        {
            if (cancellation == null) return;
            if (generator != null && generator.IsCompleted)
            {
                if (generator.IsFaulted) Debug.LogException(generator.Exception, this);
                generator = null;
            }
            // Limit native uploads even if the whole bank finished during scene loading.
            for (int i = 0; i < 2 && ready.TryDequeue(out var item); i++)
                Load(item.Key, item.Value);

            bell.transform.position = track.transform.position = tramPosition;
            float fade = 1f - Mathf.Exp(-5f * dt);
            float rough = Mathf.Max(Mathf.Max(rain, thunder), Mathf.Max(tornado, flood));
            float calm = (1f - .8f * rough) * (1f - .55f * snow);
            float headroom = 1f / Mathf.Sqrt(Mathf.Max(1f, rain * rain + wind * wind + .6f * snow * snow +
                                                         .7f * thunder * thunder + flood * flood + tornado * tornado));
            float musicMix = musicGain * (1f - .55f * Mathf.Max(rough, wind * .55f));
            Mix(music, musicMix, 1f - Mathf.Exp(-1.65f * Time.unscaledDeltaTime));
            Mix(streets, StreetAmount * calm * outside, fade);
            Mix(track, TrainAmount * (.4f + .6f * calm) * outside, fade);
            Mix(breeze, .56f * wind * headroom, fade);
            Mix(drizzle, .61f * rain * headroom, fade);
            Mix(flakes, .40f * snow * headroom, fade);
            Mix(storm, .40f * thunder * headroom, fade);
            Mix(river, .55f * flood * headroom, fade);
            Mix(funnel, .72f * tornado * headroom, fade);
            // Keep the rear generator audible when walking between bays.
            float rpm = boosting ? 1f : running ? .58f : 0f;
            shaft = Mathf.MoveTowards(shaft, rpm, dt * (rpm > shaft ? .87f : .45f));
            Mix(motor, (.26f+.064f*burst) * shaft, fade);
            motor.pitch = .54f + .72f * shaft - .11f * burst;
            Mix(manifold,(.123f*pressure+.19f*burst),fade);
            manifold.pitch=.76f+.24f*pressure+.27f*burst;
            if(discharge.isPlaying) Mix(discharge,.52f,fade);
            breeze.pitch = .8f + .36f * wind;
            drizzle.pitch = .92f + .16f * rain;
            funnel.pitch = .78f + .34f * tornado;

            if ((nextBell -= dt) <= 0f)
            {
                if(region==0)Shot(bell, "bell", .31f * calm * outside, Range(.94f, 1.02f));
                nextBell = Range(10f, 18f);
            }
            if ((nextBird -= dt) <= 0f)
            {
                birds.transform.position = new Vector3(Range(-7f, 7f), Range(3f, 5f), Range(3f, 11f));
                if(region!=8 && region!=9)Shot(birds, "birds", .17f * sun * calm * (1f - rough)*outside*dayBirds, Range(.8f, 1.25f));
                nextBird = Range(3.2f, 8.5f);
            }
            if ((nextHorn -= dt) <= 0f)
            {
                horn.transform.position = new Vector3(Range(-8f, 8f), 1f, Range(6f, 15f));
                if(region==0||region==2||region==7)Shot(horn,"horn",.12f*calm*outside,Range(.8f,1.16f));
                nextHorn = Range(14f, 24f);
            }
        }

        static void Mix(AudioSource source, float target, float fade)
        {
            float v = Mathf.Lerp(source.volume, target, fade);
            source.volume = v < .0001f ? 0f : v;
        }

        public void Strike(Vector3 point)
        {
            sky.transform.position=point;
            Play("thunder");
        }

        public void LocateVortex(Vector3 point) => funnel.transform.position=point;

        public void Mechanism(string cue,Vector3 position)
        {
            if(muted || cancellation==null) return;
            AudioSource source=cue=="door"||cue=="shutters"?door:vent;
            source.transform.position=position;
            Shot(source,cue,source==door?.25f:.19f,Range(.94f,1.05f));
        }

        bool dischargePaused;
        public void FollowRelease(bool live,bool hold)
        {
            if(!live)
            {
                if(dischargePaused || discharge.isPlaying)discharge.Stop();
                dischargePaused=false;
            }
            else if(hold && !dischargePaused && discharge.isPlaying)
            {
                discharge.Pause();dischargePaused=true;
            }
            else if(!hold && dischargePaused)
            {
                discharge.UnPause();dischargePaused=false;
            }
        }

        public void Play(string cue)
        {
            if (muted || cancellation == null || string.IsNullOrEmpty(cue)) return;
            switch (cue)
            {
                case "alarm":
                    Shot(emergency,cue,.21f,1f);
                    break;
                case "shutdown": case "restart":
                    Shot(supply,cue,.32f,1f);
                    break;
                case "fuse": case "cable": case "lock": case "key": case "aim":
                    Shot(contactor,cue,cue=="aim"?.16f:.27f,Range(.96f,1.04f));
                    break;
                case "crate": case "lift": case "door": case "steam":
                    Shot(linkage,cue,.27f,Range(.94f,1.05f));
                    break;
                case "step":
                    if(Time.unscaledTime<nextStep) break;
                    nextStep=Time.unscaledTime+.158f;
                    rightFoot=!rightFoot;
                    steps.panStereo=rightFoot?.10f:-.10f;
                    Shot(steps,cue,Range(.091f,.123f),Range(.88f,1.09f));
                    break;
                case "pump":
                    Shot(plumbing,cue,.35f,Range(.90f,1.07f));
                    break;
                case "hose":
                    Shot(flow,cue,.32f,Range(.96f,1.04f));
                    break;
                case "chain": case "ratchet": case "valve":
                    if(Time.unscaledTime<nextLink) break;
                    nextLink=Time.unscaledTime+(cue=="ratchet"?.046f:.090f);
                    Shot(linkage,cue,cue=="ratchet"?.16f:.21f,Range(.88f,1.14f));
                    break;
                case "lever": case "latch":
                    Shot(linkage,cue,cue=="lever"?.37f:.22f,Range(.93f,1.07f));
                    break;
                case "thunder":
                    Shot(sky, cue, .58f, Range(.81f, 1.11f));
                    break;
                case "press": case "grab": case "drop":
                    Shot(switches, cue, .27f, Range(.95f, 1.06f));
                    break;
                case "generator":
                    Shot(starter, cue, .40f, 1f);
                    break;
                case "fastRelease":
                case "activate":
                    dischargePaused=false;Shot(discharge,cue,.52f,1f);
                    break;
                case "plug": case "fault":
                    Shot(contactor, cue, cue == "fault" ? .27f : .34f, 1f);
                    break;
                default:
                    Shot(signal, cue, .35f, 1f);
                    break;
            }
        }

        void Shot(AudioSource source, string key, float volume, float pitch)
        {
            if (muted || volume < .001f || !clips.TryGetValue(key, out var clip)) return;
            source.pitch = pitch;
            source.volume = volume;
            source.clip = clip;
            source.Play();
        }

        float Range(float low, float high) => low + (float)random.NextDouble() * (high - low);

        public void Mute(bool value)
        {
            muted = value;
            foreach (var speaker in speakers) speaker.mute = value;
        }

        void OnDestroy()
        {
            cancellation?.Cancel();
            CloseRegions();
            cancellation?.Dispose();
            foreach (var clip in clips.Values) Destroy(clip);
            foreach (var speaker in speakers)
                if (speaker != null) Destroy(speaker.gameObject);
        }
    }
}
