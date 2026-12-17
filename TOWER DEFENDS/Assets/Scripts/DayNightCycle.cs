using UnityEngine;
using UnityEngine.Rendering.Universal; 

public class DayNightCycle : MonoBehaviour
{
    [Header("Referensi Cahaya")]
    public Light2D globalLight;

    [Header("Pengaturan Waktu")]
    public float durasiSatuHari = 60f; 
    
    [Range(0f, 1f)] 
    public float waktuMulai = 0.25f; 
    
    private float waktuBerjalan = 0f;

    [Header("Referensi Kunang-Kunang")]
    public ParticleSystem kunangKunangParticle;
    
    [Tooltip("Jika dicentang, partikel hanya aktif di siang hari (0.25 - 0.75). Jika tidak dicentang, hanya muncul di malam hari.")]
    public bool hanyaMunculSiang = true; 

    [Header("Pengaturan Visual (Transisi)")]
    public Gradient transisiWarna;
    public AnimationCurve transisiIntensitas;

    void Start()
    {
        if (transisiWarna.colorKeys.Length == 0)
        {
            Debug.LogWarning("Gradient warna belum diatur di Inspector!");
        }
        
        waktuBerjalan = durasiSatuHari * waktuMulai;
    }

    void Update()
    {
        if (globalLight == null) return;

        waktuBerjalan += Time.deltaTime;
        
        if (waktuBerjalan >= durasiSatuHari)
        {
            waktuBerjalan = 0f; 
        }

        float persentaseHari = waktuBerjalan / durasiSatuHari;

        globalLight.color = transisiWarna.Evaluate(persentaseHari);
        globalLight.intensity = transisiIntensitas.Evaluate(persentaseHari);

        // === SISTEM AKTIVASI KUNANG-KUNANG ===
        if (kunangKunangParticle != null)
        {
            // Menentukan jam siang (antara 0.25/pagi sampai 0.75/sore)
            bool sedangSiang = (persentaseHari >= 0.25f && persentaseHari <= 0.75f);
            
            // Tentukan apakah kunang-kunang harus aktif berdasarkan pengaturan
            bool harusAktif = hanyaMunculSiang ? sedangSiang : !sedangSiang;

            if (harusAktif)
            {
                // Jika belum menyala, nyalakan
                if (!kunangKunangParticle.isPlaying)
                {
                    kunangKunangParticle.Play();
                }
            }
            else
            {
                // Jika masih menyala, matikan secara halus (Stop Emitting)
                if (kunangKunangParticle.isPlaying)
                {
                    kunangKunangParticle.Stop(true, ParticleSystemStopBehavior.StopEmitting);
                }
            }
        }
    }
}