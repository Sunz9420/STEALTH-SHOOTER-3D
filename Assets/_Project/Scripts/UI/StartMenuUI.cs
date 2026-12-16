using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public class StartMenuUI : MonoBehaviour
{
    public static bool IsTitleScreenActive { get; private set; }

    [Header("Title Screen")]
    [SerializeField] private GameObject startPanel;
    [SerializeField] private UnityEvent onGameStarted = new UnityEvent();
    [Header("Player input components (auto found if empty)")]
    [SerializeField] private Behaviour[] playerInputComponents;

    private readonly List<bool> originalEnabledStates = new List<bool>();
    private bool hasStarted;

    private void Awake()
    {
        IsTitleScreenActive = true;
        if (playerInputComponents == null || playerInputComponents.Length == 0)
        {
            var found = new List<Behaviour>();
            found.AddRange(FindObjectsByType<PlayerMovement>(FindObjectsSortMode.None));
            found.AddRange(FindObjectsByType<FirstPersonLook>(FindObjectsSortMode.None));
            found.AddRange(FindObjectsByType<StealthShooter.Systems.RaycastGun>(FindObjectsSortMode.None));
            found.AddRange(FindObjectsByType<PlayerShooter>(FindObjectsSortMode.None));
            playerInputComponents = found.ToArray();
        }

        originalEnabledStates.Clear();
        foreach (Behaviour component in playerInputComponents)
        {
            originalEnabledStates.Add(component != null && component.enabled);
            if (component != null) component.enabled = false;
        }
        if (startPanel != null) startPanel.SetActive(true);
        SetCursorForMenu();
        Time.timeScale = 0f;
    }

    public void StartGame()
    {
        if (hasStarted) return;
        hasStarted = true;
        IsTitleScreenActive = false;
        if (startPanel != null) startPanel.SetActive(false);
        Time.timeScale = 1f;
        for (int i = 0; i < playerInputComponents.Length; i++)
            if (playerInputComponents[i] != null) playerInputComponents[i].enabled = originalEnabledStates[i];
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
        onGameStarted?.Invoke();
    }

    private static void SetCursorForMenu()
    {
        Cursor.lockState = CursorLockMode.None;
        Cursor.visible = true;
    }

    private void OnDestroy()
    {
        if (!hasStarted) IsTitleScreenActive = false;
    }
}
