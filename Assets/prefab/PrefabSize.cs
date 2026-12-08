using System.Collections;
using UnityEngine;

public class PrefabSize : MonoBehaviour
{
    [SerializeField] private Transform targetItem;
    [SerializeField] float largeMultiplier = 1.75f;
    [SerializeField] float transitionDuration = 0.2f;

    private Vector3 _defaultScale = Vector3.one;
    private bool _hasCachedDefaultScale;
    private Coroutine _scaleRoutine;

    public void SetTarget(Transform itemTransform)
    {
        targetItem = itemTransform;
        _hasCachedDefaultScale = false;
        CacheDefaultScaleIfNeeded();
    }

    public void SetDefaultSize()
    {
        if(!EnsureTarget()) return;
        StartScaleTransition(_defaultScale);
    }

    public void SetLargeSize()
    {
        if (!EnsureTarget()) return;
        StartScaleTransition(_defaultScale * largeMultiplier);
    }

    private bool EnsureTarget()
    {
        if (targetItem == null)
        {
            ItemClickTarget found = FindFirstObjectByType<ItemClickTarget>();
            if (found != null)
            {
                targetItem = found.transform;
            }
        }

        if (targetItem == null) return false;

        CacheDefaultScaleIfNeeded();
        return true;
    }

    private void CacheDefaultScaleIfNeeded()
    {
        if (_hasCachedDefaultScale || targetItem == null) return;
        _defaultScale = targetItem.localScale;
        _hasCachedDefaultScale = true;
    }

    private void StartScaleTransition(Vector3 desiredScale)
    {
        if (_scaleRoutine != null)
        {
            StopCoroutine(_scaleRoutine);
        }

        if (transitionDuration <= 0f)
        {
            targetItem.localScale = desiredScale;
            return;
        }

        _scaleRoutine = StartCoroutine(ScaleOverTime(desiredScale));
    }

    private IEnumerator ScaleOverTime(Vector3 desiredScale)
    {
        Vector3 startScale = targetItem.localScale;
        float elapsed = 0f;

        while (elapsed < transitionDuration)
        {
            elapsed += Time.deltaTime;
            float t =Mathf.Clamp01(elapsed / transitionDuration);
            targetItem.localScale = Vector3.Lerp(startScale, desiredScale, t);
            yield return null;
        }

        targetItem.localScale = desiredScale;
        _scaleRoutine = null;
    }
}
