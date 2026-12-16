using UnityEngine;
using UnityEngine.InputSystem;
using StealthShooter.Systems;
using StealthShooter.AI;

public class PlayerShooter : MonoBehaviour
{
    [Header("Weapon Settings")]
    [SerializeField] private Camera playerCamera;
    [SerializeField] private float damage = 35f;
    [SerializeField] private float range = 50f;
    [SerializeField] private float fireRate = 0.25f;
    [SerializeField] private LayerMask hitMask = ~0;

    [Header("Stealth Gunshot Noise")]
    [SerializeField] private float gunshotAlertRadius = 15f;

    private float nextFireTime;

    private void Awake()
    {
        if (playerCamera == null)
        {
            playerCamera = GetComponentInChildren<Camera>();
            if (playerCamera == null)
            {
                playerCamera = Camera.main;
            }
        }
    }

    private void Update()
    {
        var mouse = Mouse.current;
        if (mouse == null) return;

        if (mouse.leftButton.isPressed && Time.time >= nextFireTime)
        {
            nextFireTime = Time.time + fireRate;
            Shoot();
        }
    }

    private void Shoot()
    {
        if (playerCamera == null) return;

        Ray ray = new Ray(playerCamera.transform.position, playerCamera.transform.forward);
        Debug.DrawRay(ray.origin, ray.direction * range, Color.red, 0.3f);

        if (Physics.Raycast(ray, out RaycastHit hit, range, hitMask, QueryTriggerInteraction.Ignore))
        {
            Health targetHealth = hit.collider.GetComponentInParent<Health>();
            if (targetHealth != null && hit.collider.transform.root != transform.root)
            {
                targetHealth.TakeDamage(damage);
            }
        }

        AlertNearbyEnemies();
    }

    private void AlertNearbyEnemies()
    {
        EnemyAI[] enemies = FindObjectsByType<EnemyAI>(FindObjectsSortMode.None);
        foreach (EnemyAI enemy in enemies)
        {
            if (enemy == null) continue;
            float dist = Vector3.Distance(transform.position, enemy.transform.position);
            if (dist <= gunshotAlertRadius)
            {
                enemy.AiStateMachine.ChangeState(enemy.ChaseState);
            }
        }
    }
}