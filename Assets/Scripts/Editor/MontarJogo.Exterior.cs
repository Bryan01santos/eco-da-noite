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

// Parte do montador: a cena Game e a área externa (mapa em texto, construções, luzes, personagens, o Eco).
public static partial class MontarJogo
{
    // ====================================================================
    // CENA: JOGO (mapa em visão de cima)
    // ====================================================================

    static void CriarCenaJogo(Dictionary<string, CharacterData> elenco, Historia historia)
    {
        historia.Garantir();
        Scene cena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        PrepararVisual();

        // --- Luz global (a "lua"): fraca e azulada ---
        var luzGlobal = NovaLuz("LuzGlobal", null, Vector2.zero, Light2D.LightType.Global, new Color(0.55f, 0.65f, 0.85f), 0.45f, 0f);

        // --- Chão e obstáculos (tilemap) ---
        Transform mundo = new GameObject("Mapa").transform;
        CriarTilemap(mundo);
        CriarLimites(mundo);

        // --- Construções e objetos ---
        Transform objetos = new GameObject("Objetos").transform;
        var luzesEletricas = new List<Light2D>();

        // Pousada: 6,8 m de largura e 10 m de altura (sobrado). A colisão é a base das paredes.
        GameObject pousada = Objeto("Pousada", "Props/pousada", new Vector2(12f, 13f), objetos, new Vector2(5.8f, 2.4f), new Vector2(0f, 1.9f));
        SombraNoChao(pousada, 7f, 1f);
        SombraDaLua(pousada, 0.42f);
        SombraProjetada(pousada, new Vector2(5.8f, 2.4f), new Vector2(0f, 1.9f), false);
        GameObject janelas = Objeto("JanelasAcesas", "Props/pousada_janelas", new Vector2(12f, 13f), pousada.transform);
        janelas.GetComponent<SpriteRenderer>().sortingOrder = pousada.GetComponent<SpriteRenderer>().sortingOrder + 1; // logo por cima da pousada
        // fica dentro da pousada: sem sombra projetada (senão a própria pousada bloquearia a luz)
        Light2D luzJanelas = NovaLuz("LuzJanelas", janelas.transform, new Vector2(12f, 16.9f), Light2D.LightType.Point, new Color(1f, 0.8f, 0.5f), 1.1f, 5.5f);
        SombraDaLuz(luzJanelas, 0f);
        RelevoDaLuz(luzJanelas, 2.5f);

        GameObject casaGerador = Objeto("CasaDoGerador", "Props/casa_gerador", new Vector2(30f, 22f), objetos, new Vector2(3.6f, 2f), new Vector2(0f, 1.2f));
        SombraNoChao(casaGerador, 4.2f, 0.8f);
        SombraDaLua(casaGerador, 0.45f);
        SombraProjetada(casaGerador, new Vector2(3.6f, 2f), new Vector2(0f, 1.2f), false);
        // O gerador fica DENTRO da casinha (MontarJogo.Interiores.cs). Daqui de fora só se ouve o motor.
        SomDoLugar(casaGerador, "gerador_motor", 0.6f, 12f, "gerador_ligado");

        // Portas para os interiores (o destino é ligado em CriarInteriores)
        Porta portaPousada = PortaDeFora("PortaDaPousada", new Vector2(12f, 13.2f), objetos);
        Transform saidaPousada = PontoDeChegada("ChegadaPousada", new Vector2(12f, 12.3f), objetos);
        Porta portaCasaGerador = PortaDeFora("PortaDaCasaDoGerador", new Vector2(30f, 21.9f), objetos);
        Transform saidaCasaGerador = PontoDeChegada("ChegadaCasaDoGerador", new Vector2(30f, 21.1f), objetos);

        foreach (Vector2 p in new[] { new Vector2(15.8f, 12.2f), new Vector2(22f, 8f), new Vector2(26f, 18.6f), new Vector2(8f, 9f) })
        {
            GameObject poste = Objeto("Poste", "Props/poste", p, objetos, new Vector2(0.3f, 0.2f), new Vector2(0f, 0.1f));
            SombraNoChao(poste, 0.5f, 0.2f);
            SombraDaLua(poste, 0.5f);
            Light2D luzPoste = NovaLuz("Luz", poste.transform, p + new Vector2(0f, 2.15f), Light2D.LightType.Point, new Color(1f, 0.8f, 0.5f), 1.3f, 4.5f);
            RelevoDaLuz(luzPoste, 2.5f);
            VolumeDaLuz(luzPoste, 0.05f, false);          // halo de luz no ar
            if (p == new Vector2(22f, 8f)) // o poste da trilha está com defeito: pisca, estala e zumbe
            {
                luzPoste.gameObject.AddComponent<LuzComDefeito>();
                SomDoLugar(poste, "poste_zumbido", 0.35f, 6f, null).exigeLigado = luzPoste; // some no apagão
            }
            luzesEletricas.Add(luzPoste);
        }
        luzesEletricas.Add(janelas.GetComponentInChildren<Light2D>());

        Vector2 posFogueira = new Vector2(18f, 10f);
        GameObject fogueira = Objeto("Fogueira", "Props/fogueira", posFogueira, objetos, new Vector2(1.1f, 0.45f), new Vector2(0f, 0.25f));
        Light2D luzFogo = NovaLuz("LuzDoFogo", fogueira.transform, posFogueira + new Vector2(0f, 0.5f), Light2D.LightType.Point, new Color(1f, 0.6f, 0.3f), 1.7f, 5.5f);
        luzFogo.gameObject.AddComponent<LuzTremulante>();
        RelevoDaLuz(luzFogo, 1.2f);   // luz baixa: realça bem o relevo de quem está em volta
        VolumeDaLuz(luzFogo, 0.08f, false);
        SomDoLugar(fogueira, "amb_fogueira", 0.8f, 9f, null);
        foreach (float x in new[] { 16.2f, 19.8f })
        {
            // com colisão na base do tronco: ninguém atravessa o banco
            GameObject tronco = Objeto("Tronco", "Props/tronco", new Vector2(x, 9.1f), objetos, TamanhoBaseDoTronco, DeslocamentoBaseDoTronco);
            tronco.GetComponent<SpriteRenderer>().flipX = x > posFogueira.x; // os dois bancos espelhados em volta do fogo
            SombraNoChao(tronco, 1.9f, 0.45f);
            SombraDaLua(tronco, 0.45f);
        }
        FaiscasDaFogueira(objetos, posFogueira + new Vector2(0f, 0.7f));
        FumacaDaChamine(objetos, new Vector2(13.46f, 22.9f)); // topo da chaminé da pousada

        // Final: quando alguém volta para a fogueira depois de ligar o gerador (o nó é ligado mais abaixo)
        var zonaFinal = new GameObject("ZonaFinal", typeof(CircleCollider2D), typeof(ZonaGatilho));
        zonaFinal.transform.SetParent(objetos, false);
        zonaFinal.transform.position = posFogueira;
        var circulo = zonaFinal.GetComponent<CircleCollider2D>();
        circulo.isTrigger = true;
        circulo.radius = 2.6f;
        var gatilho = zonaFinal.GetComponent<ZonaGatilho>();
        gatilho.exigeFlag = "gerador_ligado";

        // Pista e itens (a interação da câmera da Luana é ligada depois dos nós do grupo)
        GameObject cameraLuana = Objeto("CameraDaLuana", "Props/camera_luana", new Vector2(20.5f, 27.3f), objetos);
        foreach (Vector2 p in new[] { new Vector2(34f, 25f), new Vector2(6f, 11f) })
        {
            GameObject pilha = Objeto("Pilhas", "Props/pilha", p, objetos);
            var c = pilha.AddComponent<CircleCollider2D>();
            c.isTrigger = true;
            c.radius = 0.5f;
            pilha.AddComponent<ItemPilha>();
        }

        // --- O Caio fica na fogueira (vira jogável no capítulo "O que a Luana viu", quando aceita guiar a Lena) ---
        Transform pessoas = new GameObject("Personagens").transform;

        // --- Interiores: pousada e casa do gerador (com o gerador) ---
        Area[] interiores = CriarInteriores(elenco, historia, luzesEletricas, saidaPousada, portaPousada,
                                            saidaCasaGerador, portaCasaGerador, out GameObject geradorDeDentro);
        CriarCaminhonete(objetos); // onde está a vela de ignição nova (ato do gerador)

        // --- Nós do grupo (divisão, ajuda entre amigos, mortes, chegada na fogueira) ---
        GRUPO = CriarNosDoGrupo(historia);
        gatilho.no = GRUPO.finalEntrada;
        ComEtapas(cameraLuana, GRUPO.pistaCamera, 1.2f, new Vector2(0f, 0.4f));

        // --- Capítulo "O que a Luana viu": quarto da Luana (andar de cima) e trilha das araucárias ---
        LUANA = CriarAtoLuana(historia);
        LigarAndarDeCima();
        Area trilha = CriarTrilha(objetos);
        // Falar com o Caio: pedir para ele guiar até o abrigo + conselhos, confissão e desistir do gerador
        GRUPO.ajuda["caio"] = LUANA.etapasCaio;

        // --- Lena, Bia e Rafa (jogáveis; TAB troca depois que o grupo se divide) ---
        Personagem lena = CriarJogavel("lena", pessoas, new Vector2(18f, 8.4f), Vector2.down);
        lena.tag = "Player";
        var lanternaLena = lena.gameObject.AddComponent<HabilidadeLanterna>();
        // A lanterna sai da altura do joelho: assim ela nunca fica "dentro" da sombra de uma árvore ou parede
        Light2D lanterna = NovaLuz("Lanterna", lena.transform, (Vector2)lena.transform.position + new Vector2(0f, 0.35f),
            Light2D.LightType.Point, new Color(1f, 0.96f, 0.82f), 1.9f, 8f);
        SombraDaLuz(lanterna, 0.85f);
        RelevoDaLuz(lanterna, 2.2f);
        VolumeDaLuz(lanterna, 0.14f, true); // o feixe aparece no ar e as árvores cortam o feixe
        lanterna.pointLightInnerRadius = 0.3f;
        lanterna.pointLightOuterAngle = 75f;
        lanterna.pointLightInnerAngle = 35f;
        lanterna.falloffIntensity = 0.5f;
        lanternaLena.lanterna = lanterna;

        Personagem bia = CriarJogavel("bia", pessoas, new Vector2(18f, 11.6f), Vector2.down);
        bia.GetComponent<Inventario>().Adicionar(ATO.kit); // o kit de primeiros socorros (uso único)

        Personagem rafa = CriarJogavel("rafa", pessoas, new Vector2(19.8f, 10.3f), Vector2.left);
        DarCamera(rafa); // flash: cega o Eco e revela o que só aparece no clarão

        // O Caio: sentado na fogueira; entra na troca (TAB) só depois de aceitar guiar a Lena ("caio_guia")
        Personagem caio = CriarJogavel("caio", pessoas, new Vector2(16.2f, 10.3f), Vector2.right);
        // Ele não tem lanterna nem flash: ilumina o chão com a tela do celular (um halo maior e mais frio)
        Transform celular = caio.transform.Find("LuzPessoal");
        Light2D luzDoCelular = celular != null ? celular.GetComponent<Light2D>() : null;
        if (luzDoCelular != null)
        {
            luzDoCelular.color = new Color(0.78f, 0.86f, 1f);
            luzDoCelular.intensity = 0.6f;
            luzDoCelular.pointLightOuterRadius = 3.4f;
        }

        Personagem[] jogaveis = { lena, bia, rafa, caio };

        // --- O Eco ---
        GameObject ecoObj = FiguraNoMapa("Eco", "eco", pessoas, new Vector2(22f, 26f));
        var corpoEco = ecoObj.AddComponent<Rigidbody2D>();
        corpoEco.bodyType = RigidbodyType2D.Kinematic; // atravessa a mata
        corpoEco.interpolation = RigidbodyInterpolation2D.Interpolate;
        var eco = ecoObj.AddComponent<InimigoEco>();
        eco.animador = ecoObj.GetComponent<AnimadorSprite>();
        eco.spriteRenderer = ecoObj.GetComponent<SpriteRenderer>();
        eco.sombra = ecoObj.transform.Find("SombraNoChao").GetComponent<SpriteRenderer>();
        DeixarPegadas(ecoObj, "pegada_eco", 0.62f, 0.16f, new Color(0.06f, 0.08f, 0.16f, 0.6f), 45f);
        // No flash do Rafa, a criatura sai na foto: vira prova
        var fotoDoEco = ecoObj.AddComponent<Fotografavel>();
        fotoDoEco.deslocamento = new Vector2(0f, 1.2f);
        fotoDoEco.alcance = 6f;
        fotoDoEco.flag = "foto_do_eco";
        fotoDoEco.foto = ATO.fotoEco;
        fotoDoEco.legenda = "Rafa fotografou a criatura. Agora existe uma prova.";
        fotoDoEco.exigeVisivel = eco.spriteRenderer;
        Transform rota = new GameObject("RotaDoEco").transform;
        var pontos = new List<Transform>();
        foreach (Vector2 p in new[] { new Vector2(20f, 25f), new Vector2(27f, 24f), new Vector2(35f, 19f),
                                      new Vector2(33f, 9f), new Vector2(25f, 15f), new Vector2(12f, 22f) })
        {
            var ponto = new GameObject("Ponto " + (pontos.Count + 1)).transform;
            ponto.SetParent(rota, false);
            ponto.position = p;
            pontos.Add(ponto);
        }
        eco.pontosPatrulha = pontos.ToArray();

        // --- Câmera ---
        Camera cam = CriarCamera(5.5f, false);
        cam.transform.position = new Vector3(18f, 8.4f, -10f);
        var segue = cam.gameObject.AddComponent<CameraSegue>(); // segue quem estiver sendo controlado
        segue.limiteMinimo = Vector2.zero;
        segue.limiteMaximo = new Vector2(MAPA[0].Length, MAPA.Length);
        PosProcessamento(cam);
        Neblina(new GameObject("Neblina").transform, MAPA[0].Length, MAPA.Length);
        NeveNoMundo(cam);

        // --- Interface ---
        // (a vinheta vem do pós-processamento e a neve agora cai no mapa, iluminada pelas luzes)
        Transform canvas = CriarCanvas();

        // O "ouvido" do jogo acompanha o personagem controlado
        new GameObject("Ouvido", typeof(AudioListener), typeof(OuvidoDoJogador));

        var diretor = new GameObject("Diretor").AddComponent<GameDirector>();
        diretor.jogadora = lena;
        diretor.eco = eco;
        historia.Garantir();
        diretor.noAbertura = historia.abertura;
        diretor.noPego = historia.pego;
        diretor.noSegundaChance = GRUPO.segundaChance; // 1ª vez que o Eco alcança a Lena: ação rápida para se soltar
        diretor.nosPegoAmigo = new List<GameDirector.NoDoPersonagem>
        {
            new GameDirector.NoDoPersonagem { personagem = Ficha("bia"), no = GRUPO.pego["bia"] },
            new GameDirector.NoDoPersonagem { personagem = Ficha("rafa"), no = GRUPO.pego["rafa"] },
            new GameDirector.NoDoPersonagem { personagem = Ficha("caio"), no = LUANA.pegoCaio }, // ferido, mas a criatura solta
        };
        // A mochila que cai na neve quando a criatura leva a Bia ou o Rafa (o diretor copia este modelo)
        diretor.modeloMochila = CriarModeloDaMochila();

        // Troca de personagem (TAB) e os lugares de cada um em volta da fogueira no final
        var troca = diretor.gameObject.AddComponent<TrocaDePersonagem>();
        troca.jogaveis = jogaveis;
        troca.flagParaJogar = new[] { "", "", "", "caio_guia" };
        troca.eco = eco;
        troca.fogueira = fogueira.transform;
        Transform lugares = new GameObject("LugaresNaFogueira").transform;
        troca.lugaresNaFogueira = new[]
        {
            PontoDeTeste(lugares, "Lena", new Vector2(18f, 8.4f)),
            PontoDeTeste(lugares, "Bia", new Vector2(18f, 11.6f)),
            PontoDeTeste(lugares, "Rafa", new Vector2(19.8f, 10.3f)),
            PontoDeTeste(lugares, "Caio", new Vector2(16.2f, 10.3f)),
        };
        diretor.luzGlobal = luzGlobal;
        diretor.luzesEletricas = luzesEletricas.ToArray();
        diretor.janelasAcesas = new[] { janelas };
        diretor.gerador = casaGerador.transform; // o Eco ouve o motor vindo da casinha
        var exterior = new GameObject("Exterior").AddComponent<Area>();
        exterior.id = "exterior";
        exterior.nome = "Morro da Geada";
        exterior.limiteMinimo = Vector2.zero;
        exterior.limiteMaximo = new Vector2(MAPA[0].Length, MAPA.Length);
        exterior.piso = "neve";
        exterior.pontosDoEco = eco.pontosPatrulha; // quando o Eco volta da trilha, reaparece num destes pontos
        var areas = diretor.gameObject.AddComponent<Areas>();
        areas.areas = new[] { exterior, interiores[0], interiores[1], interiores[2], trilha };
        Transform neve = cam.transform.Find("NeveCaindo");
        areas.neveCaindo = neve != null ? neve.gameObject : null;
        diretor.mapa = (string[])MAPA.Clone();
        CriarAtalhosDeTeste(diretor.gameObject); // F5 a F9, só no Play do editor

        // Sons soltos da noite (vento, galhos, coruja, gelo do lago) e a respiração da Lena
        var ambiente = diretor.gameObject.AddComponent<SonsDoAmbiente>();
        ambiente.jogador = null; // acompanha o personagem controlado
        ambiente.centroDoLago = CentroDoLago();
        foreach (Personagem p in jogaveis) p.gameObject.AddComponent<RespiracaoLena>().eco = eco;
        CriarVinhetaPerigo(canvas, eco); // atrás do HUD: bordas vermelhas quando o Eco caça por perto
        CriarHud(canvas, diretor);

        CriarDialogo(canvas);
        CriarMenuPausa();                // ESC: continuar, como jogar, menu principal, sair

        CriarEventSystem(null);
        EditorSceneManager.SaveScene(cena, PastaCenas + "/Game.unity");
    }

    static void CriarTilemap(Transform pai)
    {
        Pasta(PastaTiles);
        Tile neveA = CriarTile("neve_a"), neveB = CriarTile("neve_b"), neveC = CriarTile("neve_c");
        Tile trilha = CriarTile("trilha"), gelo = CriarTile("gelo"), rocha = CriarTile("rocha");

        var grid = new GameObject("Grid", typeof(Grid));
        grid.transform.SetParent(pai, false);

        // Chão pintado em alta definição (GerarChao.cs). Se falhar, usa os tiles de pixel art.
        Sprite chaoHD = GerarChao.Gerar(MAPA);
        if (chaoHD != null)
        {
            GerarNormais.Atualizar(PastaArte + "/Gerado", 0f, 5f); // relevo da neve, das pegadas e da trilha
            chaoHD = AssetDatabase.LoadAssetAtPath<Sprite>(GerarChao.Caminho);
        }
        Tilemap chao = chaoHD == null ? NovoTilemap("Chao", grid.transform, -10000, false) : null;
        Tilemap obstaculos = NovoTilemap("Obstaculos", grid.transform, -9999, true);
        if (chaoHD != null)
        {
            obstaculos.GetComponent<TilemapRenderer>().enabled = false; // gelo e rocha já estão pintados no chão (fica só a colisão)
            var chaoObj = new GameObject("ChaoDetalhado");
            chaoObj.transform.SetParent(pai, false);
            var chaoRender = chaoObj.AddComponent<SpriteRenderer>();
            chaoRender.sprite = chaoHD;
            if (materialSprite != null) chaoRender.sharedMaterial = materialSprite;
            chaoRender.sortingLayerID = idCamadaChao;
            chaoRender.sortingOrder = 0;
        }
        Transform arvores = new GameObject("Arvores e pedras").transform;
        arvores.SetParent(pai, false);

        int altura = MAPA.Length;
        for (int linha = 0; linha < altura; linha++)
        {
            int y = altura - 1 - linha; // a primeira linha do texto é o topo
            for (int x = 0; x < MAPA[linha].Length; x++)
            {
                char c = MAPA[linha][x];
                var celula = new Vector3Int(x, y, 0);
                int sorteio = Mathf.Abs((x * 73856093) ^ (y * 19349663)) % 10; // variação fixa da neve
                if (chao != null) chao.SetTile(celula, c == '=' ? trilha : sorteio < 6 ? neveA : sorteio < 9 ? neveB : neveC);

                Vector2 base_ = new Vector2(x + 0.5f, y + 0.15f);
                switch (c)
                {
                    case '~': break; // o lago é só pintura no chão: dá para andar por cima (os passos mudam de som)
                    case '#': obstaculos.SetTile(celula, rocha); break;
                    case 'T':
                        GameObject pinheiro = Objeto("Pinheiro", "Props/pinheiro", base_, arvores, new Vector2(0.5f, 0.4f), new Vector2(0f, 0.2f));
                        SombraNoChao(pinheiro, 1.3f, 0.45f);
                        SombraDaLua(pinheiro, 0.5f);
                        pinheiro.AddComponent<BalancoVento>().amplitude = 0.6f;
                        SombraProjetada(pinheiro, new Vector2(0.2f, 0f), new Vector2(0f, 0.2f), true);
                        break;
                    case 'A':
                        GameObject araucaria = Objeto("Araucaria", "Props/araucaria", base_, arvores, new Vector2(0.5f, 0.4f), new Vector2(0f, 0.2f));
                        SombraNoChao(araucaria, 1f, 0.4f);
                        SombraDaLua(araucaria, 0.5f);
                        araucaria.AddComponent<BalancoVento>().amplitude = 0.9f;
                        SombraProjetada(araucaria, new Vector2(0.15f, 0f), new Vector2(0f, 0.2f), true);
                        break;
                    case 'r':
                        GameObject pedra = Objeto("Pedra", "Props/rocha", base_, arvores, new Vector2(1f, 0.5f), new Vector2(0f, 0.3f));
                        SombraNoChao(pedra, 1.2f, 0.45f);
                        SombraDaLua(pedra, 0.45f);
                        SombraProjetada(pedra, new Vector2(0.25f, 0f), new Vector2(0f, 0.3f), true);
                        break;
                }
            }
        }
    }

    static Tile CriarTile(string nome)
    {
        string caminho = PastaTiles + "/" + nome + ".asset";
        var tile = AssetDatabase.LoadAssetAtPath<Tile>(caminho);
        if (tile == null)
        {
            tile = ScriptableObject.CreateInstance<Tile>();
            AssetDatabase.CreateAsset(tile, caminho);
        }
        tile.sprite = Imagem("Tiles/tile_" + nome);
        tile.colliderType = Tile.ColliderType.Grid;
        EditorUtility.SetDirty(tile);
        return tile;
    }

    static Tilemap NovoTilemap(string nome, Transform grid, int ordem, bool comColisao)
    {
        var obj = new GameObject(nome, typeof(Tilemap), typeof(TilemapRenderer));
        obj.transform.SetParent(grid, false);
        var render = obj.GetComponent<TilemapRenderer>();
        render.sortingLayerID = idCamadaChao;
        render.sortingOrder = ordem;
        if (materialSprite != null) render.sharedMaterial = materialSprite;
        if (comColisao) obj.AddComponent<TilemapCollider2D>();
        return obj.GetComponent<Tilemap>();
    }

    // Parede invisível na borda do mapa
    static void CriarLimites(Transform pai)
    {
        var obj = new GameObject("LimitesDoMapa", typeof(EdgeCollider2D));
        obj.transform.SetParent(pai, false);
        float w = MAPA[0].Length - 1f, h = MAPA.Length - 1f;
        obj.GetComponent<EdgeCollider2D>().points = new[]
        {
            new Vector2(1f, 1f), new Vector2(w, 1f), new Vector2(w, h), new Vector2(1f, h), new Vector2(1f, 1f),
        };
    }

    static GameObject Objeto(string nome, string sprite, Vector2 posicao, Transform pai,
                             Vector2? tamanhoColisor = null, Vector2 deslocamentoColisor = default)
    {
        var obj = new GameObject(nome);
        obj.transform.SetParent(pai, false);
        obj.transform.position = posicao;
        var render = obj.AddComponent<SpriteRenderer>();
        render.sprite = Imagem(sprite);
        if (materialSprite != null) render.sharedMaterial = materialSprite;
        // Ordem de desenho: mais embaixo = mais na frente. Quem tem colisão é ordenado pela FRENTE da base
        // (a borda de baixo da colisão), não pelo pé da imagem. Ex.: a escada da pousada desce 0,7 m na frente
        // da parede; ordenando pelo pé da escada, quem encostava na parede ficava "atrás" da casa e parecia
        // atravessar o alicerce. Assim: encostou na frente da base, aparece na frente; passou para trás, some atrás.
        float frenteDaBase = 0f;
        if (tamanhoColisor.HasValue)
            frenteDaBase = Mathf.Max(0f, deslocamentoColisor.y - tamanhoColisor.Value.y / 2f);
        render.sortingOrder = Ordem(posicao.y + frenteDaBase);
        if (tamanhoColisor.HasValue)
        {
            var caixa = obj.AddComponent<BoxCollider2D>();
            caixa.size = tamanhoColisor.Value;
            caixa.offset = deslocamentoColisor;
        }
        return obj;
    }

    // A mesma conta que os personagens fazem a cada quadro (AnimadorSprite): y em metros -> ordem de desenho
    static int Ordem(float y) => Mathf.RoundToInt(-y * 10f);

    // Modelo da mochila caída (Props/mochila, 0,6 m): fica DESATIVADO na raiz da cena e o GameDirector
    // faz uma cópia no lugar em que a criatura pegou a Bia ou o Rafa (ver MochilaCaida).
    // Não bloqueia a passagem; a área do E é um círculo de 1,1 m e um brilho fraco pulsa em cima dela.
    static GameObject CriarModeloDaMochila()
    {
        GameObject obj = Objeto("ModeloMochila", "Props/mochila", Vector2.zero, null);
        var area = obj.AddComponent<CircleCollider2D>();
        area.isTrigger = true;
        area.radius = 1.1f;
        area.offset = new Vector2(0f, 0.2f);
        obj.AddComponent<MochilaCaida>().acao = "Pegar a mochila";

        Light2D brilho = NovaLuz("Brilho", obj.transform, new Vector2(0f, 0.3f), Light2D.LightType.Point,
                                 new Color(1f, 0.86f, 0.55f), 1.3f, 1.8f);
        SombraDaLuz(brilho, 0f);
        brilho.pointLightInnerRadius = 0.1f;
        var pulso = brilho.gameObject.AddComponent<BrilhoDePista>(); // sem flags: brilha enquanto a mochila existir
        pulso.intensidadeMaxima = 1.3f;
        pulso.velocidade = 1f;

        obj.SetActive(false);
        return obj;
    }

    // Bases (a parte que bloqueia quem anda) dos objetos que antes não tinham colisão, medidas na própria arte:
    //   tronco caído (Props/tronco, 1,9 m): o corpo do tronco encostado no chão
    //   placa quebrada (Props/placa_quebrada): o pé da placa
    static readonly Vector2 TamanhoBaseDoTronco = new Vector2(1.6f, 0.5f), DeslocamentoBaseDoTronco = new Vector2(0f, 0.35f);
    static readonly Vector2 TamanhoBaseDaPlaca = new Vector2(0.4f, 0.2f), DeslocamentoBaseDaPlaca = new Vector2(0f, 0.1f);
    static readonly Vector2 TamanhoBaseDaPedra = new Vector2(1f, 0.5f), DeslocamentoBaseDaPedra = new Vector2(0f, 0.3f);

    // Média das casas '~' do MAPA = meio do lago congelado
    static Vector2 CentroDoLago()
    {
        Vector2 soma = Vector2.zero; int n = 0;
        for (int linha = 0; linha < MAPA.Length; linha++)
            for (int x = 0; x < MAPA[linha].Length; x++)
                if (MAPA[linha][x] == '~') { soma += new Vector2(x + 0.5f, MAPA.Length - 1 - linha + 0.5f); n++; }
        return n > 0 ? soma / n : Vector2.zero;
    }

    static SomNoMapa SomDoLugar(GameObject obj, string som, float volume, float alcance, string exigeFlag)
    {
        obj.AddComponent<AudioSource>();
        var lugar = obj.AddComponent<SomNoMapa>();
        lugar.som = som;
        lugar.volume = volume;
        lugar.alcance = alcance;
        lugar.exigeFlag = exigeFlag;
        return lugar;
    }

    static Interativo Interacao(GameObject obj, string acao, DialogueNode no, float raio)
    {
        var area = obj.AddComponent<CircleCollider2D>();
        area.isTrigger = true;
        area.radius = raio;
        area.offset = new Vector2(0f, 0.4f);
        var inter = obj.AddComponent<Interativo>();
        inter.acao = acao;
        inter.no = no;
        return inter;
    }

    // Área de interação de uma porta vista de fora (o componente Porta é completado em CriarInteriores)
    static Porta PortaDeFora(string nome, Vector2 posicao, Transform pai)
    {
        var obj = new GameObject(nome, typeof(CircleCollider2D));
        obj.transform.SetParent(pai, false);
        obj.transform.position = posicao;
        var area = obj.GetComponent<CircleCollider2D>();
        area.isTrigger = true;
        area.radius = 0.9f;
        return obj.AddComponent<Porta>();
    }

    static Transform PontoDeChegada(string nome, Vector2 posicao, Transform pai)
    {
        var obj = new GameObject(nome).transform;
        obj.SetParent(pai, false);
        obj.position = posicao;
        return obj;
    }

    static GameObject FiguraNoMapa(string nome, string id, Transform pai, Vector2 posicao)
    {
        GameObject obj = Objeto(nome, "Characters/" + id + "/" + id + "_baixo_0", posicao, pai);
        var anim = obj.AddComponent<AnimadorSprite>();
        anim.spriteRenderer = obj.GetComponent<SpriteRenderer>();
        anim.baixo = Quadros(id, "baixo");
        anim.esquerda = Quadros(id, "esquerda");
        anim.direita = Quadros(id, "direita");
        anim.cima = Quadros(id, "cima");
        anim.quadrosPorMetro = id == "eco" ? 3.6f : 5.3f; // o Eco tem passadas mais longas
        if (id == "eco") SombraNoChao(obj, 1.3f, 0.45f);
        else SombraNoChao(obj, 0.75f, 0.28f);
        anim.sombraLua = SombraDaLua(obj, 0.42f);
        return obj;
    }

    static GameObject Npc(string id, Transform pai, Vector2 posicao, string olhandoPara)
    {
        GameObject obj = FiguraNoMapa(char.ToUpper(id[0]) + id.Substring(1), id, pai, posicao);
        obj.GetComponent<SpriteRenderer>().sprite = Imagem("Characters/" + id + "/" + id + "_" + olhandoPara + "_0");
        var caixa = obj.AddComponent<BoxCollider2D>();
        caixa.size = new Vector2(0.6f, 0.35f);
        caixa.offset = new Vector2(0f, 0.18f);
        SombraProjetada(obj, new Vector2(0.45f, 0.25f), new Vector2(0f, 0.18f), false);
        return obj;
    }

    static Light2D NovaLuz(string nome, Transform pai, Vector2 posicao, Light2D.LightType tipo, Color cor, float intensidade, float raio)
    {
        var obj = new GameObject(nome);
        if (pai != null) obj.transform.SetParent(pai, false);
        obj.transform.position = posicao;
        var luz = obj.AddComponent<Light2D>();
        luz.lightType = tipo;
        luz.color = cor;
        luz.intensity = intensidade;
        luz.targetSortingLayers = TodasAsCamadas(); // ilumina o chão (camada Chao) e o resto
        SombraDaLuz(luz, tipo == Light2D.LightType.Global ? 0f : 0.7f);
        if (tipo == Light2D.LightType.Point)
        {
            luz.pointLightOuterRadius = raio;
            luz.pointLightInnerRadius = raio * 0.15f;
            luz.pointLightOuterAngle = 360f;
            luz.pointLightInnerAngle = 360f;
        }
        return luz;
    }
}
