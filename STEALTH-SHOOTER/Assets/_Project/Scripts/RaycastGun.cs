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

        private float nextFireTime;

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
        }

        private void Update()
        {
            bool wantsToFire = automaticFire
                ? Input.GetMouseButton(0)
                : Input.GetMouseButtonDown(0);

            if (wantsToFire && Time.time >= nextFireTime)
            {
                nextFireTime = Time.time + (1f / Mathf.Max(0.1f, fireRate));
                Fire();
            }
        }

        private void Fire()
        {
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
    }
}