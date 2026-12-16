using UnityEngine;
using StealthShooter.AI;

namespace StealthShooter.Systems
{
    public class RaycastGun : MonoBehaviour
    {
        [Header("Cấu hình súng M249")]
        [SerializeField] private float damage = 25f;
        [SerializeField] private float range = 80f;
        [SerializeField] private float fireRate = 10f; // Số viên mỗi giây (M249 bắn nhanh)
        [SerializeField] private bool automaticFire = true;

        [Header("Tham chiếu bắn & hiệu ứng")]
        [SerializeField] private Transform shootOrigin;
        [SerializeField] private LayerMask hitLayers = ~0;
        [SerializeField] private ParticleSystem muzzleFlash;
        [SerializeField] private GameObject hitSparkPrefab;

        [Header("Độ giật súng (Recoil)")]
        [SerializeField] private WeaponRecoil weaponRecoil;
        [SerializeField] private float recoilMultiplier = 1.2f;

        [Header("Đạn & thay đạn")]
        [SerializeField, Min(1)] private int magazineSize = 50;
        [SerializeField, Min(0)] private int currentAmmo = 50;
        [SerializeField, Min(0)] private int reserveAmmo = 150;
        [SerializeField, Min(0f)] private float reloadDuration = 1.8f;
        [SerializeField] private Transform reloadTarget;
        [SerializeField] private Vector3 reloadPositionOffset = new Vector3(0f, -0.2f, 0.08f);
        [SerializeField] private Vector3 reloadRotationOffset = new Vector3(-18f, 0f, -10f);

        private float nextFireTime;
        private float reloadElapsed;
        private Vector3 reloadTargetInitialPosition;
        private Quaternion reloadTargetInitialRotation;

        public int CurrentAmmo => currentAmmo;
        public int MagazineSize => magazineSize;
        public int ReserveAmmo => reserveAmmo;
        public bool IsReloading { get; private set; }

        private void Awake()
        {
            if (shootOrigin == null)
            {
                if (Camera.main != null)
                {
                    shootOrigin = Camera.main.transform;
                }
                else
                {
                    shootOrigin = transform;
                }
            }

            if (weaponRecoil == null)
            {
                weaponRecoil = GetComponentInParent<WeaponRecoil>();
            }

            magazineSize = Mathf.Max(1, magazineSize);
            currentAmmo = Mathf.Clamp(currentAmmo, 0, magazineSize);
            reserveAmmo = Mathf.Max(0, reserveAmmo);

            if (reloadTarget == null)
            {
                reloadTarget = weaponRecoil != null ? weaponRecoil.WeaponTransform : transform;
            }

            if (reloadTarget != null)
            {
                reloadTargetInitialPosition = reloadTarget.localPosition;
                reloadTargetInitialRotation = reloadTarget.localRotation;
            }
        }

        private void Update()
        {
            if (Input.GetKeyDown(KeyCode.R))
            {
                TriggerReload();
            }

            UpdateReload();

            bool wantsToFire = automaticFire
                ? Input.GetMouseButton(0)
                : Input.GetMouseButtonDown(0);

            if (wantsToFire && !IsReloading && Time.time >= nextFireTime)
            {
                nextFireTime = Time.time + (1f / Mathf.Max(0.1f, fireRate));
                Fire();
            }
        }

        private void Fire()
        {
            if (IsReloading) return;

            if (currentAmmo <= 0)
            {
                TriggerReload();
                return;
            }

            currentAmmo--;
            AudioManager.Instance?.PlayShoot();
            if (currentAmmo == 0)
            {
                TriggerReload();
            }

            // Kích hoạt độ giật cho cả súng/tay (WeaponHolder) và camera
            weaponRecoil?.TriggerRecoil(recoilMultiplier);

            if (muzzleFlash != null)
            {
                muzzleFlash.Play();
            }

            if (shootOrigin == null) return;

            Ray ray = new Ray(shootOrigin.position, shootOrigin.forward);
            if (Physics.Raycast(ray, out RaycastHit hit, range, hitLayers, QueryTriggerInteraction.Ignore))
            {
                if (hitSparkPrefab != null)
                {
                    Instantiate(hitSparkPrefab, hit.point, Quaternion.LookRotation(hit.normal));
                }

                // Gây sát thương nếu trúng mục tiêu có component Health
                Health health = hit.collider.GetComponentInParent<Health>();
                if (health != null)
                {
                    health.TakeDamage(damage);
                }

                // Kích hoạt nháy đỏ trúng đạn nếu mục tiêu có ZombieAnimationBridge
                ZombieAnimationBridge animBridge = hit.collider.GetComponentInParent<ZombieAnimationBridge>();
                if (animBridge != null)
                {
                    animBridge.TriggerHitFlash();
                }
            }
        }

        public void AddReserveAmmo(int amount)
        {
            if (amount > 0)
            {
                reserveAmmo += amount;
            }
        }

        public bool TriggerReload()
        {
            if (IsReloading || currentAmmo >= magazineSize || reserveAmmo <= 0)
            {
                return false;
            }

            IsReloading = true;
            reloadElapsed = 0f;
            AudioManager.Instance?.PlayReloadStart();
            return true;
        }

        private void UpdateReload()
        {
            if (!IsReloading) return;

            reloadElapsed += Time.deltaTime;
            float duration = Mathf.Max(0.01f, reloadDuration);
            float progress = Mathf.Clamp01(reloadElapsed / duration);
            float motion = Mathf.Sin(progress * Mathf.PI);
            Vector3 positionOffset = reloadPositionOffset * motion;
            Vector3 rotationOffset = reloadRotationOffset * motion;

            if (weaponRecoil != null && reloadTarget == weaponRecoil.WeaponTransform)
            {
                weaponRecoil.SetReloadMotion(positionOffset, rotationOffset);
            }
            else if (reloadTarget != null)
            {
                reloadTarget.localPosition = reloadTargetInitialPosition + positionOffset;
                reloadTarget.localRotation = reloadTargetInitialRotation * Quaternion.Euler(rotationOffset);
            }

            if (progress < 1f) return;

            int ammoToLoad = Mathf.Min(magazineSize - currentAmmo, reserveAmmo);
            currentAmmo += ammoToLoad;
            reserveAmmo -= ammoToLoad;
            IsReloading = false;
            AudioManager.Instance?.PlayReloadComplete();

            if (weaponRecoil != null && reloadTarget == weaponRecoil.WeaponTransform)
            {
                weaponRecoil.SetReloadMotion(Vector3.zero, Vector3.zero);
            }
            else if (reloadTarget != null)
            {
                reloadTarget.localPosition = reloadTargetInitialPosition;
                reloadTarget.localRotation = reloadTargetInitialRotation;
            }
        }

        private void OnDisable()
        {
            IsReloading = false;

            if (weaponRecoil != null && reloadTarget == weaponRecoil.WeaponTransform)
            {
                weaponRecoil.SetReloadMotion(Vector3.zero, Vector3.zero);
            }
            else if (reloadTarget != null)
            {
                reloadTarget.localPosition = reloadTargetInitialPosition;
                reloadTarget.localRotation = reloadTargetInitialRotation;
            }
        }
    }
}
