using UnityEngine;
using UnityEngine.UI;

public class UISpriteAnimator : MonoBehaviour
{
    public Image targetImage;
    public Sprite[] frames;
    public float framesPerSecond = 10f;

    private int currentFrame = 0;
    private float timer = 0f;

    private void Awake()
    {
        if (targetImage == null) targetImage = GetComponent<Image>();
    }

    private void OnEnable()
    {
        currentFrame = 0;
        timer = 0f;
        if (targetImage != null && frames != null && frames.Length > 0)
            targetImage.sprite = frames[0];
    }

    private void Update()
    {
        if (targetImage == null || frames == null || frames.Length == 0 || framesPerSecond <= 0f) return;

        timer += Time.unscaledDeltaTime;
        float frameDuration = 1f / framesPerSecond;

        if (timer >= frameDuration)
        {
            timer -= frameDuration;
            currentFrame = (currentFrame + 1) % frames.Length;
            targetImage.sprite = frames[currentFrame];
        }
    }
}