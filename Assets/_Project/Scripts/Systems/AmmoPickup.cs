using System;
using System.Collections;
using UnityEngine;
using UnityEngine.Events;

namespace StealthShooter.Systems
{
    [RequireComponent(typeof(Collider))]
    public class AmmoPickup : MonoBehaviour
    {
        [Header("Ammo")]
        [SerializeField] private RaycastGun targetGun;
        [SerializeField, Min(1)] private int ammoAmount = 50;

        [Header("Idle animation")]
        [SerializeField] private bool animateWhileIdle = true;
        [SerializeField] private float rotationSpeed = 35f;
        [SerializeField] private float bobAmplitude = 0.12f;
        [SerializeField] private float bobFrequency = 2f;

        [Header("Respawn")]
        [SerializeField] private bool respawnOnPickup;
        [SerializeField, Min(0f)] private float respawnDelay = 10f;

        [Header("Pickup event")]
        [SerializeField] private UnityEvent onPickedUp = new UnityEvent();

        public event Action<AmmoPickup, RaycastGun, int> PickedUp;

        private Collider[] pickupColliders;
        private Renderer[] pickupRenderers;
        private Vector3 initialLocalPosition;
        private bool isAvailable = true;

        private void Awake()
        {
            pickupColliders = GetComponentsInChildren<Collider>(true);
            pickupRenderers = GetComponentsInChildren<Renderer>(true);
            initialLocalPosition = transform.localPosition;
        }

        private void Update()
        {
            if (!animateWhileIdle || !isAvailable) return;

            transform.localPosition = initialLocalPosition
                + Vector3.up * (Mathf.Sin(Time.time * bobFrequency) * bobAmplitude);
            transform.Rotate(Vector3.up, rotationSpeed * Time.deltaTime, Space.Self);
        }

        private void OnTriggerEnter(Collider other)
        {
            if (!isAvailable || ammoAmount <= 0) return;

            RaycastGun gun = targetGun != null ? targetGun : FindGun(other);
            if (gun == null) return;

            targetGun = gun;
            isAvailable = false;
            gun.AddReserveAmmo(ammoAmount);
            AudioManager.Instance?.PlayAmmoPickup();
            onPickedUp?.Invoke();
            PickedUp?.Invoke(this, gun, ammoAmount);

            if (respawnOnPickup)
            {
                SetPickupVisible(false);
                StartCoroutine(RespawnRoutine());
            }
            else
            {
                Destroy(gameObject);
            }
        }

        private RaycastGun FindGun(Collider other)
        {
            RaycastGun gun = other.GetComponentInParent<RaycastGun>();
            if (gun != null) return gun;

            Transform root = other.transform.root;
            gun = root.GetComponentInChildren<RaycastGun>(true);
            if (gun != null) return gun;

            Camera mainCamera = Camera.main;
            if (mainCamera != null
                && (other.transform == mainCamera.transform
                    || other.transform.IsChildOf(mainCamera.transform)
                    || mainCamera.transform.IsChildOf(root)))
            {
                gun = mainCamera.GetComponentInParent<RaycastGun>();
                if (gun == null)
                {
                    gun = mainCamera.GetComponentInChildren<RaycastGun>(true);
                }

                if (gun != null) return gun;
            }

            return null;
        }

        private IEnumerator RespawnRoutine()
        {
            yield return new WaitForSeconds(respawnDelay);
            SetPickupVisible(true);
            isAvailable = true;
        }

        private void SetPickupVisible(bool visible)
        {
            foreach (Collider pickupCollider in pickupColliders)
            {
                if (pickupCollider != null) pickupCollider.enabled = visible;
            }

            foreach (Renderer pickupRenderer in pickupRenderers)
            {
                if (pickupRenderer != null) pickupRenderer.enabled = visible;
            }
        }
    }
}
