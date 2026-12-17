using UnityEngine;
using UnityEngine.UI;

public class SimpleUIAnimator : MonoBehaviour
{
    public Image imageComponent;
    public Sprite[] animationFrames; // Tempat menaruh potongan gambar
    public float speed = 0.1f; // Kecepatan animasi

    private int currentFrame;
    private float timer;

    void Update()
    {
        if (animationFrames.Length == 0 || imageComponent == null) return;

        timer += Time.unscaledDeltaTime; // Kebal waktu beku
        if (timer >= speed)
        {
            timer -= speed;
            currentFrame = (currentFrame + 1) % animationFrames.Length;
            imageComponent.sprite = animationFrames[currentFrame];
        }
    }
}