using TMPro;
using UnityEngine;
using UnityEngine.UI;

[RequireComponent(typeof(Button))]
public class GameSpeedToggle : MonoBehaviour
{
    public static float CurrentSpeed { get; private set; } = 1f;

    [Header("Optional (Auto-detected if left empty)")]
    [SerializeField] private TMP_Text labelText;
    [SerializeField] private Image buttonBackground;

    [Header("Visual Feedback")]
    [SerializeField] private Color normalColor = new Color(0.08f, 0.11f, 0.15f, 1f);
    [SerializeField] private Color fastColor = new Color(0.12f, 0.45f, 0.65f, 1f);

    private Button button;

    private void Awake()
    {
        button = GetComponent<Button>();

        if (labelText == null)
            labelText = GetComponentInChildren<TMP_Text>();

        if (buttonBackground == null)
            buttonBackground = GetComponent<Image>();

        button.onClick.AddListener(ToggleSpeed);

        CurrentSpeed = 1f;
        Time.timeScale = 1f;
        UpdateVisuals();
    }

    private void OnDestroy()
    {
        if (button != null)
            button.onClick.RemoveListener(ToggleSpeed);
    }

    public void ToggleSpeed()
    {
        CurrentSpeed = Mathf.Approximately(CurrentSpeed, 1f) ? 2f : 1f;

        // Only apply immediately if a menu isn't currently pausing the game
        if (Time.timeScale > 0f)
            Time.timeScale = CurrentSpeed;

        UpdateVisuals();
    }

    public static void RestoreSpeed()
    {
        Time.timeScale = CurrentSpeed;
    }

    public static void ResetSpeed()
    {
        CurrentSpeed = 1f;
        Time.timeScale = 1f;
    }

    private void UpdateVisuals()
    {
        if (labelText != null)
            labelText.text = Mathf.Approximately(CurrentSpeed, 1f) ? "1x" : "2x";

        if (buttonBackground != null)
            buttonBackground.color = Mathf.Approximately(CurrentSpeed, 1f) ? normalColor : fastColor;
    }
}
