using Il2CppInterop.Runtime.InteropTypes.Arrays;
using Il2CppScheduleOne.Audio;
using Il2CppScheduleOne.Core.Audio;

namespace Orderwise.Hud
{
    /// <summary>Three short sounds, played through the game's mixer at the level of its interface slider.</summary>
    internal static class Sounds
    {
        internal const string Pop = "pop";    // a deal was added
        internal const string Done = "done";  // a product is now carried in full
        internal const string Fold = "fold";  // list unfolded or folded

        private const float Level = 0.55f;

        private static readonly Dictionary<string, AudioClip> Clips = new();
        private static AudioSource _source;

        internal static void Play(string name)
        {
            if (!Preferences.Sounds) return;
            try
            {
                var clip = Clip(name);
                if (clip == null) return;
                if (_source == null)
                {
                    var go = new GameObject("Orderwise sounds");
                    _source = go.AddComponent<AudioSource>();
                    _source.playOnAwake = false;
                    _source.spatialBlend = 0f;
                    if (Singleton<AudioManager>.InstanceExists) _source.outputAudioMixerGroup = Singleton<AudioManager>.Instance.MainGameMixer;
                }
                float volume = Level * (Singleton<AudioManager>.InstanceExists
                    ? Singleton<AudioManager>.Instance.GetVolume(EAudioType.UI, true)
                    : 1f);
                _source.PlayOneShot(clip, volume);
#if DEBUG
                Core.Log.Msg("[Sound] " + name + " at volume " + volume.ToString("0.00"));
#endif
            }
            catch (Exception e)
            {
                Core.Log.Warning("[Sound] " + name + " could not be played: " + e.Message);
            }
        }

        // The files come from Assets/make_assets.py: a 44 byte RIFF header, then mono 16 bit samples.
        private static AudioClip Clip(string name)
        {
            if (Clips.TryGetValue(name, out var clip) && clip != null) return clip;
            byte[] wav = Assets.Bytes(name + ".wav");
            int rate = BitConverter.ToInt32(wav, 24), count = (wav.Length - 44) / 2;
            var samples = new Il2CppStructArray<float>(count);
            for (int i = 0; i < count; i++) samples[i] = BitConverter.ToInt16(wav, 44 + i * 2) / 32768f;
            clip = AudioClip.Create("Orderwise " + name, count, 1, rate, false);
            clip.SetData(samples, 0);
            clip.hideFlags = HideFlags.HideAndDontSave;
            return Clips[name] = clip;
        }
    }
}
