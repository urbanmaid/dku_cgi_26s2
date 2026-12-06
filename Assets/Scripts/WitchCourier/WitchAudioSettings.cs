using UnityEngine;

namespace WitchCourier
{
    internal static class WitchAudioSettings
    {
        internal const string BgmKey = "WitchCourier.BgmVolume";
        internal const string SfxKey = "WitchCourier.SfxVolume";
        private const string LegacyVolumeKey = "WitchCourier.MasterVolume";

        internal static event System.Action VolumeChanged;

        internal static float ReadVolume(string key)
        {
            return Mathf.Clamp01(PlayerPrefs.GetFloat(key, PlayerPrefs.GetFloat(LegacyVolumeKey, 1f)));
        }

        internal static void AdjustVolume(string key, int delta)
        {
            int step = Mathf.RoundToInt(ReadVolume(key) * 10f);
            PlayerPrefs.SetFloat(key, Mathf.Clamp(step + delta, 0, 10) / 10f);
            PlayerPrefs.Save();
            VolumeChanged?.Invoke();
        }
    }
}
