using UnityEngine;

namespace StealthShooter.Systems
{
    public class WeaponRecoil : MonoBehaviour
    {
        [Header("Tham chiếu")]
        [Tooltip("Kéo WeaponHolder (hoặc M249) vào đây. Để trống sẽ tự lấy chính object này.")]
        [SerializeField] private Transform weaponTransform;

        [Tooltip("Kéo Main Camera vào đây. Để trống sẽ tự tìm Camera.")]
        [SerializeField] private Transform cameraTransform;

        [Header("Độ giật súng & tay (M249 mặc định đầm tay)")]
        [SerializeField] private float kickBackZ = 0.07f;
        [SerializeField] private float kickUpPitch = 5.5f;
        [SerializeField] private float kickSideYaw = 2.0f;
        [SerializeField] private float kickRoll = 2.8f;

        [Header("Độ giật Camera")]
        [SerializeField] private float cameraPitchKick = 1.1f;
        [SerializeField] private float cameraYawKick = 0.55f;

        [Header("Tốc độ giật & hồi tâm")]
        [SerializeField] private float snappiness = 19f;
        [SerializeField] private float returnSpeed = 10f;

        private Vector3 currentPosOffset;
        private Vector3 targetPosOffset;

        private Vector3 currentRotOffset;
        private Vector3 targetRotOffset;

        private Vector3 currentCamRot;
        private Vector3 targetCamRot;

        private Vector3 reloadPositionOffset;
        private Vector3 reloadRotationOffset;

        private Vector3 initialWeaponLocalPos;
        private Quaternion initialWeaponLocalRot;

        public Transform WeaponTransform => weaponTransform != null ? weaponTransform : transform;

        private void Awake()
        {
            if (weaponTransform == null)
            {
                weaponTransform = transform;
            }

            if (cameraTransform == null)
            {
                Camera cam = GetComponentInChildren<Camera>();
                if (cam == null && Camera.main != null)
                {
                    cam = Camera.main;
                }

                if (cam != null)
                {
                    cameraTransform = cam.transform;
                }
            }

            initialWeaponLocalPos = weaponTransform.localPosition;
            initialWeaponLocalRot = weaponTransform.localRotation;
        }

        private void Update()
        {
            float dt = Time.deltaTime;

            // Kéo dần target về 0 để súng & camera hồi tâm sau khi ngừng bắn
            targetPosOffset = Vector3.Lerp(targetPosOffset, Vector3.zero, returnSpeed * dt);
            targetRotOffset = Vector3.Lerp(targetRotOffset, Vector3.zero, returnSpeed * dt);
            targetCamRot = Vector3.Lerp(targetCamRot, Vector3.zero, returnSpeed * dt);

            // Nội suy mượt từ vị trí hiện tại tới target
            currentPosOffset = Vector3.Lerp(currentPosOffset, targetPosOffset, snappiness * dt);
            currentRotOffset = Vector3.Lerp(currentRotOffset, targetRotOffset, snappiness * dt);
            currentCamRot = Vector3.Lerp(currentCamRot, targetCamRot, snappiness * dt);

            if (weaponTransform != null)
            {
                weaponTransform.localPosition = initialWeaponLocalPos + currentPosOffset + reloadPositionOffset;
                weaponTransform.localRotation = initialWeaponLocalRot * Quaternion.Euler(currentRotOffset + reloadRotationOffset);
            }
        }

        private void LateUpdate()
        {
            // Cộng thêm độ hất nhẹ cho camera sau khi đã xử lý xoay nhìn trong Update
            if (cameraTransform != null && currentCamRot.sqrMagnitude > 0.0001f)
            {
                cameraTransform.localRotation *= Quaternion.Euler(-currentCamRot.x, currentCamRot.y, currentCamRot.z);
            }
        }

        /// <summary>
        /// Gọi hàm này mỗi khi bắn ra 1 viên đạn.
        /// multiplier > 1 giúp súng nặng như M249 giật mạnh hơn, < 1 giúp súng nhẹ êm hơn.
        /// </summary>
        public void TriggerRecoil(float multiplier = 1f)
        {
            float m = Mathf.Max(0.1f, multiplier);

            float randomYaw = Random.Range(-kickSideYaw, kickSideYaw) * m;
            float randomRoll = Random.Range(-kickRoll, kickRoll) * m;

            // Giật lùi trục Z (-Z theo local space) và hất nòng lên (-X pitch trong Euler của Unity)
            targetPosOffset += new Vector3(0f, 0f, -kickBackZ * m);
            targetRotOffset += new Vector3(-kickUpPitch * m, randomYaw, randomRoll);

            float camYaw = Random.Range(-cameraYawKick, cameraYawKick) * m;
            targetCamRot += new Vector3(cameraPitchKick * m, camYaw, 0f);
        }

        public void SetReloadMotion(Vector3 positionOffset, Vector3 rotationOffset)
        {
            reloadPositionOffset = positionOffset;
            reloadRotationOffset = rotationOffset;
        }
    }
}