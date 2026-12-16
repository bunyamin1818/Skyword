using System;
using System.Collections;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.Networking;

namespace Skyword.Core
{
    public sealed class AudioManager : MonoBehaviour
    {
        readonly Dictionary<string, AudioClip> bank = new Dictionary<string, AudioClip>();
        readonly Dictionary<string, AudioClip> music = new Dictionary<string, AudioClip>();
        readonly AudioSource[] decks = new AudioSource[2];
        readonly AudioSource[] voices = new AudioSource[20];
        string folder, requested;
        int deck, voice;
        float duck, musicGain, soundGain;
        double lastNote;
        bool muted;

        AudioSource Source(bool loop = false)
        {
            var source = gameObject.AddComponent<AudioSource>();
            source.loop = loop;
            source.playOnAwake = false;
            source.spatialBlend = 0;
            source.volume = 0;
            return source;
        }

        public void Init(SaveState save)
        {
            folder = Path.Combine(Application.streamingAssetsPath, "Skyword");
            for (int i = 0; i < decks.Length; i++)
                decks[i] = Source(true);
            for (int i = 0; i < voices.Length; i++)
                voices[i] = Source();
            Apply(save);
            StartCoroutine(LoadEffects());
            foreach (var key in new[] { "bgm_sky", "bgm_emerald", "bgm_desert" })
                StartCoroutine(LoadTheme(key));
        }

        // Android packs StreamingAssets in the APK. No OS directory enumeration is available there.
        static readonly string[] Effects = "beam bonus boom chain chest click coin complete flight ice invalid jet landing lose mega note1 note10 note2 note3 note4 note5 note6 note7 note8 note9 pop1 pop2 pop3 pop4 pop5 pop6 pop7 pop8 pop9 ready shield star1 star2 star3 start swap tick win wind".Split(' ');
        IEnumerator LoadEffects()
        {
            foreach (string key in Effects)
            {
                // Canonical stereo 16-bit PCM with a 44 byte header.
                string file = folder + "/" + key + ".wav";
                byte[] bytes;
#if UNITY_ANDROID && !UNITY_EDITOR
                using(var download=UnityWebRequest.Get(file))
                {
                    yield return download.SendWebRequest();
                    if(download.result!=UnityWebRequest.Result.Success)
                    {
                        Debug.LogError("Audio "+key+" "+download.error);
                        continue;
                    }
                    bytes=download.downloadHandler.data;
                }
#else
                bytes = File.ReadAllBytes(file);
#endif
                if (bytes.Length <= 44 || BitConverter.ToInt16(bytes, 22) != 2 ||
                    BitConverter.ToInt16(bytes, 34) != 16 || BitConverter.ToInt32(bytes, 40) != bytes.Length - 44)
                    throw new InvalidDataException(file);
                float[] pcm = new float[(bytes.Length - 44) / 2];
                for (int j = 0; j < pcm.Length; j++)
                    pcm[j] = BitConverter.ToInt16(bytes, 44 + 2 * j) / 32768f;
                var clip = AudioClip.Create(key, pcm.Length / 2, 2, BitConverter.ToInt32(bytes, 24), false);
                clip.SetData(pcm, 0);
                bank.Add(key, clip);
            }
            if (bank.Count != 44)
                Debug.LogError("Incomplete sound bank " + bank.Count);
            yield break;
        }

        IEnumerator LoadTheme(string key)
        {
            string uri = folder.Contains("://") ? folder + "/" + key + ".mp3" : new Uri(Path.Combine(folder, key + ".mp3")).AbsoluteUri;
            using (var req = UnityWebRequestMultimedia.GetAudioClip(uri, AudioType.MPEG))
            {
                yield return req.SendWebRequest();
                if (req.result != UnityWebRequest.Result.Success)
                {
                    Debug.LogError(key + " " + req.error);
                    yield break;
                }
                var clip = DownloadHandlerAudioClip.GetContent(req);
                clip.name = key;
                music[key] = clip;
                if (requested == key)
                    PlayMusic(key);
            }
        }

        public void Apply(SaveState save)
        {
            muted = save.muted;
            musicGain = .37f * Mathf.Clamp01(save.music / 100f);
            soundGain = Mathf.Clamp01(save.effects / 100f);
            foreach (var s in decks)
                s.mute = muted;
            foreach (var s in voices)
            {
                s.mute = muted;
                if (muted || soundGain <= 0)
                    s.Stop();
            }
        }

        public void PlayMusic(string key)
        {
            requested = key;
            if (!music.TryGetValue(key, out var clip) || decks[deck].clip == clip)
                return;
            deck ^= 1;
            if (decks[deck].clip == clip && decks[deck].isPlaying)
                return;
            decks[deck].clip = clip;
            decks[deck].volume = 0;
            decks[deck].Play();
        }

        void Update()
        {
            if (decks[0] == null || decks[1] == null)
                return;
            duck = Mathf.Max(0, duck - Time.unscaledDeltaTime);
            for (int i = 0; i < decks.Length; i++)
            {
                float target = i == deck ? musicGain * (duck > 0 ? .34f : 1) : 0;
                var s = decks[i];
                s.volume = Mathf.MoveTowards(s.volume, target, (duck > 0 ? 1.6f : .22f) * Time.unscaledDeltaTime);
                if (i != deck && s.volume == 0 && s.isPlaying)
                    s.Stop();
            }
        }

        void Play(string id, float gain = 1, double start = 0)
        {
            if (muted || soundGain <= 0 || bank.Count < Effects.Length && !bank.ContainsKey(id))
                return;
            if (!bank.TryGetValue(id, out var clip))
            {
                Debug.LogError("Missing audio cue " + id);
                return;
            }
            var s = voices[voice];
            voice = (voice + 1) % voices.Length;
            s.Stop();
            s.clip = clip;
            s.volume = gain * soundGain;
            if (start > AudioSettings.dspTime + .005)
                s.PlayScheduled(start);
            else
                s.Play();
        }

        public void Cue(string id)
        {
            if (id == "win")
                duck = 1.55f;
            if (id == "lose")
                duck = 1.05f;
            if (id == "ready" || id == "bonus")
                Play(id, .72f, lastNote + .026);
            else if (id == "complete")
                Play(id, .78f, Math.Max(AudioSettings.dspTime, lastNote) + .126);
            else if (id == "coin")
                Play(id, .77f, AudioSettings.dspTime + .085);
            else
                Play(id);
        }

        public void PlayConnect(int length)
        {
            double now = AudioSettings.dspTime;
            lastNote = length == 1 ? now : Math.Min(now + .085, Math.Max(now, lastNote + .029));
            Play("note" + Mathf.Clamp(length, 1, 10), 1, lastNote);
        }

        public void PlayStar(int index) => Play("star" + (index + 1), .82f);
        public void PlayClear(int streak) => Play("pop" + Mathf.Clamp(streak, 1, 9), .87f, lastNote + .065);
        public void Discover(int sky, bool evolution)
        {
            double next = Math.Max(AudioSettings.dspTime, lastNote) + .25;
            int key = sky < 0 ? 1 : sky % 4 + 1;
            Play("note" + key, .42f, next);
            Play("note" + (key + 2), .36f, next + .12);
            Play("note" + (key + 4), .34f, next + .25);
            if (evolution)
                Play("bonus", .6f, next + .47);
        }
        public void PlayButton() => Play("click");
        public void PlayInvalid() => Play("invalid");
        public void PlayWin() => Cue("win");
    }
}
