using UnityEngine;
using UnityEngine.Rendering.Universal;

public class NightVisual : MonoBehaviour
{
    [Header("Pengaturan Sensor")]
    public float batasMalam = 0.5f; 
    public float kecepatanTransisi = 2f; 

    private Light2D lampuLokal;
    private ParticleSystem partikel;
    private Light2D cahayaLangit;

    private float intensitasLampuAsli;
    private float jumlahEmisiAsli;

    void Start()
    {
        lampuLokal = GetComponent<Light2D>();
        partikel = GetComponent<ParticleSystem>();

        if (lampuLokal != null) intensitasLampuAsli = lampuLokal.intensity;
        if (partikel != null) jumlahEmisiAsli = partikel.emission.rateOverTimeMultiplier;

        GameObject langitObj = GameObject.Find("Global Light 2D");
        if (langitObj != null) cahayaLangit = langitObj.GetComponent<Light2D>();
    }

    void Update()
    {
        if (cahayaLangit == null) return;

        // Mengukur seberapa terang langit saat ini
        float tingkatKecerahan = cahayaLangit.color.grayscale * cahayaLangit.intensity;
        bool isMalam = tingkatKecerahan < batasMalam;

        // === RADAR CAHAYA (Hanya nyala jika ditempel di FireFlies agar tidak spam) ===
        if (gameObject.name.Contains("FireFlies"))
        {
            Debug.Log($"☀️ Kecerahan Langit: {tingkatKecerahan:F2} | Sensor Menganggap Ini: {(isMalam ? "🌙 MALAM" : "🌞 SIANG")}");
        }

        if (lampuLokal != null)
        {
            float targetIntensitas = isMalam ? intensitasLampuAsli : 0f;
            lampuLokal.intensity = Mathf.Lerp(lampuLokal.intensity, targetIntensitas, Time.deltaTime * kecepatanTransisi);
            lampuLokal.enabled = lampuLokal.intensity > 0.01f;
        }

        if (partikel != null)
        {
            var emisi = partikel.emission;
            float targetEmisi = isMalam ? jumlahEmisiAsli : 0f;
            emisi.rateOverTimeMultiplier = Mathf.Lerp(emisi.rateOverTimeMultiplier, targetEmisi, Time.deltaTime * kecepatanTransisi);
        }
    }
}