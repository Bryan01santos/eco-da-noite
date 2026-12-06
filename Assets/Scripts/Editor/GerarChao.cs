using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

// Pinta o chão do mapa em ALTA DEFINIÇÃO a partir do array MAPA (MontarJogo.cs).
// A neve e a trilha usam as texturas do grupo (Assets/Art/Chao/neve.png e trilha.png),
// repetidas a cada 6 metros e misturadas com bordas suaves; o lago congelado e o rochedo
// são pintados por código. Sem as texturas, tudo é pintado por código (neve, pegadas, tufos).
// Gera a imagem Assets/Art/Gerado/chao_mapa.png com 64 pixels por metro.
// A proporção não muda: cada letra do MAPA continua sendo 1 metro, só a definição aumenta.
// Só pinta de novo quando o MAPA (ou este script) muda.
static class GerarChao
{
    public const int PixelsPorMetro = 64;
    const string TexturaNeve = MontarJogo.PastaArte + "/Chao/neve.png";
    const string TexturaTrilha = MontarJogo.PastaArte + "/Chao/trilha.png";
    const string TexturaGelo = MontarJogo.PastaArte + "/Chao/gelo.png"; // opcional: se existir, vira a base do lago
    const float MetrosPorTextura = 6f;     // tamanho de uma repetição da textura no mapa
    const float BrilhoTextura = 1.1f;
    public const string Caminho = MontarJogo.PastaArte + "/Gerado/chao_mapa.png";
    const string Versao = "3";
    const string ArquivoChave = "Library/EcoDaNoite_chao.txt";

    static string[] mapa;
    static int W, H, PW, PH;
    static float[] gT, gI, gR, gF;         // grades: trilha, gelo, rocha, mata
    static float[] cr, cg, cb, mT, mI;     // cor de cada pixel e máscaras da trilha e do gelo
    static Vector3[] texNeve, texTrilha, texGelo; // texturas já reduzidas para o tamanho do mapa
    static int ladoTextura;

    public static Sprite Gerar(string[] mapaTexto) => Gerar(mapaTexto, Caminho, ArquivoChave);

    // Outro mapa ao ar livre (ex.: a trilha das araucárias): pinta em outro arquivo, com a mesma regra
    public static string CaminhoDe(string id) => MontarJogo.PastaArte + "/Gerado/chao_" + id + ".png";
    public static Sprite GerarArea(string id, string[] mapaTexto) =>
        Gerar(mapaTexto, CaminhoDe(id), "Library/EcoDaNoite_chao_" + id + ".txt");

    static Sprite Gerar(string[] mapaTexto, string Caminho, string ArquivoChave)
    {
        string chave = Versao + "|" + string.Join("|", mapaTexto) + "|" + Assinatura(TexturaNeve) + "|" + Assinatura(TexturaTrilha) + "|" + Assinatura(TexturaGelo);
        bool igual = File.Exists(Caminho) && File.Exists(ArquivoChave) && File.ReadAllText(ArquivoChave) == chave;
        if (!igual)
        {
            try
            {
                EditorUtility.DisplayProgressBar("Eco da Noite", "Pintando o chão do mapa em alta definição...", 0.5f);
                Pintar(mapaTexto, Caminho);
                File.WriteAllText(ArquivoChave, chave);
            }
            finally { EditorUtility.ClearProgressBar(); }
            AssetDatabase.ImportAsset(Caminho, ImportAssetOptions.ForceUpdate);
        }

        var imp = AssetImporter.GetAtPath(Caminho) as TextureImporter;
        if (imp != null && (imp.textureType != TextureImporterType.Sprite || imp.maxTextureSize < 4096 ||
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
        return AssetDatabase.LoadAssetAtPath<Sprite>(Caminho);
    }

    // ------------------------------------------------------------------

    static void Pintar(string[] mapaTexto, string Caminho)
    {
        mapa = mapaTexto;
        H = mapa.Length; W = mapa[0].Length;
        PW = W * PixelsPorMetro; PH = H * PixelsPorMetro;
        gT = Grade("="); gI = Grade("~"); gR = Grade("#"); gF = Grade("TA");
        ladoTextura = Mathf.RoundToInt(MetrosPorTextura * PixelsPorMetro);
        texNeve = CarregarTextura(TexturaNeve, ladoTextura);
        texTrilha = CarregarTextura(TexturaTrilha, ladoTextura);
        texGelo = CarregarTextura(TexturaGelo, ladoTextura);
        int n = PW * PH;
        cr = new float[n]; cg = new float[n]; cb = new float[n]; mT = new float[n]; mI = new float[n];

        Parallel.For(0, PH, py => { for (int px = 0; px < PW; px++) PixelBase(px, py); });
        if (texNeve == null || texTrilha == null) Carimbos(); // pegadas e tufos só no chão pintado por código
        JuncosNaMargem();

        var pixels = new Color32[n];
        for (int i = 0; i < n; i++)
            pixels[i] = new Color32(Byte(cr[i]), Byte(cg[i]), Byte(cb[i]), 255);

        var tex = new Texture2D(PW, PH, TextureFormat.RGBA32, false);
        tex.SetPixels32(pixels);
        tex.Apply();
        Directory.CreateDirectory(Path.GetDirectoryName(Caminho));
        File.WriteAllBytes(Caminho, tex.EncodeToPNG());
        Object.DestroyImmediate(tex);
        cr = cg = cb = mT = mI = null;
        texNeve = texTrilha = texGelo = null;
    }

    static void PixelBase(int px, int py)
    {
        float P = PixelsPorMetro;
        float u = (px + 0.5f) / P, v = (py + 0.5f) / P;

        // bordas orgânicas: o contorno da trilha, do lago e das rochas é "entortado" por ruído
        float wx = (Vn(u * 1.3f, v * 1.3f, 5) - 0.5f) * 0.7f;
        float wy = (Vn(u * 1.3f, v * 1.3f, 6) - 0.5f) * 0.7f;
        float en = (Fbm(u * 2.5f, v * 2.5f, 7, 2) - 0.5f) * 0.35f;
        float fT = Campo(gT, u + wx, v + wy) + en;
        // o lago tem um contorno mais recortado (enseadas e pontas)
        float lx = (Vn(u * 0.6f, v * 0.6f, 24) - 0.5f) * 1.3f, ly = (Vn(u * 0.6f + 5f, v * 0.6f, 24) - 0.5f) * 1.3f;
        float fI = Campo(gI, u + wx * 0.8f + lx, v + wy * 0.8f + ly) + en * 0.8f;
        float fR = Campo(gR, u + wx, v + wy) + en * 1.2f;
        float mt = Ss(0.44f, 0.56f, fT), mi = Ss(0.47f, 0.53f, fI), mr = Ss(0.42f, 0.58f, fR);

        // neve: montes suaves, ondulações do vento, granulado e brilhos
        float d = Fbm(u * 0.35f, v * 0.35f, 1, 3);
        float rip = Mathf.Sin((u * 0.9f + v * 2.3f + Fbm(u * 0.5f, v * 0.5f, 2, 2) * 3f) * 2.6f);
        float g = Vn(u * 22f, v * 22f, 3);
        float shade = 0.93f + (d - 0.5f) * 0.18f + rip * 0.008f + (g - 0.5f) * 0.04f;
        Vector3 col;
        if (texNeve != null)
        {
            // textura do grupo + variação grande e suave (para a repetição não aparecer)
            col = Amostra(texNeve, u, v) * (BrilhoTextura * (1f + (d - 0.5f) * 0.16f));
        }
        else
        {
            col = new Vector3(0.86f, 0.90f, 0.97f) * shade;
            col = Vector3.Lerp(col, new Vector3(0.64f, 0.71f, 0.84f), Ss(0.9f, 0.8f, shade) * 0.5f);
            if (H01(px, py, 9) > 0.9965f) col += Vector3.one * 0.10f;
        }
        float fF = Campo(gF, u + wx, v + wy) + en;
        col = Vector3.Lerp(col, new Vector3(0.56f, 0.60f, 0.68f), Ss(0.3f, 0.9f, fF) * 0.25f * (0.6f + 0.4f * Vn(u * 3f, v * 3f, 8)));
        col += Vector3.one * (0.05f * Mathf.Exp(-Sq((fT - 0.36f) / 0.09f)) * (1f - mt));   // neve amontoada na beira da trilha
        col *= 1f - 0.18f * Mathf.Exp(-Sq((fR - 0.36f) / 0.10f)) * (1f - mr);             // sombra em volta das rochas
        col += Vector3.one * (0.07f * Mathf.Exp(-Sq((fI - 0.41f) / 0.05f)) * (1f - mi));  // barranco de neve na margem do lago
        col *= 1f - 0.16f * Mathf.Exp(-Sq((fI - 0.47f) / 0.025f)) * (1f - mi);           // sombra do barranco

        if (mt > 0f)
        {
            Vector3 tri;
            if (texTrilha != null)
                tri = Amostra(texTrilha, u + 2.3f, v + 1.7f) * BrilhoTextura;
            else
            {
                float sl = Fbm(u * 1.4f, v * 1.4f, 4, 3), gr = Vn(u * 30f, v * 30f, 11);
                tri = Vector3.Lerp(new Vector3(0.77f, 0.80f, 0.86f), new Vector3(0.59f, 0.62f, 0.68f), Ss(0.45f, 0.75f, sl))
                      * (0.96f + (gr - 0.5f) * 0.10f);
            }
            tri -= Vector3.one * (0.06f * Mathf.Exp(-Sq((fT - 0.62f) / 0.07f)));
            col = Vector3.Lerp(col, tri, mt);
        }
        if (mi > 0f) col = Vector3.Lerp(col, Gelo(px, py, u, v, fI), mi);
        if (mr > 0f)
        {
            float rn = Fbm(u * 2.2f, v * 2.2f, 15, 4);
            Vector3 roc = new Vector3(0.34f, 0.35f, 0.39f) * (0.75f + rn * 0.6f);
            float k = 1f - Ss(0.01f, 0.03f, Mathf.Abs(Vn(u * 2.5f, v * 2.5f, 16) - 0.5f));
            roc *= 1f - 0.35f * k;
            roc = Vector3.Lerp(roc, new Vector3(0.84f, 0.88f, 0.95f), Ss(0.5f, 0.62f, Fbm(u * 1.2f, v * 1.2f, 17, 3)) * 0.9f);
            roc *= 0.75f + 0.25f * Ss(0.5f, 0.8f, fR);
            col = Vector3.Lerp(col, roc, mr);
        }

        int i = py * PW + px;
        cr[i] = col.x; cg[i] = col.y; cb[i] = col.z;
        mT[i] = mt; mI[i] = mi;
    }

    // ---------- Lago congelado ----------
    // Gelo claro na beira e escuro no meio (profundidade), névoa leitosa dentro do gelo,
    // rachaduras brancas com sombra, bolhas presas, neve soprada pelo vento e reflexo da lua.
    static Vector3 Gelo(int px, int py, float u, float v, float fI)
    {
        float prof = Ss(0.5f, 0.95f, fI);                       // 0 = beira, 1 = meio do lago
        float nv = Fbm(u * 0.8f, v * 0.8f, 18, 3);
        Vector3 raso = new Vector3(0.58f, 0.73f, 0.85f), fundo = new Vector3(0.12f, 0.21f, 0.35f);
        Vector3 gel = Vector3.Lerp(raso, fundo, Mathf.Clamp01(prof * 0.9f + (nv - 0.5f) * 0.4f));
        if (texGelo != null) gel = Vector3.Lerp(gel, Amostra(texGelo, u + 1.1f, v + 3.7f) * BrilhoTextura, 0.7f);

        // gelo leitoso (ar preso) em manchas
        float leite = Ss(0.55f, 0.78f, Fbm(u * 1.6f + 3f, v * 1.6f, 19, 3));
        gel = Vector3.Lerp(gel, new Vector3(0.52f, 0.64f, 0.77f), leite * 0.4f);
        // riscos finos na superfície (patins do vento)
        float risco = Mathf.Abs(Mathf.Sin((u * 4.1f + v * 1.3f + Fbm(u * 0.7f, v * 0.7f, 20, 2) * 6f) * 3.1f));
        gel += Vector3.one * (Ss(0.985f, 1f, risco) * 0.05f);

        // reflexo da lua: faixa diagonal suave e brilhante
        float faixa = Mathf.Sin((u * 0.55f - v * 0.85f) * 1.4f + Fbm(u * 0.4f, v * 0.4f, 21, 2) * 2f);
        gel += new Vector3(0.10f, 0.12f, 0.14f) * (Ss(0.55f, 1f, faixa) * (0.4f + 0.6f * prof));

        // rachaduras (bordas de células): as grandes e uma rede fina em algumas regiões
        // coordenadas tortas: as rachaduras ficam irregulares, não em grade
        float ru = u * 0.7f + (Vn(u * 2.2f, v * 2.2f, 25) - 0.5f) * 0.35f;
        float rv = v * 0.7f + (Vn(u * 2.2f + 4f, v * 2.2f, 25) - 0.5f) * 0.35f;
        float f1, f2, s1, s2;
        Celulas(ru, rv, 30, out f1, out f2);
        Celulas(ru + 0.03f, rv - 0.03f, 30, out s1, out s2);
        float aparece = 0.25f + 0.75f * Ss(0.38f, 0.62f, Fbm(u * 0.45f, v * 0.45f, 26, 2)); // só parte das bordas racha
        float rachaGrande = (1f - Ss(0.008f, 0.03f, f2 - f1)) * aparece;
        float sombraRacha = Mathf.Max(0f, (1f - Ss(0.008f, 0.04f, s2 - s1)) * aparece - rachaGrande);
        float fu = u * 2.4f + 7f + (Vn(u * 5f, v * 5f, 27) - 0.5f) * 0.4f, fv = v * 2.4f + (Vn(u * 5f + 3f, v * 5f, 27) - 0.5f) * 0.4f;
        Celulas(fu, fv, 31, out f1, out f2);
        float rachaFina = (1f - Ss(0.006f, 0.022f, f2 - f1)) * Ss(0.52f, 0.68f, Fbm(u * 0.9f + 9f, v * 0.9f, 22, 2));
        gel *= 1f - 0.35f * sombraRacha;
        gel = Vector3.Lerp(gel, new Vector3(0.80f, 0.91f, 1f), Mathf.Max(rachaGrande * 0.9f, rachaFina * 0.55f) * (0.5f + 0.5f * prof));

        // bolhas presas no gelo (pontinhos claros com borda)
        float cx = Mathf.Floor(u / 0.35f), cy = Mathf.Floor(v / 0.35f);
        int ix = (int)cx, iy = (int)cy;
        if (H01(ix, iy, 40) < 0.3f && prof > 0.25f)
        {
            float bx = (cx + 0.2f + 0.6f * H01(ix, iy, 41)) * 0.35f, by = (cy + 0.2f + 0.6f * H01(ix, iy, 42)) * 0.35f;
            float raio = 0.018f + 0.03f * H01(ix, iy, 43);
            float dist = Mathf.Sqrt(Sq(u - bx) + Sq(v - by));
            float anel = Mathf.Exp(-Sq((dist - raio) / 0.008f));
            float miolo = 1f - Ss(raio * 0.4f, raio, dist);
            gel = Vector3.Lerp(gel, new Vector3(0.85f, 0.93f, 1f), anel * 0.7f + miolo * 0.25f);
        }

        // neve soprada pelo vento: faixas alongadas e acúmulo perto da margem
        float sopro = Fbm(u * 0.5f + v * 0.15f, v * 2.6f - u * 0.8f, 23, 3);
        float neve = Ss(0.56f, 0.72f, sopro) * 0.8f + (1f - Ss(0.5f, 0.66f, fI)) * 0.7f;
        Vector3 corNeve = texNeve != null ? Amostra(texNeve, u, v) * BrilhoTextura : new Vector3(0.86f, 0.90f, 0.96f);
        gel = Vector3.Lerp(gel, corNeve, Mathf.Clamp01(neve));

        // linha de gelo claro bem na beira e sombra logo depois
        gel += Vector3.one * (0.12f * Mathf.Exp(-Sq((fI - 0.51f) / 0.012f)));
        return gel;
    }

    // Ruído de células (Worley): distâncias ao ponto mais próximo (f1) e ao segundo mais próximo (f2)
    static void Celulas(float x, float y, int s, out float f1, out float f2)
    {
        int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
        f1 = 9f; f2 = 9f;
        for (int dy = -1; dy <= 1; dy++)
            for (int dx = -1; dx <= 1; dx++)
            {
                int cx = xi + dx, cy = yi + dy;
                float qx = cx + H01(cx, cy, s), qy = cy + H01(cx, cy, s + 1);
                float d = Mathf.Sqrt(Sq(x - qx) + Sq(y - qy));
                if (d < f1) { f2 = f1; f1 = d; }
                else if (d < f2) f2 = d;
            }
    }

    // Juncos secos saindo da neve na margem do lago
    static void JuncosNaMargem()
    {
        for (int cx = 0; cx < W; cx++)
            for (int cy = 0; cy < H; cy++)
            {
                if (Cel(cx, cy) != '.') continue;
                for (int k = 0; k < 4; k++)
                {
                    int vx = cx + (k == 0 ? 1 : k == 1 ? -1 : 0), vy = cy + (k == 2 ? 1 : k == 3 ? -1 : 0);
                    if (Cel(vx, vy) != '~' || H01(cx, cy, 120 + k) > 0.55f) continue;
                    // touceira um pouco antes da beira, do lado do lago
                    float bx = cx + 0.5f + (vx - cx) * 0.18f + (H01(cx, cy, 130 + k) - 0.5f) * 0.6f;
                    float by = cy + 0.5f + (vy - cy) * 0.18f + (H01(cx, cy, 140 + k) - 0.5f) * 0.6f;
                    Oval(bx + 0.05f, by - 0.02f, 0.18f, 0.06f, new Vector3(0.55f, 0.62f, 0.76f), 0.45f, 0f);
                    int n = 5 + (int)(H01(cx, cy, 150 + k) * 5f);
                    for (int i = 0; i < n; i++)
                    {
                        float a = (H01(cx, cy, 160 + i + k * 10) - 0.5f) * 0.9f;
                        float L = 0.22f + 0.28f * H01(cx, cy, 200 + i + k * 10);
                        float ox = (H01(cx, cy, 240 + i + k * 10) - 0.5f) * 0.22f;
                        Vector3 cor = Vector3.Lerp(new Vector3(0.30f, 0.26f, 0.20f), new Vector3(0.48f, 0.42f, 0.30f), H01(cx, cy, 280 + i + k * 10));
                        Segmento(bx + ox, by, bx + ox + Mathf.Sin(a) * L, by + Mathf.Cos(a) * L, 0.02f, cor, 0.95f);
                        if (H01(cx, cy, 320 + i + k * 10) < 0.3f) // ponta de taboa
                            Oval(bx + ox + Mathf.Sin(a) * L, by + Mathf.Cos(a) * L, 0.022f, 0.05f, new Vector3(0.28f, 0.20f, 0.14f), 1f, 0.1f);
                    }
                }
            }
    }

    // Pegadas na trilha, tufos de mato e pedrinhas na neve
    static void Carimbos()
    {
        for (int cx = 0; cx < W; cx++)
            for (int cy = 0; cy < H; cy++)
            {
                char c = Cel(cx, cy);
                if (c == '=')
                {
                    bool horizontal = (Cel(cx - 1, cy) == '=' || Cel(cx + 1, cy) == '=') &&
                                      !(Cel(cx, cy - 1) == '=' || Cel(cx, cy + 1) == '=');
                    for (int k = 0; k < 2; k++)
                    {
                        if (H01(cx, cy, 35 + k) < 0.25f) continue;
                        float t = (k + 0.5f) / 2f + (H01(cx, cy, 30 + k) - 0.5f) * 0.12f;
                        float lado = ((k + cx + cy) % 2 == 0 ? 0.10f : -0.10f) + (H01(cx, cy, 40 + k) - 0.5f) * 0.10f;
                        float ang = (H01(cx, cy, 45 + k) - 0.5f) * 0.4f;
                        if (horizontal) Pegada(cx + t, cy + 0.5f + lado, 0.14f, 0.06f, ang);
                        else Pegada(cx + 0.5f + lado, cy + t, 0.06f, 0.14f, ang);
                    }
                }
                else if (c == '.')
                {
                    bool perto = false;
                    for (int a = -1; a <= 1; a++)
                        for (int b = -1; b <= 1; b++)
                            if ("=~#".IndexOf(Cel(cx + a, cy + b)) >= 0) perto = true;

                    if (H01(cx, cy, 50) < 0.16f && !perto)
                    {
                        float bx = cx + 0.2f + 0.6f * H01(cx, cy, 51), by = cy + 0.2f + 0.6f * H01(cx, cy, 52);
                        Oval(bx + 0.04f, by - 0.01f, 0.14f, 0.05f, new Vector3(0.62f, 0.69f, 0.82f), 0.45f, 0f);
                        int n = 4 + (int)(H01(cx, cy, 53) * 3f);
                        for (int i = 0; i < n; i++)
                        {
                            float a = (H01(cx, cy, 60 + i) - 0.5f) * 1.3f, L = 0.10f + 0.14f * H01(cx, cy, 70 + i);
                            float ox = (H01(cx, cy, 80 + i) - 0.5f) * 0.10f;
                            Segmento(bx + ox, by, bx + ox + Mathf.Sin(a) * L, by + Mathf.Cos(a) * L, 0.022f, new Vector3(0.40f, 0.34f, 0.25f), 0.95f);
                        }
                    }
                    if (H01(cx, cy, 90) < 0.10f)
                    {
                        int n = 1 + (int)(H01(cx, cy, 91) * 3f);
                        for (int i = 0; i < n; i++)
                        {
                            float r = 0.03f + 0.04f * H01(cx, cy, 92 + i);
                            float x = cx + 0.15f + 0.7f * H01(cx, cy, 100 + i), y = cy + 0.15f + 0.7f * H01(cx, cy, 110 + i);
                            Oval(x + 0.01f, y - 0.015f, r * 1.2f, r * 0.6f, new Vector3(0.60f, 0.67f, 0.80f), 0.5f, 0f);
                            Oval(x, y, r, r * 0.75f, new Vector3(0.34f, 0.35f, 0.39f), 1f, 0.18f);
                        }
                    }
                }
            }
    }

    delegate void PorPixel(int i, float u, float v);

    static void Carimbo(float cx, float cy, float raio, PorPixel f)
    {
        float P = PixelsPorMetro;
        int x0 = Mathf.Max(0, (int)((cx - raio) * P)), x1 = Mathf.Min(PW, (int)((cx + raio) * P) + 1);
        int y0 = Mathf.Max(0, (int)((cy - raio) * P)), y1 = Mathf.Min(PH, (int)((cy + raio) * P) + 1);
        for (int py = y0; py < y1; py++)
            for (int px = x0; px < x1; px++)
                f(py * PW + px, (px + 0.5f) / P, (py + 0.5f) / P);
    }

    static void Pegada(float cx, float cy, float ax, float ay, float ang)
    {
        float ca = Mathf.Cos(ang), sa = Mathf.Sin(ang);
        Carimbo(cx, cy, 0.15f, (i, u, v) =>
        {
            float uu = u - cx, vv = v - cy;
            float a = (uu * ca + vv * sa) / ax, b = (-uu * sa + vv * ca) / ay;
            float r = Mathf.Sqrt(a * a + b * b);
            float m = (1f - Ss(0.65f, 1f, r)) * mT[i];
            float borda = Mathf.Exp(-Sq((r - 1.1f) / 0.18f)) * mT[i];
            float f = 1f - 0.24f * m + 0.05f * borda;
            cr[i] *= f; cg[i] *= f; cb[i] *= f;
        });
    }

    static void Segmento(float x0, float y0, float x1, float y1, float esp, Vector3 cor, float forca)
    {
        float dx = x1 - x0, dy = y1 - y0, L2 = dx * dx + dy * dy;
        float raio = Mathf.Sqrt(L2) / 2f + esp;
        Carimbo((x0 + x1) / 2f, (y0 + y1) / 2f, raio, (i, u, v) =>
        {
            float t = Mathf.Clamp01(((u - x0) * dx + (v - y0) * dy) / L2);
            float ex = u - x0 - t * dx, ey = v - y0 - t * dy;
            float dd = Mathf.Sqrt(ex * ex + ey * ey);
            float m = (1f - Ss(esp * 0.5f, esp, dd)) * forca * (1f - mT[i]) * (1f - mI[i]);
            Misturar(i, cor, m);
        });
    }

    static void Oval(float cx, float cy, float rx, float ry, Vector3 cor, float forca, float realce)
    {
        Carimbo(cx, cy, Mathf.Max(rx, ry) + 0.02f, (i, u, v) =>
        {
            float uu = (u - cx) / rx, vv = (v - cy) / ry;
            float r = Mathf.Sqrt(uu * uu + vv * vv);
            float m = (1f - Ss(0.75f, 1f, r)) * forca * (1f - mT[i]) * (1f - mI[i]);
            Vector3 c = cor;
            if (realce > 0f) c += Vector3.one * (realce * Ss(0f, 0.6f, vv) * (1f - Ss(0.6f, 1f, r)));
            Misturar(i, c, m);
        });
    }

    static void Misturar(int i, Vector3 c, float m)
    {
        cr[i] += (c.x - cr[i]) * m; cg[i] += (c.y - cg[i]) * m; cb[i] += (c.z - cb[i]) * m;
    }

    // ---------- texturas do grupo ----------

    // Lê a imagem e reduz para lado x lado pixels (média de cada bloco)
    static Vector3[] CarregarTextura(string caminho, int lado)
    {
        if (!File.Exists(caminho)) return null;
        var tex = new Texture2D(2, 2);
        if (!tex.LoadImage(File.ReadAllBytes(caminho))) { Object.DestroyImmediate(tex); return null; }
        Color32[] fonte = tex.GetPixels32();
        int sw = tex.width, sh = tex.height;
        Object.DestroyImmediate(tex);

        var dst = new Vector3[lado * lado];
        for (int y = 0; y < lado; y++)
        {
            int y0 = y * sh / lado, y1 = Mathf.Max(y0 + 1, (y + 1) * sh / lado);
            for (int x = 0; x < lado; x++)
            {
                int x0 = x * sw / lado, x1 = Mathf.Max(x0 + 1, (x + 1) * sw / lado);
                float r = 0f, g = 0f, b = 0f; int n = 0;
                for (int yy = y0; yy < y1; yy++)
                    for (int xx = x0; xx < x1; xx++)
                    {
                        Color32 c = fonte[yy * sw + xx];
                        r += c.r; g += c.g; b += c.b; n++;
                    }
                dst[y * lado + x] = new Vector3(r, g, b) / (255f * n);
            }
        }
        return dst;
    }

    // Cor da textura num ponto do mapa (em metros), repetindo sem emenda
    static Vector3 Amostra(Vector3[] tex, float u, float v)
    {
        int L = ladoTextura;
        float x = u / MetrosPorTextura * L - 0.5f, y = v / MetrosPorTextura * L - 0.5f;
        int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
        float fx = x - xi, fy = y - yi;
        int x0 = ((xi % L) + L) % L, y0 = ((yi % L) + L) % L, x1 = (x0 + 1) % L, y1 = (y0 + 1) % L;
        Vector3 a = tex[y0 * L + x0], b = tex[y0 * L + x1], c = tex[y1 * L + x0], d = tex[y1 * L + x1];
        Vector3 ab = a + (b - a) * fx, cd = c + (d - c) * fx;
        return ab + (cd - ab) * fy;
    }

    static string Assinatura(string caminho)
    {
        if (!File.Exists(caminho)) return "sem";
        var info = new FileInfo(caminho);
        return info.Length + ":" + info.LastWriteTimeUtc.Ticks;
    }

    // ---------- ruído (o mesmo em qualquer computador: o mapa sai sempre igual) ----------

    static char Cel(int cx, int cy)
    {
        if (cx < 0 || cy < 0 || cx >= W || cy >= H) return 'T';
        return mapa[H - 1 - cy][cx];
    }

    static float[] Grade(string letras)
    {
        var g = new float[W * H];
        for (int cx = 0; cx < W; cx++)
            for (int cy = 0; cy < H; cy++)
                g[cx * H + cy] = letras.IndexOf(Cel(cx, cy)) >= 0 ? 1f : 0f;
        return g;
    }

    static float Campo(float[] g, float u, float v)
    {
        float x = Mathf.Clamp(u - 0.5f, 0f, W - 1.0001f), y = Mathf.Clamp(v - 0.5f, 0f, H - 1.0001f);
        int xi = (int)x, yi = (int)y;
        float fx = x - xi, fy = y - yi;
        float a = g[xi * H + yi], b = g[(xi + 1) * H + yi], c = g[xi * H + yi + 1], d = g[(xi + 1) * H + yi + 1];
        return (a + (b - a) * fx) * (1f - fy) + (c + (d - c) * fx) * fy;
    }

    static uint Hash(int x, int y, int s)
    {
        unchecked
        {
            uint h = ((uint)x * 0x27d4eb2dU) ^ ((uint)y * 0x165667b1U) ^ ((uint)s * 0x9E3779B9U);
            h ^= h >> 15; h *= 0x2c1b3c6dU;
            h ^= h >> 12; h *= 0x297a2d39U;
            h ^= h >> 15;
            return h;
        }
    }

    static float H01(int x, int y, int s) => (Hash(x, y, s) >> 8) * (1f / 16777216f);

    static float Vn(float x, float y, int s)
    {
        int xi = Mathf.FloorToInt(x), yi = Mathf.FloorToInt(y);
        float fx = x - xi, fy = y - yi;
        float sx = fx * fx * (3f - 2f * fx), sy = fy * fy * (3f - 2f * fy);
        float a = H01(xi, yi, s), b = H01(xi + 1, yi, s), c = H01(xi, yi + 1, s), d = H01(xi + 1, yi + 1, s);
        float ab = a + (b - a) * sx, cd = c + (d - c) * sx;
        return ab + (cd - ab) * sy;
    }

    static float Fbm(float x, float y, int s, int oitavas)
    {
        float total = 0f, amp = 0.5f, freq = 1f, soma = 0f;
        for (int i = 0; i < oitavas; i++)
        {
            total += amp * Vn(x * freq, y * freq, s + i);
            soma += amp; amp *= 0.5f; freq *= 2f;
        }
        return total / soma;
    }

    static float Ss(float a, float b, float x)
    {
        float t = Mathf.Clamp01((x - a) / (b - a));
        return t * t * (3f - 2f * t);
    }

    static float Sq(float x) => x * x;
    static byte Byte(float x) => (byte)Mathf.Clamp(Mathf.RoundToInt(x * 255f), 0, 255);
}
