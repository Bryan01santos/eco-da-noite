using System.IO;
using UnityEditor;
using UnityEngine;

// Pinta o chão e as paredes de um interior (pousada, casa do gerador...) a partir do mapa
// em texto (Assets/Data/Mapas/<id>.txt). Gera Assets/Art/Gerado/interior_<id>.png, 128 px por metro
// (o dobro do chão de fora: os interiores são vistos de perto e merecem mais detalhe).
//
// As texturas ficam em Assets/Art/Interiores/Texturas e podem ser trocadas pela arte do grupo
// (mesmo nome, imagem quadrada que repete sem emenda):
//   madeira.png, ceramica.png, cimento.png  -> pisos (cada repetição cobre 2 x 2 metros)
//   parede_topo.png                         -> topo da parede visto de cima (1 x 1 metro)
//   parede_face.png                         -> frente da parede, que aparece abaixo dela (128 x 96 px = 1 x 0,75 m)
//   parede_face_rustica.png                 -> frente da parede onde o piso é cimento (tábuas, casa do gerador, depósito)
//   janela.png, quadro.png                  -> desenhados POR CIMA da frente da parede (PNG com transparência,
//                                              128 x 96 px) nas paredes marcadas com J (janela) e K (quadro)
// O chão escurece perto das paredes (sombra de canto). Só pinta de novo quando algo muda.
static class GerarInterior
{
    public const int PixelsPorMetro = 128;
    const string PastaTexturas = MontarJogo.PastaArte + "/Interiores/Texturas/";
    const float MetrosPorTextura = 2f;
    const int AlturaFace = 96; // pixels da frente da parede (0,75 m)
    const string Versao = "2";
    // Escala dos detalhes desenhados em pixels (contornos, capacho), que foram pensados para 64 px por metro
    const int Escala = PixelsPorMetro / 64;
    static readonly string[] Texturas =
        { "madeira", "ceramica", "cimento", "parede_topo", "parede_face", "parede_face_rustica", "janela", "quadro" };

    static string[] mapa;
    static int W, H;

    public static string Caminho(string id) => MontarJogo.PastaArte + "/Gerado/interior_" + id + ".png";

    public static Sprite Gerar(string id, string[] mapaTexto)
    {
        string caminho = Caminho(id);
        string arquivoChave = "Library/EcoDaNoite_interior_" + id + ".txt";
        string chave = Versao + "|" + string.Join("|", mapaTexto);
        foreach (string t in Texturas)
            chave += "|" + Assinatura(PastaTexturas + t + ".png");

        bool igual = File.Exists(caminho) && File.Exists(arquivoChave) && File.ReadAllText(arquivoChave) == chave;
        if (!igual)
        {
            Pintar(caminho, mapaTexto);
            File.WriteAllText(arquivoChave, chave);
            AssetDatabase.ImportAsset(caminho, ImportAssetOptions.ForceUpdate);
        }

        var imp = AssetImporter.GetAtPath(caminho) as TextureImporter;
        if (imp != null && (imp.textureType != TextureImporterType.Sprite ||
                            !Mathf.Approximately(imp.spritePixelsPerUnit, PixelsPorMetro)))
        {
            imp.maxTextureSize = 4096;
            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.spritePixelsPerUnit = PixelsPorMetro;
            imp.mipmapEnabled = false;
            imp.filterMode = FilterMode.Bilinear;
            imp.textureCompression = TextureImporterCompression.Uncompressed;
            var cfg = new TextureImporterSettings();
            imp.ReadTextureSettings(cfg);
            cfg.spriteAlignment = (int)SpriteAlignment.BottomLeft;
            imp.SetTextureSettings(cfg);
            imp.SaveAndReimport();
        }
        return AssetDatabase.LoadAssetAtPath<Sprite>(caminho);
    }

    // ------------------------------------------------------------------

    class Textura
    {
        public Color32[] px; public int w, h;
        public Color32 Em(int x, int y) => px[(((y % h) + h) % h) * w + (((x % w) + w) % w)];
    }

    static Textura Carregar(string nome, Color32 seFaltar)
    {
        var t = new Textura();
        string caminho = PastaTexturas + nome + ".png";
        var tex = new Texture2D(2, 2);
        if (File.Exists(caminho) && tex.LoadImage(File.ReadAllBytes(caminho)))
        {
            t.px = tex.GetPixels32(); t.w = tex.width; t.h = tex.height;
        }
        else
        {
            t.px = new[] { seFaltar }; t.w = 1; t.h = 1; // sem a imagem: cor lisa
        }
        Object.DestroyImmediate(tex);
        return t;
    }

    static void Pintar(string caminho, string[] mapaTexto)
    {
        mapa = mapaTexto;
        H = mapa.Length;
        W = 0;
        foreach (string linha in mapa) W = Mathf.Max(W, linha.Length);

        var madeira = Carregar("madeira", new Color32(122, 82, 54, 255));
        var ceramica = Carregar("ceramica", new Color32(201, 195, 180, 255));
        var cimento = Carregar("cimento", new Color32(127, 129, 134, 255));
        var topo = Carregar("parede_topo", new Color32(59, 42, 32, 255));
        var face = Carregar("parede_face", new Color32(184, 171, 144, 255));
        // Sem a frente rústica, o cimento usa a frente normal
        var faceRustica = File.Exists(PastaTexturas + "parede_face_rustica.png")
            ? Carregar("parede_face_rustica", new Color32(92, 74, 58, 255)) : face;
        // Janela e quadro: sem a imagem, nada é desenhado por cima (pixel transparente)
        var janela = Carregar("janela", new Color32(0, 0, 0, 0));
        var quadro = Carregar("quadro", new Color32(0, 0, 0, 0));
        // Texturas maiores que o padrão (ex.: arte do grupo em 512 px) são reduzidas na hora de amostrar
        float fatorTopo = topo.w / (float)PixelsPorMetro;
        int contorno = 3 * Escala; // largura do contorno escuro no alto das paredes

        int PW = W * PixelsPorMetro, PH = H * PixelsPorMetro;
        var pixels = new Color32[PW * PH];
        for (int py = 0; py < PH; py++)
        {
            int cy = py / PixelsPorMetro, ly = py % PixelsPorMetro;       // ly: de baixo para cima na célula
            int linha = H - 1 - cy;                                        // linha do texto (0 = topo)
            int lTopo = PixelsPorMetro - 1 - ly;                           // de cima para baixo na célula
            for (int px = 0; px < PW; px++)
            {
                int cx = px / PixelsPorMetro, lx = px % PixelsPorMetro;
                char c = Cel(cx, linha);
                Color cor;

                if (EhParede(c))
                {
                    cor = topo.Em(Mathf.FloorToInt(px * fatorTopo), Mathf.FloorToInt(py * fatorTopo));
                    // contorno escuro onde a parede encontra o chão
                    bool borda = (!EhParede(Cel(cx - 1, linha)) && lx < contorno) ||
                                 (!EhParede(Cel(cx + 1, linha)) && lx > PixelsPorMetro - 1 - contorno) ||
                                 (!EhParede(Cel(cx, linha - 1)) && lTopo < contorno) ||
                                 (!EhParede(Cel(cx, linha + 1)) && ly < contorno);
                    if (borda) cor *= 0.55f;
                }
                else if (EhParede(Cel(cx, linha - 1)) && lTopo < AlturaFace)
                {
                    // frente da parede de cima, "pendurada" no alto desta célula
                    Textura f = Material(cx, linha) == ';' ? faceRustica : face;
                    float fatorFace = f.w / (float)PixelsPorMetro;
                    cor = f.Em(Mathf.FloorToInt(px * fatorFace), f.h - 1 - lTopo * f.h / AlturaFace);

                    // janela (J) ou quadro (K) na parede de cima: desenha por cima, respeitando a transparência
                    char acima = Cel(cx, linha - 1);
                    Textura extra = acima == 'J' ? janela : acima == 'K' ? quadro : null;
                    if (extra != null)
                    {
                        Color e = extra.Em(lx * extra.w / PixelsPorMetro, extra.h - 1 - lTopo * extra.h / AlturaFace);
                        cor = Color.Lerp(cor, e, e.a);
                    }

                    if (lx < 2 * Escala && EhParede(Cel(cx - 1, linha))) cor *= 0.6f;
                    if (lx > PixelsPorMetro - 1 - 2 * Escala && EhParede(Cel(cx + 1, linha))) cor *= 0.6f;
                }
                else
                {
                    char m = Material(cx, linha);
                    Textura piso = m == ',' ? ceramica : m == ';' ? cimento : madeira;
                    float fator = piso.w / (MetrosPorTextura * PixelsPorMetro);
                    cor = piso.Em(Mathf.FloorToInt(px * fator), Mathf.FloorToInt(py * fator));

                    // sombra de canto: mais escuro perto das paredes
                    float d = 9f;
                    if (EhParede(Cel(cx - 1, linha))) d = Mathf.Min(d, lx / (float)PixelsPorMetro);
                    if (EhParede(Cel(cx + 1, linha))) d = Mathf.Min(d, (PixelsPorMetro - 1 - lx) / (float)PixelsPorMetro);
                    if (EhParede(Cel(cx, linha + 1))) d = Mathf.Min(d, ly / (float)PixelsPorMetro);
                    if (EhParede(Cel(cx, linha - 1))) d = Mathf.Min(d, (lTopo - AlturaFace) / (float)PixelsPorMetro);
                    cor *= 1f - 0.45f * Mathf.Exp(-d / 0.16f);

                    if (c == '_') cor = Capacho(cor, lx, ly); // tapete na porta de saída
                }
                cor.a = 1f;
                pixels[py * PW + px] = cor;
            }
        }

        var tex = new Texture2D(PW, PH, TextureFormat.RGBA32, false);
        tex.SetPixels32(pixels);
        tex.Apply();
        Directory.CreateDirectory(Path.GetDirectoryName(caminho));
        File.WriteAllBytes(caminho, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
    }

    // Capacho de fibra na porta de saída: listras, borda mais escura e uma sombrinha embaixo
    static Color Capacho(Color chao, int lx, int ly)
    {
        int e = Escala;
        int esq = 8 * e, dir = PixelsPorMetro - 9 * e, baixo = 10 * e, cima = PixelsPorMetro - 18 * e;
        if (lx >= esq && lx <= dir && ly >= baixo - 2 * e && ly < baixo) return chao * 0.7f; // sombra do capacho
        if (lx < esq || lx > dir || ly < baixo || ly > cima) return chao;
        bool listra = (ly / (4 * e)) % 2 == 0;
        Color c = listra ? new Color(0.29f, 0.23f, 0.17f) : new Color(0.36f, 0.29f, 0.21f);
        bool beira = lx < esq + 2 * e || lx > dir - 2 * e || ly < baixo + 2 * e || ly > cima - 2 * e;
        if (beira) c *= 0.75f;
        c *= 0.94f + 0.12f * Mathf.PerlinNoise(lx * 0.35f, ly * 0.35f); // fibra
        return c;
    }

    static char Cel(int cx, int linha)
    {
        if (linha < 0 || linha >= H || cx < 0 || cx >= mapa[linha].Length) return '#';
        return mapa[linha][cx];
    }

    // Parede: # comum, J com janela, K com quadro (as três bloqueiam e fazem sombra do mesmo jeito)
    public static bool EhParede(char c) => c == '#' || c == 'J' || c == 'K';

    // Qual piso fica embaixo de um móvel, luminária ou porta: o piso vizinho mais próximo
    static char Material(int cx, int linha)
    {
        char c = Cel(cx, linha);
        if (c == '.' || c == ',' || c == ';') return c;
        if (c == 'D' || c == 'Y' || c == '_') return '.';
        int[,] vizinhos = { { -1, 0 }, { 1, 0 }, { 0, -1 }, { 0, 1 }, { -1, -1 }, { 1, -1 }, { -1, 1 }, { 1, 1 } };
        for (int raio = 1; raio <= 3; raio++)
            for (int i = 0; i < vizinhos.GetLength(0); i++)
            {
                char v = Cel(cx + vizinhos[i, 0] * raio, linha + vizinhos[i, 1] * raio);
                if (v == '.' || v == ',' || v == ';') return v;
            }
        return '.';
    }

    static string Assinatura(string caminho)
    {
        if (!File.Exists(caminho)) return "sem";
        var info = new FileInfo(caminho);
        return info.Length + ":" + info.LastWriteTimeUtc.Ticks;
    }
}
