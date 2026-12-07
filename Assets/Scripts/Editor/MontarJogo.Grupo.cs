using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Parte do montador: o GRUPO (expansão de 30/11). Lena, Bia e Rafa jogáveis.
//
//   CriarJogavel   monta um personagem controlável: corpo, movimento, inventário, luz pessoal,
//                  pegadas, respiração e a área "Ajuda" (chegar perto de um amigo e apertar E).
//   Nós do grupo   Assets/Data/Story/Grupo (reescritos a cada montagem, como os do ato do gerador):
//     div_   o grupo se divide depois do aviso da criatura (nós 018/019) e o TAB é liberado;
//     amg_   ajuda entre amigos: tratar um ferido com o kit da Bia, entregar os itens;
//     pego_  o Eco alcança a Bia ou o Rafa: leva o amigo e o controle volta para a Lena;
//            a Lena tem UMA segunda chance (pego_lena_*: ação rápida para se soltar, sai ferida);
//     fim_   chegada na fogueira com o gerador ligado: reúne quem está vivo e segue para o final
//            (com desvios para quando a Bia ou o Rafa já morreram);
//     perda_ quem morreu levava uma peça do gerador: o jogo avisa que não tem mais conserto;
//     caio_/esc_  falar com o Caio na fogueira: desistir do gerador e esperar o amanhecer no escuro
//            (o ramo "noite no escuro": nenhuma peça perdida deixa o jogo sem saída);
//     cfs_   a confissão do Caio (decisão crucial da Lena: perdoar, confrontar ou exigir a verdade),
//            que muda o ataque final e o epílogo;
//     cons_  conselhos do Caio conforme o momento da história;
//     amg_   os amigos reagem ao que está acontecendo (dicas, avisos, o kit, o código do cadeado).
public static partial class MontarJogo
{
    const string PastaGrupo = PastaDados + "/Story/Grupo";

    class Grupo
    {
        public DialogueNode finalEntrada;
        public readonly Dictionary<string, List<InteracaoPorEtapa.Etapa>> ajuda = new Dictionary<string, List<InteracaoPorEtapa.Etapa>>();
        public readonly Dictionary<string, DialogueNode> pego = new Dictionary<string, DialogueNode>();
        public List<InteracaoPorEtapa.Etapa> pistaCamera;
        public List<InteracaoPorEtapa.Etapa> caio;
        public DialogueNode segundaChance; // 1ª vez que o Eco alcança a Lena
    }

    static Grupo GRUPO;

    static DialogueNode NoGrupo(string id, CharacterData falante, string texto, Expressao expressao = Expressao.Neutro) =>
        NoEm(PastaGrupo, id, falante, texto, expressao);

    // Liga um nó do capítulo 1 a um nó novo sem apagar o que o grupo escreveu: só preenche o "próximo"
    // se estiver vazio (ou se já apontava para um nó do Grupo, de uma montagem anterior).
    static void Continuar(string arquivoCapitulo1, DialogueNode destino)
    {
        DialogueNode no = Carregar(arquivoCapitulo1);
        if (no == null) { Debug.LogWarning("[Montar o jogo] Nó não encontrado: " + arquivoCapitulo1); return; }
        if (no.proximo != null && AssetDatabase.GetAssetPath(no.proximo) != AssetDatabase.GetAssetPath(destino) &&
            !AssetDatabase.GetAssetPath(no.proximo).StartsWith(PastaGrupo))
        {
            Debug.LogWarning("[Montar o jogo] " + arquivoCapitulo1 + " já continua em outro nó; a divisão do grupo não foi ligada.");
            return;
        }
        no.proximo = destino;
        EditorUtility.SetDirty(no);
    }

    // Chamado em CriarCenaJogo, depois do ato do gerador (usa os itens dele)
    static Grupo CriarNosDoGrupo(Historia historia)
    {
        var g = new Grupo();
        CharacterData lena = Ficha("lena"), bia = Ficha("bia"), rafa = Ficha("rafa"), caio = Ficha("caio");
        Sprite espreita = Imagem("Backgrounds/eco_espreita");

        // ===== O grupo se divide (logo depois do aviso da criatura) =====
        var d1 = NoGrupo("div_01_bia", bia, "Espera. O Seu Valdir escorregou na varanda hoje à tarde e tá de cama lá dentro, sozinho no escuro. Eu vou ver ele.", Expressao.Determinado);
        var d2 = NoGrupo("div_02_rafa", rafa, "E eu não fico parado aqui esperando aquela coisa. A câmera tem flash. Se ela chegar perto, eu disparo na cara dela.", Expressao.Medo);
        var d3 = NoGrupo("div_03_caio", caio, "Eu fico com o fogo. Se ele apagar, ninguém acha o caminho de volta.");
        var d4 = NoGrupo("div_04_lena", lena, "Então ninguém se arrisca à toa. A gente se encontra aqui.", Expressao.Determinado);
        var d5 = NoGrupo("div_05_tab", null, "O grupo se divide. Aperte TAB para trocar entre Lena, Bia e Rafa. Quem fica para trás espera parado onde está.");
        Construtor.Sequencia(d1, d2, d3, d4, d5);
        Faz(d5, Consequencia.Flag("troca_livre"));
        Continuar("018_eco_cacando", d1);
        Continuar("019_eco_patrulha", d1);

        // ===== Ajuda entre amigos (área "Ajuda" de cada jogável) =====
        // Cada amigo fala conforme o momento (a primeira fala da lista cujas condições valem) e,
        // depois da fala, aparecem as opções: tratar com o kit, entregar os itens ou seguir em frente.
        ItemData kit = ATO.kit;
        var kitComBia = new Condicao { tipo = TipoCondicao.TemItem, item = kit, personagem = bia };
        var falas = new Dictionary<string, List<KeyValuePair<DialogueNode, Condicao[]>>>();
        DialogueNode tratarAtivo = NosBiaTrataQuemChegou(bia, lena, rafa, kit);
        // Bia: a enfermeira do grupo
        Fala(falas, "bia", "amg_bia_01_ferido", "Você se machucou. Senta aqui, deixa eu ver isso.", Expressao.Determinado,
             Condicao.Ferido(null), kitComBia);
        Fala(falas, "bia", "amg_bia_02_valdir", "O Seu Valdir tá sozinho no quarto dos fundos da pousada, com a perna machucada. Me deixa ir cuidar dele: aperta TAB e me leva até lá.", Expressao.Determinado,
             Condicao.SemFlag("bia_cuidou_valdir"), Condicao.SemFlag("gerador_ligado"));
        Fala(falas, "bia", "amg_bia_03_sedativo", "Eu dei o sedativo pro Seu Valdir... Ele apagou falando alguma coisa do painel. Tem algum cuidado naquele gerador que ele não terminou de contar.", Expressao.Medo,
             Condicao.Flag("deu_sedativo"), Condicao.SemFlag("dica_chave_geral"), Condicao.SemFlag("gerador_ligado"));
        Fala(falas, "bia", "amg_bia_04_kit", "Ainda tenho o kit. Um só. Se alguém se machucar, me chama antes de qualquer coisa.", Expressao.Neutro,
             kitComBia, Condicao.SemFlag("gerador_ligado"));
        Fala(falas, "bia", "amg_bia_05_caio", "O Caio tá estranho desde que a gente chegou. Olha pra mata como se esperasse alguém sair dela.", Expressao.Triste,
             Condicao.SemFlag("caio_confessou"), Condicao.Vivo(caio));
        Fala(falas, "bia", "amg_bia_06", "Eu tô bem. Só... não demora lá fora, tá?", Expressao.Neutro);
        // Rafa: a câmera e o flash
        Fala(falas, "rafa", "amg_rafa_01_codigo", "Código riscado na madeira? No escuro ninguém lê. No clarão do flash, qualquer risco aparece. Me leva até o armário da casinha (TAB) e aperta F.", Expressao.Determinado,
             Condicao.Flag("valdir_conversa2"), Condicao.SemFlag("armario_aberto"), Condicao.SemFlag("codigo_cadeado"));
        Fala(falas, "rafa", "amg_rafa_02_foto", "Três, um, sete. Tá na foto. Dá pra abrir aquele armário sem fazer barulho nenhum.", Expressao.Determinado,
             Condicao.Flag("codigo_cadeado"), Condicao.SemFlag("armario_aberto"));
        Fala(falas, "rafa", "amg_rafa_03_eco", "Eu tenho a foto dela. Quando amanhecer, ninguém vai dizer que a gente inventou.", Expressao.Determinado,
             Condicao.Flag("foto_do_eco"));
        Fala(falas, "rafa", "amg_rafa_04_radio", "Você respondeu a voz no rádio?! Ela sabe onde a gente tá agora...", Expressao.Medo,
             Condicao.Flag("respondeu_radio"), Condicao.SemFlag("gerador_ligado"));
        Fala(falas, "rafa", "amg_rafa_05_flash", "Se aquela coisa chegar perto, me chama. Um clarão desses deixa ela cega uns segundos.", Expressao.Neutro,
             Condicao.SemFlag("gerador_ligado"));
        Fala(falas, "rafa", "amg_rafa_06", "O filme é pouco. Não vou desperdiçar nenhuma foto.", Expressao.Neutro);
        // Lena: o que pesa nela
        Fala(falas, "lena", "amg_lena_01_caio", "O Caio me contou o que aconteceu na trilha, com a Luana. Depois a gente fala disso.", Expressao.Triste,
             Condicao.Flag("caio_confessou"));
        Fala(falas, "lena", "amg_lena_02_choque", "Minha mão ainda formiga. Aquele painel quase me derrubou.", Expressao.Medo,
             Condicao.Flag("levou_choque"), Condicao.Ferido(lena));
        Fala(falas, "lena", "amg_lena_03", "A gente vai sair dessa. Junto.", Expressao.Determinado);

        string[] ids = { "lena", "bia", "rafa" };
        foreach (string id in ids)
        {
            CharacterData x = Ficha(id);
            var lista = falas[id];
            DialogueNode a0 = lista[lista.Count - 1].Key; // a fala padrão (sem condições) fica no fim
            for (int i = 0; i < lista.Count - 1; i++) Desviar(a0, lista[i].Key.name, lista[i].Key, lista[i].Value);
            var tratar = NoGrupo("amg_" + id + "_tratar", null, "Bia abre o kit, limpa o ferimento e enfaixa com firmeza. Não é hospital, mas segura a noite.");
            var tratar2 = NoGrupo("amg_" + id + "_tratar2", x, id == "lena" ? "Obrigada, Bia. De verdade." : "Valeu, Bia. Tô te devendo uma.");
            tratar.proximo = tratar2;
            Faz(tratar, Consequencia.Curar(x), Consequencia.Tirar(ATO.kit), Consequencia.Flag("kit_usado"), Consequencia.Flag("kit_em_" + id));
            tratar.avisoMariposa = "Bia usou o único kit em " + x.nome + ".";
            var entregar = NoGrupo("amg_" + id + "_entregar", null, "Você entrega tudo o que estava carregando.");
            Faz(entregar, Consequencia.Entregar(x));
            // As mesmas opções depois de qualquer fala deste amigo
            foreach (var par in lista)
            {
                DialogueNode fala = par.Key;
                Opcao(fala, "Tratar o ferimento de " + x.nome + " com o kit (só dá uma vez)", tratar,
                      Condicao.Ativo(bia), Condicao.Item(ATO.kit), Condicao.Ferido(x));
                if (id == "bia") // a Bia trata quem chegou ferido até ela
                    Opcao(fala, "Deixar a Bia tratar o seu ferimento (o kit só dá uma vez)", tratarAtivo,
                          Condicao.Ferido(null), kitComBia);
                Opcao(fala, "Entregar os seus itens", entregar, Condicao.AlgoParaEntregar());
                Opcao(fala, "Nada. Vamos em frente.", null);
            }

            g.ajuda[id] = new List<InteracaoPorEtapa.Etapa>
            {
                Etapa("Cuidar de " + x.nome, a0, Condicao.NaoAtivo(x), Condicao.Ativo(bia), Condicao.Item(ATO.kit), Condicao.Ferido(x)),
                Etapa("Falar com " + x.nome, a0, Condicao.NaoAtivo(x)),
            };
        }

        // ===== O Eco alcança a Bia ou o Rafa =====
        var pBia = NoGrupo("pego_bia", null, "A mão longa fecha sobre o ombro da Bia. Ela grita o nome da Lena uma vez. Depois, só o vento entre as araucárias.");
        pBia.cenaAntes = "eco_leva:bia";
        pBia.matarPersonagem = bia;
        pBia.avisoMariposa = "Bia morreu.";
        Faz(pBia, Consequencia.Controlar(lena));
        var pBia2 = NoGrupo("pego_bia_lena", lena, "Bia...", Expressao.Triste);
        pBia.proximo = pBia2;
        g.pego["bia"] = pBia;

        var pRafa = NoGrupo("pego_rafa", null, "A câmera do Rafa dispara uma última vez quando ele cai na neve. No clarão, a criatura arrasta ele para a mata.");
        pRafa.cenaAntes = "eco_leva:rafa";
        pRafa.matarPersonagem = rafa;
        pRafa.avisoMariposa = "Rafa morreu.";
        pRafa.evento = "som:camera_flash; flash";
        Faz(pRafa, Consequencia.Controlar(lena));
        var pRafa2 = NoGrupo("pego_rafa_lena", lena, "Rafa...", Expressao.Triste);
        pRafa.proximo = pRafa2;
        g.pego["rafa"] = pRafa;

        // ===== Segunda chance: a PRIMEIRA vez que o Eco alcança a Lena =====
        // Antes era fim de jogo na hora (e a história recomeçava do zero). Agora: ação rápida para se soltar.
        // Conseguiu: a Lena escapa FERIDA (anda mais devagar até a Bia tratar), o Eco é empurrado para longe
        // e fica atordoado, e a flag escapou_do_eco garante que não haverá outra chance.
        // Falhou: o nó 035 (a criatura pega a Lena, fim de jogo).
        var agarrada = NoGrupo("pego_lena_agarrada", null,
            "Uma mão gelada agarra o capuz da Lena por trás e puxa. As unhas atravessam o casaco.");
        agarrada.fundo = Imagem("Backgrounds/eco_close");
        agarrada.evento = "som:susto";
        agarrada.temAcaoRapida = true;
        agarrada.toquesNecessarios = 7;
        agarrada.tempoAcaoRapida = 3.5f;
        var escapou = NoGrupo("pego_lena_escapou", null,
            "Lena se debate, o casaco rasga e ela cai livre na neve. A criatura recua, guinchando com a voz da Luana.");
        escapou.avisoMariposa = "Lena escapou, mas se feriu. Não haverá outra chance.";
        Faz(escapou, Consequencia.Ferir(), Consequencia.Flag("escapou_do_eco"), Consequencia.Disparar("eco_repelido"));
        var escapou2 = NoGrupo("pego_lena_escapou_fala", lena, "Ele ouviu os meus passos... Devagar perto dele. E a luz, a luz!", Expressao.Medo);
        escapou.proximo = escapou2;
        agarrada.seConseguir = escapou;
        agarrada.seFalhar = Carregar("035_pego");
        g.segundaChance = agarrada;

        // ===== Volta à fogueira com o gerador ligado: o grupo se reúne e o final começa =====
        DialogueNode c026 = Carregar("026_final_bia"), c027 = Carregar("027_final_ameaca"), c031 = Carregar("031_final_luz"),
                     c032 = Carregar("032_final_correr"), c034 = Carregar("034_amanhecer");

        var f0 = NoGrupo("fim_00_reunir", null, "As janelas da pousada brilham de novo. Um a um, vocês voltam para a fogueira.");
        var f1 = NoGrupo("fim_01_sem_bia", null, "As janelas da pousada brilham de novo. Na fogueira, Caio e Rafa esperam por você. Ninguém fala da Bia.");
        var f2 = NoGrupo("fim_02_sem_rafa", null, "As janelas da pousada brilham de novo. Na fogueira, Caio e Bia esperam por você. Ninguém fala do Rafa.");
        var f3 = NoGrupo("fim_03_sozinhos", null, "As janelas da pousada brilham de novo. Na fogueira, só o Caio espera por você.");
        foreach (DialogueNode f in new[] { f0, f1, f2, f3 }) f.evento = "reunir_grupo";
        Desviar(f0, "Bia e Rafa morreram", f3, Condicao.Morto(bia), Condicao.Morto(rafa));
        Desviar(f0, "Rafa morreu", f2, Condicao.Morto(rafa));
        Desviar(f0, "Bia morreu", f1, Condicao.Morto(bia));
        f0.proximo = c026; // "Lena! Você conseguiu!" e o final de sempre
        f1.proximo = c027; // o ataque ao Rafa, sem a fala da Bia

        // Sem o Rafa: a criatura vem pelo Caio
        var f10 = NoGrupo("fim_10_ameaca_caio", null, "Atrás de vocês, a neve range. Caio se vira devagar: a três passos dele, uma figura alta e pálida chama o nome dele com a voz da Luana.");
        f10.fundo = espreita;
        f10.evento = "som:susto";
        var f11 = NoGrupo("fim_11_escolha", lena, "Decida rápido!", Expressao.Medo);
        f11.fundo = espreita;
        var f12 = NoGrupo("fim_12_puxar", null, "Lena agarra o braço do Caio e puxa com toda a força.");
        var f13 = NoGrupo("fim_13_salvou", null, "Caio cai sentado ao lado da fogueira. A criatura para no limite da luz do fogo... e recua para a mata.");
        var f14 = NoGrupo("fim_14_caio", null, "A mão longa fecha sobre o ombro do Caio. Ele ainda tenta se segurar no tronco, mas a neve escorrega.");
        f14.cenaAntes = "eco_ataca:caio";
        f14.matarPersonagem = caio;
        f14.avisoMariposa = "Caio morreu.";
        f2.proximo = f10;
        f3.proximo = f10;
        f10.proximo = f11;
        f11.tempoLimite = 6f;
        f11.seTempoAcabar = f14;
        // Se a Lena perdoou o Caio (ou ele prometeu contar a verdade), ele consegue não ir até a voz
        var f15 = NoGrupo("fim_15_nao_e_ela", lena, "Caio! Não é a Luana! Você sabe que não é!", Expressao.Determinado);
        f15.fundo = espreita;
        var f16 = NoGrupo("fim_16_caio_fica", null, "Caio fecha os olhos e não se mexe. A voz da Luana chama o nome dele mais uma vez... e ele não vai. A criatura para no limite da luz do fogo e recua para a mata.");
        Faz(f16, Consequencia.Flag("caio_resistiu"));
        f15.proximo = f16;
        f16.proximo = c034;
        var gritar = Construtor.Opcao("Gritar: \"Caio, não é a Luana!\"", f15);
        gritar.condicoes = new List<Condicao> { Condicao.Flag("caio_confessou"), Condicao.SemFlag("caio_confrontado") };
        f11.escolhas.Add(gritar);
        // Quem ouviu a criatura no abrigo velho também pode gritar (capítulo "O que a Luana viu")
        var f15b = NoGrupo("fim_15b_ouvi_no_abrigo", lena, "Caio! Não é a Luana! Eu ouvi essa coisa dizer, lá no abrigo!", Expressao.Determinado);
        f15b.fundo = espreita;
        f15b.proximo = f16;
        var gritarAbrigo = Construtor.Opcao("Gritar: \"Caio, não é a Luana! Ela mesma me disse!\"", f15b);
        gritarAbrigo.condicoes = new List<Condicao> { Condicao.Flag("sabe_que_nao_e_luana"), Condicao.SemFlag("caio_confessou"), Condicao.SemFlag("caio_confrontado") };
        f11.escolhas.Add(gritarAbrigo);
        var gritarAbrigo2 = Construtor.Opcao("Gritar: \"Caio, não é a Luana! Ela mesma me disse!\"", f15b);
        gritarAbrigo2.condicoes = new List<Condicao> { Condicao.Flag("sabe_que_nao_e_luana"), Condicao.Flag("caio_confrontado") };
        f11.escolhas.Add(gritarAbrigo2);
        f11.escolhas.Add(Construtor.Opcao("Puxar o Caio para perto do fogo", f12));
        f11.escolhas.Add(Construtor.Opcao("Apontar a lanterna para a criatura", c031, exige: "sabe_da_luz"));
        f11.escolhas.Add(Construtor.Opcao("Todo mundo para dentro da pousada!", c032));
        f12.temAcaoRapida = true;
        f12.toquesNecessarios = 6;
        f12.tempoAcaoRapida = 3f;
        f12.seConseguir = f13;
        f12.seFalhar = f14;
        // Confrontado, o Caio hesita: quer ir até a voz, e puxar ele fica mais difícil
        var f12b = NoGrupo("fim_12b_puxar_hesita", null, "Lena agarra o braço do Caio, mas ele resiste: os olhos presos na figura que fala com a voz da Luana. \"Eu deixei ela lá uma vez...\"");
        f12b.temAcaoRapida = true;
        f12b.toquesNecessarios = 9;
        f12b.tempoAcaoRapida = 3f;
        f12b.seConseguir = f13;
        f12b.seFalhar = f14;
        Desviar(f12, "A Lena confrontou o Caio: ele hesita", f12b, Condicao.Flag("caio_confrontado"));
        f13.proximo = c034;
        f14.proximo = c034;
        g.finalEntrada = f0;

        // ===== Uma peça do gerador foi junto com quem a criatura levou =====
        // Cada nó só aparece se a peça se perdeu; se não, o desvio pula para a próxima verificação.
        var perdaFusivel = NoGrupo("perda_01_fusivel", null, "O fusível estava com quem a criatura levou. Sem ele, o gerador não liga mais.");
        var perdaVela = NoGrupo("perda_02_vela", null, "A vela de ignição estava com quem a criatura levou. Sem ela, o gerador não liga mais.");
        var perdaChaveVela = NoGrupo("perda_03_chave_vela", null, "A chave de vela estava com quem a criatura levou. Sem ela, a vela velha não sai do motor.");
        var perdaChaveDeposito = NoGrupo("perda_04_chave_deposito", null, "A chave do depósito estava com quem a criatura levou. O fusível ficou trancado lá dentro.");
        Desviar(perdaFusivel, "Alguém ainda tem o fusível", perdaVela, Condicao.GrupoTem(ATO.fusivel));
        Desviar(perdaFusivel, "Ninguém pegou o fusível", perdaVela, Condicao.SemFlag("pegou_fusivel"));
        Desviar(perdaFusivel, "Já está no painel", perdaVela, Condicao.Flag("fusivel_trocado"));
        Desviar(perdaVela, "Alguém ainda tem a vela", perdaChaveVela, Condicao.GrupoTem(ATO.vela));
        Desviar(perdaVela, "Ninguém pegou a vela", perdaChaveVela, Condicao.SemFlag("pegou_vela"));
        Desviar(perdaVela, "Já está no motor", perdaChaveVela, Condicao.Flag("vela_trocada"));
        Desviar(perdaChaveVela, "Alguém ainda tem a chave de vela", perdaChaveDeposito, Condicao.GrupoTem(ATO.chaveVela));
        Desviar(perdaChaveVela, "Ninguém pegou a chave de vela", perdaChaveDeposito, Condicao.SemFlag("pegou_chave_vela"));
        Desviar(perdaChaveVela, "A vela já foi trocada", perdaChaveDeposito, Condicao.Flag("vela_trocada"));
        Desviar(perdaChaveDeposito, "Alguém ainda tem a chave", null, Condicao.GrupoTem(ATO.chaveDeposito));
        Desviar(perdaChaveDeposito, "Ninguém pegou a chave", null, Condicao.SemFlag("pegou_chave_deposito"));
        Desviar(perdaChaveDeposito, "O depósito já foi aberto", null, Condicao.Flag("deposito_aberto"));
        Desviar(perdaChaveDeposito, "O fusível já foi pego", null, Condicao.Flag("pegou_fusivel"));
        foreach (DialogueNode perda in new[] { perdaFusivel, perdaVela, perdaChaveVela, perdaChaveDeposito })
        {
            Faz(perda, Consequencia.Flag("peca_perdida"),
                Consequencia.NovoObjetivo("Sem a peça, não há conserto: fale com o Caio na fogueira"));
            perda.avisoMariposa = "Uma peça do gerador se perdeu na mata.";
        }
        // ===== A mochila de quem foi levado fica na neve =====
        // O GameDirector (cena eco_leva) deixa a mochila no lugar em que o amigo foi pego, com tudo o que ele
        // carregava, e ativa a flag mochila_<id>. Então nenhuma peça some de vez: dá para voltar e buscar.
        // Sem mochila (ele não carregava nada), segue para a verificação de peças perdidas, como antes.
        var mochilaBia = NoGrupo("mochila_bia", null, "Na neve, onde a criatura pegou a Bia, ficou a mochila dela. O que ela carregava ainda está lá dentro, e a criatura não deve estar longe.");
        var mochilaRafa = NoGrupo("mochila_rafa", null, "Na neve, onde a criatura pegou o Rafa, ficou a mochila dele. O que ele carregava ainda está lá dentro, e a criatura não deve estar longe.");
        Desviar(mochilaBia, "A Bia não carregava nada", perdaFusivel, Condicao.SemFlag("mochila_bia"));
        Desviar(mochilaRafa, "O Rafa não carregava nada", perdaFusivel, Condicao.SemFlag("mochila_rafa"));
        mochilaBia.avisoMariposa = "A mochila da Bia ficou na neve. Vá buscar com cuidado.";
        mochilaRafa.avisoMariposa = "A mochila do Rafa ficou na neve. Vá buscar com cuidado.";
        pBia2.proximo = mochilaBia;
        pRafa2.proximo = mochilaRafa;

        // ===== Desistir do gerador: esperar o amanhecer no escuro (falar com o Caio) =====
        var caioPergunta = NoGrupo("caio_00_gerador", caio, "E o gerador? Sem luz, essa noite não acaba.", Expressao.Medo);
        var caioSemPeca = NoGrupo("caio_01_sem_peca", caio, "Sem aquela peça não tem conserto, Lena. Fica aqui com a gente. O fogo segura até o sol.", Expressao.Triste);
        Desviar(caioPergunta, "Uma peça se perdeu", caioSemPeca, Condicao.Flag("peca_perdida"));
        var esperar = NoGrupo("esc_01_esperar", null, "Ninguém liga o gerador. Vocês se encolhem em volta do fogo, de costas para a mata, e esperam o sol.");
        esperar.evento = "reunir_grupo";
        esperar.avisoMariposa = "Sem luz, a noite vai ser longa.";
        Faz(esperar, Consequencia.Flag("noite_no_escuro"), Consequencia.NovoObjetivo("Sobreviva até o amanhecer"));
        esperar.proximo = c027;           // a criatura vem pelo Rafa...
        esperar.seTiverFlag = "morto_rafa";
        esperar.entaoIrPara = f10;        // ...ou pelo Caio, se o Rafa já morreu
        foreach (DialogueNode pergunta in new[] { caioPergunta, caioSemPeca })
        {
            Opcao(pergunta, "Ainda não. Vou continuar tentando.", null);
            Opcao(pergunta, "Não vai dar. A gente espera o amanhecer aqui, perto do fogo.", esperar);
        }
        var caioOutro = NoGrupo("caio_02_outro", caio, "Eu fico de olho no fogo. Vai, e traz a Lena inteira de volta.");

        // ----- Conselhos do Caio, conforme o momento (ele conhece a serra) -----
        var cons0 = NoGrupo("cons_00", caio, "Ela não enxerga, {nome}. Ela escuta. Anda devagar, não corre à toa e só acende a lanterna quando precisar.");
        var consCasinha = NoGrupo("cons_01_casinha", caio, "A casinha do gerador fica a nordeste. Segue a trilha e depois os postes. E não corre: aquela coisa escuta passo.");
        var consCasaco = NoGrupo("cons_02_casaco", caio, "A chave do depósito tá no casaco do Seu Valdir? O cabideiro fica no hall, logo na entrada da pousada.");
        var consEstrada = NoGrupo("cons_03_estrada", caio, "A estrada velha termina lá no norte, depois do lago congelado. A caminhonete do Seu Valdir fica parada no fim dela. Vai pela beira da mata e para de andar se ouvir a neve rangendo.");
        var consArmario = NoGrupo("cons_04_armario", caio, "O armário da casinha? Arrombar faz um barulho que se ouve da trilha. Se o Rafa estiver por perto, pede pra ele fotografar a madeira com o flash.");
        var consPainel = NoGrupo("cons_05_painel", caio, "Meu pai era eletricista. Antes de mexer em painel, sempre baixava a chave geral. Sempre.", Expressao.Determinado);
        Desviar(cons0, "Ainda não viu o gerador", consCasinha, Condicao.SemFlag("gerador_diagnosticado"), Condicao.SemFlag("valdir_conversa1"));
        Desviar(cons0, "Procurando a chave do depósito", consCasaco, Condicao.Flag("valdir_conversa1"), Condicao.SemFlag("pegou_chave_deposito"));
        Desviar(cons0, "Precisa da vela", consEstrada, Condicao.Flag("valdir_conversa2"), Condicao.SemFlag("pegou_vela"));
        Desviar(cons0, "Precisa da chave de vela", consArmario, Condicao.Flag("valdir_conversa2"), Condicao.SemFlag("armario_aberto"));
        // a dica do pai do Caio salva quem vai consertar sem a conversa 3 do Seu Valdir (ele dormiu, por exemplo)
        Desviar(cons0, "Com as peças e sem a dica da chave geral", consPainel, Condicao.SemFlag("dica_chave_geral"),
                Condicao.GrupoTem(ATO.fusivel), Condicao.Flag("pegou_vela"), Condicao.Flag("pegou_chave_vela"));
        Faz(consPainel, Consequencia.Flag("dica_chave_geral"));
        consPainel.avisoMariposa = "O Caio lembrou do cuidado com a chave geral.";
        foreach (DialogueNode c in new[] { cons0, consCasinha, consCasaco, consEstrada, consArmario, consPainel })
            Opcao(c, "Valeu, Caio.", null);
        foreach (DialogueNode pergunta in new[] { caioPergunta, caioSemPeca, caioOutro })
            Opcao(pergunta, "Pedir um conselho", cons0);
        Opcao(caioOutro, "Tá bom. Até já.", null);

        // ----- A confissão do Caio (só com a Lena) -----
        // Ela começa quando a Lena acha a câmera da Luana ou volta da estrada velha com a vela.
        var cfsCamera = NoGrupo("cfs_00_camera", caio, "Essa câmera... é da Luana. Lena, senta aqui. Eu preciso te contar uma coisa que eu nunca contei pra ninguém.", Expressao.Triste);
        var cfsEstrada = NoGrupo("cfs_01_estrada", caio, "Você subiu a estrada velha. Foi por ali que eu e a Luana fomos, naquela noite. Senta aqui, Lena. Eu preciso te contar uma coisa.", Expressao.Triste);
        var cfs2 = NoGrupo("cfs_02", caio, "A gente brigou na trilha. Ela queria fotografar o abrigo velho, no meio da nevasca. Eu disse que era loucura e virei as costas.", Expressao.Triste);
        var cfs3 = NoGrupo("cfs_03", caio, "Ela seguiu sozinha. Uns minutos depois, eu ouvi ela me chamar. O meu nome, Lena. Duas vezes.", Expressao.Medo);
        var cfs4 = NoGrupo("cfs_04", caio, "E eu não voltei. Fiquei parado no escuro, com medo, até a voz parar. Pra polícia eu disse que a gente tinha se separado aqui na pousada.", Expressao.Triste);
        var cfs5 = NoGrupo("cfs_05_lena", lena, "Um ano, Caio. Um ano.", Expressao.Triste);
        ComFundo("bg_abrigo_velho", cfs2, cfs3, cfs4); // ilustração opcional (bíblia > Prompts de imagem)
        cfsCamera.proximo = cfs2;
        cfsEstrada.proximo = cfs2;
        Construtor.Sequencia(cfs2, cfs3, cfs4, cfs5);
        Faz(cfs2, Consequencia.Flag("caio_confessou"));

        var perdoa = NoGrupo("cfs_10_perdoa", lena, "Você teve medo. Qualquer um teria. Mas hoje ninguém fica pra trás.", Expressao.Determinado);
        var perdoa2 = NoGrupo("cfs_11_pilhas", caio, "...Obrigado. Toma: as pilhas reserva da minha lanterna. Aquela coisa odeia luz.", Expressao.Triste);
        perdoa.proximo = perdoa2;
        Faz(perdoa2, Consequencia.Flag("caio_perdoado"), Consequencia.Disparar("pilhas:90"));
        perdoa2.avisoMariposa = "Lena perdoou o Caio.";

        var confronta = NoGrupo("cfs_20_confronta", lena, "Você ouviu ela te chamar e ficou parado. E mentiu pra mim esse tempo todo.", Expressao.Triste);
        var confronta2 = NoGrupo("cfs_21_confronta", caio, "Eu sei. Não precisa me perdoar. Eu só não aguentava mais carregar isso sozinho.", Expressao.Triste);
        confronta.proximo = confronta2;
        Faz(confronta2, Consequencia.Flag("caio_confrontado"));
        confronta2.avisoMariposa = "Lena não perdoou o Caio.";

        var verdade = NoGrupo("cfs_30_verdade", lena, "Quando a gente descer a serra, você conta tudo pra polícia. Tudo. A Luana merece isso.", Expressao.Determinado);
        var verdade2 = NoGrupo("cfs_31_verdade", caio, "Conto. Eu juro, Lena. Nem que seja a última coisa que eu faça.", Expressao.Determinado);
        verdade.proximo = verdade2;
        Faz(verdade2, Consequencia.Flag("caio_vai_contar"));
        verdade2.avisoMariposa = "O Caio prometeu contar a verdade.";

        Opcao(cfs5, "Perdoar: \"Você teve medo. Qualquer um teria.\"", perdoa);
        Opcao(cfs5, "Confrontar: \"Você deixou ela lá.\"", confronta);
        Opcao(cfs5, "Exigir a verdade: \"Amanhã você conta pra polícia.\"", verdade);

        var caioDepois = NoGrupo("cfs_40_depois", caio, "Vai lá. Eu cuido do fogo. Dessa vez eu não saio daqui.", Expressao.Determinado);
        Desviar(caioDepois, "Gerador sem conserto: pergunta dele", caioPergunta, Condicao.SemFlag("gerador_ligado"), Condicao.Flag("peca_perdida"));
        Opcao(caioDepois, "Pedir um conselho", cons0, Condicao.SemFlag("gerador_ligado"));
        Opcao(caioDepois, "Esperar o amanhecer aqui, perto do fogo", esperar, Condicao.SemFlag("gerador_ligado"));
        Opcao(caioDepois, "Vamos em frente.", null);

        g.caio = new List<InteracaoPorEtapa.Etapa>
        {
            Etapa("Falar com o Caio", cfsCamera, Condicao.Ativo(lena), Condicao.SemFlag("caio_confessou"), Condicao.Flag("camera_luana"), Condicao.SemFlag("gerador_ligado")),
            Etapa("Falar com o Caio", cfsEstrada, Condicao.Ativo(lena), Condicao.SemFlag("caio_confessou"), Condicao.Flag("pegou_vela"), Condicao.SemFlag("gerador_ligado")),
            Etapa("Falar com o Caio", caioDepois, Condicao.Ativo(lena), Condicao.Flag("caio_confessou"), Condicao.SemFlag("gerador_ligado")),
            Etapa("Falar com o Caio", caioPergunta, Condicao.Ativo(lena), Condicao.SemFlag("gerador_ligado")),
            Etapa("Falar com o Caio", caioOutro, Condicao.NaoAtivo(lena), Condicao.SemFlag("gerador_ligado")),
        };

        // A fala depois de ligar o gerador ("Esse barulho dá pra ouvir de longe...") é de quem ligou
        DialogueNode c022 = Carregar("022_gerador_lena");
        if (c022 != null && !c022.falaQuemJoga)
        {
            c022.falaQuemJoga = true;
            EditorUtility.SetDirty(c022);
        }

        // ===== A câmera da Luana (pista na trilha): é a Lena quem reconhece =====
        var outro = NoGrupo("pista_camera_outro", null, "Uma câmera instantânea, meio enterrada na neve. Parece a da Luana. É melhor a Lena ver isso.");
        historia.Garantir();
        g.pistaCamera = new List<InteracaoPorEtapa.Etapa>
        {
            Etapa("Examinar", historia.camera, Condicao.Ativo(lena), Condicao.SemFlag("camera_luana")),
            Etapa("Examinar", outro, Condicao.SemFlag("camera_luana")),
        };
        return g;
    }

    // Uma fala de um amigo, guardada na lista dele. Ao conversar, aparece a primeira da lista
    // cujas condições valem; a última fala (sem condições) é a padrão.
    static void Fala(Dictionary<string, List<KeyValuePair<DialogueNode, Condicao[]>>> falas, string quem,
                     string arquivo, string texto, Expressao expressao, params Condicao[] condicoes)
    {
        List<KeyValuePair<DialogueNode, Condicao[]>> doAmigo;
        if (!falas.TryGetValue(quem, out doAmigo))
        {
            doAmigo = new List<KeyValuePair<DialogueNode, Condicao[]>>();
            falas[quem] = doAmigo;
        }
        doAmigo.Add(new KeyValuePair<DialogueNode, Condicao[]>(NoGrupo(arquivo, Ficha(quem), texto, expressao), condicoes));
    }

    // Quem está ferido (Lena ou Rafa) chega até a Bia, que está parada com o kit: ela trata ali mesmo.
    // Devolve o nó de entrada (Lena); se quem chegou foi o Rafa, o desvio troca para o nó dele.
    static DialogueNode NosBiaTrataQuemChegou(CharacterData bia, CharacterData lena, CharacterData rafa, ItemData kit)
    {
        var tiraKitDaBia = new Consequencia { tipo = TipoConsequencia.TirarItem, item = kit, personagem = bia };
        var tLena = NoGrupo("amg_bia_trata_lena", null, "Bia abre o kit, limpa o ferimento da Lena e enfaixa com firmeza. Não é hospital, mas segura a noite.");
        Faz(tLena, Consequencia.Curar(lena), tiraKitDaBia, Consequencia.Flag("kit_usado"), Consequencia.Flag("kit_em_lena"));
        tLena.avisoMariposa = "Bia usou o único kit na Lena.";
        var tLena2 = NoGrupo("amg_bia_trata_lena2", lena, "Obrigada, Bia. De verdade.");
        tLena.proximo = tLena2;
        var tRafa = NoGrupo("amg_bia_trata_rafa", null, "Bia abre o kit, limpa o ferimento do Rafa e enfaixa com firmeza. Não é hospital, mas segura a noite.");
        Faz(tRafa, Consequencia.Curar(rafa), tiraKitDaBia, Consequencia.Flag("kit_usado"), Consequencia.Flag("kit_em_rafa"));
        tRafa.avisoMariposa = "Bia usou o único kit no Rafa.";
        var tRafa2 = NoGrupo("amg_bia_trata_rafa2", rafa, "Valeu, Bia. Tô te devendo uma.");
        tRafa.proximo = tRafa2;
        Desviar(tLena, "Quem chegou ferido foi o Rafa", tRafa, Condicao.Ativo(rafa));
        return tLena;
    }

    // ====================================================================
    // PERSONAGEM JOGÁVEL
    // ====================================================================

    static string NomeDaDirecao(Vector2 d) =>
        Mathf.Abs(d.x) > Mathf.Abs(d.y) ? (d.x < 0f ? "esquerda" : "direita") : (d.y > 0f ? "cima" : "baixo");

    // Monta Lena, Bia ou Rafa. A habilidade de cada um (lanterna, câmera) é colocada depois, por quem chama.
    static Personagem CriarJogavel(string id, Transform pai, Vector2 posicao, Vector2 olhar)
    {
        CharacterData ficha = Ficha(id);
        GameObject obj = FiguraNoMapa(char.ToUpper(id[0]) + id.Substring(1), id, pai, posicao);
        obj.GetComponent<SpriteRenderer>().sprite = Imagem("Characters/" + id + "/" + id + "_" + NomeDaDirecao(olhar) + "_0");

        var corpo = obj.AddComponent<Rigidbody2D>();
        corpo.gravityScale = 0f;
        corpo.freezeRotation = true;
        corpo.interpolation = RigidbodyInterpolation2D.Interpolate;
        corpo.sleepMode = RigidbodySleepMode2D.NeverSleep;
        var capsula = obj.AddComponent<CapsuleCollider2D>();
        capsula.direction = CapsuleDirection2D.Horizontal;
        capsula.size = new Vector2(0.6f, 0.35f);
        capsula.offset = new Vector2(0f, 0.18f);

        var personagem = obj.AddComponent<Personagem>();
        personagem.dados = ficha;
        var controle = obj.AddComponent<ControlePersonagem>();
        controle.animador = obj.GetComponent<AnimadorSprite>();
        controle.olharInicial = olhar;
        obj.AddComponent<Inventario>();

        // Um halo fraco: dá para achar o amigo no escuro
        Light2D luzPessoal = NovaLuz("LuzPessoal", obj.transform, posicao + new Vector2(0f, 0.6f),
            Light2D.LightType.Point, new Color(0.7f, 0.78f, 0.95f), 0.35f, 1.8f);
        SombraDaLuz(luzPessoal, 0f);
        RelevoDaLuz(luzPessoal, 1f);
        DeixarPegadas(obj, "pegada_bota", 0.42f, 0.09f, new Color(0.10f, 0.14f, 0.24f, 0.5f), 30f);
        Respiracao(obj.transform);

        // Ajuda: chegar perto deste amigo (controlando outro) e apertar E
        var ajuda = new GameObject("Ajuda");
        ajuda.transform.SetParent(obj.transform, false);
        var area = ajuda.AddComponent<CircleCollider2D>();
        area.isTrigger = true;
        area.radius = 1.1f;
        area.offset = new Vector2(0f, 0.3f);
        var inter = ajuda.AddComponent<InteracaoPorEtapa>();
        inter.acao = "Falar com " + (ficha != null ? ficha.nome : id);
        inter.etapas = GRUPO.ajuda.TryGetValue(id, out List<InteracaoPorEtapa.Etapa> etapas) ? etapas : new List<InteracaoPorEtapa.Etapa>();
        return personagem;
    }

    // O flash da câmera do Rafa: luz forte em cone, apagada até a foto
    static void DarCamera(Personagem rafa)
    {
        var camera = rafa.gameObject.AddComponent<HabilidadeCamera>();
        Light2D flash = NovaLuz("Flash", rafa.transform, (Vector2)rafa.transform.position + new Vector2(0f, 0.6f),
            Light2D.LightType.Point, new Color(0.92f, 0.96f, 1f), 5f, 7f);
        SombraDaLuz(flash, 0.8f);
        RelevoDaLuz(flash, 2f);
        flash.pointLightInnerRadius = 0.4f;
        flash.pointLightOuterAngle = 100f;
        flash.pointLightInnerAngle = 60f;
        flash.falloffIntensity = 0.4f;
        camera.luzFlash = flash;
    }
}
