#if UNITY_EDITOR
using UnityEngine;
using UnityEditor;
using TMPro;

public class AutoGantiFont : EditorWindow
{
    public TMP_FontAsset fontBaru;

    // Menambahkan tombol baru di menu paling atas Unity
    [MenuItem("Towering Rogue/Ganti Semua Font UI")]
    public static void ShowWindow()
    {
        GetWindow<AutoGantiFont>("Ganti Font UI");
    }

    private void OnGUI()
    {
        GUILayout.Label("Alat Ganti Font TextMeshPro Massal", EditorStyles.boldLabel);
        GUILayout.Space(10);
        
        fontBaru = (TMP_FontAsset)EditorGUILayout.ObjectField("Pilih Font Menu", fontBaru, typeof(TMP_FontAsset), false);
        
        GUILayout.Space(10);

        if (GUILayout.Button("Ganti Semua Teks di Scene Sekarang!", GUILayout.Height(30)))
        {
            if (fontBaru == null)
            {
                Debug.LogWarning("Pilih dulu Font Asset-nya di kotak atas!");
                return;
            }

            // Cari semua komponen teks di scene (termasuk yang disembunyikan / SetActive(false))
            TextMeshProUGUI[] semuaTeks = FindObjectsByType<TextMeshProUGUI>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            int jumlah = 0;

            foreach (TextMeshProUGUI teks in semuaTeks)
            {
                Undo.RecordObject(teks, "Ganti Font UI"); // Agar bisa di-Undo (Ctrl+Z) jika salah
                teks.font = fontBaru;
                EditorUtility.SetDirty(teks); // Beri tahu Unity bahwa file ini berubah dan harus di-save
                jumlah++;
            }

            Debug.Log($"<b>BERES!</b> Berhasil mengganti {jumlah} teks UI menjadi font {fontBaru.name}.");
        }
    }
}
#endif