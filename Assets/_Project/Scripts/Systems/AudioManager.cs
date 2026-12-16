using UnityEngine;

namespace StealthShooter.Systems
{
    public class AudioManager : MonoBehaviour
    {
        private const string MasterKey = "Audio.Master";
        private const string SfxKey = "Audio.Sfx";
        private const string MusicKey = "Audio.Music";

        public static AudioManager Instance { get; private set; }

        [Header("SFX Clips")]
        [SerializeField] private AudioClip shootClip;
        [SerializeField] private AudioClip reloadStartClip;
        [SerializeField] private AudioClip reloadCompleteClip;
        [SerializeField] private AudioClip ammoPickupClip;
        [SerializeField] private AudioClip zombieHitClip;
        [SerializeField] private AudioClip zombieAttackClip;
        [Header("Music / Ambience")]
        [SerializeField] private AudioClip ambientClip;
        [SerializeField] private bool loopAmbient = true;
        [Header("Volumes")]
        [SerializeField, Range(0f, 1f)] private float masterVolume = 1f;
        [SerializeField, Range(0f, 1f)] private float sfxVolume = 1f;
        [SerializeField, Range(0f, 1f)] private float musicVolume = 0.7f;

        private AudioSource sfxSource;
        private AudioSource musicSource;

        private void Awake()
        {
            if (Instance != null && Instance != this) { Destroy(gameObject); return; }
            Instance = this;
            sfxSource = gameObject.AddComponent<AudioSource>();
            musicSource = gameObject.AddComponent<AudioSource>();
            musicSource.loop = loopAmbient;
            masterVolume = PlayerPrefs.GetFloat(MasterKey, masterVolume);
            sfxVolume = PlayerPrefs.GetFloat(SfxKey, sfxVolume);
            musicVolume = PlayerPrefs.GetFloat(MusicKey, musicVolume);
            if (ambientClip != null) musicSource.clip = ambientClip;
        }

        private void Start() { if (ambientClip != null) musicSource.Play(); }
        private void OnDestroy() { if (Instance == this) Instance = null; }

        public void PlayShoot() => PlaySfx(shootClip);
        public void PlayReloadStart() => PlaySfx(reloadStartClip);
        public void PlayReloadComplete() => PlaySfx(reloadCompleteClip);
        public void PlayAmmoPickup() => PlaySfx(ammoPickupClip);
        public void PlayZombieHit() => PlaySfx(zombieHitClip);
        public void PlayZombieAttack() => PlaySfx(zombieAttackClip);

        public void SetMasterVolume(float value) { masterVolume = Mathf.Clamp01(value); PlayerPrefs.SetFloat(MasterKey, masterVolume); }
        public void SetSfxVolume(float value) { sfxVolume = Mathf.Clamp01(value); PlayerPrefs.SetFloat(SfxKey, sfxVolume); }
        public void SetMusicVolume(float value) { musicVolume = Mathf.Clamp01(value); PlayerPrefs.SetFloat(MusicKey, musicVolume); }

        private void PlaySfx(AudioClip clip)
        {
            if (clip != null && sfxSource != null) sfxSource.PlayOneShot(clip, masterVolume * sfxVolume);
        }

        private void Update()
        {
            if (musicSource != null) musicSource.volume = masterVolume * musicVolume;
        }
    }
}
