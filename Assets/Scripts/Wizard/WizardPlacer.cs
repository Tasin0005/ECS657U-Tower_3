using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.Serialization;

// Picks a wizard in the shop panel, places it on an empty pad, and removes placed wizards on double-click
public class WizardPlacer : MonoBehaviour
{
    public GameObject basicPrefab;
    [FormerlySerializedAs("advancedPrefab")]
    public GameObject physicalPrefab;
    public WizardData basicData;
    [FormerlySerializedAs("advancedData")]
    public WizardData physicalData;
    public Camera gameCamera;

    [Header("Double-Click Removal")]
    [SerializeField] private float doubleClickWindow = 0.35f;

    public WizardType? SelectedType => selected;
    public event Action<WizardType?> OnWizardSelected;

    private WizardType? selected;
    private readonly Dictionary<Transform, GameObject> placedWizards = new Dictionary<Transform, GameObject>();
    private readonly RaycastHit[] raycastHits = new RaycastHit[16];

    private Transform lastClickedPad;
    private float lastClickTime = -10f;

    private void Start()
    {
        if (SkillPoints.Instance != null)
            SkillPoints.Instance.OnSkillRelocked += HandleSkillRelocked;
    }

    private void OnDestroy()
    {
        if (SkillPoints.Instance != null)
            SkillPoints.Instance.OnSkillRelocked -= HandleSkillRelocked;
    }

    public void SelectWizardType(WizardType type)
    {
        selected = type;
        OnWizardSelected?.Invoke(selected);
    }

    private void HandleSkillRelocked(SkillId relocked)
    {
        if (relocked == SkillId.Physical && selected == WizardType.Physical)
            SelectWizardType(WizardType.Basic);
    }

    private void Update()
    {
        if ((SkillTreeUI.Instance != null && SkillTreeUI.Instance.IsOpen) ||
            (SettingsMenu.Instance != null && SettingsMenu.Instance.IsOpen))
            return;

        if (Mouse.current == null || !Mouse.current.leftButton.wasPressedThisFrame)
            return;

        if (EventSystem.current != null && EventSystem.current.IsPointerOverGameObject())
            return;

        HandlePadClick(Mouse.current.position.ReadValue());
    }

    private void HandlePadClick(Vector2 screenPosition)
    {
        Transform pad = FindPadUnderMouse(screenPosition);
        if (pad == null)
        {
            lastClickedPad = null;
            return;
        }

        // Clean up if a tracked wizard was destroyed externally
        if (placedWizards.TryGetValue(pad, out GameObject existingWizard) && existingWizard == null)
        {
            placedWizards.Remove(pad);
            existingWizard = null;
        }

        // Pad already has a wizard -> handle double-click removal
        if (existingWizard != null)
        {
            float now = Time.unscaledTime;
            if (pad == lastClickedPad && (now - lastClickTime) <= doubleClickWindow)
            {
                Destroy(existingWizard);
                placedWizards.Remove(pad);
                lastClickedPad = null;
            }
            else
            {
                lastClickedPad = pad;
                lastClickTime = now;
            }
            return;
        }

        // Empty pad -> clear double-click tracker so a rapid double-click won't immediately delete a new wizard
        lastClickedPad = null;

        if (selected.HasValue)
            TryPlace(pad);
    }

    private void TryPlace(Transform pad)
    {
        bool isBasic = selected.Value == WizardType.Basic;
        WizardData data = isBasic ? basicData : physicalData;
        GameObject prefab = isBasic ? basicPrefab : physicalPrefab;

        if (data == null || prefab == null || SkillPoints.Instance == null)
            return;

        if (!SkillPoints.Instance.TrySpendPoints(data.cost))
            return;

        Vector3 top = pad.position + Vector3.up * (pad.localScale.y / 2f);
        GameObject spawnedWizard = Instantiate(prefab, top, Quaternion.identity);
        placedWizards[pad] = spawnedWizard;
    }

    private Transform FindPadUnderMouse(Vector2 screenPosition)
    {
        if (gameCamera == null)
            return null;

        Ray ray = gameCamera.ScreenPointToRay(screenPosition);
        int hitCount = Physics.RaycastNonAlloc(ray, raycastHits);

        for (int i = 0; i < hitCount; i++)
        {
            Transform hitTransform = raycastHits[i].transform;
            if (hitTransform.name.StartsWith("Pad_"))
                return hitTransform;
        }

        // Fallback if a taller 3D wizard model with a collider is clicked slightly outside its pad
        for (int i = 0; i < hitCount; i++)
        {
            Transform hitTransform = raycastHits[i].transform;
            foreach (KeyValuePair<Transform, GameObject> pair in placedWizards)
            {
                if (pair.Value != null &&
                    (hitTransform == pair.Value.transform || hitTransform.IsChildOf(pair.Value.transform)))
                    return pair.Key;
            }
        }

        return null;
    }
}
