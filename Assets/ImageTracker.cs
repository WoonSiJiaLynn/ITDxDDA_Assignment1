using System.Collections.Generic;
using UnityEngine;
using UnityEngine.XR.ARFoundation;
using UnityEngine.XR.ARSubsystems;

public class ImageTracker : MonoBehaviour
{
    [SerializeField] private ARTrackedImageManager trackedImageManager;
    [SerializeField] private GameObject[] placeablePrefabs;
    [SerializeField] private ProductCardController productCardController;
    [SerializeField] private GameObject detailsButtonObject; // Details button on ARScene Canvas

    private readonly Dictionary<string, GameObject> spawnedPrefabs = new Dictionary<string, GameObject>();
    private readonly Dictionary<GameObject, GameObject> spawnedObjects = new Dictionary<GameObject, GameObject>();
    private readonly HashSet<string> activelyTrackedImages = new HashSet<string>();

    private void Start()
    {
        if (detailsButtonObject != null)
        {
            detailsButtonObject.SetActive(false);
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
            targetPrefab.transform.SetParent(null);
            targetPrefab.SetActive(false);
        }
        else if (trackedImage.trackingState == TrackingState.Tracking)
        {
            activelyTrackedImages.Add(imageName);
            Debug.Log($"{trackedImage.gameObject.name} ({imageName}) is being tracked.");

            if (targetPrefab.transform.parent != trackedImage.transform)
            {
                Debug.Log("Enabling associated content: " + targetPrefab.name);
                targetPrefab.transform.SetParent(trackedImage.transform);
                targetPrefab.transform.localPosition = spawnedObjects[targetPrefab].transform.localPosition;
                targetPrefab.transform.localRotation = spawnedObjects[targetPrefab].transform.localRotation;
                targetPrefab.SetActive(true);
            }

            if (productCardController != null)
            {
                productCardController.SetActiveProduct(imageName);
            }
        }
    }

    public bool HasAnyTrackedImage()
    {
        return activelyTrackedImages.Count > 0;
    }

    public void SetDetailsButtonVisible(bool shouldShow)
    {
        if (detailsButtonObject == null) return;

        bool cardIsOpen = productCardController != null && productCardController.IsCardOpen;
        detailsButtonObject.SetActive(shouldShow && !cardIsOpen && HasAnyTrackedImage());
    }

    public void RefreshDetailsButtonVisibility()
    {
        SetDetailsButtonVisible(true);
    }
}