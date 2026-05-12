using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;

public class ArtifactController : MonoBehaviour
{
    [Header("Puzzle Settings")]
    public int totalFragments = 4;
    private int fragmentsPlaced = 0;
    private bool[] fragmentsCompleted;
    private int nextRequiredFragmentID = 0;

    [Header("UI References")]
    public TextMeshProUGUI progressText;
    public TextMeshProUGUI hintText;
    public GameObject completionPanel;
    public TextMeshProUGUI completionTitleText;
    public Button redoButton;

    [Header("Hint Menu")]
    public GameObject hintMenuPanel;
    public Button btnMiddleParts;
    public Button btnEndParts;
    public Button btnCloseHintMenu;
    public TextMeshProUGUI hintMenuTitle;

    [Header("Visual Effects")]
    public ParticleSystem completionParticles;
    public AudioClip completionSound;
    public AudioClip fragmentPlaceSound;
    public AudioClip wrongOrderSound;
    public AudioClip hintButtonSound;

    [Header("Artifact References")]
    public GameObject completeArtifactVisual;
    public List<GameObject> fragmentObjects;
    public List<Transform> targetSlots;

    [Header("Hint Settings")]
    public Material hintMaterial;
    public enum HintMode { None, MiddleParts, EndParts }
    private HintMode currentHintMode = HintMode.None;
    private HintMode selectedHintMode = HintMode.None;

    [Header("Events")]
    public UnityEvent onArtifactRestored;
    public UnityEvent onArtifactRedo;
    public UnityEvent<int> onFragmentPlaced;

    private AudioSource audioSource;
    private Material[] originalMaterials;
    private Material[] hintMaterials;
    private bool isMenuOpen = false;

    void Awake()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
            audioSource = gameObject.AddComponent<AudioSource>();

        fragmentsCompleted = new bool[totalFragments];

        if (completionPanel != null)
            completionPanel.SetActive(false);

        if (completeArtifactVisual != null)
            completeArtifactVisual.SetActive(false);

        if (redoButton != null)
            redoButton.onClick.AddListener(OnRedoButtonClicked);

        SetupHintMenu();
        StoreOriginalMaterials();
        CreateHintMaterialInstances();
    }

    void Start()
    {
        UpdateProgressUI();
        UpdateHintText();
        UpdateSnappingPermissions();

        if (hintMenuPanel != null)
            hintMenuPanel.SetActive(false);
    }

    void Update()
    {
        if (Input.GetKeyDown(KeyCode.Tab))
        {
            ToggleHintMenu();
        }

        if (Input.GetKeyDown(KeyCode.R))
        {
            ResetFragmentPositionsOnly();
        }
    }

    void UpdateSnappingPermissions()
    {
        for (int i = 0; i < fragmentObjects.Count; i++)
        {
            if (fragmentObjects[i] != null && !fragmentsCompleted[i])
            {
                DraggableFragment dragScript = fragmentObjects[i].GetComponent<DraggableFragment>();
                if (dragScript != null)
                {
                    bool canSnap = (i == nextRequiredFragmentID);
                    dragScript.SetCanSnap(canSnap);
                }
            }
        }
    }

    void SetupHintMenu()
    {
        if (btnMiddleParts != null)
        {
            btnMiddleParts.onClick.AddListener(() => OnHintButtonClicked(HintMode.MiddleParts));
        }

        if (btnEndParts != null)
        {
            btnEndParts.onClick.AddListener(() => OnHintButtonClicked(HintMode.EndParts));
        }

        if (btnCloseHintMenu != null)
        {
            btnCloseHintMenu.onClick.AddListener(CloseHintMenu);
        }
    }

    void ToggleHintMenu()
    {
        if (fragmentsPlaced >= totalFragments) return;

        isMenuOpen = !isMenuOpen;

        if (hintMenuPanel != null)
        {
            hintMenuPanel.SetActive(isMenuOpen);

            if (isMenuOpen)
            {
                UpdateButtonStates();
                if (hintButtonSound != null)
                    AudioSource.PlayClipAtPoint(hintButtonSound, Camera.main.transform.position, 0.4f);
            }
        }
    }

    void CloseHintMenu()
    {
        isMenuOpen = false;
        if (hintMenuPanel != null)
            hintMenuPanel.SetActive(false);

        if (hintButtonSound != null)
            AudioSource.PlayClipAtPoint(hintButtonSound, Camera.main.transform.position, 0.3f);
    }

    void OnHintButtonClicked(HintMode mode)
    {
        if (hintButtonSound != null)
            AudioSource.PlayClipAtPoint(hintButtonSound, Camera.main.transform.position, 0.5f);

        ClearHint();

        selectedHintMode = mode;
        currentHintMode = mode;

        if (mode == HintMode.MiddleParts)
        {
            ShowMiddlePartsHint();
            UpdateHintTextMessage("Hint: Middle parts highlighted (IDs 1 and 2)");
        }
        else if (mode == HintMode.EndParts)
        {
            ShowEndPartsHint();
            UpdateHintTextMessage("Hint: End parts highlighted (IDs 0 and 3)");
        }

        UpdateButtonStates();
        CloseHintMenu();
    }

    void UpdateButtonStates()
    {
        if (btnMiddleParts != null)
        {
            var colors = btnMiddleParts.colors;
            if (currentHintMode == HintMode.MiddleParts)
            {
                colors.normalColor = new Color(0.2f, 0.7f, 0.3f);
                btnMiddleParts.colors = colors;
            }
            else
            {
                colors.normalColor = new Color(0.2f, 0.3f, 0.5f);
                btnMiddleParts.colors = colors;
            }
        }

        if (btnEndParts != null)
        {
            var colors = btnEndParts.colors;
            if (currentHintMode == HintMode.EndParts)
            {
                colors.normalColor = new Color(0.2f, 0.7f, 0.3f);
                btnEndParts.colors = colors;
            }
            else
            {
                colors.normalColor = new Color(0.7f, 0.4f, 0.1f);
                btnEndParts.colors = colors;
            }
        }
    }

    void UpdateHintTextMessage(string message)
    {
        if (hintText != null)
        {
            hintText.text = message;
            hintText.color = Color.cyan;
            Invoke(nameof(RestoreHintText), 3f);
        }
    }

    void RestoreHintText()
    {
        if (currentHintMode != HintMode.None)
        {
            if (currentHintMode == HintMode.MiddleParts)
                hintText.text = "Hint: Middle parts active. Press Tab for menu";
            else if (currentHintMode == HintMode.EndParts)
                hintText.text = "Hint: End parts active. Press Tab for menu";
            hintText.color = Color.cyan;
        }
        else
        {
            UpdateHintText();
        }
    }

    void StoreOriginalMaterials()
    {
        originalMaterials = new Material[totalFragments];
        for (int i = 0; i < fragmentObjects.Count && i < totalFragments; i++)
        {
            if (fragmentObjects[i] != null)
            {
                Renderer renderer = fragmentObjects[i].GetComponent<Renderer>();
                if (renderer != null)
                {
                    originalMaterials[i] = renderer.material;
                }
            }
        }
    }

    void CreateHintMaterialInstances()
    {
        hintMaterials = new Material[totalFragments];

        if (hintMaterial == null)
        {
            hintMaterial = new Material(Shader.Find("Universal Render Pipeline/Lit"));
            hintMaterial.color = new Color(0.2f, 0.6f, 1f, 0.8f);
            hintMaterial.EnableKeyword("_EMISSION");
            hintMaterial.SetColor("_EmissionColor", new Color(0.1f, 0.3f, 0.8f));
        }

        for (int i = 0; i < totalFragments; i++)
        {
            if (hintMaterial != null)
            {
                hintMaterials[i] = new Material(hintMaterial);
            }
        }
    }

    public void RegisterFragmentPlaced(int fragmentID)
    {
        if (fragmentID != nextRequiredFragmentID)
        {
            if (wrongOrderSound != null)
                AudioSource.PlayClipAtPoint(wrongOrderSound, Camera.main.transform.position, 0.6f);

            StartCoroutine(ShowWrongOrderMessage(fragmentID));
            return;
        }

        if (fragmentID < 0 || fragmentID >= totalFragments)
            return;

        if (!fragmentsCompleted[fragmentID])
        {
            fragmentsCompleted[fragmentID] = true;
            fragmentsPlaced++;
            nextRequiredFragmentID++;

            if (fragmentPlaceSound != null)
                AudioSource.PlayClipAtPoint(fragmentPlaceSound, Camera.main.transform.position, 0.6f);

            onFragmentPlaced?.Invoke(fragmentID);
            UpdateProgressUI();

            UpdateSnappingPermissions();

            if (currentHintMode != HintMode.None)
            {
                ClearHint();
                selectedHintMode = HintMode.None;
                currentHintMode = HintMode.None;
            }

            if (fragmentsPlaced >= totalFragments)
            {
                CompleteArtifact();
            }
        }
    }

    IEnumerator ShowWrongOrderMessage(int attemptedFragmentID)
    {
        string fragmentName = GetFragmentName(attemptedFragmentID);
        string requiredName = GetFragmentName(nextRequiredFragmentID);

        if (hintText != null)
        {
            string originalText = hintText.text;
            hintText.text = $"Wrong order. Cannot snap {fragmentName} yet. Place {requiredName} first.";
            hintText.color = Color.red;
            yield return new WaitForSeconds(2f);
            hintText.text = originalText;
            hintText.color = Color.white;
        }
    }

    string GetFragmentName(int fragmentID)
    {
        switch (fragmentID)
        {
            case 0: return "Bottom";
            case 1: return "Middle";
            case 2: return "Upper";
            case 3: return "Neck";
            default: return "Piece";
        }
    }

    void UpdateProgressUI()
    {
        if (progressText != null)
        {
            progressText.text = $"{fragmentsPlaced} / {totalFragments} pieces restored";

            if (fragmentsPlaced == totalFragments)
                progressText.color = Color.green;
            else if (fragmentsPlaced >= totalFragments - 1)
                progressText.color = Color.yellow;
        }
    }

    void UpdateHintText()
    {
        if (hintText != null && nextRequiredFragmentID < totalFragments)
        {
            string nextFragment = GetFragmentName(nextRequiredFragmentID);
            hintText.text = $"Next: {nextFragment} piece can snap. Press Tab for hints.";
            hintText.color = Color.white;
        }
        else if (hintText != null)
        {
            hintText.text = "All pieces placed.";
        }
    }

    void ShowMiddlePartsHint()
    {
        List<int> middleParts = new List<int> { 1, 2 };

        foreach (int id in middleParts)
        {
            if (!fragmentsCompleted[id])
            {
                ApplyHintMaterial(id);
            }
        }
    }

    void ShowEndPartsHint()
    {
        List<int> endParts = new List<int> { 0, 3 };

        foreach (int id in endParts)
        {
            if (!fragmentsCompleted[id])
            {
                ApplyHintMaterial(id);
            }
        }
    }

    void ApplyHintMaterial(int fragmentID)
    {
        if (fragmentID >= 0 && fragmentID < fragmentObjects.Count && fragmentObjects[fragmentID] != null)
        {
            Renderer renderer = fragmentObjects[fragmentID].GetComponent<Renderer>();
            DraggableFragment dragScript = fragmentObjects[fragmentID].GetComponent<DraggableFragment>();

            if (renderer != null && hintMaterials != null && hintMaterials[fragmentID] != null)
            {
                if (dragScript != null && !dragScript.IsPlaced())
                {
                    renderer.material = hintMaterials[fragmentID];
                }
            }
        }
    }

    void ClearHint()
    {
        for (int i = 0; i < fragmentObjects.Count && i < totalFragments; i++)
        {
            if (fragmentObjects[i] != null && !fragmentsCompleted[i])
            {
                Renderer renderer = fragmentObjects[i].GetComponent<Renderer>();
                if (renderer != null && originalMaterials[i] != null)
                {
                    renderer.material = originalMaterials[i];
                }
            }
        }

        currentHintMode = HintMode.None;
    }

    void CompleteArtifact()
    {
        Debug.Log($"Artifact {gameObject.name} fully restored");

        if (completionSound != null)
            AudioSource.PlayClipAtPoint(completionSound, Camera.main.transform.position, 0.8f);

        if (completionParticles != null)
            completionParticles.Play();

        if (completionPanel != null)
        {
            completionPanel.SetActive(true);

            if (redoButton != null)
            {
                TextMeshProUGUI buttonText = redoButton.GetComponentInChildren<TextMeshProUGUI>();
                if (buttonText != null)
                    buttonText.text = "Redo";
            }

            if (completionTitleText != null)
            {
                string artifactName = gameObject.name.Replace("Artifact_", "").Replace("_", " ");
                completionTitleText.text = $"{artifactName} Restored";
            }
        }

        if (completeArtifactVisual != null)
        {
            completeArtifactVisual.SetActive(true);

            foreach (GameObject frag in fragmentObjects)
            {
                if (frag != null)
                    frag.SetActive(false);
            }
        }

        if (hintMenuPanel != null)
            hintMenuPanel.SetActive(false);

        ClearHint();
        onArtifactRestored?.Invoke();
        DisableAllFragments();
    }

    void DisableAllFragments()
    {
        DraggableFragment[] fragments = FindObjectsOfType<DraggableFragment>();
        foreach (DraggableFragment frag in fragments)
        {
            Collider col = frag.GetComponent<Collider>();
            if (col != null) col.enabled = false;
        }
    }

    void OnRedoButtonClicked()
    {
        Debug.Log("Redo: Full restart with new random positions");

        // Reset all progress
        fragmentsPlaced = 0;
        nextRequiredFragmentID = 0;

        for (int i = 0; i < fragmentsCompleted.Length; i++)
            fragmentsCompleted[i] = false;

        // Fully reset ALL fragments with new random positions
        DraggableFragment[] fragments = FindObjectsOfType<DraggableFragment>();
        foreach (DraggableFragment frag in fragments)
        {
            frag.FullReset();  // Generates new random position
            frag.SetCanSnap(true);
        }

        // Hide completion panel
        if (completionPanel != null)
            completionPanel.SetActive(false);

        // Hide complete artifact, show all fragments
        if (completeArtifactVisual != null)
            completeArtifactVisual.SetActive(false);

        // Show and enable all fragments
        foreach (GameObject frag in fragmentObjects)
        {
            if (frag != null)
            {
                frag.SetActive(true);
                Collider col = frag.GetComponent<Collider>();
                if (col != null) col.enabled = true;
            }
        }

        // Restore original materials for all fragments
        for (int i = 0; i < fragmentObjects.Count && i < totalFragments; i++)
        {
            if (fragmentObjects[i] != null)
            {
                Renderer renderer = fragmentObjects[i].GetComponent<Renderer>();
                if (renderer != null && originalMaterials[i] != null)
                {
                    renderer.material = originalMaterials[i];
                }
            }
        }

        if (redoButton != null)
        {
            TextMeshProUGUI buttonText = redoButton.GetComponentInChildren<TextMeshProUGUI>();
            if (buttonText != null)
                buttonText.text = "Redo";
        }

        // Update snapping permissions
        UpdateSnappingPermissions();

        // Clear any active hints
        ClearHint();
        selectedHintMode = HintMode.None;
        currentHintMode = HintMode.None;

        if (hintMenuPanel != null)
            hintMenuPanel.SetActive(false);
        isMenuOpen = false;

        // Update UI
        UpdateProgressUI();
        UpdateHintText();

        if (hintButtonSound != null)
            AudioSource.PlayClipAtPoint(hintButtonSound, Camera.main.transform.position, 0.5f);

        onArtifactRedo?.Invoke();

        Debug.Log("Puzzle restarted with new random fragment positions");
    }

    public void ResetFragmentPositionsOnly()
    {
        Debug.Log("Resetting fragment positions only (keeping progress)");

        DraggableFragment[] fragments = FindObjectsOfType<DraggableFragment>();
        foreach (DraggableFragment frag in fragments)
        {
            if (!frag.IsPlaced())
            {
                frag.ResetPositionOnly();
            }
        }

        if (completionPanel != null)
            completionPanel.SetActive(false);

        if (completeArtifactVisual != null)
            completeArtifactVisual.SetActive(false);

        foreach (GameObject frag in fragmentObjects)
        {
            if (frag != null && !frag.GetComponent<DraggableFragment>().IsPlaced())
            {
                Collider col = frag.GetComponent<Collider>();
                if (col != null) col.enabled = true;
            }
        }

        for (int i = 0; i < fragmentObjects.Count && i < totalFragments; i++)
        {
            if (fragmentObjects[i] != null && !fragmentsCompleted[i])
            {
                Renderer renderer = fragmentObjects[i].GetComponent<Renderer>();
                if (renderer != null && originalMaterials[i] != null)
                {
                    renderer.material = originalMaterials[i];
                }
            }
        }

        UpdateSnappingPermissions();

        ClearHint();
        selectedHintMode = HintMode.None;
        currentHintMode = HintMode.None;

        if (hintMenuPanel != null)
            hintMenuPanel.SetActive(false);
        isMenuOpen = false;

        Debug.Log($"Positions reset. Progress remains: {fragmentsPlaced}/{totalFragments}");
    }

    public bool IsFragmentPlaced(int fragmentID)
    {
        if (fragmentID >= 0 && fragmentID < totalFragments)
            return fragmentsCompleted[fragmentID];
        return false;
    }
}