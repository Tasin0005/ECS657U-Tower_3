using TMPro;
using UnityEngine;
using UnityEngine.UI;

// HUD button that cycles game speed (1x -> 2x -> 3x -> 1x).
// Everything in the game uses scaled time (enemy movement, wizard damage, spawn intervals),
// so changing Time.timeScale speeds up the whole wave consistently.
[RequireComponent(typeof(Button))]
public class GameSpeedToggle : MonoBehaviour
{
    // Read this when unpausing (e.g. the Esc menu) so the game resumes at the chosen speed instead of 1x.
    public static float CurrentSpeed { get; private set; } = 1f;

    public float[] speeds = { 1f, 2f, 3f };
    public TMP_Text label;

    private int index;

    private void Awake()
    {
        // Scene reload (Restart) should always start back at normal speed.
        index = 0;
        CurrentSpeed = speeds.Length > 0 ? speeds[0] : 1f;
        GetComponent<Button>().onClick.AddListener(Cycle);
    }

    private void Start()
    {
        if (SkillPoints.Instance != null)
        {
            SkillPoints.Instance.OnVictory += HandleGameOver;
            SkillPoints.Instance.OnDefeat += HandleGameOver;
        }

        RefreshLabel();
    }

    private void OnDestroy()
    {
        if (SkillPoints.Instance != null)
        {
            SkillPoints.Instance.OnVictory -= HandleGameOver;
            SkillPoints.Instance.OnDefeat -= HandleGameOver;
        }
    }

    public void Cycle()
    {
        if (speeds.Length == 0 || IsGameOver())
            return;

        index = (index + 1) % speeds.Length;
        CurrentSpeed = speeds[index];

        // Don't override a pause (timeScale 0) — the speed will be applied when the game resumes.
        if (Time.timeScale > 0f)
            Time.timeScale = CurrentSpeed;

        RefreshLabel();
    }

    private void HandleGameOver()
    {
        GetComponent<Button>().interactable = false;
    }

    private static bool IsGameOver()
    {
        return GameOverUI.Instance != null && GameOverUI.Instance.IsGameOver;
    }

    private void RefreshLabel()
    {
        if (label != null)
            label.text = CurrentSpeed + "x";
    }
}
