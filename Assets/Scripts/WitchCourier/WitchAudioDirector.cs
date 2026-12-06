using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

namespace WitchCourier
{
    /// <summary>
    /// Studio-curated OGG/MP3 Audio Director for "Witch Courier: Acropolis":
    /// - 4 Studio Ghibli / Genshin-style European fantasy BGM tracks (PeriTune CC-BY 4.0)
    /// - Dual-AudioSource smooth crossfading (automatically swells into soaring "Whistling Winds"
    ///   when flying on the Magic Broom and gently returns to the twilight town waltz on foot!)
    /// - Crisp, warm 48kHz OGG Vorbis magic & foley SFX (zero harsh .wav recordings)
    /// - Press [M] in-game anytime to cycle through all 4 BGM tracks smoothly.
    /// </summary>
    public sealed class WitchAudioDirector : MonoBehaviour
    {
        public WitchCourierController Player;
        public DeliveryQuestManager QuestManager;

        [Header("4 European Fantasy BGM Tracks (OGG/MP3, PeriTune CC-BY 4.0)")]
        public AudioClip[] BgmTracks;
        public string[] BgmTrackNames = {
            "Minstrel Twilight Waltz (PeriTune)",
            "Whistling Winds Flight (PeriTune)",
            "Village Fete Folk (PeriTune)",
            "Twilight River Flow (PeriTune)"
        };

        [Header("Twilight Ambience & Crisp Magic/Foley SFX (48kHz OGG)")]
        public AudioClip RainAmbienceLoop; // Warm twilight river breeze & water murmur loop
        public AudioClip[] FootstepCobbleClips;
        public AudioClip JumpMagicClip;
        public AudioClip LandImpactClip;
        public AudioClip SlideSteamClip;
        public AudioClip WallRunLatchClip;
        public AudioClip DashWhooshClip;
        public AudioClip BroomMountClip;
        public AudioClip GaleBoostClip;
        public AudioClip ParcelHarpClip;
        public AudioClip BigBenCheckpointClip;
        public AudioClip GoalFanfareClip;

        [Header("Mix & Dynamic Crossfade")]
        public float BgmMaxVolume = 0.44f;
        public float AmbienceVolume = 0.14f;
        public float CrossfadeDuration = 1.25f;

        public int CurrentTrackIndex { get; private set; }
        public string CurrentTrackLabel =>
            BgmTrackNames != null && CurrentTrackIndex >= 0 && CurrentTrackIndex < BgmTrackNames.Length
                ? BgmTrackNames[CurrentTrackIndex]
                : "Acropolis Twilight";

        private AudioSource bgmSourceA;
        private AudioSource bgmSourceB;
        private bool usingSourceA = true;
        private float crossfadeTimer = 1f;
        private int preferredTownTrackIndex = 0;
        private bool wasFlyingMusicActive;
        private bool manualTrackOverride;
        private float groundedRevertTimer;

        private AudioSource ambSource;
        private AudioSource sfxSource;
        private readonly List<AudioSource> sfxVoices = new List<AudioSource>();
        private float bgmVolumeMultiplier;

        private AudioSource ActiveBgmSource => usingSourceA ? bgmSourceA : bgmSourceB;
        private AudioSource FadingBgmSource => usingSourceA ? bgmSourceB : bgmSourceA;

        private void Awake()
        {
            bgmSourceA = CreateFlatAudioSource(loop: true, volume: BgmMaxVolume);
            bgmSourceB = CreateFlatAudioSource(loop: true, volume: 0f);
            ambSource = CreateFlatAudioSource(loop: true, volume: AmbienceVolume);
            sfxSource = CreateFlatAudioSource(loop: false, volume: 0.90f);
            sfxVoices.Add(sfxSource);
        }

        private AudioSource CreateFlatAudioSource(bool loop, float volume)
        {
            var src = gameObject.AddComponent<AudioSource>();
            src.loop = loop;
            src.volume = volume;
            src.spatialBlend = 0f;
            src.dopplerLevel = 0f;
            src.playOnAwake = false;
            return src;
        }

        private void OnEnable()
        {
            WitchAudioSettings.VolumeChanged += ApplyVolumeSettings;
            ApplyVolumeSettings();
        }

        private void OnDisable() => WitchAudioSettings.VolumeChanged -= ApplyVolumeSettings;

        private void ApplyVolumeSettings()
        {
            bgmVolumeMultiplier = WitchAudioSettings.ReadVolume(WitchAudioSettings.BgmKey);
            float sfxVolumeMultiplier = WitchAudioSettings.ReadVolume(WitchAudioSettings.SfxKey);
            ambSource.volume = AmbienceVolume * sfxVolumeMultiplier;
            foreach (var voice in sfxVoices)
                voice.volume = 0.90f * sfxVolumeMultiplier;
            UpdateBgmMix();
        }

        private void Start()
        {
            if (BgmTracks != null && BgmTracks.Length > 0 && BgmTracks[0] != null)
            {
                CurrentTrackIndex = 0;
                preferredTownTrackIndex = 0;
                bgmSourceA.clip = BgmTracks[0];
                bgmSourceA.Play();
            }

            if (RainAmbienceLoop != null)
            {
                ambSource.clip = RainAmbienceLoop;
                ambSource.Play();
            }

            if (Player != null)
            {
                Player.OnFootstep += PlayFootstep;
                Player.OnJumped += () => PlaySfx(JumpMagicClip, 0.50f, Random.Range(0.97f, 1.05f));
                Player.OnLanded += impact => PlaySfx(LandImpactClip, Mathf.Clamp(impact / 16f, 0.25f, 0.58f), Random.Range(0.94f, 1.06f));
                Player.OnSlideTriggered += () => PlaySfx(SlideSteamClip, 0.48f, Random.Range(0.96f, 1.04f));
                Player.OnWallRunStarted += () => PlaySfx(WallRunLatchClip, 0.42f, 1.08f);
                Player.OnDashTriggered += () => PlaySfx(DashWhooshClip, 0.58f, Random.Range(0.98f, 1.06f));
                Player.OnBroomGlideStarted += () =>
                {
                    AudioClip clip = BroomMountClip != null ? BroomMountClip : JumpMagicClip;
                    PlaySfx(clip, 0.62f, 1.0f);
                };
            }

            if (QuestManager != null)
            {
                QuestManager.OnParcelPickedUp += (p, cur, tot) =>
                {
                    PlaySfx(ParcelHarpClip, 0.76f, 1.0f);
                };
                QuestManager.OnMissionComplete += _ => PlaySfx(GoalFanfareClip, 0.82f, 1.0f);
            }
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame)
                CycleBgmTrack();

            UpdateDynamicFlightMusic();
            UpdateCrossfade();
        }

        private void UpdateDynamicFlightMusic()
        {
            if (Player == null || BgmTracks == null || BgmTracks.Length < 2) return;

            bool flyingNow = Player.IsBroomFlying;
            if (flyingNow)
            {
                groundedRevertTimer = 0f;
                if (!wasFlyingMusicActive)
                {
                    wasFlyingMusicActive = true;
                    manualTrackOverride = false;
                    if (CurrentTrackIndex != 1 && BgmTracks[1] != null)
                        CrossfadeToTrack(1, showToast: false);
                }
            }
            else if (wasFlyingMusicActive)
            {
                // Brief 1.1s grace period on foot so quick remounts don't cause audio flicker
                if (Player.IsGrounded)
                    groundedRevertTimer += Time.unscaledDeltaTime;

                if (groundedRevertTimer >= 1.1f)
                {
                    wasFlyingMusicActive = false;
                    groundedRevertTimer = 0f;
                    if (!manualTrackOverride && CurrentTrackIndex != preferredTownTrackIndex)
                        CrossfadeToTrack(preferredTownTrackIndex, showToast: false);
                }
            }
        }

        private void UpdateCrossfade()
        {
            if (crossfadeTimer >= 1f) return;

            float dur = Mathf.Max(0.15f, CrossfadeDuration);
            crossfadeTimer = Mathf.Min(1f, crossfadeTimer + Time.unscaledDeltaTime / dur);
            UpdateBgmMix();

            if (crossfadeTimer >= 1f && FadingBgmSource.isPlaying)
                FadingBgmSource.Stop();
        }

        private void UpdateBgmMix()
        {
            float t = crossfadeTimer * crossfadeTimer * (3f - 2f * crossfadeTimer);
            float volume = BgmMaxVolume * bgmVolumeMultiplier;
            ActiveBgmSource.volume = volume * t;
            FadingBgmSource.volume = volume * (1f - t);
        }

        public void CycleBgmTrack()
        {
            if (BgmTracks == null || BgmTracks.Length == 0) return;
            int nextIndex = (CurrentTrackIndex + 1) % BgmTracks.Length;
            manualTrackOverride = true;
            if (Player == null || !Player.IsBroomFlying)
                preferredTownTrackIndex = nextIndex;
            CrossfadeToTrack(nextIndex, showToast: true);
        }

        public void CrossfadeToTrack(int trackIndex, bool showToast)
        {
            if (BgmTracks == null || trackIndex < 0 || trackIndex >= BgmTracks.Length) return;
            var nextClip = BgmTracks[trackIndex];
            if (nextClip == null) return;

            CurrentTrackIndex = trackIndex;
            if (ActiveBgmSource.clip == nextClip && ActiveBgmSource.isPlaying)
            {
                if (showToast && QuestManager != null)
                    QuestManager.ShowToast($"♪ BGM: {CurrentTrackLabel}", 3.0f);
                return;
            }

            // Swap A/B deck and start equal-power crossfade
            usingSourceA = !usingSourceA;
            ActiveBgmSource.clip = nextClip;
            ActiveBgmSource.volume = 0f;
            ActiveBgmSource.Play();
            crossfadeTimer = 0f;

            if (showToast && QuestManager != null)
                QuestManager.ShowToast($"♪ BGM 전환: {CurrentTrackLabel}", 3.0f);
        }

        private void PlayFootstep()
        {
            if (FootstepCobbleClips == null || FootstepCobbleClips.Length == 0) return;
            var clip = FootstepCobbleClips[Random.Range(0, FootstepCobbleClips.Length)];
            PlaySfx(clip, 0.36f, Random.Range(0.92f, 1.09f));
        }

        private void PlaySfx(AudioClip clip, float volume, float pitch)
        {
            if (clip == null || sfxSource == null) return;
            // Pitch belongs to the source, so never change a voice still playing another SFX.
            AudioSource voice = sfxVoices.Find(source => !source.isPlaying);
            if (voice == null)
            {
                voice = CreateFlatAudioSource(loop: false, volume: sfxSource.volume);
                sfxVoices.Add(voice);
            }
            voice.pitch = pitch;
            voice.PlayOneShot(clip, volume);
        }
    }
}
