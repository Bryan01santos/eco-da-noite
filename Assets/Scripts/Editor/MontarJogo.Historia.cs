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

// Parte do montador: personagens e história do capítulo 1 (nós de diálogo, ilustrações, sons e cenas nos nós).
public static partial class MontarJogo
{
    // Ilustrações em tela cheia que aparecem atrás do diálogo em momentos da história.
    // Esquerda: arquivo do nó em Assets/Data/Story/Capitulo1. Direita: imagem em Assets/Art/Backgrounds.
    static readonly string[,] ILUSTRACOES =
    {
        { "001_inicio", "bg_pousada_exterior" },
        { "002_intro_luana", "luana_memoria" },
        { "018_eco_cacando", "eco_espreita" },
        { "020_gerador", "bg_casa_gerador" },
        { "021_gerador_ok", "bg_casa_gerador" },
        { "023_gerador_falha", "bg_casa_gerador" },
        { "024_camera", "bg_trilha_araucarias" },
        { "025_camera_foto", "pista_foto_luana" },
        { "027_final_ameaca", "eco_espreita" },
        { "028_final_escolha", "eco_espreita" },
        { "034_amanhecer", "bg_mirante_amanhecer" },
        { "035_pego", "eco_close" },
    };

    // Sons que tocam quando um nó da história aparece (viram o evento "som:..." do nó).
    // Os arquivos ficam em Assets/Resources/Audio.
    static readonly string[,] SONS =
    {
        { "008_apagao", "som:apagao" },
        { "009_a_voz", "som:eco_sussurro" },
        { "018_eco_cacando", "som:susto" },
        { "020_gerador", "som:gerador_partida" },
        { "027_final_ameaca", "som:susto" },
        { "035_pego", "som:susto" },
        { "023_gerador_falha", "som:gerador_falha" },
        { "024_camera", "som:camera_pegar" },
        { "027_final_ameaca", "som:camera_flash" },
        { "027_final_ameaca", "flash" },          // clarão na tela junto com o som do flash
        { "033_final_rafa", "som:camera_flash" },
        { "033_final_rafa", "flash" },
    };

    // Cenas no mapa que acontecem ANTES da fala do nó (campo "Cena Antes").
    // eco_ataca:<personagem> = o Eco sai da escuridão, vai até o amigo e o arrasta para a mata.
    static readonly string[,] CENAS =
    {
        { "033_final_rafa", "eco_ataca:rafa" },   // tempo acabou ou falhou em puxar o Rafa
        { "032_final_correr", "eco_ataca:caio" }, // todo mundo correu para a pousada
    };

    [MenuItem("Eco da Noite/3. Aplicar ilustrações, sons e cenas na história", priority = 3)]
    public static void AplicarIlustracoesMenu()
    {
        ConfigurarImagens();
        int ilustracoes = AplicarIlustracoes();
        int sons = AplicarSons();
        int cenas = AplicarCenas();
        AssetDatabase.SaveAssets();
        EditorUtility.DisplayDialog("História atualizada",
            ilustracoes + " ilustração(ões), " + sons + " som(ns) e " + cenas + " cena(s) aplicados.\n\n" +
            "As listas ficam em MontarJogo.cs (tabelas ILUSTRACOES, SONS e CENAS).", "OK");
    }

    static int AplicarCenas()
    {
        int total = 0;
        for (int i = 0; i < CENAS.GetLength(0); i++)
        {
            DialogueNode no = Carregar(CENAS[i, 0]);
            if (no == null) continue;
            if (no.cenaAntes != CENAS[i, 1])
            {
                no.cenaAntes = CENAS[i, 1];
                EditorUtility.SetDirty(no);
            }
            total++;
        }
        return total;
    }

    static int AplicarSons()
    {
        int total = 0;
        for (int i = 0; i < SONS.GetLength(0); i++)
        {
            DialogueNode no = Carregar(SONS[i, 0]);
            string evento = SONS[i, 1];
            if (no == null) continue;
            if (JaTemEvento(no.evento, evento)) { total++; continue; } // já tem
            no.evento = string.IsNullOrEmpty(no.evento) ? evento : no.evento + "; " + evento;
            EditorUtility.SetDirty(no);
            total++;
        }
        return total;
    }

    static bool JaTemEvento(string eventos, string evento)
    {
        if (string.IsNullOrEmpty(eventos)) return false;
        foreach (string e in eventos.Split(';')) if (e.Trim() == evento) return true;
        return false;
    }

    static int AplicarIlustracoes()
    {
        int total = 0;
        for (int i = 0; i < ILUSTRACOES.GetLength(0); i++)
        {
            DialogueNode no = Carregar(ILUSTRACOES[i, 0]);
            Sprite imagem = Imagem("Backgrounds/" + ILUSTRACOES[i, 1]);
            if (no == null || imagem == null) continue;
            no.fundo = imagem;
            EditorUtility.SetDirty(no);
            total++;
        }
        return total;
    }

    [MenuItem("Eco da Noite/4. Mostrar pasta da história", priority = 20)]
    public static void MostrarHistoria()
    {
        var pasta = AssetDatabase.LoadAssetAtPath<Object>(PastaHistoria);
        if (pasta == null) { EditorUtility.DisplayDialog("Eco da Noite", "Rode primeiro \"1. Montar o jogo\".", "OK"); return; }
        Selection.activeObject = pasta;
        EditorGUIUtility.PingObject(pasta);
    }

    // ====================================================================
    // PERSONAGENS
    // ====================================================================

    static Dictionary<string, CharacterData> CriarPersonagens()
    {
        Pasta(PastaPersonagens);
        // id, nome exibido, cor-assinatura (versão clara, para ler sobre o fundo escuro),
        // tratamento (como os mais velhos chamam: o {guria} dos textos)
        var fichas = new[]
        {
            new[] { "lena", "Lena", "#C4505C", "guria" },
            new[] { "caio", "Caio", "#D8A63A", "guri" },
            new[] { "rafa", "Rafa", "#3FA9B3", "guri" },
            new[] { "bia",  "Bia",  "#AE9DD0", "guria" },
            new[] { "valdir", "Seu Valdir", "#A3B37A", "seu" }, // zelador da pousada (não jogável)
        };

        var elenco = new Dictionary<string, CharacterData>();
        foreach (string[] ficha in fichas)
        {
            string caminho = PastaPersonagens + "/" + ficha[0] + ".asset";
            var personagem = AssetDatabase.LoadAssetAtPath<CharacterData>(caminho);
            if (personagem == null) // só preenche na primeira vez, para não apagar edições do grupo
            {
                personagem = ScriptableObject.CreateInstance<CharacterData>();
                personagem.id = ficha[0];
                personagem.nome = ficha[1];
                personagem.cor = Hex(ficha[2]);
                AssetDatabase.CreateAsset(personagem, caminho);
            }
            personagem.tratamento = ficha[3];
            AtribuirRetratos(personagem); // (também marca a ficha como alterada)
            elenco[personagem.id] = personagem;
        }
        return elenco;
    }

    static int AtribuirRetratos(CharacterData p)
    {
        int encontrados = 0;
        Sprite s;
        if ((s = Imagem("Portraits/" + p.id + "_neutro")) != null) { p.retratoNeutro = s; encontrados++; }
        if ((s = Imagem("Portraits/" + p.id + "_medo")) != null) { p.retratoMedo = s; encontrados++; }
        if ((s = Imagem("Portraits/" + p.id + "_determinado")) != null) { p.retratoDeterminado = s; encontrados++; }
        if ((s = Imagem("Portraits/" + p.id + "_triste")) != null) { p.retratoTriste = s; encontrados++; }
        EditorUtility.SetDirty(p);
        return encontrados;
    }

    // ====================================================================
    // HISTÓRIA DO CAPÍTULO 1
    // Escolha comum, efeito mariposa, consequência tardia (flag testada depois),
    // opção que só aparece se o jogador descobriu algo jogando, escolha com tempo,
    // ação rápida, mortes e finais diferentes.
    // ====================================================================

    class Construtor
    {
        public readonly List<DialogueNode> nos = new List<DialogueNode>();

        public DialogueNode No(string id, CharacterData falante, string texto,
                               Expressao expressao = Expressao.Neutro, Sprite fundo = null)
        {
            string caminho = PastaHistoria + "/" + (nos.Count + 1).ToString("000") + "_" + id + ".asset";
            var no = ScriptableObject.CreateInstance<DialogueNode>();
            no.falante = falante;
            no.texto = texto;
            no.expressao = expressao;
            no.fundo = fundo;
            nos.Add(no);
            AssetDatabase.CreateAsset(no, caminho);
            return no;
        }

        public static void Sequencia(params DialogueNode[] lista)
        {
            for (int i = 0; i < lista.Length - 1; i++) lista[i].proximo = lista[i + 1];
        }

        public static Choice Opcao(string texto, DialogueNode destino, string flag = null, string aviso = null, string exige = null)
        {
            return new Choice { texto = texto, destino = destino, flagQueAtiva = flag, avisoMariposa = aviso, flagNecessaria = exige };
        }
    }

    static DialogueNode Carregar(string arquivo) => AssetDatabase.LoadAssetAtPath<DialogueNode>(PastaHistoria + "/" + arquivo + ".asset");

    static Historia CriarHistoria(Dictionary<string, CharacterData> elenco)
    {
        // Se a história já existe, não sobrescreve o que o grupo escreveu
        if (Carregar("001_inicio") != null)
        {
            return new Historia
            {
                abertura = Carregar("001_inicio"),
                gerador = Carregar("020_gerador"),
                camera = Carregar("024_camera"),
                final = Carregar("026_final_bia"),
                pego = Carregar("035_pego"),
            };
        }

        Pasta(PastaHistoria);
        var h = new Construtor();
        CharacterData lena = elenco["lena"], caio = elenco["caio"], rafa = elenco["rafa"], bia = elenco["bia"];
        Sprite exterior = Imagem("Backgrounds/bg_pousada_exterior");
        Sprite mirante = Imagem("Backgrounds/bg_mirante_amanhecer");

        // ---------- Abertura (001 a 019) ----------
        var inicio = h.No("inicio", null, "Morro da Geada, Serra Catarinense. 22h. Pela segunda vez em décadas, neva.", fundo: exterior);
        var luana = h.No("intro_luana", null, "Há um ano, na primeira nevasca, Luana Duarte desapareceu na trilha das araucárias. Nunca encontraram nada.", fundo: exterior);
        var encontro = h.No("intro_fogueira", null, "Hoje, a irmã dela reuniu os amigos em volta da fogueira, em frente à pousada da família.");
        var s1 = h.No("fogueira_lena", lena, "Obrigada por virem. Eu não ia aguentar passar essa noite sozinha.", Expressao.Triste);
        var s2 = h.No("fogueira_rafa", rafa, "Eu trouxe a câmera. Uma foto por Luana, combinado?");
        var s3 = h.No("fogueira_caio", caio, "Eu ainda acho que voltar aqui foi uma péssima ideia.");
        var s4 = h.No("fogueira_bia", bia, "O Seu Valdir pediu pra ninguém sair da luz depois que escurecer. Coisa de lenda da serra, ele disse.");
        var apagao = h.No("apagao", null, "As luzes da pousada piscam. E se apagam. Só a fogueira continua acesa.");
        apagao.evento = "apagao";
        var voz = h.No("a_voz", null, "Da mata, uma voz chama: “Lena... me ajuda...”");
        var reconhece = h.No("lena_reconhece", lena, "Essa voz... é a Luana!", Expressao.Medo);

        var escolhaVoz = h.No("escolha_voz", lena, "O que você faz?", Expressao.Medo);
        var respondeu = h.No("respondeu", null, "A voz para. Depois, uma risada baixa, com a mesma voz, se espalha entre as araucárias.");
        var silencio1 = h.No("silencio_bia", bia, "Não responde. Seja o que for, não responde.", Expressao.Medo);
        var silencio2 = h.No("silencio_voz", null, "A voz chama mais duas vezes. Depois, silêncio.");
        escolhaVoz.escolhas.Add(Construtor.Opcao("Responder: “Luana?! Eu tô aqui!”", respondeu, "respondeu_voz", "Alguma coisa na mata ouviu você."));
        escolhaVoz.escolhas.Add(Construtor.Opcao("Ficar em silêncio", silencio1, "ficou_em_silencio", "Às vezes, o silêncio protege."));

        var g1 = h.No("plano_caio", caio, "Sem luz a gente não passa a noite. O gerador fica na casinha atrás da pousada, a nordeste.", Expressao.Determinado);
        var g2 = h.No("plano_lena", lena, "Eu vou. Vocês ficam juntos perto do fogo.", Expressao.Determinado);
        var g3 = h.No("plano_bia", bia, "Leva a lanterna. E não corre: na neve, tudo faz barulho.");
        g3.evento = "objetivo:Ligue o gerador na casinha a nordeste";
        g3.seTiverFlag = "respondeu_voz"; // consequência da escolha da voz
        var ecoCaca = h.No("eco_cacando", null, "Entre as araucárias, algo muito alto se move. Ele sabe o seu nome.");
        ecoCaca.evento = "eco_cacando";
        var ecoPatrulha = h.No("eco_patrulha", null, "Lá longe, na trilha, um vulto alto atravessa a neve devagar.");
        ecoPatrulha.evento = "eco_patrulha";

        // ---------- Gerador (020 a 023) ----------
        var gerador = h.No("gerador", null, "Você puxa a corda de partida do gerador. Ela está dura de frio.");
        var geradorOk = h.No("gerador_ok", null, "O motor ronca alto. As luzes da pousada voltam a acender.");
        geradorOk.ativarFlag = "gerador_ligado";
        geradorOk.evento = "luzes_voltam; barulho_gerador; objetivo:Volte para a fogueira";
        geradorOk.avisoMariposa = "O barulho do motor atraiu alguma coisa.";
        var geradorOk2 = h.No("gerador_lena", lena, "Esse barulho dá pra ouvir de longe. Preciso voltar. Agora.", Expressao.Medo);
        var geradorFalha = h.No("gerador_falha", null, "A corda escapa dos seus dedos congelados. Tente de novo.");
        gerador.temAcaoRapida = true;
        gerador.toquesNecessarios = 8;
        gerador.tempoAcaoRapida = 4f;
        gerador.seConseguir = geradorOk;
        gerador.seFalhar = geradorFalha;

        // ---------- Pista: câmera da Luana (024 a 025) ----------
        var camera = h.No("camera", null, "Uma câmera instantânea, meio enterrada na neve. É da Luana.");
        camera.ativarFlag = "camera_luana";
        camera.avisoMariposa = "Pista encontrada: a câmera da Luana.";
        var camera2 = h.No("camera_foto", lena, "Tem uma foto dentro. Ela, sorrindo. E atrás dela, entre as árvores, uma coisa alta e pálida.", Expressao.Triste);

        // ---------- Final na fogueira (026 a 034) ----------
        var f1 = h.No("final_bia", bia, "Lena! Você conseguiu!");
        var f2 = h.No("final_ameaca", null, "Atrás de vocês, a neve range. Rafa se vira com a câmera erguida, e o flash ilumina uma figura a três passos dele.");
        var f3 = h.No("final_escolha", lena, "Decida rápido!", Expressao.Medo);
        var puxar = h.No("final_puxar", null, "Lena agarra o capuz do Rafa e puxa com toda a força.");
        var salvou = h.No("final_salvou", null, "Rafa cai sentado ao lado da fogueira. A criatura para no limite da luz do fogo... e recua para a mata.");
        var luz = h.No("final_luz", null, "A lanterna acerta a crosta de gelo do rosto. A criatura recua, gritando com a voz da Luana, e some entre as araucárias.");
        var correr = h.No("final_correr", null, "Vocês correm para a porta da pousada. Caio escorrega no gelo da varanda. Quando você olha para trás, ele não está mais lá.");
        var rafaMorre = h.No("final_rafa", null, "A mão longa fecha sobre o ombro do Rafa. A câmera cai na neve, ainda disparando o flash.");
        var amanhecer = h.No("amanhecer", null, "6h. A neve para. O sol nasce sobre o mar de nuvens do Morro da Geada.", fundo: mirante);

        f3.tempoLimite = 6f;
        f3.seTempoAcabar = rafaMorre;
        f3.escolhas.Add(Construtor.Opcao("Puxar o Rafa para perto do fogo", puxar));
        // Esta opção só aparece se o jogador DESCOBRIU, jogando, que a luz afasta o Eco
        f3.escolhas.Add(Construtor.Opcao("Apontar a lanterna para a criatura", luz, exige: "sabe_da_luz"));
        f3.escolhas.Add(Construtor.Opcao("Todo mundo para dentro da pousada!", correr));

        puxar.temAcaoRapida = true;
        puxar.toquesNecessarios = 6;
        puxar.tempoAcaoRapida = 3f;
        puxar.seConseguir = salvou;
        puxar.seFalhar = rafaMorre;

        rafaMorre.matarPersonagem = rafa;
        rafaMorre.avisoMariposa = "Rafa morreu.";
        correr.matarPersonagem = caio;
        correr.avisoMariposa = "Caio morreu.";
        amanhecer.ehFinal = true;

        // ---------- A criatura alcançou a Lena (035) ----------
        var pego = h.No("pego", null, "Uma mão gelada fecha sobre o seu ombro. No seu ouvido, a voz da Luana sussurra: “Achei você.”");
        pego.matarPersonagem = lena;
        pego.avisoMariposa = "Lena morreu.";
        pego.ehFinal = true;

        // ---------- Ligações ----------
        Construtor.Sequencia(inicio, luana, encontro, s1, s2, s3, s4, apagao, voz, reconhece, escolhaVoz);
        Construtor.Sequencia(respondeu, g1);
        Construtor.Sequencia(silencio1, silencio2, g1);
        Construtor.Sequencia(g1, g2, g3, ecoPatrulha); // "proximo" do g3 = patrulha calma
        g3.entaoIrPara = ecoCaca;                       // com a flag respondeu_voz = criatura caçando
        Construtor.Sequencia(geradorOk, geradorOk2);
        Construtor.Sequencia(camera, camera2);
        Construtor.Sequencia(f1, f2, f3);
        Construtor.Sequencia(salvou, amanhecer);
        Construtor.Sequencia(luz, amanhecer);
        Construtor.Sequencia(correr, amanhecer);
        Construtor.Sequencia(rafaMorre, amanhecer);

        foreach (DialogueNode no in h.nos) EditorUtility.SetDirty(no);
        AssetDatabase.SaveAssets();

        return new Historia { abertura = inicio, gerador = gerador, camera = camera, final = f1, pego = pego };
    }
}
