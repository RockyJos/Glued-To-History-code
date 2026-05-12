using UnityEngine;
using System.Collections.Generic;

public class DraggableFragment : MonoBehaviour
{
    private Vector3 initialSpawnPosition;
    private Vector3 randomOffset;
    private Transform originalParent;

    [Header("Slot Settings")]
    public Transform targetSlot;
    public int fragmentID;
    public float snapDistance = 1.5f;

    [Header("Movement Bounds")]
    public float minX = -6f;
    public float maxX = 6f;
    public float minY = 0f;
    public float maxY = 6f;
    public float minZ = -6f;
    public float maxZ = 6f;

    [Header("Spawn Randomization")]
    public bool randomizeSpawn = true;
    public float minSpawnX = -3f;
    public float maxSpawnX = 3f;
    public float minSpawnY = 0f;
    public float maxSpawnY = 1.5f;
    public float minSpawnZ = -1.5f;
    public float maxSpawnZ = 1.5f;
    public int maxSpawnAttempts = 50;

    [Header("Movement Settings")]
    public float scrollSpeed = 3f;

    [Header("Visual Feedback")]
    public Material defaultMaterial;
    public Material highlightMaterial;
    public Material draggingMaterial;
    private Renderer objectRenderer;

    [Header("Audio")]
    public AudioClip snapSound;

    private bool isPlaced = false;
    private bool isDragging = false;
    private bool isHovering = false;
    private bool canSnap = true;

    private Camera mainCamera;
    private Vector3 dragOffset;
    private float currentHeight;
    private Rigidbody rb;
    private Collider fragmentCollider;

    void Awake()
    {
        mainCamera = Camera.main;
        objectRenderer = GetComponent<Renderer>();

        if (defaultMaterial == null && objectRenderer != null)
            defaultMaterial = objectRenderer.material;

        rb = GetComponent<Rigidbody>();
        if (rb == null)
        {
            rb = gameObject.AddComponent<Rigidbody>();
        }
        rb.isKinematic = true;
        rb.useGravity = false;

        fragmentCollider = GetComponent<Collider>();
        if (fragmentCollider == null)
        {
            BoxCollider col = gameObject.AddComponent<BoxCollider>();
            col.size = new Vector3(0.8f, 0.2f, 0.8f);
            fragmentCollider = col;
        }
    }

    void Start()
    {
        originalParent = transform.parent;
        GenerateNewRandomPosition();
    }

    public void GenerateNewRandomPosition()
    {
        if (!randomizeSpawn)
        {
            randomOffset = Vector3.zero;
            initialSpawnPosition = transform.position;
            transform.position = initialSpawnPosition;
            currentHeight = initialSpawnPosition.y;
            return;
        }

        Vector3 testPosition;
        bool validPositionFound = false;
        int attempts = 0;

        // Try to find a non-colliding position
        while (!validPositionFound && attempts < maxSpawnAttempts)
        {
            randomOffset = new Vector3(
                Random.Range(minSpawnX, maxSpawnX),
                Random.Range(minSpawnY, maxSpawnY),
                Random.Range(minSpawnZ, maxSpawnZ)
            );

            testPosition = transform.position + randomOffset;

            // Temporarily move to test position
            Vector3 originalPos = transform.position;
            transform.position = testPosition;

            // Check for collisions with other fragments
            Collider[] hits = Physics.OverlapBox(
                transform.position,
                fragmentCollider.bounds.extents,
                transform.rotation
            );

            bool colliding = false;
            foreach (Collider hit in hits)
            {
                DraggableFragment otherFragment = hit.GetComponent<DraggableFragment>();
                if (otherFragment != null && otherFragment != this && !otherFragment.IsPlaced())
                {
                    colliding = true;
                    break;
                }
            }

            // Return to original position
            transform.position = originalPos;

            if (!colliding)
            {
                validPositionFound = true;
                initialSpawnPosition = testPosition;
            }

            attempts++;
        }

        // If no valid position found, use last generated position
        if (!validPositionFound)
        {
            initialSpawnPosition = transform.position + randomOffset;
            Debug.LogWarning($"{gameObject.name} could not find non-colliding position after {maxSpawnAttempts} attempts");
        }

        transform.position = initialSpawnPosition;
        currentHeight = initialSpawnPosition.y;

        // Reset placement state
        isPlaced = false;
        isDragging = false;
        isHovering = false;
        canSnap = true;

        transform.parent = originalParent;

        if (fragmentCollider != null)
        {
            fragmentCollider.enabled = true;
            fragmentCollider.isTrigger = false;
        }

        if (rb != null)
        {
            rb.isKinematic = true;
            rb.detectCollisions = true;
        }

        if (defaultMaterial != null && objectRenderer != null)
            objectRenderer.material = defaultMaterial;

        Debug.Log($"{gameObject.name} spawned at position: {initialSpawnPosition} (attempts: {attempts})");
    }

    void Update()
    {
        if (isPlaced) return;

        float scroll = Input.GetAxis("Mouse ScrollWheel");
        if (scroll != 0 && isDragging)
        {
            currentHeight += scroll * scrollSpeed;
            currentHeight = Mathf.Clamp(currentHeight, minY, maxY);

            Vector3 newPos = transform.position;
            newPos.y = currentHeight;

            if (!WouldCollideAtPosition(newPos))
            {
                transform.position = newPos;
            }
        }

        if (Input.GetMouseButtonDown(0))
        {
            Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
            RaycastHit hit;

            if (Physics.Raycast(ray, out hit))
            {
                if (hit.collider.gameObject == gameObject)
                {
                    StartDragging();
                }
            }
        }

        if (isDragging && Input.GetMouseButton(0))
        {
            Drag();
        }

        if (isDragging && Input.GetMouseButtonUp(0))
        {
            StopDragging();
        }
    }

    void StartDragging()
    {
        isDragging = true;

        Vector3 mouseWorldPos = GetMouseWorldPosition();
        dragOffset = transform.position - mouseWorldPos;

        if (draggingMaterial != null && objectRenderer != null)
            objectRenderer.material = draggingMaterial;

        if (rb != null) rb.detectCollisions = false;
    }

    void Drag()
    {
        Vector3 mouseWorldPos = GetMouseWorldPosition();
        Vector3 newPosition = mouseWorldPos + dragOffset;
        newPosition.y = currentHeight;

        newPosition.x = Mathf.Clamp(newPosition.x, minX, maxX);
        newPosition.z = Mathf.Clamp(newPosition.z, minZ, maxZ);
        newPosition.y = Mathf.Clamp(newPosition.y, minY, maxY);

        if (!WouldCollideAtPosition(newPosition))
        {
            transform.position = newPosition;
            currentHeight = newPosition.y;
        }
    }

    bool WouldCollideAtPosition(Vector3 targetPosition)
    {
        Vector3 originalPos = transform.position;
        transform.position = targetPosition;

        Collider[] hits = Physics.OverlapBox(
            transform.position,
            fragmentCollider.bounds.extents,
            transform.rotation
        );

        bool colliding = false;
        foreach (Collider hit in hits)
        {
            DraggableFragment otherFragment = hit.GetComponent<DraggableFragment>();

            if (hit.gameObject == gameObject)
                continue;

            if (otherFragment != null)
            {
                colliding = true;
                break;
            }
        }

        transform.position = originalPos;

        return colliding;
    }

    void StopDragging()
    {
        isDragging = false;

        if (rb != null) rb.detectCollisions = true;

        if (!isPlaced)
        {
            if (isHovering && highlightMaterial != null && objectRenderer != null)
                objectRenderer.material = highlightMaterial;
            else if (defaultMaterial != null && objectRenderer != null)
                objectRenderer.material = defaultMaterial;
        }

        if (canSnap && targetSlot != null && Vector3.Distance(transform.position, targetSlot.position) < snapDistance)
        {
            SnapToSlot();
        }
    }

    Vector3 GetMouseWorldPosition()
    {
        Ray ray = mainCamera.ScreenPointToRay(Input.mousePosition);
        Plane plane = new Plane(Vector3.up, new Vector3(0, currentHeight, 0));

        if (plane.Raycast(ray, out float distance))
        {
            return ray.GetPoint(distance);
        }

        return transform.position;
    }

    void SnapToSlot()
    {
        isPlaced = true;
        transform.position = targetSlot.position;
        transform.parent = targetSlot;
        currentHeight = targetSlot.position.y;

        if (defaultMaterial != null && objectRenderer != null)
            objectRenderer.material = defaultMaterial;

        if (snapSound != null)
            AudioSource.PlayClipAtPoint(snapSound, Camera.main.transform.position, 0.5f);

        if (fragmentCollider != null)
        {
            fragmentCollider.isTrigger = false;
            fragmentCollider.enabled = true;
        }

        if (rb != null)
        {
            rb.isKinematic = true;
            rb.detectCollisions = true;
        }

        StartCoroutine(SnapFeedback());

        ArtifactController controller = FindObjectOfType<ArtifactController>();
        if (controller != null)
        {
            controller.RegisterFragmentPlaced(fragmentID);
        }

        Debug.Log($"{gameObject.name} snapped to slot");
    }

    System.Collections.IEnumerator SnapFeedback()
    {
        Vector3 originalScale = transform.localScale;
        transform.localScale = originalScale * 1.2f;
        yield return new WaitForSeconds(0.1f);
        transform.localScale = originalScale;
    }

    public void ResetPositionOnly()
    {
        if (isPlaced) return;

        isDragging = false;
        isHovering = false;

        transform.position = initialSpawnPosition;
        transform.parent = originalParent;
        currentHeight = initialSpawnPosition.y;

        if (fragmentCollider != null)
        {
            fragmentCollider.enabled = true;
            fragmentCollider.isTrigger = false;
        }

        if (rb != null)
        {
            rb.isKinematic = true;
            rb.detectCollisions = true;
        }

        if (defaultMaterial != null && objectRenderer != null)
            objectRenderer.material = defaultMaterial;

        Debug.Log($"Reset {gameObject.name} to initial position: {initialSpawnPosition}");
    }

    public void FullReset()
    {
        GenerateNewRandomPosition();
    }

    public void SetCanSnap(bool allowed)
    {
        canSnap = allowed;
    }

    public bool IsPlaced()
    {
        return isPlaced;
    }

    void OnMouseEnter()
    {
        if (!isPlaced && !isDragging)
        {
            isHovering = true;
            if (highlightMaterial != null && objectRenderer != null)
                objectRenderer.material = highlightMaterial;
        }
    }

    void OnMouseExit()
    {
        if (!isPlaced && !isDragging)
        {
            isHovering = false;
            if (defaultMaterial != null && objectRenderer != null)
                objectRenderer.material = defaultMaterial;
        }
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(0, 1, 0, 0.3f);
        Vector3 center = new Vector3((minX + maxX) / 2, (minY + maxY) / 2, (minZ + maxZ) / 2);
        Vector3 size = new Vector3(maxX - minX, maxY - minY, maxZ - minZ);
        Gizmos.DrawWireCube(center, size);

        if (randomizeSpawn && !Application.isPlaying)
        {
            Gizmos.color = new Color(1, 1, 0, 0.2f);
            Vector3 spawnCenter = transform.position;
            Vector3 spawnSize = new Vector3(maxSpawnX - minSpawnX, maxSpawnY - minSpawnY, maxSpawnZ - minSpawnZ);
            Gizmos.DrawWireCube(spawnCenter, spawnSize);
        }
    }
}