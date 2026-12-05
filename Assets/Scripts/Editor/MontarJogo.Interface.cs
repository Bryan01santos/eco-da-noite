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

// Parte do montador: interface (HUD, caixa de diálogo, vinheta de perigo, menu de pausa, tela Como jogar)
// e peças de UI usadas pelas três cenas.
public static partial class MontarJogo
{
    // ---------- Interface do jogo (HUD) ----------

    static void CriarHud(Transform canvas, GameDirector diretor)
    {
        // Objetivo (canto de cima, à esquerda)
        Posicionar(NovoTexto("RotuloObjetivo", canvas, "OBJETIVO", fonteTexto, 20, Ambar, TextAnchor.UpperLeft),
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -30f), new Vector2(700f, 30f));
        diretor.textoObjetivo = NovoTexto("Objetivo", canvas, "", fonteItalico, 30, Neve, TextAnchor.UpperLeft);
        Posicionar(diretor.textoObjetivo, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -58f), new Vector2(1180f, 44f));

        // Bateria da lanterna (o grupo some quando o personagem controlado não tem lanterna)
        GameObject hudLanterna = NovoUI("HudLanterna", canvas);
        Esticar(hudLanterna);
        diretor.hudLanterna = hudLanterna;
        Posicionar(NovoTexto("RotuloLanterna", hudLanterna.transform, "LANTERNA  (F)", fonteTexto, 20, Ambar, TextAnchor.UpperLeft),
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -116f), new Vector2(400f, 30f));
        Image fundoBarra = NovaImagem("FundoBateria", hudLanterna.transform, new Color(0.1f, 0.13f, 0.2f, 0.85f), spritePixel);
        Posicionar(fundoBarra, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -148f), new Vector2(260f, 14f));
        diretor.barraBateria = NovaBarra("Bateria", fundoBarra.transform, Ambar);
        Esticar(diretor.barraBateria);

        // Filme da câmera do Rafa (no mesmo lugar da lanterna: cada um tem uma das duas)
        var hud = canvas.gameObject.AddComponent<HudPersonagem>();
        GameObject hudCamera = NovoUI("HudCamera", canvas);
        Esticar(hudCamera);
        hud.hudCamera = hudCamera;
        Posicionar(NovoTexto("RotuloCamera", hudCamera.transform, "CÂMERA  (F)", fonteTexto, 20, Ambar, TextAnchor.UpperLeft),
            new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -116f), new Vector2(400f, 30f));
        hud.textoFotos = NovoTexto("Fotos", hudCamera.transform, "Fotos: 6 de 6", fonteTexto, 24, Neve, TextAnchor.UpperLeft);
        Posicionar(hud.textoFotos, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -142f), new Vector2(400f, 34f));

        // Quem está sendo controlado (canto de cima, à direita), ferimento e a dica do TAB
        hud.nome = NovoTexto("PersonagemAtivo", canvas, "LENA", fonteTitulo, 46, Neve, TextAnchor.UpperRight);
        Posicionar(hud.nome, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -22f), new Vector2(600f, 60f));
        hud.nome.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.8f);
        hud.ferido = NovoTexto("Ferido", canvas, "Ferimento: anda mais devagar", fonteItalico, 22, new Color(0.88f, 0.33f, 0.37f), TextAnchor.UpperRight);
        Posicionar(hud.ferido, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -84f), new Vector2(600f, 30f));
        Text dicaTroca = NovoTexto("DicaTroca", canvas, "TAB  —  trocar de personagem", fonteTexto, 20, Geada, TextAnchor.UpperRight);
        Posicionar(dicaTroca, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -116f), new Vector2(600f, 30f));
        hud.dicaTroca = dicaTroca.gameObject;

        // Itens do personagem controlado (abaixo da lanterna): ícone + nome, um por linha
        GameObject hudItens = NovoUI("HudItens", canvas);
        Esticar(hudItens);
        var inventarioUI = hudItens.AddComponent<InventarioUI>();
        Text rotuloItens = NovoTexto("RotuloItens", hudItens.transform, "ITENS", fonteTexto, 20, Ambar, TextAnchor.UpperLeft);
        Posicionar(rotuloItens, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(40f, -182f), new Vector2(400f, 30f));
        inventarioUI.rotulo = rotuloItens.gameObject;
        RectTransform linha = (RectTransform)NovoUI("ModeloItem", hudItens.transform).transform;
        linha.anchorMin = linha.anchorMax = new Vector2(0f, 1f);
        linha.pivot = new Vector2(0f, 1f);
        linha.anchoredPosition = new Vector2(40f, -214f);
        linha.sizeDelta = new Vector2(520f, 40f);
        Image icone = NovaImagem("Icone", linha, Color.white);
        icone.preserveAspect = true;
        Posicionar(icone, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(0f, 0f), new Vector2(40f, 40f));
        Text nomeItem = NovoTexto("Nome", linha, "Item", fonteTexto, 24, Neve, TextAnchor.MiddleLeft);
        Posicionar(nomeItem, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(52f, 0f), new Vector2(460f, 40f));
        nomeItem.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.8f);
        inventarioUI.modeloLinha = linha;

        // Dica de interação, legenda dos sussurros e controles
        diretor.textoDica = NovoTexto("Dica", canvas, "E  —  Examinar", fonteTexto, 32, Neve, TextAnchor.MiddleCenter);
        Posicionar(diretor.textoDica, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 140f), new Vector2(900f, 50f));
        diretor.textoDica.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.8f);

        diretor.textoLegenda = NovoTexto("Legenda", canvas, "", fonteItalico, 34, new Color(0.8f, 0.88f, 1f), TextAnchor.MiddleCenter);
        Posicionar(diretor.textoLegenda, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 220f), new Vector2(1400f, 60f));
        diretor.textoLegenda.gameObject.AddComponent<Outline>().effectColor = new Color(0f, 0f, 0f, 0.8f);

        Text controles = NovoTexto("Controles", canvas,
            "WASD andar   ·   SHIFT correr (faz barulho)   ·   Mouse mira   ·   F lanterna ou flash   ·   E interagir   ·   TAB trocar   ·   ESC pausa",
            fonteTexto, 22, Geada, TextAnchor.LowerLeft);
        Posicionar(controles, Vector2.zero, Vector2.zero, new Vector2(40f, 30f), new Vector2(1840f, 36f));
        diretor.painelControles = controles.gameObject;
    }

    // ---------- Diálogo por cima do mapa ----------

    static void CriarDialogo(Transform canvas)
    {
        var dm = NovoUI("Dialogo", canvas).AddComponent<DialogueManager>();
        dm.fonteFala = fonteTexto;
        dm.fonteNarrador = fonteItalico;

        GameObject painel = NovoUI("PainelDialogo", canvas);
        Esticar(painel);
        dm.painelDialogo = painel.AddComponent<CanvasGroup>();
        Esticar(NovaImagem("Escurecer", painel.transform, new Color(0.01f, 0.02f, 0.05f, 0.45f)));
        dm.ilustracao = NovaImagem("Ilustracao", painel.transform, new Color(1f, 1f, 1f, 0f));
        Esticar(dm.ilustracao);

        dm.retrato = NovaImagem("Retrato", painel.transform, Color.white);
        dm.retrato.preserveAspect = true;
        Posicionar(dm.retrato, Vector2.zero, Vector2.zero, new Vector2(70f, 240f), new Vector2(500f, 500f));

        Image caixa = NovaImagem("CaixaDialogo", painel.transform, Painel);
        var rtCaixa = (RectTransform)caixa.transform;
        rtCaixa.anchorMin = new Vector2(0f, 0f);
        rtCaixa.anchorMax = new Vector2(1f, 0f);
        rtCaixa.pivot = new Vector2(0.5f, 0f);
        rtCaixa.sizeDelta = new Vector2(-120f, 290f);
        rtCaixa.anchoredPosition = new Vector2(0f, 40f);

        Image linha = NovaImagem("Linha", caixa.transform, new Color(Ambar.r, Ambar.g, Ambar.b, 0.8f));
        var rtLinha = (RectTransform)linha.transform;
        rtLinha.anchorMin = new Vector2(0f, 1f);
        rtLinha.anchorMax = new Vector2(1f, 1f);
        rtLinha.pivot = new Vector2(0.5f, 1f);
        rtLinha.sizeDelta = new Vector2(0f, 2f);
        rtLinha.anchoredPosition = Vector2.zero;

        dm.nome = NovoTexto("Nome", caixa.transform, "Nome", fonteTitulo, 46, Ambar, TextAnchor.UpperLeft);
        Posicionar(dm.nome, new Vector2(0f, 1f), new Vector2(0f, 1f), new Vector2(48f, -22f), new Vector2(900f, 60f));

        dm.fala = NovoTexto("Fala", caixa.transform, "", fonteTexto, 36, Neve, TextAnchor.UpperLeft);
        dm.fala.lineSpacing = 1.15f;
        Esticar(dm.fala, 48f, 34f, 48f, 86f);

        Text continuar = NovoTexto("Continuar", caixa.transform, "clique ou espaço  ›", fonteItalico, 24, Geada, TextAnchor.LowerRight);
        Posicionar(continuar, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-36f, 16f), new Vector2(400f, 36f));
        dm.indicadorContinuar = continuar.gameObject;

        // Escolhas
        GameObject escolhas = NovoUI("PainelEscolhas", painel.transform);
        Posicionar(escolhas, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(1040f, 420f));
        var layout = escolhas.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 18f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;
        dm.painelEscolhas = (RectTransform)escolhas.transform;

        dm.modeloBotao = NovoBotao("ModeloBotaoEscolha", escolhas.transform, "Escolha");
        dm.modeloBotao.gameObject.AddComponent<LayoutElement>().preferredHeight = 88f;
        dm.modeloBotao.gameObject.SetActive(false);

        dm.barraTempo = NovaBarra("BarraTempo", painel.transform, Ambar);
        Posicionar(dm.barraTempo, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 390f), new Vector2(1040f, 10f));

        // Ação rápida (QTE)
        Image qte = NovaImagem("PainelAcaoRapida", canvas, new Color(0.22f, 0.03f, 0.06f, 0.92f));
        Posicionar(qte, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 150f), new Vector2(960f, 280f));
        dm.painelAcaoRapida = qte.gameObject;
        dm.textoAcaoRapida = NovoTexto("Texto", qte.transform, "APERTE ESPAÇO!", fonteTitulo, 72, Neve, TextAnchor.MiddleCenter);
        Esticar(dm.textoAcaoRapida, 20f, 110f, 20f, 30f);
        Posicionar(NovoTexto("Dica", qte.transform, "Aperte várias vezes, rápido (ou clique)", fonteItalico, 26, Geada, TextAnchor.MiddleCenter),
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 62f), new Vector2(900f, 40f));
        dm.barraAcaoRapida = NovaBarra("Barra", qte.transform, Ambar);
        Posicionar(dm.barraAcaoRapida, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 30f), new Vector2(820f, 14f));

        // Aviso do efeito mariposa
        Image aviso = NovaImagem("AvisoMariposa", canvas, new Color(0.02f, 0.04f, 0.08f, 0.85f));
        // fica abaixo do nome do personagem controlado e da dica do TAB (HudPersonagem)
        Posicionar(aviso, new Vector2(1f, 1f), new Vector2(1f, 1f), new Vector2(-40f, -158f), new Vector2(660f, 112f));
        var grupo = aviso.gameObject.AddComponent<CanvasGroup>();
        grupo.alpha = 0f;
        grupo.blocksRaycasts = false;
        grupo.interactable = false;
        dm.avisoMariposa = grupo;
        Image icone = NovaImagem("Icone", aviso.transform, Color.white, Imagem("UI/ui_mariposa"));
        icone.preserveAspect = true;
        Posicionar(icone, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(18f, 0f), new Vector2(76f, 76f));
        dm.textoMariposa = NovoTexto("Texto", aviso.transform, "", fonteItalico, 28, Neve, TextAnchor.MiddleLeft);
        Esticar(dm.textoMariposa, 110f, 12f, 22f, 12f);
    }

    // ---------- Vinheta de perigo (bordas vermelhas quando o Eco caça por perto) ----------

    // Fica ATRÁS do resto do HUD (criar antes dele): pinta só as bordas da tela.
    static void CriarVinhetaPerigo(Transform canvas, InimigoEco eco)
    {
        Image vinheta = NovaImagem("VinhetaPerigo", canvas, new Color(1f, 1f, 1f, 0f), Imagem("UI/ui_vinheta_perigo"));
        Esticar(vinheta);
        vinheta.gameObject.AddComponent<VinhetaPerigo>().eco = eco;
    }

    // ---------- Menu de pausa (ESC) ----------

    // Canvas próprio, por cima do HUD e do diálogo (sortingOrder maior), mas abaixo do fade do GameManager.
    static void CriarMenuPausa()
    {
        Transform canvas = CriarCanvas();
        canvas.name = "CanvasPausa";
        canvas.GetComponent<Canvas>().sortingOrder = 50;
        var menu = canvas.gameObject.AddComponent<MenuPausa>();

        GameObject painel = NovoUI("PainelPausa", canvas);
        Esticar(painel);
        Image fundo = painel.AddComponent<Image>();
        fundo.color = new Color(0.01f, 0.02f, 0.05f, 0.82f);
        fundo.raycastTarget = true; // bloqueia cliques no diálogo que está embaixo
        menu.painel = painel;

        Posicionar(NovoTexto("Titulo", painel.transform, "Pausado", fonteTitulo, 120, Neve, TextAnchor.MiddleCenter),
            new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 250f), new Vector2(1000f, 160f));

        string[] rotulos = { "Continuar", "Como jogar", "Menu principal", "Sair do jogo" };
        UnityAction[] acoes = { menu.Continuar, menu.ComoJogar, menu.MenuPrincipal, menu.Sair };
        for (int i = 0; i < rotulos.Length; i++)
        {
            Button botao = NovoBotao("Botao" + rotulos[i].Replace(" ", ""), painel.transform, rotulos[i]);
            Posicionar(botao, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, 90f - i * 106f), new Vector2(480f, 86f));
            UnityEventTools.AddPersistentListener(botao.onClick, acoes[i]);
            if (i == 0) menu.primeiroBotao = botao.gameObject;
        }
        Posicionar(NovoTexto("DicaEsc", painel.transform, "ESC  —  continuar", fonteItalico, 26, Geada, TextAnchor.MiddleCenter),
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 60f), new Vector2(800f, 40f));

        GameObject comoJogar = CriarPainelComoJogar(canvas, out Button voltar);
        UnityEventTools.AddPersistentListener(voltar.onClick, new UnityAction(menu.FecharComoJogar));
        menu.painelComoJogar = comoJogar;
    }

    // ---------- Tela "Como jogar" (menu principal e pausa) ----------

    const string CorTecla = "#E3A24A";
    static string Tecla(string tecla) => "<color=" + CorTecla + ">" + tecla + "</color>";

    static GameObject CriarPainelComoJogar(Transform canvas, out Button voltar)
    {
        GameObject painel = NovoUI("PainelComoJogar", canvas);
        Esticar(painel);
        Image fundo = painel.AddComponent<Image>();
        fundo.color = new Color(0.02f, 0.03f, 0.07f, 1f); // opaco: o título do menu não aparece por trás
        fundo.raycastTarget = true;

        Posicionar(NovoTexto("Titulo", painel.transform, "Como jogar", fonteTitulo, 96, Neve, TextAnchor.MiddleCenter),
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -60f), new Vector2(1200f, 130f));
        Posicionar(NovoTexto("Objetivo", painel.transform,
                "Sobreviva até o amanhecer. Siga o OBJETIVO escrito no canto de cima da tela.",
                fonteItalico, 30, Geada, TextAnchor.MiddleCenter),
            new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -190f), new Vector2(1600f, 50f));

        Text controles = NovoTexto("Controles", painel.transform,
            "<b>CONTROLES</b>\n" +
            Tecla("W A S D") + " ou setas  —  andar\n" +
            Tecla("SHIFT") + "  —  correr (mais rápido, mas faz barulho)\n" +
            Tecla("Mouse") + "  —  mirar a lanterna\n" +
            Tecla("F") + "  —  lanterna (Lena) ou flash da câmera (Rafa)\n" +
            Tecla("E") + "  —  examinar, pegar, abrir portas, falar\n" +
            Tecla("TAB") + "  —  trocar de personagem (quando o grupo se divide)\n" +
            Tecla("ESPAÇO") + " ou clique  —  avançar o diálogo\n" +
            Tecla("ESC") + "  —  pausar",
            fonteTexto, 30, Neve, TextAnchor.UpperLeft);
        controles.supportRichText = true;
        controles.lineSpacing = 1.25f;
        Posicionar(controles, new Vector2(0.5f, 0.5f), new Vector2(1f, 0.5f), new Vector2(-40f, 0f), new Vector2(820f, 500f));

        Text dicas = NovoTexto("Dicas", painel.transform,
            "<b>DICAS</b>\n" +
            "A criatura não enxerga: ela " + Tecla("OUVE") + ". Perto dela, ande devagar.\n" +
            "A lanterna é a sua melhor amiga, mas a bateria acaba: procure pilhas.\n" +
            "Dentro de casa ela não entra.\n" +
            "Bordas " + "<color=#E0545E>vermelhas</color>" + " na tela: ela está perto.\n" +
            "Nas ações rápidas, aperte " + Tecla("ESPAÇO") + " várias vezes.\n" +
            "Cada escolha muda quem vê o amanhecer.",
            fonteTexto, 30, Neve, TextAnchor.UpperLeft);
        dicas.supportRichText = true;
        dicas.lineSpacing = 1.25f;
        Posicionar(dicas, new Vector2(0.5f, 0.5f), new Vector2(0f, 0.5f), new Vector2(40f, 0f), new Vector2(820f, 500f));

        voltar = NovoBotao("BotaoVoltar", painel.transform, "Voltar");
        Posicionar(voltar, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 70f), new Vector2(440f, 86f));

        painel.SetActive(false);
        return painel;
    }

    // ====================================================================
    // PEÇAS REAPROVEITADAS PELAS TRÊS CENAS
    // ====================================================================

    // ouvido: põe o AudioListener na câmera. Na cena do jogo ele fica na personagem.
    static Camera CriarCamera(float tamanho, bool ouvido = true)
    {
        var obj = new GameObject("Main Camera");
        obj.tag = "MainCamera";
        var camera = obj.AddComponent<Camera>();
        if (ouvido) obj.AddComponent<AudioListener>();
        camera.orthographic = true;
        camera.orthographicSize = tamanho;
        camera.clearFlags = CameraClearFlags.SolidColor;
        camera.backgroundColor = Noite;
        obj.transform.position = new Vector3(0f, 0f, -10f);
        return camera;
    }

    static Transform CriarCanvas()
    {
        var obj = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        obj.layer = LayerMask.NameToLayer("UI");
        obj.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var escala = obj.GetComponent<CanvasScaler>();
        escala.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escala.referenceResolution = new Vector2(1920f, 1080f);
        escala.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        escala.matchWidthOrHeight = 0.5f;
        return obj.transform;
    }

    static void CriarNeve(Transform canvas)
    {
        var neve = NovoUI("Neve", canvas);
        Esticar(neve);
        neve.AddComponent<NeveUI>().floco = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");
    }

    // Input System novo: o EventSystem precisa do InputSystemUIInputModule
    static void CriarEventSystem(GameObject selecionadoPrimeiro)
    {
        var obj = new GameObject("EventSystem", typeof(EventSystem), typeof(InputSystemUIInputModule));
        obj.GetComponent<EventSystem>().firstSelectedGameObject = selecionadoPrimeiro;
    }

    static GameObject NovoUI(string nome, Transform pai)
    {
        var obj = new GameObject(nome, typeof(RectTransform));
        obj.layer = LayerMask.NameToLayer("UI");
        obj.transform.SetParent(pai, false);
        return obj;
    }

    static Image NovaImagem(string nome, Transform pai, Color cor, Sprite sprite = null)
    {
        var imagem = NovoUI(nome, pai).AddComponent<Image>();
        imagem.sprite = sprite;
        imagem.color = cor;
        imagem.raycastTarget = false;
        return imagem;
    }

    static Image NovaBarra(string nome, Transform pai, Color cor)
    {
        Image barra = NovaImagem(nome, pai, cor, spritePixel);
        barra.type = Image.Type.Filled;
        barra.fillMethod = Image.FillMethod.Horizontal;
        barra.fillOrigin = (int)Image.OriginHorizontal.Left;
        barra.fillAmount = 1f;
        return barra;
    }

    static Text NovoTexto(string nome, Transform pai, string conteudo, Font fonte, int tamanho, Color cor, TextAnchor alinhamento)
    {
        var texto = NovoUI(nome, pai).AddComponent<Text>();
        texto.text = conteudo;
        texto.font = fonte;
        texto.fontSize = tamanho;
        texto.color = cor;
        texto.alignment = alinhamento;
        texto.horizontalOverflow = HorizontalWrapMode.Wrap;
        texto.verticalOverflow = VerticalWrapMode.Overflow;
        texto.raycastTarget = false;
        return texto;
    }

    static Button NovoBotao(string nome, Transform pai, string rotulo)
    {
        Image fundo = NovaImagem(nome, pai, Color.white, spriteBotao);
        fundo.type = Image.Type.Sliced;
        fundo.raycastTarget = true; // o botão precisa receber o clique
        ((RectTransform)fundo.transform).sizeDelta = new Vector2(440f, 86f);

        var botao = fundo.gameObject.AddComponent<Button>();
        botao.targetGraphic = fundo;
        ColorBlock cores = botao.colors;
        cores.normalColor = new Color(0.07f, 0.10f, 0.17f, 0.92f);
        cores.highlightedColor = new Color(0.17f, 0.23f, 0.36f, 1f);
        cores.selectedColor = cores.highlightedColor;
        cores.pressedColor = Ambar;
        cores.disabledColor = new Color(0.2f, 0.2f, 0.2f, 0.5f);
        cores.colorMultiplier = 1f;
        cores.fadeDuration = 0.1f;
        botao.colors = cores;

        Text texto = NovoTexto("Texto", fundo.transform, rotulo, fonteTexto, 32, Neve, TextAnchor.MiddleCenter);
        Esticar(texto, 24f, 6f, 24f, 6f);
        return botao;
    }

    // Faz o objeto ocupar todo o pai, com margens opcionais
    static void Esticar(Component c, float esquerda = 0f, float baixo = 0f, float direita = 0f, float cima = 0f)
    {
        Esticar(c.gameObject, esquerda, baixo, direita, cima);
    }

    static void Esticar(GameObject obj, float esquerda = 0f, float baixo = 0f, float direita = 0f, float cima = 0f)
    {
        var rt = (RectTransform)obj.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(esquerda, baixo);
        rt.offsetMax = new Vector2(-direita, -cima);
    }

    static void Posicionar(Component c, Vector2 ancora, Vector2 pivo, Vector2 posicao, Vector2 tamanho)
    {
        Posicionar(c.gameObject, ancora, pivo, posicao, tamanho);
    }

    static void Posicionar(GameObject obj, Vector2 ancora, Vector2 pivo, Vector2 posicao, Vector2 tamanho)
    {
        var rt = (RectTransform)obj.transform;
        rt.anchorMin = ancora;
        rt.anchorMax = ancora;
        rt.pivot = pivo;
        rt.anchoredPosition = posicao;
        rt.sizeDelta = tamanho;
    }
}
