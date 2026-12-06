using UnityEditor;
using UnityEngine;

// Aplica sozinho a regra de importação de Assets/Art (Characters, Tiles e Props)
// toda vez que uma imagem é adicionada ou trocada. Assim, uma imagem nova já entra
// no tamanho certo do mapa, sem precisar rodar o montador de novo.
// A regra (pixels por metro, filtro e pivô) fica em MontarJogo.RegraDaPasta.
class ImportarArte : AssetPostprocessor
{
    void OnPreprocessTexture()
    {
        if (!assetPath.StartsWith(MontarJogo.PastaArte + "/")) return;

        MontarJogo.RegraDaPasta(assetPath, out bool personalizar, out float ppm,
                                out FilterMode filtro, out SpriteAlignment pivo);
        if (!personalizar) return;

        var imp = (TextureImporter)assetImporter;
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.filterMode = filtro;
        imp.spritePixelsPerUnit = ppm;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        if (assetPath.StartsWith(MontarJogo.PastaArte + "/Gerado/")) imp.maxTextureSize = 4096; // chão do mapa (2560 px)

        var cfg = new TextureImporterSettings();
        imp.ReadTextureSettings(cfg);
        cfg.spriteAlignment = (int)pivo;
        // Imagens cortadas em fatias (ex.: Props/caminhonete_fatias): a malha é o retângulo inteiro,
        // senão o Unity recorta cada fatia pelo contorno e podem aparecer frestas entre uma e outra
        if (assetPath.Contains("_fatias/")) cfg.spriteMeshType = SpriteMeshType.FullRect;
        imp.SetTextureSettings(cfg);
    }
}
