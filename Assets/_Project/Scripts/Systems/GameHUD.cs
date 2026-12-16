using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using StealthShooter.Systems;
using StealthShooter.AI;

public class GameHUD : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Health playerHealth;
    [SerializeField] private PlayerMovement playerMovement;

    private bool isGameOver;
    private bool isVictory;
    private float enemyCheckTimer;

    private void Awake()
    {
        if (playerHealth == null || playerMovement == null)
        {
            GameObject playerObj = GameObject.FindGameObjectWithTag("Player");
            if (playerObj != null)
            {
                if (playerHealth == null) playerHealth = playerObj.GetComponent<Health>();
                if (playerMovement == null) playerMovement = playerObj.GetComponent<PlayerMovement>();
            }
        }
    }

    private void Update()
    {
        if (playerHealth != null && playerHealth.IsDead && !isGameOver && !isVictory)
        {
            isGameOver = true;
            Time.timeScale = 0f;
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        if (!isGameOver && !isVictory)
        {
            enemyCheckTimer -= Time.deltaTime;
            if (enemyCheckTimer <= 0f)
            {
                enemyCheckTimer = 0.3f;
                EnemyAI[] enemies = FindObjectsByType<EnemyAI>(FindObjectsSortMode.None);
                if (enemies.Length == 0)
                {
                    isVictory = true;
                    Time.timeScale = 0f;
                    Cursor.lockState = CursorLockMode.None;
                    Cursor.visible = true;
                }
            }
        }

        if ((isGameOver || isVictory) && Keyboard.current != null && Keyboard.current.rKey.wasPressedThisFrame)
        {
            Time.timeScale = 1f;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }
    }

    private void OnGUI()
    {
        // 1. Tâm ngắm ở chính giữa màn hình
        if (!isGameOver && !isVictory)
        {
            float cx = Screen.width * 0.5f;
            float cy = Screen.height * 0.5f;
            GUI.color = Color.white;
            GUI.Box(new Rect(cx - 8f, cy - 1.5f, 16f, 3f), GUIContent.none);
            GUI.Box(new Rect(cx - 1.5f, cy - 8f, 3f, 16f), GUIContent.none);
        }

        GUIStyle labelStyle = new GUIStyle(GUI.skin.box)
        {
            fontSize = 18,
            fontStyle = FontStyle.Bold,
            alignment = TextAnchor.MiddleLeft
        };

        // 2. Thanh máu Player (Góc trên bên trái)
        if (playerHealth != null)
        {
            GUI.color = playerHealth.CurrentHealth > 35f ? Color.green : Color.red;
            GUI.Box(new Rect(20f, 20f, 220f, 36f), $"  HP: {Mathf.CeilToInt(playerHealth.CurrentHealth)} / {Mathf.CeilToInt(playerHealth.MaxHealth)}", labelStyle);
        }

        // 3. Trạng thái Stealth / Cảnh báo (Ngay dưới thanh máu)
        string statusText = "  TRẠNG THÁI: BÌNH THƯỜNG";
        Color statusColor = Color.white;

        if (IsAnyEnemyChasing())
        {
            statusText = "  CẢNH BÁO: BỊ PHÁT HIỆN!";
            statusColor = Color.red;
        }
        else if (playerMovement != null && playerMovement.IsCrouching)
        {
            statusText = "  TRẠNG THÁI: RÓN RÉN (ẨN)";
            statusColor = Color.cyan;
        }

        GUI.color = statusColor;
        GUI.Box(new Rect(20f, 64f, 290f, 36f), statusText, labelStyle);

        // 4. Bảng kết thúc trận (Thắng / Thua + Chơi lại)
        if (isGameOver || isVictory)
        {
            GUIStyle endStyle = new GUIStyle(GUI.skin.box)
            {
                fontSize = 26,
                fontStyle = FontStyle.Bold,
                alignment = TextAnchor.MiddleCenter
            };

            GUI.color = isVictory ? Color.green : Color.red;
            string title = isVictory
                ? "HOÀN THÀNH NHIỆM VỤ!\nNhấn [R] để chơi lại"
                : "BẠN ĐÃ BỊ HẠ GỤC!\nNhấn [R] để chơi lại";

            GUI.Box(new Rect(Screen.width * 0.5f - 210f, Screen.height * 0.5f - 70f, 420f, 140f), title, endStyle);
        }
    }

    private bool IsAnyEnemyChasing()
    {
        EnemyAI[] enemies = FindObjectsByType<EnemyAI>(FindObjectsSortMode.None);
        foreach (EnemyAI enemy in enemies)
        {
            if (enemy != null && enemy.AiStateMachine != null && enemy.AiStateMachine.CurrentState == enemy.ChaseState)
            {
                return true;
            }
        }
        return false;
    }
}