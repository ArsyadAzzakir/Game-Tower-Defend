using UnityEngine;

public class PawnMineSFX : MonoBehaviour
{
    public AudioClip hitStoneClip;
    [Range(0f, 1f)] public float volume = 0.5f;
    public float minPitch = 0.9f;
    public float maxPitch = 1.15f;

    private static float nextAllowedTime = 0f;

    // Dipanggil oleh Animation Event tepat saat cangkul menyentuh batu
    public void PlayPickaxeHit()
    {
        if (hitStoneClip == null || Time.time < nextAllowedTime) return;
        nextAllowedTime = Time.time + 0.06f;

        GameObject tempAudio = new GameObject("TempAudio_PickaxeHit");
        tempAudio.transform.position = Camera.main != null ? Camera.main.transform.position : transform.position;

        AudioSource source = tempAudio.AddComponent<AudioSource>();
        source.clip = hitStoneClip;
        source.volume = volume;
        source.pitch = Random.Range(minPitch, maxPitch);
        source.Play();

        Destroy(tempAudio, hitStoneClip.length / source.pitch + 0.05f);
    }
}