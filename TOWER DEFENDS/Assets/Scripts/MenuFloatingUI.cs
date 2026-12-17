using UnityEngine;

public class MenuFloatingUI : MonoBehaviour
{
    public float floatAmplitude = 10f;
    public float floatSpeed = 1.8f;
    public float pulseAmount = 0.025f;
    public float pulseSpeed = 1.4f;

    private RectTransform rect;
    private Vector2 basePos;
    private Vector3 baseScale;

    private void Awake()
    {
        rect = GetComponent<RectTransform>();
        basePos = rect.anchoredPosition;
        baseScale = rect.localScale;
    }

    private void Update()
    {
        float yOffset = Mathf.Sin(Time.time * floatSpeed) * floatAmplitude;
        rect.anchoredPosition = basePos + new Vector2(0f, yOffset);

        float scaleFactor = 1f + Mathf.Sin(Time.time * pulseSpeed) * pulseAmount;
        rect.localScale = baseScale * scaleFactor;
    }
}