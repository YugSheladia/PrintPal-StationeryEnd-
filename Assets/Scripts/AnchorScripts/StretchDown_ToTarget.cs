
using UnityEngine;

[RequireComponent(typeof(RectTransform))]
public class StretchDown_ToTarget : MonoBehaviour
{
    [SerializeField] private RectTransform target;

    private RectTransform rectTransform;
    private RectTransform parentRect;
    private readonly Vector3[] corners = new Vector3[4];

    private void Awake()
    {
        rectTransform = GetComponent<RectTransform>();
        parentRect = rectTransform.parent as RectTransform;

        rectTransform.anchorMin = new Vector2(0, 1);
        rectTransform.anchorMax = new Vector2(1, 1);
        rectTransform.pivot = new Vector2(0.5f, 1);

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

        float targetTop =
            (parentRect.InverseTransformPoint(corners[1]).y +
             parentRect.InverseTransformPoint(corners[2]).y) / 2f;

        float parentTop = parentRect.rect.yMax;

        rectTransform.offsetMin = new Vector2(0, targetTop - parentTop);
        rectTransform.offsetMax = Vector2.zero;
    }
}
