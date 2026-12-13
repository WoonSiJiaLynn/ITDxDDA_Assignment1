using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class ImageTracker : MonoBehaviour
{
    [Header("AR Tracking")]
    [SerializeField] private ARTrackedImageManager trackedImageManager;
    [SerializeField] private GameObject[] placeablePrefabs;

    [Header("HUD & Product Card")]
    [SerializeField] private ProductCardController productCardController;
    [SerializeField] private GameObject detailsButtonObject; // Details button on ARScene Canvas
    [SerializeField] private GameObject enlargeButtonObject; // Enlarge button
    [SerializeField] private GameObject shrinkButtonObject; // Shrink button

    [Header("Scale Settings")]
    [SerializeField] private float scaleStep = 0.2f;
    [SerializeField] private float minScaleMultiplier = 0.4f;
    [SerializeField] private float maxScaleMultiplier = 2.5f;

    private readonly Dictionary<string, GameObject> spawnedPrefabs = new Dictionary<string, GameObject>();
    private readonly Dictionary<GameObject, GameObject> spawnedObjects = new Dictionary<GameObject, GameObject>();
    private readonly Dictionary<GameObject, Vector3> initialScales = new Dictionary<GameObject, Vector3>();
    private readonly HashSet<string> activelyTrackedImages = new HashSet<string>();

    private GameObject activeTrackedPrefab;
    private Vector3 initialPrefabScale = Vector3.one;
    private float currentScaleMultiplier = 1.0f;

    private void Start()
    {                                                                                                                                      
        SetHUDActionButtonsActive(false);
        
        if (detailsButtonObject != null)
        {
            detailsButtonObject.SetActive(false);
        }

        if (enlargeButtonObject != null && enlargeButtonObject.TryGetComponent(out Button enlargeBtn))
        {
            enlargeBtn.onClick.RemoveListener(EnlargeActivePrefab);
            enlargeBtn.onClick.AddListener(EnlargeActivePrefab);
        }

        if (shrinkButtonObject != null && shrinkButtonObject.TryGetComponent(out Button shrinkBtn))
        {
            shrinkBtn.onClick.RemoveListener(ShrinkActivePrefab);
            shrinkBtn.onClick.AddListener(ShrinkActivePrefab);
        }

        if (trackedImageManager != null)
        {
            trackedImageManager.trackablesChanged.AddListener(OnImageChanged);
            SetupPrefabs();
        }
    }

    private void OnDestroy()
    {
        if (trackedImageManager != null)
        {
            trackedImageManager.trackablesChanged.RemoveListener(OnImageChanged);
        }
    }

    private void SetupPrefabs()
    {
        foreach (GameObject prefab in placeablePrefabs)
        {
            if (prefab == null || spawnedPrefabs.ContainsKey(prefab.name)) continue;

            GameObject newPrefab = Instantiate(prefab);
            newPrefab.name = prefab.name;
            newPrefab.SetActive(false);

            spawnedPrefabs.Add(prefab.name, newPrefab);
            spawnedObjects.Add(newPrefab, prefab);
            initialScales.Add(newPrefab, prefab.transform.localScale);
        }
    }

    private void OnImageChanged(ARTrackablesChangedEventArgs<ARTrackedImage> eventArgs)
    {
        foreach (ARTrackedImage trackedImage in eventArgs.added)
        {
            UpdateImage(trackedImage);
        }

        foreach (ARTrackedImage trackedImage in eventArgs.updated)
        {
            UpdateImage(trackedImage);
        }

        foreach (KeyValuePair<TrackableId, ARTrackedImage> lostObj in eventArgs.removed)
        {
            RemoveTrackedImage(lostObj.Value);
        }

        RefreshDetailsButtonVisibility();
    }

    private void RemoveTrackedImage(ARTrackedImage trackedImage)
    {
        if (trackedImage == null) return;

        string imageName = trackedImage.referenceImage.name;
        if (!string.IsNullOrEmpty(imageName))
        {
            activelyTrackedImages.Remove(imageName);
        }

        if (!string.IsNullOrEmpty(imageName) && spawnedPrefabs.TryGetValue(imageName, out GameObject targetPrefab))
        {
            if (activeTrackedPrefab == targetPrefab)
            {
                activeTrackedPrefab = null;
                currentScaleMultiplier = 1.0f;
            }

            targetPrefab.transform.SetParent(null);
            targetPrefab.SetActive(false);
        }
    }

    private void UpdateImage(ARTrackedImage trackedImage)
    {
        if (trackedImage == null) return;

        string imageName = trackedImage.referenceImage.name;
        if (string.IsNullOrEmpty(imageName)) return;

        if (!spawnedPrefabs.TryGetValue(imageName, out GameObject targetPrefab))
        {
            return;
        }

        if (trackedImage.trackingState == TrackingState.Limited || trackedImage.trackingState == TrackingState.None)
        {
            activelyTrackedImages.Remove(imageName);

            if (activeTrackedPrefab == targetPrefab)
            {
                activeTrackedPrefab = null;
                currentScaleMultiplier = 1.0f;
            }

            targetPrefab.transform.SetParent(null);
            targetPrefab.SetActive(false);
        }
        else if (trackedImage.trackingState == TrackingState.Tracking)
        {
            activelyTrackedImages.Add(imageName);
            activeTrackedPrefab = targetPrefab;
            Debug.Log($"{trackedImage.gameObject.name} ({imageName}) is being tracked.");

            if (targetPrefab.transform.parent != trackedImage.transform)
            {
                Debug.Log("Enabling associated content: " + targetPrefab.name);
                GameObject originalPrefab = spawnedObjects[targetPrefab];
                initialPrefabScale = originalPrefab.transform.localScale;
                currentScaleMultiplier = 1.0f;

                targetPrefab.transform.SetParent(trackedImage.transform);
                targetPrefab.transform.localPosition = spawnedObjects[targetPrefab].transform.localPosition;
                targetPrefab.transform.localRotation = spawnedObjects[targetPrefab].transform.localRotation;
                targetPrefab.transform.localScale = initialPrefabScale;
                targetPrefab.SetActive(true);
            }

            if (productCardController != null)
            {
                productCardController.SetActiveProduct(imageName);
            }
        }
    }

    public void EnlargeActivePrefab()
    {
        ApplyScaleDelta(scaleStep);
    }

    public void ShrinkActivePrefab()
    {
        ApplyScaleDelta(-scaleStep);
    }

    private void ApplyScaleDelta(float delta)
    {
        if (activeTrackedPrefab == null || !activeTrackedPrefab.activeSelf) return;

        currentScaleMultiplier = Mathf.Clamp(currentScaleMultiplier + delta, minScaleMultiplier, maxScaleMultiplier);
        Vector3 baseScale = initialScales.TryGetValue(activeTrackedPrefab, out Vector3 s) ? s : Vector3.one;
        activeTrackedPrefab.transform.localScale = baseScale * currentScaleMultiplier;
    }

    public bool HasAnyTrackedImage()
    {
        return activelyTrackedImages.Count > 0;
    }

    public void SetDetailsButtonVisible(bool shouldShow)
    {
        bool cardIsOpen = productCardController != null && productCardController.IsCardOpen;
        bool visible = shouldShow && !cardIsOpen && HasAnyTrackedImage();
        
        if (detailsButtonObject != null)
        {
            detailsButtonObject.SetActive(visible);
        }

        SetHUDActionButtonsActive(visible);
    }

    private void SetHUDActionButtonsActive(bool visible)
    {
        if (enlargeButtonObject != null)
        {
            enlargeButtonObject.SetActive(visible);
        }

        if (shrinkButtonObject != null)
        {
            shrinkButtonObject.SetActive(visible);
        }
    }

    public void RefreshDetailsButtonVisibility()
    {
        SetDetailsButtonVisible(true);
    }
}