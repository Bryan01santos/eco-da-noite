using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.Events;
using UnityEngine.InputSystem.UI;
using UnityEngine.Rendering.Universal;
using UnityEngine.SceneManagement;
using UnityEngine.Tilemaps;
using UnityEngine.UI;

// Script de EDITOR (só roda dentro do Unity, não vai para o jogo final).
// Cria o menu "Eco da Noite" na barra de cima do Unity:
//   1. Montar o jogo        -> personagens, história, mapa (tilemap), luzes, criatura e as 3 cenas
//   2. Atualizar retratos   -> liga as imagens da pasta Art/Portraits aos personagens, pelo nome
//   3. Aplicar ilustrações, sons e cenas -> coloca ilustrações (Art/Backgrounds), sons (Resources/Audio)
//      e cenas no mapa (tabela CENAS) nos nós da história
//   4. Mostrar pasta da história
// A parte visual (chão em alta definição, sombras, pós-processamento, partículas) fica em
// MontarVisual.cs e GerarChao.cs.
//
// Os MAPAS ficam em texto em Assets/Data/Mapas (exterior.txt, pousada_terreo.txt, casa_gerador.txt).
// Edite o .txt e rode "1. Montar o jogo" de novo. Se o arquivo não existir, ele é criado com o mapa padrão.
//
// O montador está dividido em partes (todas são a mesma classe "MontarJogo"):
//   MontarJogo.cs            menus, recursos e utilitários (este arquivo)
//   MontarJogo.Historia.cs   personagens e história
//   MontarJogo.Exterior.cs   a cena Game e a área externa
//   MontarJogo.Interiores.cs pousada e casa do gerador por dentro, portas e áreas
//   MontarJogo.AtoGerador.cs itens, Seu Valdir e o conserto do gerador
//   MontarJogo.Grupo.cs      Lena, Bia e Rafa jogáveis: divisão do grupo, ajuda entre amigos, mortes, final
//   MontarJogo.Interface.cs  HUD e caixa de diálogo
//   MontarJogo.Cenas.cs      cenas MainMenu e Ending
public static partial class MontarJogo
{
    // ------------------------------------------------------------------
    // MAPA (40 x 30). Cada letra é um quadrado de 1 metro (16 pixels):
    //   .  neve        =  trilha         ~  lago congelado (dá para andar, mas o gelo range e faz barulho)
    //   #  rochedo     T  pinheiro       A  araucária        r  pedra
    // A primeira linha do texto é o TOPO do mapa.
    // Pousada, gerador, fogueira, postes e personagens são posicionados em CriarCenaJogo.
    // Este é o mapa PADRÃO: o que vale é o arquivo Assets/Data/Mapas/exterior.txt.
    // ------------------------------------------------------------------
    static string[] MAPA;
    static readonly string[] MAPA_PADRAO =
    {
        "TTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTT",
        "T.T.T.T.T.T.T.T.T.T.T.T.T.T.T.T.T.T.T.TT",
        "TT.######.........==........T..........T",
        "T..##..T#.........==................A.TT",
        "TT................==...................T",
        "T...r.............==....A.............TT",
        "TT........A.......==...................T",
        "T.................==..............r...TT",
        "TT................=============........T",
        "T.....A...........=============.......TT",
        "TT................==...................T",
        "T.................==.......r..........TT",
        "TT................==...................T",
        "T.................==.............T....TT",
        "TT...A............==...A...............T",
        "T.................==..................TT",
        "TT................==.........T.........T",
        "T............=======..............A...TT",
        "TT................==.....T.............T",
        "T.................==..................TT",
        "TT.........r......=======............T.T",
        "T.................==..................TT",
        "TT..~~~~.......T..==...........A.......T",
        "T..~~~~~~.........==..................TT",
        "TT.~~~~~~.................A............T",
        "T..~~~~~~...T.........r............A..TT",
        "TT..~~~~...............................T",
        "T.....................................TT",
        "TT.T.T.T.T.T.T.T.T.T.T.T.T.T.T.T.T.T.T.T",
        "TTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTTT",
    };

    internal const string PastaArte = "Assets/Art";
    const string PastaMapas = "Assets/Data/Mapas";
    const string PastaDados = "Assets/Data";
    const string PastaCenas = "Assets/Scenes";
    const string PastaHistoria = PastaDados + "/Story/Capitulo1";
    const string PastaPersonagens = PastaDados + "/Characters";
    const string PastaTiles = PastaDados + "/Tiles";

    // Paleta da bíblia visual
    static readonly Color Noite = Hex("#0C1322");
    static readonly Color Painel = new Color(0.03f, 0.05f, 0.10f, 0.9f);
    static readonly Color Ambar = Hex("#E3A24A");
    static readonly Color Geada = Hex("#9FB0C4");
    static readonly Color Neve = Hex("#E6EDF5");
    static readonly Color Nevoa = Hex("#6D7F97");

    static Font fonteTitulo, fonteTexto, fonteItalico, fontePixel;
    static Sprite spriteBotao, spritePixel;
    static Material materialSprite;

    // Nós da história que as cenas precisam conhecer
    class Historia
    {
        public DialogueNode abertura, pego, gerador, geradorBloqueado, camera, final;

        // Ao criar uma cena nova, o Unity pode tirar da memória os nós que nenhuma cena usa ainda:
        // a variável passa a valer null mesmo com o arquivo no lugar. Garantir() relê esses nós do disco.
        // Chame antes de ligar um nó a um objeto da cena.
        public void Garantir()
        {
            abertura = Reler(abertura, "001_inicio");
            gerador = Reler(gerador, "020_gerador");
            camera = Reler(camera, "024_camera");
            final = Reler(final, "026_final_bia");
            pego = Reler(pego, "035_pego");
        }

        static DialogueNode Reler(DialogueNode no, string arquivo)
        {
            if (no != null) return no;
            DialogueNode relido = Carregar(arquivo);
            if (relido == null) Debug.LogWarning("[Montar o jogo] Nó da história não encontrado: " + PastaHistoria + "/" + arquivo + ".asset");
            return relido;
        }
    }

    // ====================================================================
    // MENUS
    // ====================================================================

    [MenuItem("Eco da Noite/1. Montar o jogo", priority = 1)]
    public static void MontarTudo()
    {
        if (File.Exists(PastaCenas + "/Game.unity") &&
            !EditorUtility.DisplayDialog("Montar o jogo",
                "As cenas MainMenu, Game e Ending serão recriadas do zero. " +
                "Mudanças feitas nelas serão perdidas.\n\n" +
                "Personagens e nós da história NÃO são apagados.",
                "Recriar cenas", "Cancelar"))
            return;

        if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;

        CarregarRecursos();
        MAPA = LerMapa("exterior", MAPA_PADRAO);
        Dictionary<string, CharacterData> elenco = CriarPersonagens();
        Historia historia = CriarHistoria(elenco);
        AplicarIlustracoes();
        AplicarSons();
        AplicarCenas();

        Pasta(PastaCenas);
        CriarCenaMenu();
        CriarCenaJogo(elenco, historia);
        CriarCenaFinal(elenco);

        // Ordem das cenas no build: a primeira é a que abre quando o jogo começa
        EditorBuildSettings.scenes = new[]
        {
            new EditorBuildSettingsScene(PastaCenas + "/MainMenu.unity", true),
            new EditorBuildSettingsScene(PastaCenas + "/Game.unity", true),
            new EditorBuildSettingsScene(PastaCenas + "/Ending.unity", true),
        };

        AssetDatabase.SaveAssets();
        EditorSceneManager.OpenScene(PastaCenas + "/MainMenu.unity");

        EditorUtility.DisplayDialog("Pronto!",
            "Jogo montado.\n\nA cena MainMenu está aberta: aperte Play (▶).\n\n" +
            "Controles: WASD anda, SHIFT corre, mouse mira, F lanterna (Lena) ou flash (Rafa), E interage, " +
            "TAB troca de personagem (depois que o grupo se divide), ESC pausa.", "Jogar");
    }

    [MenuItem("Eco da Noite/2. Atualizar retratos dos personagens", priority = 2)]
    public static void AtualizarRetratos()
    {
        ConfigurarImagens();
        int total = 0;
        foreach (string guid in AssetDatabase.FindAssets("t:CharacterData", new[] { PastaDados }))
        {
            var personagem = AssetDatabase.LoadAssetAtPath<CharacterData>(AssetDatabase.GUIDToAssetPath(guid));
            total += AtribuirRetratos(personagem);
        }
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("Retratos atualizados",
            total + " retrato(s) ligados aos personagens.\n\n" +
            "Regra dos nomes: Assets/Art/Portraits/<id>_<expressao>.png\n" +
            "Ex.: lena_neutro.png, lena_medo.png, lena_determinado.png, lena_triste.png", "OK");
    }

    // ====================================================================
    // RECURSOS (imagens e fontes)
    // ====================================================================

    static void CarregarRecursos()
    {
        ConfigurarImagens();
        Font padrao = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        fonteTitulo = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/IMFellEnglish-Regular.ttf") ?? padrao;
        fonteTexto = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Spectral-Regular.ttf") ?? padrao;
        fonteItalico = AssetDatabase.LoadAssetAtPath<Font>("Assets/Fonts/Spectral-Italic.ttf") ?? fonteTexto;
        // Fonte pixel (Press Start 2P): sem suavização, para as letras ficarem quadradinhas e nítidas
        const string caminhoPixel = "Assets/Fonts/PressStart2P-Regular.ttf";
        if (AssetImporter.GetAtPath(caminhoPixel) is TrueTypeFontImporter importador &&
            importador.fontRenderingMode != FontRenderingMode.HintedRaster)
        {
            importador.fontRenderingMode = FontRenderingMode.HintedRaster;
            importador.SaveAndReimport();
        }
        fontePixel = AssetDatabase.LoadAssetAtPath<Font>(caminhoPixel) ?? fonteTexto;
        spriteBotao = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/UISprite.psd");
        spritePixel = Imagem("UI/ui_pixel");
        // Material que recebe as luzes 2D (Sprite-Lit-Default do URP 2D)
        materialSprite = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Lit-Default.mat");
    }

    // Como cada pasta de Assets/Art deve ser importada:
    //   Tiles:         tiles antigos de pixel art, 16 pixels por metro, sem suavizar (Point)
    //   Props:         objetos do mapa, 100 pixels por metro (pousada de 680 px = 6,8 m de largura)
    //   Chao:          texturas de neve e trilha usadas para pintar o chão (GerarChao.cs)
    //   Characters:    sprites em alta resolução, com o mesmo tamanho dos antigos em pixel art:
    //                  pessoa 175 px de altura = 1,5 m (117 px por metro); Eco 260 px = 2,5 m (104 px por metro)
    //   Gerado:        chão do mapa pintado pelo montador, 48 pixels por metro (GerarChao.cs)
    //   Efeitos:       sombra oval e partícula suave, 128 pixels por metro
    //   Interiores:    móveis (Moveis) a 128 pixels por metro; as texturas (Texturas) são lidas pelo GerarInterior.cs
    //                  e o piso pintado de cada interior (Gerado/interior_*) também fica em 128 pixels por metro
    //   Resto (retratos, ilustrações, UI): padrão do Unity
    // Tudo que fica no mapa tem o "pé" (pivô) embaixo, para ordenar por altura.
    internal static void RegraDaPasta(string caminho, out bool personalizar, out float pixelsPorMetro,
                             out FilterMode filtro, out SpriteAlignment pivo)
    {
        personalizar = true;
        pixelsPorMetro = 16f;
        filtro = FilterMode.Point;
        pivo = SpriteAlignment.BottomCenter;
        if (caminho.StartsWith(PastaArte + "/Tiles/")) { pivo = SpriteAlignment.Center; return; }
        if (caminho.StartsWith(PastaArte + "/Props/")) { pixelsPorMetro = 100f; filtro = FilterMode.Bilinear; return; }
        if (caminho.StartsWith(PastaArte + "/Interiores/Moveis/")) { pixelsPorMetro = 128f; filtro = FilterMode.Bilinear; return; }
        if (caminho.StartsWith(PastaArte + "/Itens/")) { pixelsPorMetro = 128f; filtro = FilterMode.Bilinear; pivo = SpriteAlignment.Center; return; }
        if (caminho.StartsWith(PastaArte + "/Gerado/interior_"))
        {
            pixelsPorMetro = GerarInterior.PixelsPorMetro;
            filtro = FilterMode.Bilinear;
            pivo = SpriteAlignment.BottomLeft;
            return;
        }
        if (caminho.StartsWith(PastaArte + "/Gerado/"))
        {
            pixelsPorMetro = GerarChao.PixelsPorMetro;
            filtro = FilterMode.Bilinear;
            pivo = SpriteAlignment.BottomLeft;
            return;
        }
        if (caminho.StartsWith(PastaArte + "/Efeitos/"))
        {
            pixelsPorMetro = 128f;
            filtro = FilterMode.Bilinear;
            pivo = SpriteAlignment.Center;
            return;
        }
        if (caminho.StartsWith(PastaArte + "/Characters/"))
        {
            pixelsPorMetro = caminho.StartsWith(PastaArte + "/Characters/eco/") ? 104f : 117f;
            filtro = FilterMode.Bilinear;
            return;
        }
        personalizar = false;
        pivo = SpriteAlignment.Center;
    }

    // Toda imagem em Assets/Art vira Sprite, com a regra da pasta onde está.
    static void ConfigurarImagens()
    {
        foreach (string guid in AssetDatabase.FindAssets("t:Texture2D", new[] { PastaArte }))
        {
            string caminho = AssetDatabase.GUIDToAssetPath(guid);
            var imp = AssetImporter.GetAtPath(caminho) as TextureImporter;
            if (imp == null) continue;

            RegraDaPasta(caminho, out bool personalizar, out float ppm, out FilterMode filtro, out SpriteAlignment pivo);

            var cfg = new TextureImporterSettings();
            imp.ReadTextureSettings(cfg);
            bool jaCerto = imp.textureType == TextureImporterType.Sprite &&
                           imp.spriteImportMode == SpriteImportMode.Single &&
                           !imp.mipmapEnabled && cfg.spriteAlignment == (int)pivo &&
                           (!personalizar || (imp.filterMode == filtro &&
                                              Mathf.Approximately(imp.spritePixelsPerUnit, ppm) &&
                                              imp.textureCompression == TextureImporterCompression.Uncompressed));
            if (jaCerto) continue;

            imp.textureType = TextureImporterType.Sprite;
            imp.spriteImportMode = SpriteImportMode.Single;
            imp.mipmapEnabled = false;
            imp.alphaIsTransparency = true;
            imp.maxTextureSize = 4096;
            if (personalizar)
            {
                imp.filterMode = filtro;
                imp.spritePixelsPerUnit = ppm;
                imp.textureCompression = TextureImporterCompression.Uncompressed;
            }
            imp.ReadTextureSettings(cfg);
            cfg.spriteAlignment = (int)pivo;
            imp.SetTextureSettings(cfg);
            imp.SaveAndReimport();
        }
    }

    static Sprite Imagem(string nome) => AssetDatabase.LoadAssetAtPath<Sprite>(PastaArte + "/" + nome + ".png");

    // Os 3 quadros de uma direção: lena_baixo_0, lena_baixo_1, lena_baixo_2
    // Quadros de uma direção: 0 parado, 1 e 2 passos e, se existirem, 3 passagem, 4 e 5 meio-passos
    static Sprite[] Quadros(string id, string direcao)
    {
        var quadros = new List<Sprite>();
        for (int i = 0; i < 6; i++)
        {
            Sprite quadro = Imagem("Characters/" + id + "/" + id + "_" + direcao + "_" + i);
            if (quadro == null && i >= 3) break;
            quadros.Add(quadro);
        }
        return quadros.ToArray();
    }

    // ====================================================================
    // UTILITÁRIOS
    // ====================================================================

    static void Pasta(string caminho)
    {
        if (AssetDatabase.IsValidFolder(caminho)) return;
        string pai = Path.GetDirectoryName(caminho).Replace('\\', '/');
        Pasta(pai);
        AssetDatabase.CreateFolder(pai, Path.GetFileName(caminho));
    }

    // Lê um mapa em texto de Assets/Data/Mapas/<nome>.txt (linhas com // são comentários).
    // Se o arquivo não existe, cria com o mapa padrão.
    static string[] LerMapa(string nome, string[] padrao, string legenda = null)
    {
        string caminho = PastaMapas + "/" + nome + ".txt";
        if (!File.Exists(caminho))
        {
            Pasta(PastaMapas);
            File.WriteAllText(caminho, (legenda ?? "") + string.Join("\n", padrao) + "\n");
            AssetDatabase.ImportAsset(caminho);
        }
        var linhas = new List<string>();
        foreach (string bruta in File.ReadAllLines(caminho))
        {
            string linha = bruta.TrimEnd('\r', ' ', '\t');
            if (linha.Length == 0 || linha.StartsWith("//")) continue;
            linhas.Add(linha);
        }
        if (linhas.Count == 0)
        {
            Debug.LogWarning("Mapa vazio em " + caminho + ": usando o padrão.");
            return padrao;
        }
        return linhas.ToArray();
    }

    static Color Hex(string hex)
    {
        ColorUtility.TryParseHtmlString(hex, out Color cor);
        return cor;
    }
}
