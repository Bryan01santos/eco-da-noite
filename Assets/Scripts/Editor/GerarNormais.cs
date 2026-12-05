using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

// Gera os MAPAS DE RELEVO (normal maps) da arte, sem precisar desenhar nada:
//   - as bordas de cada objeto ficam arredondadas (como se tivessem volume)
//   - os detalhes claros/escuros da própria arte viram pequenos altos e baixos
// Com eles, as luzes 2D (lanterna, fogueira, postes) iluminam o LADO do objeto virado para a luz.
// Os mapas ficam em Assets/Data/Normais e são ligados a cada imagem como textura secundária "_NormalMap".
// Só são refeitos quando a imagem original muda.
static class GerarNormais
{
    public const string Pasta = "Assets/Data/Normais";
    const float Inclinacao = 3f; // força do relevo

    // pastaArte: ex. "Assets/Art/Props". raioBorda e alturaDetalhe em pixels.
    public static int Atualizar(string pastaArte, float raioBorda, float alturaDetalhe)
    {
        var pares = new List<KeyValuePair<string, string>>();
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { pastaArte }))
        {
            string origem = AssetDatabase.GUIDToAssetPath(guid);
            if (!origem.EndsWith(".png")) continue;
            string destino = Pasta + origem.Substring(MontarJogo.PastaArte.Length).Replace(".png", "_relevo.png");
            pares.Add(new KeyValuePair<string, string>(origem, destino));
        }

        int gerados = 0;
        try
        {
            for (int i = 0; i < pares.Count; i++)
            {
                EditorUtility.DisplayProgressBar("Eco da Noite", "Gerando relevo: " + Path.GetFileName(pares[i].Key), (float)i / pares.Count);
                if (Gerar(pares[i].Key, pares[i].Value, raioBorda, alturaDetalhe)) gerados++;
            }
        }
        finally { EditorUtility.ClearProgressBar(); }

        foreach (var par in pares) Ligar(par.Key, par.Value);
        return gerados;
    }

    // Cria o mapa de relevo se ele não existe ou se a imagem original é mais nova
    static bool Gerar(string origem, string destino, float raioBorda, float alturaDetalhe)
    {
        if (File.Exists(destino) && File.GetLastWriteTimeUtc(destino) >= File.GetLastWriteTimeUtc(origem)) return false;

        var tex = new Texture2D(2, 2);
        if (!tex.LoadImage(File.ReadAllBytes(origem))) { Object.DestroyImmediate(tex); return false; }
        int w = tex.width, h = tex.height;
        Color32[] px = tex.GetPixels32(); // linha 0 = embaixo
        Object.DestroyImmediate(tex);

        Color32[] normais = Calcular(px, w, h, raioBorda, alturaDetalhe);
        var saida = new Texture2D(w, h, TextureFormat.RGBA32, false);
        saida.SetPixels32(normais);
        saida.Apply();
        Directory.CreateDirectory(Path.GetDirectoryName(destino));
        File.WriteAllBytes(destino, saida.EncodeToPNG());
        Object.DestroyImmediate(saida);
        AssetDatabase.ImportAsset(destino, ImportAssetOptions.ForceUpdate);
        return true;
    }

    public static Color32[] Calcular(Color32[] px, int w, int h, float raioBorda, float alturaDetalhe)
    {
        int n = w * h;
        var alfa = new float[n];
        var lum = new float[n];
        for (int i = 0; i < n; i++)
        {
            alfa[i] = px[i].a / 255f;
            lum[i] = (0.3f * px[i].r + 0.59f * px[i].g + 0.11f * px[i].b) / 255f;
        }

        // Distância até a borda (aproximada, em pixels): base do arredondamento
        var dist = new float[n];
        const float Inf = 1e9f;
        for (int i = 0; i < n; i++) dist[i] = alfa[i] > 0.5f ? Inf : 0f;
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                if (dist[i] == 0f) continue;
                float d = dist[i];
                if (x > 0) d = Mathf.Min(d, dist[i - 1] + 1f);
                if (y > 0) d = Mathf.Min(d, dist[i - w] + 1f);
                if (x > 0 && y > 0) d = Mathf.Min(d, dist[i - w - 1] + 1.414f);
                if (x < w - 1 && y > 0) d = Mathf.Min(d, dist[i - w + 1] + 1.414f);
                dist[i] = d;
            }
        for (int y = h - 1; y >= 0; y--)
            for (int x = w - 1; x >= 0; x--)
            {
                int i = y * w + x;
                if (dist[i] == 0f) continue;
                float d = dist[i];
                if (x < w - 1) d = Mathf.Min(d, dist[i + 1] + 1f);
                if (y < h - 1) d = Mathf.Min(d, dist[i + w] + 1f);
                if (x < w - 1 && y < h - 1) d = Mathf.Min(d, dist[i + w + 1] + 1.414f);
                if (x > 0 && y < h - 1) d = Mathf.Min(d, dist[i + w - 1] + 1.414f);
                dist[i] = d;
            }

        // Altura = borda arredondada + detalhe da arte (luminosidade suavizada)
        var altura = new float[n];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                float borda = 0f;
                if (raioBorda > 0f)
                {
                    float t = Mathf.Clamp01(dist[i] / raioBorda);
                    borda = Mathf.Sqrt(1f - (1f - t) * (1f - t)) * raioBorda;
                }
                float soma = 0f; int cont = 0;
                for (int dy = -1; dy <= 1; dy++)
                    for (int dx = -1; dx <= 1; dx++)
                    {
                        int xx = Mathf.Clamp(x + dx, 0, w - 1), yy = Mathf.Clamp(y + dy, 0, h - 1);
                        soma += lum[yy * w + xx]; cont++;
                    }
                altura[i] = borda + soma / cont * alturaDetalhe;
            }

        // Inclinação (Sobel) -> normal
        var saida = new Color32[n];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int i = y * w + x;
                if (alfa[i] < 0.05f) { saida[i] = new Color32(128, 128, 255, 255); continue; }
                float gx = (A(altura, w, h, x + 1, y - 1) + 2f * A(altura, w, h, x + 1, y) + A(altura, w, h, x + 1, y + 1)
                          - A(altura, w, h, x - 1, y - 1) - 2f * A(altura, w, h, x - 1, y) - A(altura, w, h, x - 1, y + 1)) / 8f;
                float gy = (A(altura, w, h, x - 1, y + 1) + 2f * A(altura, w, h, x, y + 1) + A(altura, w, h, x + 1, y + 1)
                          - A(altura, w, h, x - 1, y - 1) - 2f * A(altura, w, h, x, y - 1) - A(altura, w, h, x + 1, y - 1)) / 8f;
                var normal = new Vector3(-gx * Inclinacao, -gy * Inclinacao, 1f).normalized;
                saida[i] = new Color32(Byte(normal.x), Byte(normal.y), Byte(normal.z), 255);
            }
        return saida;
    }

    static float A(float[] v, int w, int h, int x, int y) => v[Mathf.Clamp(y, 0, h - 1) * w + Mathf.Clamp(x, 0, w - 1)];
    static byte Byte(float c) => (byte)Mathf.Clamp(Mathf.RoundToInt((c * 0.5f + 0.5f) * 255f), 0, 255);

    // Configura o mapa como "Normal map" e liga à imagem original
    static void Ligar(string origem, string destino)
    {
        var impRelevo = AssetImporter.GetAtPath(destino) as TextureImporter;
        var impOrigem = AssetImporter.GetAtPath(origem) as TextureImporter;
        if (impRelevo == null || impOrigem == null) return;

        if (impRelevo.textureType != TextureImporterType.NormalMap || impRelevo.mipmapEnabled ||
            impRelevo.textureCompression != TextureImporterCompression.Uncompressed || impRelevo.maxTextureSize < 4096)
        {
            impRelevo.textureType = TextureImporterType.NormalMap;
            impRelevo.convertToNormalmap = false;
            impRelevo.mipmapEnabled = false;
            impRelevo.wrapMode = TextureWrapMode.Clamp;
            impRelevo.filterMode = impOrigem.filterMode;
            impRelevo.textureCompression = TextureImporterCompression.Uncompressed;
            impRelevo.maxTextureSize = 4096;
            impRelevo.SaveAndReimport();
        }

        var relevo = AssetDatabase.LoadAssetAtPath<Texture2D>(destino);
        if (relevo == null) return;
        SecondarySpriteTexture[] atuais = impOrigem.secondarySpriteTextures;
        if (atuais != null && atuais.Length == 1 && atuais[0].name == "_NormalMap" && atuais[0].texture == relevo) return;
        impOrigem.secondarySpriteTextures = new[] { new SecondarySpriteTexture { name = "_NormalMap", texture = relevo } };
        impOrigem.SaveAndReimport();
    }
}
