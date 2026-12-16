using System.Collections;
using UnityEngine;
using UnityEngine.AI;

namespace StealthShooter.AI
{
    public class ZombieAnimationBridge : MonoBehaviour
    {
        [Header("Tham chiếu")]
        [SerializeField] private Animator animator;
        [SerializeField] private NavMeshAgent agent;
        [SerializeField] private EnemyAI enemyAI;
        [SerializeField] private Component health;

        [Header("Tên tham số trong Animator")]
        [SerializeField] private string speedParam = "Speed";
        [SerializeField] private string attackTrigger = "Attack";
        [SerializeField] private string deadBool = "IsDead";
        [SerializeField] private string deadTrigger = "Die";

        [Header("Chuyển động & Phản hồi trúng đạn")]
        [SerializeField] private float dampTime = 0.1f;
        [SerializeField] private bool flashRedOnHit = true;
        [SerializeField] private Color hitFlashColor = Color.red;
        [SerializeField] private float hitFlashDuration = 0.08f;

        private bool isDeadTriggered;
        private Coroutine hitFlashCoroutine;

        private void Awake()
        {
            if (animator == null)
            {
                animator = GetComponentInChildren<Animator>();
            }

            if (agent == null)
            {
                agent = GetComponent<NavMeshAgent>();
            }

            if (enemyAI == null)
            {
                enemyAI = GetComponent<EnemyAI>();
            }

            if (health == null)
            {
                health = GetComponent("Health");
            }
        }

        private void Update()
        {
            if (animator == null || isDeadTriggered) return;

            float currentSpeed = 0f;
            if (agent != null && agent.enabled && !agent.isStopped)
            {
                currentSpeed = agent.velocity.magnitude;
            }

            if (!string.IsNullOrEmpty(speedParam))
            {
                animator.SetFloat(speedParam, currentSpeed, dampTime, Time.deltaTime);
            }
        }

        public void TriggerAttack()
        {
            if (animator == null || isDeadTriggered) return;
            AudioManager.Instance?.PlayZombieAttack();
            if (!string.IsNullOrEmpty(attackTrigger))
            {
                animator.SetTrigger(attackTrigger);
            }
        }

        public void TriggerDie()
        {
            if (isDeadTriggered) return;
            isDeadTriggered = true;

            if (hitFlashCoroutine != null)
            {
                StopCoroutine(hitFlashCoroutine);
                hitFlashCoroutine = null;
            }

            if (animator != null)
            {
                if (!string.IsNullOrEmpty(deadBool))
                {
                    animator.SetBool(deadBool, true);
                }

                if (!string.IsNullOrEmpty(deadTrigger))
                {
                    animator.SetTrigger(deadTrigger);
                }
            }
        }

        public void TriggerHitFlash()
        {
            AudioManager.Instance?.PlayZombieHit();
            if (!flashRedOnHit || isDeadTriggered) return;

            if (hitFlashCoroutine != null)
            {
                StopCoroutine(hitFlashCoroutine);
            }

            hitFlashCoroutine = StartCoroutine(HitFlashRoutine());
        }

        private IEnumerator HitFlashRoutine()
        {
            Renderer[] renderers = GetComponentsInChildren<Renderer>();
            Color[] originalColors = new Color[renderers.Length];
            bool[] hasBaseColor = new bool[renderers.Length];

            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null && renderers[i].material != null)
                {
                    if (renderers[i].material.HasProperty("_BaseColor"))
                    {
                        hasBaseColor[i] = true;
                        originalColors[i] = renderers[i].material.GetColor("_BaseColor");
                        renderers[i].material.SetColor("_BaseColor", hitFlashColor);
                    }
                    else if (renderers[i].material.HasProperty("_Color"))
                    {
                        hasBaseColor[i] = true;
                        originalColors[i] = renderers[i].material.GetColor("_Color");
                        renderers[i].material.SetColor("_Color", hitFlashColor);
                    }
                }
            }

            yield return new WaitForSeconds(hitFlashDuration);

            for (int i = 0; i < renderers.Length; i++)
            {
                if (renderers[i] != null && renderers[i].material != null && hasBaseColor[i])
                {
                    if (renderers[i].material.HasProperty("_BaseColor"))
                    {
                        renderers[i].material.SetColor("_BaseColor", originalColors[i]);
                    }
                    else if (renderers[i].material.HasProperty("_Color"))
                    {
                        renderers[i].material.SetColor("_Color", originalColors[i]);
                    }
                }
            }

            hitFlashCoroutine = null;
        }
    }
}
