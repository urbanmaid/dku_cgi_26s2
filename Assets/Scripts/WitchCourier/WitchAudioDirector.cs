using UnityEngine;
using UnityEngine.InputSystem;

namespace WitchCourier
{
    /// <summary>
    /// Full 48kHz WAV Audio Director wiring our real Symphony Orchestra BGM tracks,
    /// Rainy London Night ambience, and all Witch-Courier parkour/magic/clock SFX!
    /// Press [M] in-game to cycle through all 4 orchestral BGM tracks live.
    /// </summary>
    public sealed class WitchAudioDirector : MonoBehaviour
    {
        public WitchCourierController Player;
        public DeliveryQuestManager QuestManager;

        [Header("4 Real Symphony Orchestra BGM Loops (48kHz WAV)")]
        public AudioClip[] BgmTracks;
        public string[] BgmTrackNames = {
            "Swan Lake Magic Waltz (Tchaikovsky)",
            "In the Hall of the Mountain King (Grieg)",
            "Danse Macabre (Saint-Saens)",
            "Hungarian Dance No. 5 (Brahms)"
        };

        [Header("Ambience & Action SFX (48kHz WAV)")]
        public AudioClip RainAmbienceLoop;
        public AudioClip[] FootstepCobbleClips;
        public AudioClip JumpMagicClip;
        public AudioClip LandImpactClip;
        public AudioClip SlideSteamClip;
        public AudioClip WallRunLatchClip;
        public AudioClip DashWhooshClip;
        public AudioClip GaleBoostClip;
        public AudioClip ParcelHarpClip;
        public AudioClip BigBenCheckpointClip;
        public AudioClip GoalFanfareClip;

        public int CurrentTrackIndex { get; private set; }
        public string CurrentTrackLabel =>
            BgmTrackNames != null && CurrentTrackIndex < BgmTrackNames.Length
                ? BgmTrackNames[CurrentTrackIndex]
                : "Acropolis Orchestra";

        private AudioSource bgmSource;
        private AudioSource ambSource;
        private AudioSource sfxSource;

        private void Awake()
        {
            bgmSource = gameObject.AddComponent<AudioSource>();
            bgmSource.loop = true;
            bgmSource.volume = 0.42f;
            bgmSource.spatialBlend = 0f;

            ambSource = gameObject.AddComponent<AudioSource>();
            ambSource.loop = true;
            ambSource.volume = 0.24f;
            ambSource.spatialBlend = 0f;

            sfxSource = gameObject.AddComponent<AudioSource>();
            sfxSource.loop = false;
            sfxSource.volume = 0.85f;
            sfxSource.spatialBlend = 0f;
        }

        private void Start()
        {
            if (BgmTracks != null && BgmTracks.Length > 0 && BgmTracks[0] != null)
            {
                bgmSource.clip = BgmTracks[0];
                bgmSource.Play();
            }
            if (RainAmbienceLoop != null)
            {
                ambSource.clip = RainAmbienceLoop;
                ambSource.Play();
            }

            if (Player != null)
            {
                Player.OnFootstep += PlayFootstep;
                Player.OnJumped += () => PlaySfx(JumpMagicClip, 0.72f, 1.0f);
                Player.OnLanded += impact => PlaySfx(LandImpactClip, Mathf.Clamp01(impact / 14f) * 0.85f, Random.Range(0.95f, 1.06f));
                Player.OnSlideTriggered += () => PlaySfx(SlideSteamClip, 0.78f, 1.0f);
                Player.OnWallRunStarted += () => PlaySfx(WallRunLatchClip, 0.72f, 1.0f);
                Player.OnDashTriggered += () => PlaySfx(DashWhooshClip, 0.75f, 1.12f);
                Player.OnBroomGlideStarted += () => PlaySfx(JumpMagicClip, 0.70f, 1.24f);
                Player.OnArcaneGaleCast += () => PlaySfx(GaleBoostClip != null ? GaleBoostClip : JumpMagicClip, 0.90f, 0.92f);
            }

            if (QuestManager != null)
            {
                QuestManager.OnParcelPickedUp += (p, cur, tot) =>
                {
                    PlaySfx(ParcelHarpClip, 0.92f, 1.0f);
                    if (cur == tot) PlaySfx(BigBenCheckpointClip, 0.65f, 1.0f);
                };
                QuestManager.OnMissionComplete += _ => PlaySfx(GoalFanfareClip, 0.95f, 1.0f);
            }
        }

        private void Update()
        {
            if (Keyboard.current != null && Keyboard.current.mKey.wasPressedThisFrame)
                CycleBgmTrack();
        }

        public void CycleBgmTrack()
        {
            if (BgmTracks == null || BgmTracks.Length == 0) return;
            CurrentTrackIndex = (CurrentTrackIndex + 1) % BgmTracks.Length;
            if (BgmTracks[CurrentTrackIndex] != null)
            {
                bgmSource.clip = BgmTracks[CurrentTrackIndex];
                bgmSource.Play();
                if (QuestManager != null)
                    QuestManager.ShowToast($"♪ BGM 전환: {CurrentTrackLabel}", 3.0f);
            }
        }

        private void PlayFootstep()
        {
            if (FootstepCobbleClips == null || FootstepCobbleClips.Length == 0) return;
            var clip = FootstepCobbleClips[Random.Range(0, FootstepCobbleClips.Length)];
            PlaySfx(clip, 0.52f, Random.Range(0.92f, 1.08f));
        }

        private void PlaySfx(AudioClip clip, float volume, float pitch)
        {
            if (clip == null || sfxSource == null) return;
            sfxSource.pitch = pitch;
            sfxSource.PlayOneShot(clip, volume);
        }
    }
}
