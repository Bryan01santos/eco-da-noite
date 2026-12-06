using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Parte do montador: os INTERIORES (pousada e casa do gerador por dentro).
//
// Cada interior é desenhado em texto em Assets/Data/Mapas/<id>.txt (a legenda está no próprio arquivo).
// Todos ficam na mesma cena Game, longe do exterior (que vai de 0 a 40 metros):
//   pousada (térreo)    -> começa em x = 200
//   casa do gerador     -> começa em x = 240
//   pousada (andar de cima, com o quarto da Luana) -> começa em x = 280 (MontarJogo.Luana.cs)
// As portas (componente Porta) levam o personagem de um lugar para outro com um fade.
public static partial class MontarJogo
{
    const string PastaNosInteriores = "Assets/Data/Story/Interiores";

    static readonly Vector2 OrigemPousada = new Vector2(200f, 0f);
    static readonly Vector2 OrigemCasaGerador = new Vector2(240f, 0f);

    // Um móvel: imagem em Assets/Art/Interiores/Moveis, largura e profundidade (metros, a parte que bloqueia)
    class Movel
    {
        public string imagem;
        public float largura, profundidade;
        public bool noChao; // tapete: fica no chão, sem colisão
        public Movel(string imagem, float largura, float profundidade, bool noChao = false)
        {
            this.imagem = imagem; this.largura = largura; this.profundidade = profundidade; this.noChao = noChao;
        }
    }

    static readonly Dictionary<char, Movel> MOVEIS = new Dictionary<char, Movel>
    {
        { 'e', new Movel("estante", 1.6f, 0.5f) },
        { 'L', new Movel("lareira", 2.0f, 0.9f) },
        { 'p', new Movel("poltrona", 1.0f, 0.8f) },
        { 't', new Movel("tapete", 3.0f, 2.0f, true) },
        { 's', new Movel("sofa", 2.4f, 0.9f) },
        { 'f', new Movel("fogao", 1.2f, 0.8f) },
        { 'b', new Movel("bancada_pia", 2.0f, 0.7f) },
        { 'g', new Movel("geladeira", 0.9f, 0.7f) },
        { 'm', new Movel("mesa_jantar", 2.2f, 1.4f) },
        { 'c', new Movel("cabideiro", 0.7f, 0.35f) },
        { 'P', new Movel("prateleira", 1.8f, 0.5f) },
        { 'x', new Movel("caixas", 1.1f, 0.8f) },
        { 'k', new Movel("tanque", 1.0f, 0.7f) },
        { 'r', new Movel("guarda_roupa", 1.6f, 0.6f) },
        { 'n', new Movel("criado_mudo", 0.6f, 0.5f) },
        { 'Z', new Movel("cama_zelador", 1.5f, 2.1f) },
        { 'h', new Movel("banheira", 1.8f, 0.8f) },
        { 'v', new Movel("vaso", 0.6f, 0.6f) },
        { 'i', new Movel("pia_banheiro", 0.8f, 0.5f) },
        { 'S', new Movel("escada", 3.0f, 3.0f) },
        { 'Q', new Movel("painel", 0.9f, 0.3f) },
        { 'B', new Movel("bancada", 2.0f, 0.7f) },
        { 'F', new Movel("quadro_ferramentas", 1.6f, 0.25f) },
        { 'A', new Movel("armario_cadeado", 1.0f, 0.6f) },
        { 'j', new Movel("galoes", 1.0f, 0.6f) },
        { 'u', new Movel("tapete_corredor", 4.0f, 0.9f, true) },
        // andar de cima (capítulo da Luana)
        { 'W', new Movel("cama", 1.3f, 2.0f) },
        { 'w', new Movel("cama_luana", 1.3f, 2.0f) },
        { 'E', new Movel("escrivaninha", 1.4f, 0.6f) },
        { 'M', new Movel("mural_fotos", 1.6f, 0.25f) },
    };

    // Móveis que NÃO projetam sombra das luzes: a lareira e o criado-mudo têm luz própria em cima
    // (luz dentro da forma da sombra escurece o cômodo todo) e a escada é grande demais.
    const string MOVEIS_SEM_SOMBRA = "LnS";

    // Móveis que dá para examinar (E): letra do mapa, texto da dica, arquivo do nó, fala do narrador.
    // Os nós ficam em Assets/Data/Story/Interiores e NÃO são sobrescritos depois de criados:
    // o grupo pode reescrever o texto no Inspector.
    static readonly string[,] EXAMINAR =
    {
        { "L", "Examinar", "pousada_lareira",   "A lareira ainda tem brasas. É o lugar mais quente da casa." },
        { "e", "Examinar", "pousada_estante",   "Fotos da família Duarte na estante. Em quase todas, a Luana está com uma câmera na mão." },
    };
    // Casaco (c), cama do Seu Valdir (Z), prateleiras (P), caixas (x), painel (Q), armário (A) e o gerador (G)
    // fazem parte do ato do gerador: as interações deles estão em MontarJogo.AtoGerador.cs.

    const string LEGENDA_INTERIOR =
        "// Mapa de um interior (1 letra = 1 metro). A primeira linha de mapa é o TOPO.\n" +
        "// Linhas que começam com // são comentários. Depois de editar, rode \"Eco da Noite > 1. Montar o jogo\".\n" +
        "//   #  parede            .  piso de madeira      ,  cerâmica (cozinha, banheiro)     ;  cimento\n" +
        "//   J  parede com janela (o luar entra por ela)    K  parede com quadro\n" +
        "//   _  porta para fora   D  porta trancada (depósito)                                o  luminária de teto\n" +
        "// Móveis (a letra marca o canto de baixo/esquerda do móvel):\n" +
        "//   e estante   L lareira   p poltrona   t tapete   s sofá      f fogão     b bancada com pia\n" +
        "//   g geladeira m mesa      c cabideiro  P prateleira x caixas  k tanque    r guarda-roupa\n" +
        "//   n criado-mudo  Z cama do zelador  h banheira  v vaso  i pia de banheiro  S escada\n" +
        "//   G gerador   Q painel elétrico   B bancada de ferramentas   F quadro de ferramentas\n" +
        "//   A armário com cadeado   j galões   u passadeira (tapete comprido de corredor)\n" +
        "//   W cama   w cama da Luana   E escrivaninha   M mural de fotos (na parede)\n" +
        "//   Y porta trancada do quarto da Luana (só a Lena abre)\n";

    static readonly string[] MAPA_POUSADA_PADRAO =
    {
        "#######J#######J#####J####",
        "#e..L.....#f,b,,,g#P;;P;;#",
        "#.........#,,,,,,,#;;;;;;#",
        "#....o....#,,,o,,,#;;o;;;#",
        "#......p..#,,,,,,,#;;;;;;#",
        "#.t.......#,,m,,,,#x;;;;k#",
        "#.s.......#,,,,,,,#;;;;;;#",
        "#.........#,,,,,,,#x;;;;;#",
        "##K##..###K###..##K##D####",
        "#......o.........o.......#",
        "#..u...........u.........#",
        "####..#K####..#####..##..#",
        "#r.......#......#h,,,#...#",
        "#....o...#..o...#,,o,#...#",
        "#........#......#,,,,#...#",
        "#nZ......#c.....#v,i,#S..#",
        "############_#############",
    };

    static readonly string[] MAPA_CASA_GERADOR_PADRAO =
    {
        "####J#######",
        "#F;;;;Q;P;;#",
        "#;;;;;;;;;;#",
        "#;;;;o;;;;;#",
        "#;;;;;;;;;;#",
        "#;;G;;;;B;;#",
        "#;;;;;;;;;;#",
        "#A;;;;;;;j;#",
        "#####_######",
    };

    // O que o montador da cena precisa saber de um interior depois de pronto
    class Interior
    {
        public Area area;
        public Transform entrada;      // onde o personagem aparece ao entrar (logo acima da porta)
        public Porta portaDeSaida;     // o "destino" dela é ligado ao exterior pelo montador
        public readonly Dictionary<char, List<GameObject>> objetos = new Dictionary<char, List<GameObject>>();

        public GameObject Primeiro(char letra) =>
            objetos.TryGetValue(letra, out List<GameObject> lista) && lista.Count > 0 ? lista[0] : null;
    }

    // Monta a pousada e a casa do gerador e liga as portas ao exterior.
    // Devolve as duas áreas (a cena usa para câmera, luz e som).
    static Area[] CriarInteriores(Dictionary<string, CharacterData> elenco, Historia historia, List<Light2D> luzesEletricas,
                                  Transform saidaPousada, Porta portaPousada,
                                  Transform saidaCasaGerador, Porta portaCasaGerador,
                                  out GameObject geradorDeDentro)
    {
        Interior pousada = CriarInterior("pousada_terreo", "Pousada (térreo)", OrigemPousada, MAPA_POUSADA_PADRAO,
                                         "madeira", 0.3f, 0.05f, luzesEletricas);
        Interior casa = CriarInterior("casa_gerador", "Casa do gerador", OrigemCasaGerador, MAPA_CASA_GERADOR_PADRAO,
                                      "cimento", 0.25f, 0.04f, luzesEletricas);

        // Portas: fora <-> dentro
        Ligar(portaPousada, pousada.entrada, "Entrar na pousada");
        Ligar(pousada.portaDeSaida, saidaPousada, "Sair");
        Ligar(portaCasaGerador, casa.entrada, "Entrar");
        Ligar(casa.portaDeSaida, saidaCasaGerador, "Sair");

        // A lareira da sala tem fogo de verdade: continua acesa no apagão
        GameObject lareira = pousada.Primeiro('L');
        if (lareira != null)
        {
            Light2D fogo = NovaLuz("Fogo", lareira.transform, (Vector2)lareira.transform.position + new Vector2(0f, 0.4f),
                                   Light2D.LightType.Point, new Color(1f, 0.6f, 0.3f), 1.2f, 4.5f);
            fogo.gameObject.AddComponent<LuzTremulante>();
            RelevoDaLuz(fogo, 1.2f);
            SomDoLugar(lareira, "amb_fogueira", 0.5f, 6f, null);
        }

        // O gerador agora fica DENTRO da casinha, e o conserto é o ato do gerador (MontarJogo.AtoGerador.cs)
        geradorDeDentro = casa.Primeiro('G');
        historia.Garantir();
        ATO = CriarAtoGerador(elenco, historia);
        if (geradorDeDentro == null)
            Debug.LogWarning("[Montar o jogo] O mapa casa_gerador.txt não tem 'G': não há gerador para ligar.");
        else
            SomDoLugar(geradorDeDentro, "gerador_motor", 0.7f, 10f, "gerador_ligado");
        LigarAtoGerador(pousada, casa, geradorDeDentro);

        // Pilhas extras dentro de casa (a bateria dura mais, mas a noite é longa):
        // uma no depósito da pousada e uma na casa do gerador
        PilhasNoChao(pousada.area.transform, OrigemPousada + new Vector2(21.5f, 12.3f));
        PilhasNoChao(casa.area.transform, OrigemCasaGerador + new Vector2(9.5f, 5.3f));

        // Escada: leva ao andar de cima (corredor, quarto de hóspedes, banheiro e o quarto da Luana).
        // As interações do quarto da Luana são ligadas em MontarJogo.Luana.cs.
        Interior cima = CriarInterior("pousada_cima", "Pousada (andar de cima)", OrigemPousadaCima, MAPA_POUSADA_CIMA_PADRAO,
                                      "madeira", 0.3f, 0.05f, luzesEletricas);
        CIMA = cima;
        GameObject escada = pousada.Primeiro('S'), escadaDeCima = cima.Primeiro('S');
        if (escada != null && escadaDeCima != null)
        {
            // chega no patamar, logo acima do primeiro degrau
            Transform chegaEmCima = PontoDeChegada("ChegadaDaEscada", (Vector2)escadaDeCima.transform.position + new Vector2(0f, 4.2f), cima.area.transform);
            Transform chegaEmBaixo = PontoDeChegada("ChegadaDaEscada", (Vector2)escada.transform.position + new Vector2(0f, 3.55f), pousada.area.transform);
            EscadaComPorta(escada, "Subir", chegaEmCima);
            EscadaComPorta(escadaDeCima, "Descer", chegaEmBaixo);
        }
        else Debug.LogWarning("[Montar o jogo] Falta a escada ('S') no térreo ou no andar de cima: não há como subir.");
        // pilhas no quarto de hóspedes: quem sobe é recompensado
        PilhasNoChao(cima.area.transform, OrigemPousadaCima + new Vector2(3.5f, 10.5f));

        // Móveis que dá para examinar
        foreach (Interior interior in new[] { pousada, casa })
            for (int i = 0; i < EXAMINAR.GetLength(0); i++)
            {
                GameObject alvo = interior.Primeiro(EXAMINAR[i, 0][0]);
                if (alvo == null) continue;
                var inter = Interacao(alvo, EXAMINAR[i, 1], NoDeTexto(EXAMINAR[i, 2], EXAMINAR[i, 3]), 1.2f);
                inter.GetComponent<CircleCollider2D>().offset = new Vector2(0f, 0.1f);
            }

        return new[] { pousada.area, casa.area, cima.area };
    }

    // A escada é uma "porta": apertando E no patamar, a tela escurece e o personagem aparece no outro andar
    static void EscadaComPorta(GameObject escada, string acao, Transform destino)
    {
        var area = escada.AddComponent<CircleCollider2D>();
        area.isTrigger = true;
        area.radius = 1.1f;
        area.offset = new Vector2(0f, 3.4f); // no patamar, em cima da escada
        var porta = escada.AddComponent<Porta>();
        porta.acao = acao;
        porta.destino = destino;
    }

    static void Ligar(Porta porta, Transform destino, string acao)
    {
        if (porta == null) return;
        porta.destino = destino;
        porta.acao = acao;
    }

    static Interior CriarInterior(string id, string nome, Vector2 origem, string[] padrao, string piso,
                                  float luzComEnergia, float luzSemEnergia, List<Light2D> luzesEletricas)
    {
        string[] mapa = LerMapa(id, padrao, LEGENDA_INTERIOR);
        int H = mapa.Length, W = 0;
        foreach (string linha in mapa) W = Mathf.Max(W, linha.Length);

        var raiz = new GameObject("Interior - " + nome).transform;
        var interior = new Interior();

        var area = raiz.gameObject.AddComponent<Area>();
        area.id = id;
        area.nome = nome;
        area.limiteMinimo = origem;
        area.limiteMaximo = origem + new Vector2(W, H);
        area.dentroDeCasa = true;
        area.piso = piso;
        area.luzComEnergia = luzComEnergia;
        area.luzSemEnergia = luzSemEnergia;
        interior.area = area;

        // Chão e paredes pintados a partir do mapa (GerarInterior.cs)
        var chao = new GameObject("Chao");
        chao.transform.SetParent(raiz, false);
        chao.transform.position = origem;
        var desenho = chao.AddComponent<SpriteRenderer>();
        desenho.sprite = GerarInterior.Gerar(id, mapa);
        if (materialSprite != null) desenho.sharedMaterial = materialSprite;
        desenho.sortingLayerID = idCamadaChao;
        desenho.sortingOrder = 0;

        CriarParedes(mapa, origem, raiz);
        PoeiraNoAr(raiz, origem, W, H);

        var moveis = new GameObject("Moveis").transform;
        moveis.SetParent(raiz, false);

        for (int linha = 0; linha < H; linha++)
        {
            float y = origem.y + (H - 1 - linha); // base (lado de baixo) desta linha
            for (int x = 0; x < mapa[linha].Length; x++)
            {
                char c = mapa[linha][x];
                float xm = origem.x + x;

                if (MOVEIS.TryGetValue(c, out Movel m))
                {
                    Vector2 base_ = new Vector2(xm + m.largura / 2f, y);
                    GameObject obj = Objeto(m.imagem, "Interiores/Moveis/" + m.imagem, base_, moveis,
                                            m.noChao ? (Vector2?)null : new Vector2(m.largura * 0.92f, m.profundidade),
                                            new Vector2(0f, m.profundidade / 2f));
                    if (m.noChao)
                    {
                        var r = obj.GetComponent<SpriteRenderer>();
                        r.sortingLayerID = idCamadaChao;
                        r.sortingOrder = 3;
                    }
                    else if (MOVEIS_SEM_SOMBRA.IndexOf(c) < 0)
                    {
                        // a base do móvel faz sombra no chão com as luminárias, o luar e a lanterna
                        SombraProjetada(obj, new Vector2(m.largura * 0.85f, m.profundidade * 0.8f),
                                        new Vector2(0f, m.profundidade * 0.45f), false);
                    }
                    if (c == 'n') Lampiao(obj, raiz);
                    Registrar(interior, c, obj);
                }
                else if (c == 'G')
                {
                    // o gerador pintado do mapa antigo (Props/gerador, 1,4 m)
                    GameObject gerador = Objeto("Gerador", "Props/gerador", new Vector2(xm + 0.7f, y), moveis,
                                                new Vector2(1.2f, 0.5f), new Vector2(0f, 0.3f));
                    SombraNoChao(gerador, 1.5f, 0.5f);
                    Registrar(interior, c, gerador);
                }
                else if (c == 'o')
                {
                    Light2D luz = NovaLuz("Luminaria", raiz, new Vector2(xm + 0.5f, y + 0.5f), Light2D.LightType.Point,
                                          new Color(1f, 0.82f, 0.6f), 0.95f, 5.5f);
                    RelevoDaLuz(luz, 2.6f);
                    luzesEletricas.Add(luz);
                }
                else if (c == 'J')
                {
                    Luar(raiz, new Vector2(xm + 0.5f, y - 0.2f));
                }
                else if (c == '_')
                {
                    CriarSaida(interior, raiz, new Vector2(xm + 0.5f, y));
                }
                else if (c == 'D')
                {
                    Registrar(interior, c, CriarPortaTrancada(raiz, new Vector2(xm + 0.5f, y)));
                }
                else if (c == 'Y')
                {
                    Registrar(interior, c, CriarPortaDaLuana(raiz, new Vector2(xm + 0.5f, y)));
                }
            }
        }
        return interior;
    }

    // Janela (J): o luar entra pelo vidro e abre um leque azulado no chão, para dentro da casa.
    // Não é luz elétrica: continua acesa no apagão (é a lua lá fora) e é ela que deixa o escuro "legível".
    static void Luar(Transform raiz, Vector2 posicao)
    {
        Light2D luar = NovaLuz("Luar", raiz, posicao, Light2D.LightType.Point, new Color(0.55f, 0.65f, 1f), 0.6f, 4.6f);
        luar.transform.rotation = Quaternion.Euler(0f, 0f, 180f); // o leque aponta para baixo
        luar.pointLightOuterAngle = 115f;
        luar.pointLightInnerAngle = 45f;
        luar.pointLightInnerRadius = 0.4f;
        RelevoDaLuz(luar, 2.2f);           // luz alta e inclinada: os móveis ganham o lado azul
        VolumeDaLuz(luar, 0.05f, true);    // um facho fraco de luar no ar, cortado pelos móveis
    }

    // Lampião no criado-mudo do Seu Valdir: chama de querosene, tremendo, acesa a noite toda
    static void Lampiao(GameObject criadoMudo, Transform raiz)
    {
        Vector2 alto = (Vector2)criadoMudo.transform.position + new Vector2(0.02f, 0.82f);
        Light2D chama = NovaLuz("Lampiao", raiz, alto, Light2D.LightType.Point, new Color(1f, 0.62f, 0.32f), 1.25f, 3.8f);
        chama.pointLightInnerRadius = 0.35f;
        var tremor = chama.gameObject.AddComponent<LuzTremulante>();
        tremor.variacao = 0.12f;
        tremor.velocidade = 4f;
        RelevoDaLuz(chama, 1.6f);
        VolumeDaLuz(chama, 0.09f, false);  // halo quente em volta da chama
    }

    // Poeira no ar: pontinhos que flutuam devagar. Usam o material com luz,
    // então só aparecem onde há luz (no facho da lanterna, no luar, perto das luminárias).
    static void PoeiraNoAr(Transform raiz, Vector2 origem, int W, int H)
    {
        ParticleSystem ps = NovasParticulas("PoeiraNoAr", raiz, origem + new Vector2(W / 2f, H / 2f), 400);
        var main = ps.main;
        main.startLifetime = new ParticleSystem.MinMaxCurve(7f, 12f);
        main.startSize = new ParticleSystem.MinMaxCurve(0.03f, 0.07f);
        main.startColor = new Color(1f, 0.96f, 0.88f, 0.4f);
        main.maxParticles = Mathf.Max(40, W * H / 2);
        var emissao = ps.emission;
        emissao.rateOverTime = W * H / 22f;
        var forma = ps.shape;
        forma.shapeType = ParticleSystemShapeType.Box;
        forma.scale = new Vector3(W - 2f, H - 2f, 0f);
        Velocidade(ps, new Vector2(-0.04f, -0.05f), new Vector2(0.04f, 0.02f));
        Desvanecer(ps, 0.25f, 0.7f);
        Balanco(ps, 0.06f, 0.25f);
    }

    // Pilhas no chão de um interior (mesmo item das pilhas da mata)
    static void PilhasNoChao(Transform pai, Vector2 posicao)
    {
        GameObject pilha = Objeto("Pilhas", "Props/pilha", posicao, pai);
        var c = pilha.AddComponent<CircleCollider2D>();
        c.isTrigger = true;
        c.radius = 0.5f;
        pilha.AddComponent<ItemPilha>();
        SombraNoChao(pilha, 0.4f, 0.12f);
    }

    static void Registrar(Interior interior, char letra, GameObject obj)
    {
        if (!interior.objetos.TryGetValue(letra, out List<GameObject> lista))
            interior.objetos[letra] = lista = new List<GameObject>();
        lista.Add(obj);
    }

    // Paredes: colisão por trechos de cada linha e sombra projetada (as luzes não atravessam paredes).
    // Quando há chão logo abaixo da parede, a colisão desce um pouco: assim o personagem não "entra"
    // na frente da parede que aparece em 3/4 (e a lanterna nunca nasce dentro da sombra da parede).
    static void CriarParedes(string[] mapa, Vector2 origem, Transform raiz)
    {
        var paredes = new GameObject("Paredes").transform;
        paredes.SetParent(raiz, false);
        int H = mapa.Length;
        const float descer = 0.55f;

        for (int linha = 0; linha < H; linha++)
        {
            string l = mapa[linha];
            float y = origem.y + (H - 1 - linha);
            int x = 0;
            while (x < l.Length)
            {
                if (!GerarInterior.EhParede(l[x])) { x++; continue; }
                bool comFrente = TemChaoAbaixo(mapa, x, linha);
                int fim = x;
                while (fim + 1 < l.Length && GerarInterior.EhParede(l[fim + 1]) && TemChaoAbaixo(mapa, fim + 1, linha) == comFrente) fim++;
                int n = fim - x + 1;

                var obj = new GameObject("Parede");
                obj.transform.SetParent(paredes, false);
                obj.transform.position = new Vector2(origem.x + x + n / 2f, y + 0.5f);
                var caixa = obj.AddComponent<BoxCollider2D>();
                caixa.size = new Vector2(n, comFrente ? 1f + descer : 1f);
                caixa.offset = new Vector2(0f, comFrente ? -descer / 2f : 0f);
                SombraProjetada(obj, new Vector2(n, 1f), Vector2.zero, false);
                x = fim + 1;
            }
        }
    }

    static bool TemChaoAbaixo(string[] mapa, int x, int linha)
    {
        int abaixo = linha + 1;
        if (abaixo >= mapa.Length || x >= mapa[abaixo].Length) return false;
        return !GerarInterior.EhParede(mapa[abaixo][x]);
    }

    // Porta de saída: a área de interação na porta, o ponto de chegada logo acima
    // e um bloqueio do lado de fora (para ninguém sair andando do mapa).
    static void CriarSaida(Interior interior, Transform raiz, Vector2 baseDaPorta)
    {
        var entrada = new GameObject("Entrada").transform;
        entrada.SetParent(raiz, false);
        entrada.position = baseDaPorta + new Vector2(0f, 1.4f);
        interior.entrada = entrada;

        var portaObj = new GameObject("PortaDeSaida", typeof(CircleCollider2D));
        portaObj.transform.SetParent(raiz, false);
        portaObj.transform.position = baseDaPorta + new Vector2(0f, 0.5f);
        var area = portaObj.GetComponent<CircleCollider2D>();
        area.isTrigger = true;
        area.radius = 0.9f;
        interior.portaDeSaida = portaObj.AddComponent<Porta>();

        var fora = new GameObject("BloqueioDaPorta", typeof(BoxCollider2D));
        fora.transform.SetParent(raiz, false);
        fora.transform.position = baseDaPorta + new Vector2(0f, -0.5f);
    }

    // Porta do depósito: fechada e trancada. Abre com a flag "chave_deposito" (a chave do zelador).
    static GameObject CriarPortaTrancada(Transform raiz, Vector2 baseDaPorta)
    {
        GameObject porta = Objeto("PortaDoDeposito", "Interiores/Moveis/porta_fechada", baseDaPorta, raiz,
                                  new Vector2(1f, 1f), new Vector2(0f, 0.5f));
        var bloqueio = porta.GetComponent<BoxCollider2D>();
        var area = porta.AddComponent<CircleCollider2D>();
        area.isTrigger = true;
        area.radius = 0.9f;
        area.offset = new Vector2(0f, -0.2f); // do lado do corredor
        var trancada = porta.AddComponent<PortaTrancada>();
        trancada.acao = "Abrir";
        trancada.exigeFlag = "chave_deposito";
        trancada.mensagemTrancada = "A porta do depósito está trancada.";
        trancada.bloqueio = bloqueio;
        trancada.fechada = porta;
        return porta;
    }

    // Porta do quarto da Luana: trancada, e só a Lena sabe onde fica a chave (em cima do batente)
    static GameObject CriarPortaDaLuana(Transform raiz, Vector2 baseDaPorta)
    {
        GameObject porta = CriarPortaTrancada(raiz, baseDaPorta);
        porta.name = "PortaDoQuartoDaLuana";
        var trancada = porta.GetComponent<PortaTrancada>();
        trancada.exigeFlag = "";
        trancada.exigePersonagem = Ficha("lena");
        trancada.flagAoAbrir = "quarto_luana_aberto";
        trancada.mensagemOutroPersonagem = "O quarto da Luana está trancado. Só a Lena sabe onde ela escondia a chave.";
        trancada.legendaAoAbrir = "A chave continua em cima do batente, onde a Luana sempre deixava.";
        return porta;
    }

    // Nó de narração simples (cria só se ainda não existir: o texto pode ser editado no Inspector)
    static DialogueNode NoDeTexto(string arquivo, string texto)
    {
        Pasta(PastaNosInteriores);
        string caminho = PastaNosInteriores + "/" + arquivo + ".asset";
        var no = AssetDatabase.LoadAssetAtPath<DialogueNode>(caminho);
        if (no != null) return no;
        no = ScriptableObject.CreateInstance<DialogueNode>();
        no.texto = texto;
        AssetDatabase.CreateAsset(no, caminho);
        return no;
    }
}
