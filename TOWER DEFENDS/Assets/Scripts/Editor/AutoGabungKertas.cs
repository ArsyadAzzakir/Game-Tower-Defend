#if UNITY_EDITOR
using System.IO;
using UnityEngine;
using UnityEditor;

public class AutoGabungKertas : EditorWindow
{
    public Texture2D regularPaperTex;

    [MenuItem("Towering Rogue/Gabung RegularPaper (9-Slice)")]
    public static void ShowWindow()
    {
        GetWindow<AutoGabungKertas>("Gabung Kertas UI");
    }

    private void OnGUI()
    {
        GUILayout.Label("Otomatis Rapatkan 9 Potongan Kertas", EditorStyles.boldLabel);
        GUILayout.Space(8);

        regularPaperTex = (Texture2D)EditorGUILayout.ObjectField("File RegularPaper", regularPaperTex, typeof(Texture2D), false);
        GUILayout.Space(8);

        if (GUILayout.Button("Gabung & Atur 9-Slice Sekarang!", GUILayout.Height(30)))
        {
            if (regularPaperTex == null)
            {
                Debug.LogWarning("Masukkan dulu file RegularPaper.png ke kotak di atas!");
                return;
            }
            StitchPaper(regularPaperTex);
        }
    }

    private void StitchPaper(Texture2D source)
    {
        string srcPath = AssetDatabase.GetAssetPath(source);
        TextureImporter srcImp = AssetImporter.GetAtPath(srcPath) as TextureImporter;

        // Buka izin baca sementara agar piksel bisa dibaca skrip
        bool oldReadable = srcImp.isReadable;
        TextureImporterCompression oldComp = srcImp.textureCompression;
        srcImp.isReadable = true;
        srcImp.textureCompression = TextureImporterCompression.Uncompressed;
        srcImp.SaveAndReimport();

        int cellW = source.width / 3;
        int cellH = source.height / 3;

        int[] colMinX = { cellW, cellW, cellW };
        int[] colMaxX = { 0, 0, 0 };
        int[] rowMinY = { cellH, cellH, cellH };
        int[] rowMaxY = { 0, 0, 0 };

        // Cari batas piksel berisi di tiap kolom & baris dari grid 3x3
        for (int r = 0; r < 3; r++)
        {
            for (int c = 0; c < 3; c++)
            {
                for (int y = 0; y < cellH; y++)
                {
                    for (int x = 0; x < cellW; x++)
                    {
                        Color px = source.GetPixel(c * cellW + x, r * cellH + y);
                        if (px.a > 0.1f)
                        {
                            if (x < colMinX[c]) colMinX[c] = x;
                            if (x > colMaxX[c]) colMaxX[c] = x;
                            if (y < rowMinY[r]) rowMinY[r] = y;
                            if (y > rowMaxY[r]) rowMaxY[r] = y;
                        }
                    }
                }
            }
        }

        int[] w = { colMaxX[0] - colMinX[0] + 1, colMaxX[1] - colMinX[1] + 1, colMaxX[2] - colMinX[2] + 1 };
        int[] h = { rowMaxY[0] - rowMinY[0] + 1, rowMaxY[1] - rowMinY[1] + 1, rowMaxY[2] - rowMinY[2] + 1 };

        int outW = w[0] + w[1] + w[2];
        int outH = h[0] + h[1] + h[2];

        Texture2D output = new Texture2D(outW, outH, TextureFormat.RGBA32, false);

        // Tempel ke-9 potongan rapat tanpa celah
        int dstY = 0;
        for (int r = 0; r < 3; r++)
        {
            int dstX = 0;
            for (int c = 0; c < 3; c++)
            {
                Color[] block = source.GetPixels(c * cellW + colMinX[c], r * cellH + rowMinY[r], w[c], h[r]);
                output.SetPixels(dstX, dstY, w[c], h[r], block);
                dstX += w[c];
            }
            dstY += h[r];
        }
        output.Apply();

        // Kembalikan pengaturan file asli
        srcImp.isReadable = oldReadable;
        srcImp.textureCompression = oldComp;
        srcImp.SaveAndReimport();

        // Simpan file baru di folder yang sama
        string dir = Path.GetDirectoryName(srcPath);
        string outPath = Path.Combine(dir, "RegularPaper_Full.png").Replace("\\", "/");
        File.WriteAllBytes(outPath, output.EncodeToPNG());
        AssetDatabase.Refresh();

        // Otomatis set Point Filter & Border 9-Slice di file baru
        TextureImporter outImp = AssetImporter.GetAtPath(outPath) as TextureImporter;
        outImp.textureType = TextureImporterType.Sprite;
        outImp.filterMode = FilterMode.Point;
        outImp.textureCompression = TextureImporterCompression.Uncompressed;
        outImp.spriteBorder = new Vector4(w[0], h[0], w[2], h[2]); // Left, Bottom, Right, Top
        outImp.SaveAndReimport();

        Debug.Log($"<b>BERES!</b> File siap pakai dibuat di: {outPath} (9-Slice sudah aktif otomatis).");
    }
}
#endif