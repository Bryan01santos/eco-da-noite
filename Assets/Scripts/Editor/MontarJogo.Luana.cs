using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Parte do montador: o capítulo "O que a Luana viu" (05/12). Um ato OPCIONAL, durante a noite:
//
//   ANDAR DE CIMA DA POUSADA (Assets/Data/Mapas/pousada_cima.txt, em x = 280)
//     Corredor, quarto de hóspedes (pilhas), banheiro e o QUARTO DA LUANA, trancado: só a Lena
//     sabe onde fica a chave. Lá dentro: o diário (o abrigo velho, a briga com a Lena) e o mural
//     com o mapa da trilha ("esquerda no tronco caído, direita na pedra grande, esquerda na placa quebrada").
//
//   TRILHA DAS ARAUCÁRIAS (Assets/Data/Mapas/trilha.txt, em x = 320, área ao ar livre)
//     Começa no norte do mapa, depois da câmera da Luana. Mata fechada, neblina densa e três bifurcações:
//     o caminho errado faz andar em círculos (TrilhaErrada) e chama a criatura. No fim, o ABRIGO VELHO.
//     Quem sabe o caminho: o CAIO (vira jogável quando a Lena pede para ele guiar; marca as bifurcações
//     com tiras do cachecol, que ficam para os outros) ou quem leu o mural da Luana.
//
//   NO ABRIGO, cada um vive uma coisa:
//     Lena  entra: o cachecol vermelho e o pingente da Luana; a voz na boca da toca (escolha com tempo);
//           pegar o pingente e fugir (ação rápida), responder (a criatura diz que não é a Luana) ou sair em silêncio.
//     Rafa  fotografa: as marcas de mãos na pedra e o rolo de filme da Luana (a câmera recarrega).
//     Caio  volta ao lugar onde deixou a Luana e amarra o resto do cachecol na entrada.
//
//   O FINAL ganha frases novas (o diário, o pingente, a foto do abrigo, o cachecol do Caio) e, quem ouviu
//   da criatura que ela não é a Luana, pode gritar isso para o Caio no ataque final.
//
// Os nós ficam em Assets/Data/Story/Luana (reescritos a cada montagem, como os do ato do gerador).
public static partial class MontarJogo
{
    const string PastaLuana = PastaDados + "/Story/Luana";
    static readonly Vector2 OrigemPousadaCima = new Vector2(280f, 0f);
    static readonly Vector2 OrigemTrilha = new Vector2(320f, 0f);
    // Na trilha do mapa de fora (norte), onde começa a trilha das araucárias
    static readonly Vector2 EntradaDaTrilhaLaFora = new Vector2(19.5f, 28.5f);
    static readonly Vector2 VoltaDaTrilhaLaFora = new Vector2(19.5f, 27.4f);

    static readonly string[] MAPA_POUSADA_CIMA_PADRAO =
    {
        "####J#####J#####J###J#",
        "#r.....#vi.#M..E..r..#",
        "#......#,,,#.........#",
        "#..o...#,o,#....o....#",
        "#...W..#,,,#.........#",
        "#......#,,,#..t....w.#",
        "#......#,,,#.........#",
        "#K#..###.###K###Y##K##",
        "#....................#",
        "#.....o...u......o...#",
        "#...##################",
        "#...##################",
        "#...##################",
        "#...##################",
        "#...##################",
        "#S..##################",
        "######################"
    };

    const string LEGENDA_TRILHA =
        "// Trilha das araucárias (1 letra = 1 metro). A primeira linha é o TOPO. Rode \"Eco da Noite > 1. Montar o jogo\" depois de editar.\n" +
        "//   =  trilha   .  neve (clareira)   A araucária   T pinheiro   F mata fechada   X neve fechada (sem árvore)   r pedra\n" +
        "//   E  começo da trilha (quem entra chega aqui; a saída fica logo abaixo)\n" +
        "//   1 2 3  bifurcações (tronco caído, pedra grande, placa quebrada)   x y z  onde o Caio amarra a tira do cachecol\n" +
        "//   a b c  fim dos caminhos errados (quem chega aqui volta para a bifurcação)\n" +
        "//   @  o abrigo velho (base, no meio)   p pilhas   e pontos por onde o Eco ronda (podem ficar na mata)\n";

    static readonly string[] MAPA_TRILHA_PADRAO =
    {
        "FFFFFFFFFFFFFFFFFFFFFFFFFFFFFF",
        "FFFFFFFFFFFFXXXXXXXFFFFFFFFFFF",
        "FFFFFFFFFFFFXXXXXXXFFFFFFFFFFF",
        "FFFFFFFFFFFFXXXXXXXFFFFFFFFFFF",
        "FFFFFFFFFFFAXXX@XXXAFFFFFFFFFF",
        "FFFFFFFFFFTA.......AAFeFFFFFFF",
        "FFFFFFFFFFA.........AFFFFFFFFF",
        "FFFFFFFFFFA.........AFFFFFFFFF",
        "FFFFFFFFFFAA.......ATFFFFFFFFF",
        "FFFFFFFFFFFAA....TAAFFFFFFFFFF",
        "FFFFFeFFFFFT===TAAFFFFAATAAFFF",
        "FFFFFFFFFFFA===AFFFAAAT=c=AFFF",
        "FFFFFFFFFFFAA===ATT=======AFFF",
        "FFATTAFFFFFFTA=zA====AAATTAFFF",
        "FFT==AFFFFFFFT==.==AAAFFFFFFFF",
        "FFTb=TFFFFFFFAT.3.ATFFFFFFFFFF",
        "FFA==TFFFFFFFTA...AFFFFFFFFFFF",
        "FFT===AAFFFAA====AAFFFFFFFFFFF",
        "FFAT====AAT====TAAFFFFFFeFFFFF",
        "FFFATT==..y==AAAFFFFFFFFFFFFFF",
        "FFFFFAA=..=AAAFFFFFFFFFFFFFFFF",
        "FFFFFFA.2..AFFFFFFFFFFFFFFFFFF",
        "FFFFFFAT..TAFFFFFFFFFFFFFFFFFF",
        "FFFFFFFA==TFFFFFFFFFFFFFFFFFFF",
        "FFFFFFFAp=TFFFFFFFFFFTTTAAFFFF",
        "FFFFFFFA==AFFFFFFFFAAA=a=AFFFF",
        "FFFFFFFA===AFFFFFFAA====AAFFFF",
        "FFFFFFFTA===AFFFFA====ATTFFFFF",
        "FFFFFFFFAA===AAAT===ATAFFFFFFF",
        "FFFFFFFFFAA=x=..A==ATFFFFFFFFF",
        "FFFFFFFFFFTT==..==AAFFFFFeFFFF",
        "FFFFFFFFFFFAT.1..ATFFFFFFFFFFF",
        "FFFFFFFFFFFFAA..TTFFFFFFFFFFFF",
        "FFFFFeFFFFFFFT==TFFFFFFFFFFFFF",
        "FFFFFFFFFFFFFT==TFFFFFFFFFFFFF",
        "FFFFFFFFFFFFFA==AFFFFFFFFFFFFF",
        "FFFFFFFFFFFFFA==AFFFFFFFFFFFFF",
        "FFFFFFFFFFFFFAE=AFFFFFFFFFFFFF",
        "FFFFFFFFFFFFFA==TFFFFFFFFFFFFF",
        "FFFFFFFFFFFFFTATTFFFFFFFFFFFFF",
    };

    class AtoLuana
    {
        public ItemData diario, pingente, fotoAbrigo;
        public List<InteracaoPorEtapa.Etapa> escrivaninha, mural, camaLuana, roupasLuana, abrigo, etapasCaio;
        public List<InteracaoPorEtapa.Etapa>[] bifurcacoes = new List<InteracaoPorEtapa.Etapa>[3];
        public string[] voltaDaBifurcacao = new string[3];
        public DialogueNode quartoEntrada, trilhaEntrada, abrigoChegada, pegoCaio;
        public Transform pontoTesteQuarto, pontoTesteTrilha;
    }

    static AtoLuana LUANA;
    static Interior CIMA; // o andar de cima (criado em CriarInteriores, ligado em LigarAndarDeCima)

    static DialogueNode NoLuana(string id, CharacterData falante, string texto, Expressao expressao = Expressao.Neutro) =>
        NoEm(PastaLuana, id, falante, texto, expressao);

    // Fala de quem estiver jogando (a ficha da Lena fica de reserva no Inspector)
    static DialogueNode NoLuanaQuemJoga(string id, string texto, Expressao expressao = Expressao.Neutro)
    {
        DialogueNode no = NoLuana(id, Ficha("lena"), texto, expressao);
        no.falaQuemJoga = true;
        return no;
    }

    // ====================================================================
    // ITENS E NÓS DA HISTÓRIA
    // ====================================================================

    static AtoLuana CriarAtoLuana(Historia historia)
    {
        var a = new AtoLuana();
        CharacterData lena = Ficha("lena"), bia = Ficha("bia"), rafa = Ficha("rafa"), caio = Ficha("caio");

        a.diario = Item("diario_luana", "Diário da Luana", "O diário de couro da Luana. A última página fala do abrigo velho.", pessoal: true);
        a.pingente = Item("pingente_luana", "Pingente da Luana", "O pingente de araucária que a Lena deu para a Luana.", pessoal: true);
        a.fotoAbrigo = Item("foto_abrigo", "Foto do abrigo", "No clarão do flash: marcas de mãos compridas na pedra do abrigo.", pessoal: true);

        // ----- O quarto (só a Lena abre a porta) -----
        var q0 = NoLuana("q00_quarto", null, "O quarto da Luana está do jeito que ela deixou há um ano. A cama feita, as fotos no mural. Ninguém teve coragem de mexer em nada.");
        var q1 = NoLuana("q01_quarto_lena", lena, "Desculpa ter demorado tanto pra entrar aqui, Lu.", Expressao.Triste);
        q0.proximo = q1;
        Desviar(q1, "Quem entrou não é a Lena", null, Condicao.NaoAtivo(lena));
        a.quartoEntrada = q0;

        // O diário (escrivaninha)
        var d0 = NoLuana("d00_diario", null, "Na escrivaninha, o diário de couro da Luana. A última página tem a data da nevasca.");
        var d1 = NoLuana("d01_diario", null, "“O Seu Valdir me contou do abrigo velho, no fim da trilha das araucárias. Os antigos diziam que lá dentro a gente ouve a voz de quem já se foi.”");
        var d2 = NoLuana("d02_diario", null, "“Briguei com a Lena de novo. Ela diz que eu só enxergo o mundo pelo visor da câmera. Amanhã eu peço desculpa.”");
        var d3 = NoLuana("d03_diario", null, "“Vai nevar amanhã, pela primeira vez em décadas. Vou fotografar o abrigo na neve. O Caio disse que vai comigo. Deixei o caminho desenhado no mural, pra não me perder na neblina.”");
        var d4 = NoLuana("d04_diario_lena", lena, "Ela ia me pedir desculpa.", Expressao.Triste);
        Construtor.Sequencia(d0, d1, d2, d3, d4);
        Faz(d1, Consequencia.Flag("leu_diario"));
        d3.avisoMariposa = "Pista: o abrigo velho, no fim da trilha das araucárias (ao norte).";
        var dGuardar = NoLuana("d05_guardar", null, "Você guarda o diário dentro do casaco, junto do peito.");
        Faz(dGuardar, Consequencia.Dar(a.diario), Consequencia.Flag("guardou_diario"));
        dGuardar.avisoMariposa = "Lena guardou o diário da Luana.";
        var dDeixar = NoLuana("d06_deixar", null, "Você deixa o diário aberto na última página. É o lugar dele.");
        Faz(dDeixar, Consequencia.Flag("deixou_diario"));
        var d7 = NoLuana("d07_lena", lena, "A trilha começa no fim da estrada, ao norte. Eu vou até esse abrigo, Lu.", Expressao.Determinado);
        dGuardar.proximo = d7;
        dDeixar.proximo = d7;
        Opcao(d4, "Guardar o diário com você", dGuardar);
        Opcao(d4, "Deixar o diário aberto na escrivaninha, onde ela deixou", dDeixar);
        var eVazio = NoLuana("d10_mesa_vazia", null, "Fotos da trilha espalhadas na escrivaninha. O lugar do diário ficou vazio.");
        var eAberto = NoLuana("d11_mesa_diario", null, "O diário continua aberto na última página: “Amanhã eu peço desculpa.”");
        var eOutro = NoLuana("d12_mesa_outro", null, "O diário da Luana, de capa de couro, em cima da escrivaninha. Não é você quem devia ler isso. É a Lena.");
        a.escrivaninha = new List<InteracaoPorEtapa.Etapa>
        {
            Etapa("Ler o diário", d0, Condicao.Ativo(lena), Condicao.SemFlag("leu_diario")),
            Etapa("Examinar", eVazio, Condicao.Flag("guardou_diario")),
            Etapa("Examinar", eAberto, Condicao.Flag("leu_diario")),
            Etapa("Examinar", eOutro),
        };

        // O mural (o mapa das bifurcações)
        var m0 = NoLuana("m00_mural", null, "Um mural de cortiça cheio de fotos da trilha das araucárias, ligadas por uma linha vermelha a um mapa desenhado à mão.");
        var m1 = NoLuana("m01_mural", null, "No mapa, três bifurcações marcadas a caneta: “esquerda no tronco caído, direita na pedra grande, esquerda na placa quebrada”. No fim, um quadradinho preto: o abrigo velho.");
        var m2 = NoLuanaQuemJoga("m02_mural", "Esquerda, direita, esquerda. Dá pra decorar.", Expressao.Determinado);
        Construtor.Sequencia(m0, m1, m2);
        Faz(m1, Consequencia.Flag("viu_mural"));
        m1.avisoMariposa = "Pista: o caminho até o abrigo velho. Sem ele, a neblina engana.";
        var mDepois = NoLuana("m10_mural", null, "O mapa da Luana: esquerda no tronco caído, direita na pedra grande, esquerda na placa quebrada.");
        a.mural = new List<InteracaoPorEtapa.Etapa>
        {
            Etapa("Examinar o mural", m0, Condicao.SemFlag("viu_mural")),
            Etapa("Examinar o mural", mDepois),
        };

        // A cama e as roupas
        var c0 = NoLuana("c00_cama", null, "A colcha xadrez vermelha. Em cima dela, uma foto esquecida: a Luana e a Lena pequenas, de touca, na primeira neve que viram.");
        var c1 = NoLuana("c01_cama_lena", lena, "A gente prometeu ver a próxima neve juntas.", Expressao.Triste);
        c0.proximo = c1;
        Desviar(c1, "Quem olhou não é a Lena", null, Condicao.NaoAtivo(lena));
        a.camaLuana = new List<InteracaoPorEtapa.Etapa> { Etapa("Examinar", c0) };
        var g0 = NoLuana("g00_roupas", null, "As roupas da Luana, ainda dobradas. O casaco vermelho e as botas de neve não estão aqui. Ela saiu com eles.");
        a.roupasLuana = new List<InteracaoPorEtapa.Etapa> { Etapa("Examinar", g0) };

        // ----- O Caio aceita guiar até o abrigo (e entra na troca de personagem) -----
        var cg0 = NoLuana("cg00_pedir", lena, "Caio. O abrigo velho, no fim da trilha das araucárias. Você sabe o caminho.", Expressao.Determinado);
        var cg1 = NoLuana("cg01_caio", caio, "...Sei. Ninguém fala desse lugar faz um ano. Tá. Eu te levo. Mas a gente vai junto e volta junto.", Expressao.Medo);
        var cg1b = NoLuana("cg02_caio_confessou", caio, "Sei. É o caminho que eu nunca mais quis fazer. Eu te levo, Lena. Dessa vez eu vou até o fim.", Expressao.Determinado);
        var cg2 = NoLuana("cg03_levanta", null, "O Caio se levanta do tronco e fecha o casaco até o queixo. O cachecol mostarda balança no vento.");
        cg0.proximo = cg1;
        Desviar(cg1, "Ele já contou a verdade", cg1b, Condicao.Flag("caio_confessou"));
        cg1.proximo = cg2;
        cg1b.proximo = cg2;
        Faz(cg2, Consequencia.Flag("caio_guia"));
        cg2.avisoMariposa = "O Caio agora pode ser controlado (TAB). Ele conhece a trilha.";
        // A Bia trata o Caio (o kit é um só: quem usar aqui, não usa em mais ninguém)
        var tc0 = NoLuana("tc00_tratar_caio", null, "Bia abre o kit, limpa os arranhões no ombro do Caio e enfaixa com firmeza.");
        var tc1 = NoLuana("tc01_tratar_caio", caio, "Valeu, Bia. Tô te devendo uma.");
        tc0.proximo = tc1;
        Faz(tc0, Consequencia.Curar(caio), Consequencia.Tirar(ATO.kit), Consequencia.Flag("kit_usado"), Consequencia.Flag("kit_em_caio"));
        tc0.avisoMariposa = "Bia usou o único kit no Caio.";

        a.etapasCaio = new List<InteracaoPorEtapa.Etapa>
        {
            Etapa("Tratar o ferimento do Caio com o kit", tc0, Condicao.Ativo(bia), Condicao.Item(ATO.kit), Condicao.Ferido(caio)),
        };
        // Pedir para guiar: só depois que o grupo se divide (TAB liberado) e antes do gerador ligar (o final começa na fogueira)
        var pedirGuia = new List<InteracaoPorEtapa.Etapa>();
        foreach (string pista in new[] { "viu_mural", "leu_diario", "entrou_trilha" })
            pedirGuia.Add(Etapa("Pedir para o Caio guiar até o abrigo", cg0, Condicao.Ativo(lena), Condicao.SemFlag("caio_guia"),
                                Condicao.Flag(pista), Condicao.Flag("troca_livre"), Condicao.SemFlag("gerador_ligado")));
        // As etapas do Caio no ato do gerador (Grupo.cs): a confissão vem antes do pedido (é a cena mais importante dele);
        // o pedido vem antes da conversa de depois da confissão (que vale para sempre e esconderia o pedido).
        int depoisDaConfissao = GRUPO.caio.FindIndex(e => e.no != null && e.no.name == "cfs_40_depois");
        if (depoisDaConfissao < 0) depoisDaConfissao = 0;
        a.etapasCaio.AddRange(GRUPO.caio.GetRange(0, depoisDaConfissao));
        a.etapasCaio.AddRange(pedirGuia);
        a.etapasCaio.AddRange(GRUPO.caio.GetRange(depoisDaConfissao, GRUPO.caio.Count - depoisDaConfissao));
        // Depois de aceitar guiar, ele não diz mais "eu não saio daqui (da fogueira)": mesma escolha, outra fala
        DialogueNode depoisDaConversa = depoisDaConfissao < GRUPO.caio.Count ? GRUPO.caio[depoisDaConfissao].no : null;
        if (depoisDaConversa != null)
        {
            var cg10 = NoLuana("cg10_depois_guia", caio, "Eu conheço essa serra de olhos fechados, {nome}. Fala o que você precisa.", Expressao.Determinado);
            cg10.escolhas = new List<Choice>(depoisDaConversa.escolhas);
            Desviar(depoisDaConversa, "Ele está guiando a Lena", cg10, Condicao.Flag("caio_guia"));
        }

        // A criatura alcança o Caio: ela não quer ele (ele fica ferido; não morre na trilha)
        var pc0 = NoLuana("pc00_pego_caio", null, "A mão longa agarra o Caio pelo cachecol, ergue, chega perto do rosto dele... e solta na neve.");
        var pc1 = NoLuana("pc01_pego_caio", null, "No ouvido dele, a voz da Luana: “Você de novo? Você me deixou lá.”");
        pc0.proximo = pc1;
        Faz(pc1, Consequencia.Ferir(), Consequencia.Disparar("eco_repelido"));
        pc1.avisoMariposa = "O Caio se feriu. A criatura soltou ele.";
        a.pegoCaio = pc0;

        // ----- A trilha -----
        var t0 = NoLuana("t00_trilha", null, "A trilha das araucárias. A neblina engole tudo a poucos metros. Foi por aqui que a Luana entrou, há um ano, e não voltou.");
        Faz(t0, Consequencia.Flag("entrou_trilha"));
        var t1x = NoLuanaQuemJoga("t01_sem_mapa", "Sem saber o caminho, dá pra se perder fácil aqui. O Caio conhece essa trilha... e a Luana anotava tudo.", Expressao.Medo);
        var t1c = NoLuana("t02_caio", caio, "Três bifurcações até o abrigo. Eu sei quais. Se eu marcar com o cachecol, ninguém se perde depois.", Expressao.Determinado);
        var t1m = NoLuanaQuemJoga("t03_mural", "O mapa da Luana: esquerda, direita, esquerda. Não posso errar.", Expressao.Determinado);
        t0.proximo = t1x;
        Desviar(t1x, "O Caio está guiando", t1c, Condicao.Ativo(caio));
        Desviar(t1x, "Viu o mural", t1m, Condicao.Flag("viu_mural"));
        ComFundo("bg_trilha_araucarias", t0);
        a.trilhaEntrada = t0;

        string[] nomes = { "tronco caído", "pedra grande", "placa quebrada" };
        string[] desse = { "desse", "dessa", "dessa" };
        string[] no = { "no", "na", "na" };
        string[] lado = { "esquerda", "direita", "esquerda" };
        string[] ao = { "ao tronco caído", "à pedra grande", "à placa quebrada" };
        for (int i = 0; i < 3; i++)
        {
            string marca = "marca_trilha_" + (i + 1);
            var bMarcar = NoLuana("b" + (i + 1) + "0_marcar", caio, "É pela " + lado[i] + ". Eu lembro " + desse[i] + " " + nomes[i] + ".", Expressao.Determinado);
            var bMarcar2 = NoLuana("b" + (i + 1) + "1_amarra", null, "O Caio rasga uma tira do cachecol mostarda e amarra num galho, do lado " + lado[i] + ".");
            bMarcar.proximo = bMarcar2;
            Faz(bMarcar2, Consequencia.Flag(marca));
            bMarcar2.avisoMariposa = "O Caio marcou o caminho certo.";
            var bMarcado = NoLuana("b" + (i + 1) + "2_marcado", null, "Uma tira do cachecol mostarda do Caio, amarrada num galho do lado " + lado[i] + ". É por ali.");
            var bMural = NoLuanaQuemJoga("b" + (i + 1) + "3_mural", "Pelo mapa da Luana: " + lado[i] + " " + no[i] + " " + nomes[i] + ".");
            var bNada = NoLuana("b" + (i + 1) + "4_nada", null, "Dois caminhos iguais, engolidos pela neblina. Daqui não dá para saber qual leva ao abrigo.");
            a.bifurcacoes[i] = new List<InteracaoPorEtapa.Etapa>
            {
                Etapa("Marcar o caminho com o cachecol", bMarcar, Condicao.Ativo(caio), Condicao.SemFlag(marca)),
                Etapa("Examinar", bMarcado, Condicao.Flag(marca)),
                Etapa("Examinar", bMural, Condicao.Flag("viu_mural")),
                Etapa("Examinar", bNada),
            };
            a.voltaDaBifurcacao[i] = "A neblina fecha. Você andou em círculos e voltou " + ao[i] + ".";
        }

        // ----- O abrigo velho -----
        var ab0 = NoLuana("ab00_chegada", null, "No fim da trilha, uma toca de pedra empilhada, coberta de neve. O vento para de repente. Lá de dentro, alguma coisa respira.");
        ab0.evento = "som:eco_respira";
        Faz(ab0, Consequencia.Flag("viu_abrigo"));
        a.abrigoChegada = ab0;

        // Lena entra
        var al0 = NoLuana("al00_entra", null, "Lá dentro, pingentes de gelo descem do teto. No chão, mochilas e casacos velhos, cobertos de gelo: gente que entrou aqui e não saiu.");
        var al1 = NoLuana("al01_cachecol", null, "No fundo, preso numa pedra, o cachecol vermelho da Luana. Enrolado nele, o pingente de araucária que você deu a ela no último aniversário.");
        var al2 = NoLuana("al02_voz", null, "Atrás de você, na boca do abrigo, a voz dela: “Lena? Você veio me buscar?”");
        al2.evento = "som:eco_sussurro";
        Construtor.Sequencia(al0, al1, al2);
        var alCorre = NoLuana("al10_corre", null, "A coisa se curva para entrar, ocupando a boca de pedra. Você agarra o pingente e corre para a fresta de luz!");
        alCorre.temAcaoRapida = true;
        alCorre.toquesNecessarios = 7;
        alCorre.tempoAcaoRapida = 3.5f;
        var alSaiu = NoLuana("al11_saiu", null, "Você passa por baixo do braço comprido e cai do lado de fora, na neve, com o pingente apertado na mão. Corre!");
        Faz(alSaiu, Consequencia.Dar(a.pingente), Consequencia.Flag("pegou_pingente"), Consequencia.Flag("abrigo_lena"), Consequencia.Disparar("eco_surge"));
        alSaiu.avisoMariposa = "Lena pegou o pingente da Luana. A criatura saiu atrás.";
        var alFerida = NoLuana("al12_ferida", null, "Uma mão gelada fecha no seu braço. Você puxa com toda a força, o casaco rasga, e você cai na neve do lado de fora, sangrando, com o pingente na mão. Corre!");
        Faz(alFerida, Consequencia.Ferir(), Consequencia.Dar(a.pingente), Consequencia.Flag("pegou_pingente"), Consequencia.Flag("abrigo_lena"),
            Consequencia.Flag("ferida_no_abrigo"), Consequencia.Disparar("eco_surge"));
        alFerida.avisoMariposa = "Lena se feriu, mas pegou o pingente. A criatura saiu atrás.";
        alCorre.seConseguir = alSaiu;
        alCorre.seFalhar = alFerida;
        var alResponde = NoLuana("al20_responde", null, "A voz ri, baixinho, com a risada dela. “A Luana não está aqui, Lena. Faz tempo. Só eu.”");
        Faz(alResponde, Consequencia.Flag("sabe_que_nao_e_luana"));
        alResponde.avisoMariposa = "A criatura não é a Luana. Nunca foi.";
        var alResponde2 = NoLuana("al21_lena", lena, "Não é ela. Nunca foi ela.", Expressao.Medo);
        Construtor.Sequencia(alResponde, alResponde2, alCorre);
        var alSilencio = NoLuana("al30_silencio", null, "Você recua sem respirar, um passo de cada vez. A voz chama mais duas vezes, cada vez mais longe, e se cala. O pingente ficou lá dentro.");
        Faz(alSilencio, Consequencia.Flag("abrigo_lena"), Consequencia.Flag("saiu_em_silencio"));
        al2.tempoLimite = 6f;
        al2.seTempoAcabar = alCorre; // ficou parada: a coisa entra
        Opcao(al2, "Pegar o pingente e correr", alCorre);
        Opcao(al2, "Responder: “Luana, é você?”", alResponde);
        Opcao(al2, "Ficar em silêncio e sair devagar", alSilencio);
        ComFundo("bg_gruta_eco", al0, al1, al2, alCorre);
        var alDepois = NoLuana("al40_depois", null, "A boca do abrigo, escura e quieta. Você não vai entrar aí de novo.");

        // Rafa fotografa
        var ar0 = NoLuana("ar00_flash", null, "Rafa ergue a câmera e dispara para dentro do abrigo.");
        ar0.evento = "som:camera_flash; flash";
        var ar1 = NoLuana("ar01_marcas", null, "No clarão, o fundo do abrigo aparece por um instante: dezenas de marcas de mãos compridas na pedra. E, no chão, a mochila da Luana, com um rolo de filme novo.");
        Faz(ar1, Consequencia.Dar(a.fotoAbrigo), Consequencia.Flag("foto_do_abrigo"), Consequencia.Disparar("filme_luana"));
        ar1.avisoMariposa = "Rafa fotografou o abrigo e achou o filme da Luana.";
        var ar2 = NoLuana("ar02_rafa", rafa, "Ninguém vai acreditar. Mas agora tá na foto.", Expressao.Medo);
        Construtor.Sequencia(ar0, ar1, ar2);
        ComFundo("bg_gruta_eco", ar1);

        // Caio volta ao lugar
        var ac0 = NoLuana("ac00_caio", caio, "Foi aqui. Ela entrou pra fotografar e eu fiquei aí fora, gritando que era loucura.", Expressao.Triste);
        var ac1 = NoLuana("ac01_caio", caio, "Ela me chamou. Eu ouvi. E corri pro outro lado.", Expressao.Medo);
        var ac2 = NoLuana("ac02_cachecol", null, "O Caio tira o que sobrou do cachecol mostarda e amarra na viga da entrada, com as mãos tremendo.");
        Construtor.Sequencia(ac0, ac1, ac2);
        Faz(ac2, Consequencia.Flag("caio_no_abrigo"));
        ac2.avisoMariposa = "O Caio deixou o cachecol no abrigo.";

        var aBia = NoLuana("ab10_bia", bia, "Não tem como alguém aguentar uma noite aí dentro. Muito menos um ano.", Expressao.Triste);
        var aGeral = NoLuana("ab11_geral", null, "A toca de pedra, escura e quieta. Lá de dentro, nenhum som. Nenhum vento.");
        a.abrigo = new List<InteracaoPorEtapa.Etapa>
        {
            Etapa("Entrar no abrigo", al0, Condicao.Ativo(lena), Condicao.SemFlag("abrigo_lena")),
            Etapa("Fotografar o abrigo", ar0, Condicao.Ativo(rafa), Condicao.SemFlag("foto_do_abrigo")),
            Etapa("Voltar ao abrigo", ac0, Condicao.Ativo(caio), Condicao.SemFlag("caio_no_abrigo")),
            Etapa("Examinar", aBia, Condicao.Ativo(bia)),
            Etapa("Examinar", alDepois, Condicao.Ativo(lena)),
            Etapa("Examinar", aGeral),
        };
        AssetDatabase.SaveAssets();
        return a;
    }

    // ====================================================================
    // ANDAR DE CIMA: liga as interações do quarto da Luana
    // ====================================================================

    static void LigarAndarDeCima()
    {
        if (CIMA == null) return;
        Transform raiz = CIMA.area.transform;
        GameObject mural = CIMA.Primeiro('M'), mesa = CIMA.Primeiro('E'), cama = CIMA.Primeiro('w');
        GameObject roupas = Enesimo(CIMA, 'r', 1); // o primeiro guarda-roupa é o do quarto de hóspedes
        if (mural != null) ComEtapas(mural, LUANA.mural, 1.2f, new Vector2(0f, -0.4f));
        if (mesa != null)
        {
            ComEtapas(mesa, LUANA.escrivaninha, 1.2f, new Vector2(0f, -0.2f));
            // a luminária de pilha da Luana, na escrivaninha: não depende do gerador (fica acesa no apagão)
            Light2D abajur = NovaLuz("LuminariaDePilha", raiz, (Vector2)mesa.transform.position + new Vector2(0.35f, 0.9f),
                                     Light2D.LightType.Point, new Color(1f, 0.74f, 0.45f), 0.75f, 3.4f);
            RelevoDaLuz(abajur, 1.4f);
        }
        if (cama != null) ComEtapas(cama, LUANA.camaLuana, 1.3f, new Vector2(-0.6f, 1f));
        if (roupas != null) ComEtapas(roupas, LUANA.roupasLuana, 1.1f, new Vector2(0f, -0.2f));

        // Primeira vez no quarto (só dá para entrar depois que a Lena abre a porta)
        GameObject porta = CIMA.Primeiro('Y');
        if (porta != null)
        {
            Vector2 centro = (Vector2)porta.transform.position + new Vector2(0f, 3.5f);
            var zona = new GameObject("ZonaQuartoDaLuana", typeof(BoxCollider2D), typeof(ZonaGatilho));
            zona.transform.SetParent(raiz, false);
            zona.transform.position = centro;
            var caixa = zona.GetComponent<BoxCollider2D>();
            caixa.isTrigger = true;
            caixa.size = new Vector2(5f, 3f);
            zona.GetComponent<ZonaGatilho>().no = LUANA.quartoEntrada;
            LUANA.pontoTesteQuarto = PontoDeTeste(new GameObject("PontosDeTesteLuana").transform, "F3_PortaDoQuartoDaLuana",
                                                  (Vector2)porta.transform.position + new Vector2(0f, -0.8f));
        }
    }

    // ====================================================================
    // TRILHA DAS ARAUCÁRIAS (área ao ar livre)
    // ====================================================================

    const string LETRAS_DA_TRILHA = "E123abcxyzp@";
    static bool BloqueiaNaTrilha(char c) => c == 'F' || c == 'A' || c == 'T' || c == 'X' || c == 'e' || c == 'r';

    // Como cada letra é pintada no chão (GerarChao só conhece neve, trilha, gelo, rochedo e mata)
    static char PinturaDaTrilha(char c)
    {
        if (c == 'F' || c == 'e') return 'T';
        if (c == 'X' || c == '@') return '.';
        if (LETRAS_DA_TRILHA.IndexOf(c) >= 0) return '=';
        return c;
    }

    static Area CriarTrilha(Transform objetosLaFora)
    {
        string[] mapa = LerMapa("trilha", MAPA_TRILHA_PADRAO, LEGENDA_TRILHA);
        int H = mapa.Length, W = 0;
        foreach (string l in mapa) W = Mathf.Max(W, l.Length);
        Vector2 o = OrigemTrilha;

        var raiz = new GameObject("Trilha das araucarias").transform;
        var area = raiz.gameObject.AddComponent<Area>();
        area.id = "trilha";
        area.nome = "Trilha das araucárias";
        area.limiteMinimo = o;
        area.limiteMaximo = o + new Vector2(W, H);
        area.piso = "neve";
        area.fatorLuzLaFora = 0.85f; // a mata fechada deixa passar menos luar

        // Chão pintado em alta definição, com a mesma regra do exterior
        var pintura = new string[H];
        for (int l = 0; l < H; l++)
        {
            var linha = new System.Text.StringBuilder();
            for (int x = 0; x < W; x++) linha.Append(PinturaDaTrilha(x < mapa[l].Length ? mapa[l][x] : 'F'));
            pintura[l] = linha.ToString();
        }
        Sprite chao = GerarChao.GerarArea("trilha", pintura);
        if (chao != null)
        {
            GerarNormais.Atualizar(PastaArte + "/Gerado", 0f, 5f);
            chao = AssetDatabase.LoadAssetAtPath<Sprite>(GerarChao.CaminhoDe("trilha"));
            var chaoObj = new GameObject("Chao");
            chaoObj.transform.SetParent(raiz, false);
            chaoObj.transform.position = o;
            var render = chaoObj.AddComponent<SpriteRenderer>();
            render.sprite = chao;
            if (materialSprite != null) render.sharedMaterial = materialSprite;
            render.sortingLayerID = idCamadaChao;
            render.sortingOrder = 0;
        }

        // Árvores: as da beira da trilha completas (sombra, luar, vento); a mata fechada, mais leve
        var arvores = new GameObject("Arvores").transform;
        arvores.SetParent(raiz, false);
        var marcas = new Dictionary<char, Vector2>();
        var pontosEco = new List<Transform>();
        for (int l = 0; l < H; l++)
        {
            int y = H - 1 - l;
            for (int x = 0; x < mapa[l].Length; x++)
            {
                char c = mapa[l][x];
                Vector2 base_ = o + new Vector2(x + 0.5f, y + 0.15f);
                int sorteio = Mathf.Abs((x * 73856093) ^ (l * 19349663)) % 10;
                // Visão de cima: a árvore "sobe" na tela e cobre as casas acima dela. Uma araucária (5 m de
                // altura, quase 3 de largura) logo abaixo da trilha esconderia o caminho; por isso só entra
                // árvore onde ela não cobre nenhuma casa por onde se anda (a mata continua fechada: a colisão
                // fica em todas as casas F, A e T, e o chão ali é pintado como mata).
                bool cabeAraucaria = !AndaAcima(mapa, x, l, 1, 4), cabePinheiro = !AndaAcima(mapa, x, l, 0, 3);
                bool beira = c == 'A' || c == 'T';
                bool fundo = (c == 'F' || c == 'e') && (x + l) % 2 == 0;
                if (beira || fundo)
                {
                    bool querAraucaria = beira ? c == 'A' : sorteio < 6;
                    Vector2 onde = beira ? base_ : base_ + new Vector2((sorteio - 4.5f) * 0.06f, 0f);
                    if (querAraucaria && cabeAraucaria) ArvoreDaTrilha(true, onde, arvores, beira);
                    else if (cabePinheiro) ArvoreDaTrilha(false, onde, arvores, beira);
                    else if (beira && sorteio < 4)
                    {
                        // logo abaixo do caminho: só uma pedra baixa coberta de neve
                        GameObject pedra = Objeto("Pedra", "Props/rocha", base_, arvores);
                        pedra.transform.localScale = new Vector3(0.75f, 0.75f, 1f);
                        SombraNoChao(pedra, 0.9f, 0.35f);
                    }
                }
                else if (c == 'r')
                {
                    GameObject pedra = Objeto("Pedra", "Props/rocha", base_, arvores);
                    SombraNoChao(pedra, 1.2f, 0.45f);
                    SombraDaLua(pedra, 0.45f);
                }
                if (LETRAS_DA_TRILHA.IndexOf(c) >= 0) marcas[c] = o + new Vector2(x + 0.5f, y + 0.5f);
                if (c == 'e')
                {
                    var ponto = new GameObject("PontoDoEco " + (pontosEco.Count + 1)).transform;
                    ponto.SetParent(raiz, false);
                    ponto.position = o + new Vector2(x + 0.5f, y + 0.5f);
                    pontosEco.Add(ponto);
                }
            }
        }
        area.pontosDoEco = pontosEco.ToArray();

        // Mata fechada: colisão por trechos de cada linha (só a trilha e as clareiras dão passagem)
        var bloqueios = new GameObject("MataFechada").transform;
        bloqueios.SetParent(raiz, false);
        for (int l = 0; l < H; l++)
        {
            string linha = mapa[l].PadRight(W, 'F');
            int x = 0;
            while (x < W)
            {
                if (!BloqueiaNaTrilha(linha[x])) { x++; continue; }
                int fim = x;
                while (fim + 1 < W && BloqueiaNaTrilha(linha[fim + 1])) fim++;
                int n = fim - x + 1;
                var b = new GameObject("Mata");
                b.transform.SetParent(bloqueios, false);
                b.transform.position = o + new Vector2(x + n / 2f, H - 1 - l + 0.5f);
                b.AddComponent<BoxCollider2D>().size = new Vector2(n, 1f);
                x = fim + 1;
            }
        }
        Neblina(raiz, W, H, o, 1.7f); // neblina bem mais densa que lá fora

        // Entrada e saída
        Vector2 entrada = marcas.TryGetValue('E', out Vector2 e) ? e : o + new Vector2(W / 2f, 2.5f);
        Transform chegada = PontoDeChegada("ChegadaNaTrilha", entrada, raiz);
        Porta saida = PortaDeFora("SaidaDaTrilha", entrada + new Vector2(0.5f, -1f), raiz);
        Transform voltaLaFora = PontoDeChegada("VoltaDaTrilha", VoltaDaTrilhaLaFora, objetosLaFora);
        Ligar(saida, voltaLaFora, "Voltar para a pousada");
        Porta entrar = PortaDeFora("EntradaDaTrilha", EntradaDaTrilhaLaFora, objetosLaFora);
        Ligar(entrar, chegada, "Entrar na trilha das araucárias");
        // com colisão no pé da placa: ninguém passa "através" dela
        GameObject placaLaFora = Objeto("PlacaDaTrilha", "Props/placa_quebrada", new Vector2(17.6f, 27.15f), objetosLaFora,
                                        TamanhoBaseDaPlaca, DeslocamentoBaseDaPlaca);
        SombraNoChao(placaLaFora, 0.6f, 0.2f);
        SombraDaLua(placaLaFora, 0.5f);
        LUANA.pontoTesteTrilha = chegada;
        ZonaDeHistoria("ZonaEntradaDaTrilha", raiz, entrada + new Vector2(0f, 1.5f), new Vector2(4f, 3f), LUANA.trilhaEntrada);

        // As três bifurcações: o marco (tronco, pedra, placa), a tira do cachecol e o caminho errado
        char[] marcos = { '1', '2', '3' }, fitas = { 'x', 'y', 'z' }, becos = { 'a', 'b', 'c' };
        string[] imagens = { "Props/tronco", "Props/rocha", "Props/placa_quebrada" };
        // a base de cada marco bloqueia a passagem (sobra caminho dos lados: as clareiras têm 3 ou 4 m)
        Vector2[] bases = { TamanhoBaseDoTronco, TamanhoBaseDaPedra, TamanhoBaseDaPlaca };
        Vector2[] deslocamentos = { DeslocamentoBaseDoTronco, DeslocamentoBaseDaPedra, DeslocamentoBaseDaPlaca };
        for (int i = 0; i < 3; i++)
        {
            if (!marcas.TryGetValue(marcos[i], out Vector2 pos)) { Debug.LogWarning("[Montar o jogo] Falta a bifurcação " + marcos[i] + " no mapa trilha.txt"); continue; }
            GameObject marco = Objeto("Bifurcacao" + (i + 1), imagens[i], pos - new Vector2(0f, 0.35f), raiz, bases[i], deslocamentos[i]);
            if (i == 1) marco.transform.localScale = new Vector3(1.4f, 1.4f, 1f); // a pedra grande
            SombraNoChao(marco, i == 0 ? 1.8f : i == 1 ? 1.6f : 0.6f, 0.4f);
            SombraDaLua(marco, 0.45f);
            ComEtapas(marco, LUANA.bifurcacoes[i], 1.5f, new Vector2(0f, 0.3f));

            if (marcas.TryGetValue(fitas[i], out Vector2 fita))
            {
                var marcaObj = new GameObject("MarcaDoCaio" + (i + 1)).transform;
                marcaObj.SetParent(raiz, false);
                marcaObj.position = fita;
                GameObject tira = Objeto("Cachecol", "Props/cachecol_marca", fita - new Vector2(0f, 0.4f), marcaObj);
                SombraNoChao(tira, 0.4f, 0.15f);
                var mostrar = marcaObj.gameObject.AddComponent<MostrarComFlag>();
                mostrar.flag = "marca_trilha_" + (i + 1);
                mostrar.objetos = new[] { tira };
                Light2D brilho = NovaLuz("Brilho", marcaObj, fita + new Vector2(0f, 0.3f), Light2D.LightType.Point,
                                         new Color(1f, 0.78f, 0.35f), 1.1f, 1.8f);
                SombraDaLuz(brilho, 0f);
                var pulso = brilho.gameObject.AddComponent<BrilhoDePista>();
                pulso.apareceComFlag = "marca_trilha_" + (i + 1);
                pulso.intensidadeMaxima = 1.1f;
                pulso.velocidade = 0.6f;
            }
            if (marcas.TryGetValue(becos[i], out Vector2 beco))
            {
                var errado = new GameObject("CaminhoErrado" + (i + 1), typeof(BoxCollider2D), typeof(TrilhaErrada));
                errado.transform.SetParent(raiz, false);
                errado.transform.position = beco;
                var caixa = errado.GetComponent<BoxCollider2D>();
                caixa.isTrigger = true;
                caixa.size = new Vector2(2.4f, 2.4f);
                var volta = errado.GetComponent<TrilhaErrada>();
                volta.voltarPara = PontoDeChegada("VoltaDaBifurcacao" + (i + 1), pos - new Vector2(0f, 1.1f), raiz);
                volta.legenda = LUANA.voltaDaBifurcacao[i];
            }
        }

        // Pilhas no meio do caminho
        if (marcas.TryGetValue('p', out Vector2 pilhas)) PilhasNoChao(raiz, pilhas);

        // O abrigo velho
        if (marcas.TryGetValue('@', out Vector2 meio))
        {
            Vector2 base_ = meio - new Vector2(0f, 0.5f);
            GameObject abrigo = Objeto("AbrigoVelho", "Props/abrigo_velho", base_, raiz, new Vector2(3.6f, 1.4f), new Vector2(0f, 0.7f));
            SombraNoChao(abrigo, 4.4f, 0.9f);
            SombraDaLua(abrigo, 0.45f);
            SombraProjetada(abrigo, new Vector2(3.6f, 1.4f), new Vector2(0f, 0.7f), false);
            // A área do E fica num objeto na boca da toca: a escolha de "quem está mais perto" usa a posição
            // do objeto, e os amigos que esperam aqui na frente não podem "roubar" o E do abrigo.
            var boca = new GameObject("BocaDoAbrigo");
            boca.transform.SetParent(abrigo.transform, false);
            boca.transform.position = base_ + new Vector2(0f, -0.6f);
            ComEtapas(boca, LUANA.abrigo, 1.9f, Vector2.zero);
            // um brilho frio na boca da toca (gelo lá dentro) e uma respiração que não para
            Light2D gelo = NovaLuz("BrilhoDoGelo", abrigo.transform, base_ + new Vector2(0f, 0.7f), Light2D.LightType.Point,
                                   new Color(0.55f, 0.7f, 1f), 0.55f, 2.6f);
            SombraDaLuz(gelo, 0f);
            SomDoLugar(abrigo, "eco_respira1", 0.35f, 7f, null);
            ZonaDeHistoria("ZonaDoAbrigo", raiz, base_ + new Vector2(0f, -2.4f), new Vector2(7f, 3f), LUANA.abrigoChegada);
        }
        return area;
    }

    // Existe casa por onde se anda nas "linhas" acima de (x, linha), até "alcance" linhas, entre x - largura e x + largura?
    static bool AndaAcima(string[] mapa, int x, int linha, int largura, int alcance)
    {
        for (int k = 1; k <= alcance; k++)
        {
            int l = linha - k;
            if (l < 0) break;
            for (int dx = -largura; dx <= largura; dx++)
            {
                int xx = x + dx;
                if (xx < 0 || xx >= mapa[l].Length) continue;
                if (!BloqueiaNaTrilha(mapa[l][xx])) return true;
            }
        }
        return false;
    }

    static void ArvoreDaTrilha(bool araucaria, Vector2 base_, Transform pai, bool completa)
    {
        GameObject arvore = Objeto(araucaria ? "Araucaria" : "Pinheiro", araucaria ? "Props/araucaria" : "Props/pinheiro", base_, pai);
        SombraNoChao(arvore, araucaria ? 1f : 1.3f, araucaria ? 0.4f : 0.45f);
        if (!completa) return;
        SombraDaLua(arvore, 0.5f);
        arvore.AddComponent<BalancoVento>().amplitude = araucaria ? 0.9f : 0.6f;
        SombraProjetada(arvore, new Vector2(araucaria ? 0.15f : 0.2f, 0f), new Vector2(0f, 0.2f), true);
    }

    // Área invisível que conta um pedaço da história quando o personagem controlado entra (uma vez)
    static void ZonaDeHistoria(string nome, Transform pai, Vector2 centro, Vector2 tamanho, DialogueNode no)
    {
        var zona = new GameObject(nome, typeof(BoxCollider2D), typeof(ZonaGatilho));
        zona.transform.SetParent(pai, false);
        zona.transform.position = centro;
        var caixa = zona.GetComponent<BoxCollider2D>();
        caixa.isTrigger = true;
        caixa.size = tamanho;
        zona.GetComponent<ZonaGatilho>().no = no;
    }
}
