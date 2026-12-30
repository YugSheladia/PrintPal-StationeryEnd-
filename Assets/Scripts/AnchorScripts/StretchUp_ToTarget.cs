
using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public class StretchUp_ToTarget : MonoBehaviour
{
    [SerializeField] private RectTransform target;

    private RectTransform rectTransform;
    private RectTransform parentRect;
    private readonly Vector3[] corners = new Vector3[4];

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        parentRect = rectTransform.parent as RectTransform;

        rectTransform.anchorMin = new Vector2(0, 0);
        rectTransform.anchorMax = new Vector2(1, 0);
        rectTransform.pivot = new Vector2(0.5f, 0);

        Apply();
    }

    private void LateUpdate()
    {
        Apply();
    }

    private void Apply()
    {
        if (target == null || parentRect == null) return;

        target.GetWorldCorners(corners);

        float targetBottom =
            (parentRect.InverseTransformPoint(corners[0]).y +
             parentRect.InverseTransformPoint(corners[3]).y) / 2f;

        float parentBottom = parentRect.rect.yMin;

        rectTransform.offsetMin = Vector2.zero;
        rectTransform.offsetMax = new Vector2(0, targetBottom - parentBottom);
    }
}
