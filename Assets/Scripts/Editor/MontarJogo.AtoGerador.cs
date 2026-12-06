using System.Collections.Generic;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Parte do montador: o ATO DO GERADOR (expansão de 30/11).
//
// O gerador não liga mais só com a ação rápida: a tempestade queimou o fusível e carbonizou a vela.
// O Seu Valdir, zelador acamado, ensina o conserto em três conversas:
//   1) o fusível de reserva está no depósito; a chave do depósito está no casaco dele, no hall;
//   2) a vela nova está na caminhonete dele (fim da estrada, borda norte do mapa); a chave de vela
//      está no armário com cadeado da casinha (código esquecido: arrombar com o pé de cabra faz barulho);
//   3) o cuidado: baixar a chave geral antes de trocar o fusível. Sem essa dica, quem fizer leva choque.
// Com tudo na mão: chave geral -> fusível -> vela -> a ação rápida de sempre (nó 020_gerador).
//
// Com o grupo dividido (MontarJogo.Grupo.cs), qualquer um pode conversar, pegar e consertar:
// as falas de quem conversa com o Seu Valdir usam "fala quem joga" e {guria}.
//   Bia: a primeira visita dela é cuidar do Seu Valdir. Analgésico (ele continua acordado) ou
//        sedativo (ele conta o que falta, menos o cuidado com a chave geral, e dorme: quem consertar
//        leva choque). Depois, o kit único: usar na perna dele ou guardar para quem se ferir.
//   Rafa: o flash revela o código riscado ao lado do cadeado (3-1-7): abre sem barulho.
//
// Depois de pegar a vela ou a chave de vela, quem joga diz o que falta e o objetivo muda sozinho
// (desvios conforme o que o grupo já tem). Na caminhonete há uma decisão: o rádio do Seu Valdir
// (chamar ajuda e arriscar ouvir a voz da Luana; responder à voz faz a criatura caçar).
//
// Itens: Assets/Data/Itens (ícones em Assets/Art/Itens/<id>.png).
// Nós:   Assets/Data/Story/AtoGerador.
// ATENÇÃO: enquanto o ato está em desenvolvimento, o montador REESCREVE estes nós (e os do Grupo)
// a cada montagem. Para mudar um texto, mude aqui. Depois da entrega, ReescreverAtoGerador = false
// protege as edições feitas no Inspector.
public static partial class MontarJogo
{
    const string PastaItens = PastaDados + "/Itens";
    const string PastaAtoGerador = PastaDados + "/Story/AtoGerador";
    const bool ReescreverAtoGerador = true;

    class AtoGerador
    {
        public ItemData chaveDeposito, fusivel, vela, chaveVela, peDeCabra;
        public ItemData kit, fotoCadeado, fotoEco;   // da Bia e do Rafa (pessoais)
        public DialogueNode fotoDoCodigo;            // o que o flash revela no armário
        public List<InteracaoPorEtapa.Etapa> valdir, gerador, casaco, prateleira, mantimentos, caixas, armario, painel, caminhonete;
    }

    static AtoGerador ATO;

    // ---------- Itens ----------

    static ItemData Item(string id, string nome, string descricao, bool pessoal = false)
    {
        Pasta(PastaItens);
        string caminho = PastaItens + "/" + id + ".asset";
        var item = AssetDatabase.LoadAssetAtPath<ItemData>(caminho);
        if (item == null)
        {
            item = ScriptableObject.CreateInstance<ItemData>();
            item.id = id;
            item.nome = nome;
            item.descricao = descricao;
            AssetDatabase.CreateAsset(item, caminho);
        }
        Sprite icone = Imagem("Itens/" + id);
        if (icone != null) item.icone = icone;
        item.pessoal = pessoal;
        EditorUtility.SetDirty(item);
        return item;
    }

    // ---------- Nós do ato (reescritos a cada montagem enquanto ReescreverAtoGerador = true) ----------

    static DialogueNode NoAto(string id, CharacterData falante, string texto, Expressao expressao = Expressao.Neutro) =>
        NoEm(PastaAtoGerador, id, falante, texto, expressao);

    // Nó da fala de quem estiver jogando (Lena, Bia ou Rafa)
    static DialogueNode NoAtoDeQuemJoga(string id, string texto, Expressao expressao = Expressao.Neutro)
    {
        DialogueNode no = NoAto(id, Ficha("lena"), texto, expressao); // a Lena fica como reserva no Inspector
        no.falaQuemJoga = true;
        return no;
    }

    static DialogueNode NoEm(string pasta, string id, CharacterData falante, string texto, Expressao expressao)
    {
        Pasta(pasta);
        string caminho = pasta + "/" + id + ".asset";
        var no = AssetDatabase.LoadAssetAtPath<DialogueNode>(caminho);
        if (no == null)
        {
            no = ScriptableObject.CreateInstance<DialogueNode>();
            AssetDatabase.CreateAsset(no, caminho);
        }
        else if (ReescreverAtoGerador)
        {
            var limpo = ScriptableObject.CreateInstance<DialogueNode>();
            EditorUtility.CopySerialized(limpo, no); // volta tudo ao padrão (escolhas, próximo, consequências...)
            Object.DestroyImmediate(limpo);
        }
        no.name = id;
        no.falante = falante;
        no.texto = texto;
        no.expressao = expressao;
        EditorUtility.SetDirty(no);
        return no;
    }

    static CharacterData Ficha(string id) => AssetDatabase.LoadAssetAtPath<CharacterData>(PastaPersonagens + "/" + id + ".asset");

    static void Faz(DialogueNode no, params Consequencia[] consequencias) => no.consequencias.AddRange(consequencias);

    static void Opcao(DialogueNode no, string texto, DialogueNode destino, params Condicao[] condicoes)
    {
        no.escolhas.Add(new Choice { texto = texto, destino = destino, condicoes = new List<Condicao>(condicoes) });
    }

    static void Desviar(DialogueNode no, string nota, DialogueNode destino, params Condicao[] condicoes)
    {
        no.desvios.Add(new Desvio { nota = nota, destino = destino, condicoes = new List<Condicao>(condicoes) });
    }

    static InteracaoPorEtapa.Etapa Etapa(string acao, DialogueNode no, params Condicao[] condicoes)
    {
        return new InteracaoPorEtapa.Etapa { nota = acao, acao = acao, no = no, condicoes = new List<Condicao>(condicoes) };
    }

    // Monta itens, nós e etapas do ato. Chamado em CriarInteriores, depois de pintar os interiores.
    static AtoGerador CriarAtoGerador(Dictionary<string, CharacterData> elenco, Historia historia)
    {
        var ato = new AtoGerador();
        historia.Garantir();
        // Relê as fichas do disco: as do "elenco" podem ter sido tiradas da memória ao criar as cenas,
        // e um nó que aponta para uma ficha "sumida" mostraria a fala como narrador (sem nome).
        CharacterData lena = Ficha("lena"), valdir = Ficha("valdir"), bia = Ficha("bia"), rafa = Ficha("rafa");

        ato.chaveDeposito = Item("chave_deposito", "Chave do depósito", "Chave de ferro num chaveiro de couro. Estava no casaco do Seu Valdir.");
        ato.fusivel = Item("fusivel", "Fusível", "Fusível de reserva, igual ao que queimou no painel da casinha.");
        ato.vela = Item("vela", "Vela de ignição", "Vela nova, ainda na embalagem. Estava na caminhonete do Seu Valdir.");
        ato.chaveVela = Item("chave_vela", "Chave de vela", "Chave em T, do tamanho da vela do gerador.");
        ato.peDeCabra = Item("pe_de_cabra", "Pé de cabra", "Ferro pesado e enferrujado. Abre quase tudo, mas faz barulho.");
        ato.kit = Item("kit", "Kit de primeiros socorros", "O kit da Bia: gaze, atadura, antisséptico e uma tala. Dá para usar uma única vez.", true);
        ato.fotoCadeado = Item("foto_cadeado", "Foto do armário", "No clarão do flash, os números riscados ao lado do cadeado: 3-1-7.", true);
        ato.fotoEco = Item("foto_eco", "Foto da criatura", "Borrada, mas está lá: uma coisa alta e pálida entre as árvores.", true);

        string ligado = "gerador_ligado";

        // ===== Gerador =====
        var gExaminar = NoAto("ger_01_examinar", null, "Você puxa a corda. O motor tosse uma vez e morre. Do painel elétrico vem um cheiro de fio queimado.");
        var gExaminar2 = NoAtoDeQuemJoga("ger_02_examinar_lena", "Não é só o frio. Alguma coisa queimou aqui. O zelador deve saber o que fazer.", Expressao.Medo);
        gExaminar.proximo = gExaminar2;
        Faz(gExaminar2, Consequencia.Flag("gerador_diagnosticado"),
            Consequencia.NovoObjetivo("Fale com o zelador, no quarto dos fundos da pousada"));
        // Se a Lena já falou com o Seu Valdir antes de vir aqui, o objetivo não volta para "fale com o zelador"
        var gExaminarSabendo = NoAtoDeQuemJoga("ger_02b_examinar_sabendo", "O fusível queimou, como o Seu Valdir disse.", Expressao.Determinado);
        var gExaminarSabendo0 = NoAto("ger_01b_examinar", null, "Você puxa a corda. O motor tosse uma vez e morre. O painel elétrico cheira a fio queimado.");
        gExaminarSabendo0.proximo = gExaminarSabendo;
        Faz(gExaminarSabendo, Consequencia.Flag("gerador_diagnosticado"));

        var gFaltaFusivel = NoAto("ger_03_falta_fusivel", null, "O fusível do painel está preto. Sem um novo, não adianta puxar a corda.");
        var gFaltaVela = NoAto("ger_04_falta_vela", null, "A vela de ignição está coberta de fuligem. Sem uma nova, o motor não pega.");
        var gFaltaChave = NoAto("ger_05_falta_chave", null, "A vela velha está presa no motor. Para tirar, precisa de uma chave de vela.");

        var gReparo = NoAto("ger_06_reparo", null, "Fusível, vela nova e a chave de vela na mão. Hora de trocar as peças.");
        var gChaveGeral = NoAto("ger_07_chave_geral", null, "Você baixa a alavanca vermelha da chave geral. O painel dá um estalo seco e fica quieto.");
        var gChoque = NoAto("ger_08_choque", null, "Assim que o fusível encosta no painel, um estalo azul sobe pelo seu braço. Você cai no chão de cimento, com a mão formigando.");
        var gChoque2 = NoAtoDeQuemJoga("ger_09_choque_lena", "A chave geral... estava ligada.", Expressao.Medo);
        var gChoque3 = NoAto("ger_10_choque_depois", null, "Com a mão ainda tremendo, você baixa a alavanca vermelha. Agora o painel fica quieto.");
        var gTroca = NoAto("ger_11_troca", null, "Fusível novo no painel. Com a chave de vela, a vela carbonizada sai e a nova entra no lugar. Você sobe a chave geral de novo.");
        Opcao(gReparo, "Baixar a chave geral primeiro", gChaveGeral, Condicao.Flag("dica_chave_geral"));
        Opcao(gReparo, "Trocar o fusível", gChoque);
        Opcao(gReparo, "Agora não", null);
        gChaveGeral.proximo = gTroca;
        Faz(gChoque, Consequencia.Ferir(), Consequencia.Flag("levou_choque"), Consequencia.Disparar("som:susto"));
        gChoque.avisoMariposa = "Sem a dica do zelador, o painel cobrou o preço: {nome} se feriu.";
        gChoque.proximo = gChoque2;
        gChoque2.proximo = gChoque3;
        gChoque3.proximo = gTroca;
        Faz(gTroca, Consequencia.Tirar(ato.fusivel), Consequencia.Tirar(ato.vela),
            Consequencia.Flag("fusivel_trocado"), Consequencia.Flag("vela_trocada"),
            Consequencia.NovoObjetivo("Ligue o gerador"));
        gTroca.proximo = historia.gerador; // a ação rápida de sempre (020_gerador)

        ato.gerador = new List<InteracaoPorEtapa.Etapa>
        {
            Etapa("Ligar o gerador", historia.gerador, Condicao.SemFlag(ligado), Condicao.Flag("fusivel_trocado")),
            Etapa("Examinar o gerador", gExaminarSabendo0, Condicao.SemFlag(ligado), Condicao.SemFlag("gerador_diagnosticado"), Condicao.Flag("valdir_conversa1")),
            Etapa("Examinar o gerador", gExaminar, Condicao.SemFlag(ligado), Condicao.SemFlag("gerador_diagnosticado")),
            Etapa("Consertar o gerador", gReparo, Condicao.SemFlag(ligado), Condicao.Item(ato.fusivel), Condicao.Item(ato.vela), Condicao.Item(ato.chaveVela)),
            Etapa("Examinar o gerador", gFaltaFusivel, Condicao.SemFlag(ligado), Condicao.SemItem(ato.fusivel)),
            Etapa("Examinar o gerador", gFaltaVela, Condicao.SemFlag(ligado), Condicao.SemItem(ato.vela)),
            Etapa("Examinar o gerador", gFaltaChave, Condicao.SemFlag(ligado), Condicao.SemItem(ato.chaveVela)),
        };

        var painel = NoAto("ger_12_painel", null, "O painel elétrico cheira a fio queimado. Um dos fusíveis está preto. Do lado, a alavanca vermelha da chave geral.");
        ato.painel = new List<InteracaoPorEtapa.Etapa> { Etapa("Examinar", painel) };

        // ===== Seu Valdir =====
        var vDormindo = NoAto("val_00_dormindo", null, "Ele dorme pesado, a respiração lenta. O remédio fez efeito.");
        var vDepois = NoAto("val_01_depois", valdir, "Tá ouvindo? O motor pegou. Agora volta pra fogueira, {guria}, e não para no caminho.", Expressao.Medo);

        var v1a = NoAto("val_10_c1", valdir, "Ô, {guria}! Quase me mata do coração. Pensei que fosse... deixa pra lá. Entra.", Expressao.Medo);
        var v1b = NoAtoDeQuemJoga("val_11_c1_lena", "Seu Valdir? O senhor tá bem? A luz caiu e o gerador não pega.");
        var v1c = NoAto("val_12_c1", valdir, "Bem eu não tô. Escorreguei no gelo da varanda feito um pato, e a perna não deixa eu levantar.");
        var v1d = NoAto("val_13_c1", valdir, "Mas o gerador eu conheço. Tempestade assim queima o fusível do painel. Tem fusível de reserva no depósito, na prateleira.", Expressao.Determinado);
        var v1e = NoAto("val_14_c1", valdir, "A chave do depósito tá no bolso do meu casaco, no cabideiro da entrada.");
        var v1Luana = NoAto("val_15_c1_luana", lena, "O senhor tava aqui no ano passado. Na noite em que a Luana sumiu.", Expressao.Triste);
        var v1Luana2 = NoAto("val_16_c1_luana", valdir, "Tua irmã era curiosa demais, guria. Fazia pergunta demais.", Expressao.Triste);
        var v1Luana3 = NoAto("val_17_c1_luana", null, "Ele vira o rosto para a parede e fica quieto.");
        var v1Fim = NoAto("val_18_c1_fim", valdir, "Vai. E não sai da luz, ouviu?");
        Construtor.Sequencia(v1a, v1b, v1c, v1d, v1e);
        // Depois do analgésico da Bia, ele já está mais calmo: vai direto ao gerador
        var v1Calmo = NoAto("val_19_c1_calmo", valdir, "Agora que a dor deu uma trégua: o gerador. Tempestade assim queima o fusível do painel. Tem fusível de reserva no depósito, na prateleira.", Expressao.Determinado);
        v1Calmo.proximo = v1e;
        Desviar(v1a, "Já tomou o analgésico", v1Calmo, Condicao.Flag("deu_analgesico"));
        Faz(v1e, Consequencia.Flag("valdir_conversa1"),
            Consequencia.NovoObjetivo("Pegue o fusível no depósito (chave no casaco do zelador)"));
        Opcao(v1e, "Perguntar da Luana", v1Luana, Condicao.Ativo(lena)); // é a irmã dela
        Opcao(v1e, "Ir buscar a chave", v1Fim);
        Construtor.Sequencia(v1Luana, v1Luana2, v1Luana3, v1Fim);
        Faz(v1Luana2, Consequencia.Flag("perguntou_luana_valdir"));

        var v2a = NoAto("val_20_c2", valdir, "Achou o fusível? Boa. Mas só ele não resolve.");
        var v2b = NoAto("val_21_c2", valdir, "A vela de ignição daquele motor tá carbonizada faz tempo. A nova ficou na minha caminhonete, parada no fim da estrada, lá no norte. Numa caixa de peças, na caçamba.", Expressao.Determinado);
        var v2c = NoAto("val_22_c2", valdir, "Pra trocar a vela precisa da chave de vela. Tá no armário de ferramentas da casinha, com cadeado.");
        var v2d = NoAtoDeQuemJoga("val_23_c2_lena", "E o código do cadeado?");
        var v2e = NoAto("val_24_c2", valdir, "Faz anos, {guria}. Não lembro. Acho que risquei o número em algum canto da madeira, mas vai achar isso no escuro... Tem um pé de cabra no depósito, encostado nas caixas. Só que arrombar aquele cadeado faz barulho.", Expressao.Triste);
        var v2f = NoAtoDeQuemJoga("val_25_c2_lena", "Barulho é a última coisa que eu quero.", Expressao.Medo);
        Construtor.Sequencia(v2a, v2b, v2c, v2d, v2e, v2f);
        Faz(v2e, Consequencia.Flag("valdir_conversa2"),
            Consequencia.NovoObjetivo("Pegue a vela na caminhonete, ao norte, e a chave de vela"));

        var v3a = NoAto("val_30_c3", valdir, "Tudo na mão? Então presta atenção, que essa é a parte que machuca.");
        var v3b = NoAto("val_31_c3", valdir, "Antes de mexer no painel, baixa a chave geral. A alavanca vermelha, do lado do painel. Se trocar o fusível com ela ligada, leva um choque de derrubar.", Expressao.Determinado);
        var v3c = NoAto("val_32_c3", valdir, "Depois o fusível, depois a vela, e puxa a corda com vontade.");
        var v3d = NoAto("val_33_c3", valdir, "E quando o motor pegar, volta correndo pra fogueira. Aquele barulho chama coisa.", Expressao.Medo);
        Construtor.Sequencia(v3a, v3b, v3c, v3d);
        Faz(v3d, Consequencia.Flag("valdir_conversa3"), Consequencia.Flag("dica_chave_geral"),
            Consequencia.NovoObjetivo("Conserte o gerador: chave geral, fusível e vela"));

        var vRep1 = NoAto("val_41_repete", valdir, "O casaco tá no cabideiro da entrada. A chave fica no bolso de dentro.");
        var vRep2 = NoAto("val_42_repete", valdir, "A caminhonete fica no fim da estrada, lá no norte. E o pé de cabra tá no depósito, se precisar.");
        var vRep3 = NoAto("val_43_repete", valdir, "Chave geral primeiro, {guria}. Depois o resto.");

        // ===== A Bia cuida do Seu Valdir (primeira visita dela) =====
        var b1 = NoAto("bia_01_chega", valdir, "Bia! Bendita hora. Essa perna tá me matando, {guria}.", Expressao.Medo);
        var b2 = NoAto("bia_02_bia", bia, "Deixa eu ver isso, Seu Valdir.", Expressao.Determinado);
        var b3 = NoAto("bia_03_perna", null, "O tornozelo está roxo e inchado, preso numa tala feita de tábua de caixote. No criado-mudo, ao lado do rádio, duas cartelas de remédio: um analgésico fraco e um sedativo forte.");
        var b4 = NoAto("bia_04_pede", valdir, "Me dá qualquer coisa que faça essa dor parar.", Expressao.Triste);
        Construtor.Sequencia(b1, b2, b3, b4);
        var bAnalgesico = NoAto("bia_10_analgesico", null, "Ele engole o comprimido com um gole de chimarrão frio. A dor diminui, mas não passa.");
        var bAnalgesico2 = NoAto("bia_11_analgesico", valdir, "Já ajuda. Deus te pague, {guria}. Fico aqui acordado, de ouvido no rádio.");
        bAnalgesico.proximo = bAnalgesico2;
        Faz(bAnalgesico, Consequencia.Flag("deu_analgesico"), Consequencia.Flag("bia_cuidou_valdir"));
        var bSedativo = NoAto("bia_20_sedativo", null, "Ele engole o comprimido. Em poucos minutos, o rosto dele relaxa e as pálpebras pesam.");
        Faz(bSedativo, Consequencia.Flag("deu_sedativo"), Consequencia.Flag("bia_cuidou_valdir"));
        // Sonolento, ele conta de uma vez o que ainda não contou... menos o cuidado com a chave geral
        var bConta = NoAto("bia_21_conta_tudo", valdir, "Escuta, antes que eu apague... O fusível de reserva tá no depósito, a chave no meu casaco. A vela nova, na caminhonete, lá no norte. E a chave de vela... no armário da casinha. O cadeado... não lembro...", Expressao.Triste);
        Faz(bConta, Consequencia.Flag("valdir_conversa1"), Consequencia.Flag("valdir_conversa2"),
            Consequencia.NovoObjetivo("Junte o fusível, a vela e a chave de vela"));
        var bFaltou = NoAto("bia_22_faltou", valdir, "Deus te pague, {guria}... Tinha mais uma coisa... sobre o painel... uma coisa importante...", Expressao.Triste);
        var bDorme0 = NoAto("bia_24_obrigado", valdir, "Deus te pague, {guria}...");
        var bDorme = NoAto("bia_23_dorme", null, "Ele dorme no meio da frase.");
        bSedativo.proximo = bConta;
        Desviar(bConta, "Já contou tudo (conversa 3)", bDorme0, Condicao.Flag("valdir_conversa3"));
        Desviar(bConta, "Já contou da vela (conversa 2)", bFaltou, Condicao.Flag("valdir_conversa2"));
        bConta.proximo = bDorme;
        bFaltou.proximo = bDorme;
        bDorme0.proximo = bDorme;
        Faz(bDorme, Consequencia.Flag("valdir_dormindo"));
        Opcao(b4, "Dar o analgésico: alivia um pouco, e ele fica acordado", bAnalgesico);
        Opcao(b4, "Dar o sedativo: a dor passa, mas ele vai dormir", bSedativo);

        // O kit único: usar na perna dele ou guardar para quem se ferir depois
        var bKit = NoAto("bia_30_kit", bia, "Essa tala não aguenta a noite. Com o kit dá pra imobilizar direito... mas é o único que a gente tem.");
        Desviar(bKit, "Sem o kit", null, Condicao.SemItem(ato.kit));
        var bKitUsa = NoAto("bia_31_kit_usado", null, "Bia troca a tábua por uma tala de verdade e enfaixa o tornozelo com firmeza.");
        Faz(bKitUsa, Consequencia.Tirar(ato.kit), Consequencia.Flag("kit_usado"), Consequencia.Flag("kit_no_valdir"));
        var bKitGuarda = NoAto("bia_32_kit_guardado", bia, "Melhor guardar. A noite ainda não acabou.");
        Opcao(bKit, "Usar o kit na perna do Seu Valdir", bKitUsa);
        Opcao(bKit, "Guardar o kit para quem se ferir depois", bKitGuarda);
        bAnalgesico2.proximo = bKit;
        bDorme.proximo = bKit;

        ato.valdir = new List<InteracaoPorEtapa.Etapa>
        {
            Etapa("Cuidar do Seu Valdir", b1, Condicao.Ativo(bia), Condicao.SemFlag("bia_cuidou_valdir")),
            Etapa("Falar", vDepois, Condicao.Flag(ligado)),
            Etapa("Falar", vDormindo, Condicao.Flag("valdir_dormindo")),
            Etapa("Falar com o zelador", v1a, Condicao.SemFlag("valdir_conversa1")),
            Etapa("Falar", v2a, Condicao.SemFlag("valdir_conversa2"), Condicao.Flag("pegou_fusivel")),
            Etapa("Falar", v3a, Condicao.Flag("valdir_conversa2"), Condicao.SemFlag("valdir_conversa3"),
                  Condicao.Flag("pegou_vela"), Condicao.Flag("pegou_chave_vela")),
            Etapa("Falar", vRep3, Condicao.Flag("valdir_conversa3")),
            Etapa("Falar", vRep2, Condicao.Flag("valdir_conversa2")),
            Etapa("Falar", vRep1),
        };

        // ===== Casaco no cabideiro do hall =====
        var casacoChave = NoAto("pou_01_casaco", null, "O casaco do Seu Valdir, pesado e com cheiro de fumaça de lareira. No bolso de dentro, uma chave de ferro presa num chaveiro de couro.");
        Faz(casacoChave, Consequencia.Dar(ato.chaveDeposito));
        var casacoVazio = NoAto("pou_02_casaco_vazio", null, "O casaco do Seu Valdir. Os bolsos estão vazios agora.");
        ato.casaco = new List<InteracaoPorEtapa.Etapa>
        {
            Etapa("Revistar o casaco", casacoChave, Condicao.SemFlag("pegou_chave_deposito")),
            Etapa("Examinar", casacoVazio),
        };

        // ===== Depósito =====
        var prateleiraFusivel = NoAto("pou_03_prateleira", null, "Entre latas de tinta e lâmpadas queimadas, uma caixinha de fusíveis. Um deles é igual ao do painel da casinha.");
        Faz(prateleiraFusivel, Consequencia.Dar(ato.fusivel), Consequencia.NovoObjetivo("Mostre o fusível ao zelador, no quarto dos fundos"));
        var prateleiraVazia = NoAto("pou_04_prateleira_vazia", null, "Latas de tinta, lâmpadas queimadas, pregos. Nada mais que sirva.");
        ato.prateleira = new List<InteracaoPorEtapa.Etapa>
        {
            Etapa("Procurar na prateleira", prateleiraFusivel, Condicao.SemFlag("pegou_fusivel")),
            Etapa("Examinar", prateleiraVazia),
        };
        var mantimentos = NoAto("pou_05_mantimentos", null, "Mantimentos para o inverno: farinha, erva-mate, pinhão em conserva.");
        ato.mantimentos = new List<InteracaoPorEtapa.Etapa> { Etapa("Examinar", mantimentos) };

        var caixasPe = NoAto("pou_06_caixas", null, "Encostado nas caixas, um pé de cabra enferrujado.");
        Faz(caixasPe, Consequencia.Dar(ato.peDeCabra));
        var caixasVazias = NoAto("pou_07_caixas_vazias", null, "Caixas de papelão com enfeites de Natal e louça velha.");
        ato.caixas = new List<InteracaoPorEtapa.Etapa>
        {
            Etapa("Mexer nas caixas", caixasPe, Condicao.SemFlag("pegou_pe_de_cabra")),
            Etapa("Examinar", caixasVazias),
        };

        // ===== Armário com cadeado (casa do gerador) =====
        var armario = NoAto("cas_01_armario", null, "Um armário de ferramentas de metal, trancado com um cadeado de três números. A madeira em volta está cheia de riscos que não dá para ler no escuro. Sem o código, só arrombando.");
        var armarioCodigo = NoAto("cas_02_codigo", null, "Três, um, sete. O cadeado abre com um clique. Lá dentro, entre chaves de boca, está a chave de vela.");
        var armarioArrombar = NoAto("cas_03_arrombar", null, "Você encaixa o pé de cabra e puxa com o corpo inteiro. O cadeado estoura com um estalo de metal que ecoa lá fora. Lá dentro está a chave de vela.");
        var armarioArrombar2 = NoAtoDeQuemJoga("cas_04_arrombar_lena", "Isso deu pra ouvir lá da trilha.", Expressao.Medo);
        Opcao(armario, "Usar o código da foto: 3-1-7", armarioCodigo, Condicao.Flag("codigo_cadeado"));
        Opcao(armario, "Arrombar com o pé de cabra", armarioArrombar, Condicao.Item(ato.peDeCabra));
        Opcao(armario, "Deixar para depois", null);
        Faz(armarioCodigo, Consequencia.Dar(ato.chaveVela), Consequencia.Flag("armario_aberto"));
        Faz(armarioArrombar, Consequencia.Dar(ato.chaveVela), Consequencia.Flag("armario_aberto"),
            Consequencia.Flag("arrombou_armario"), Consequencia.Disparar("barulho_gerador; som:susto"));
        armarioArrombar.avisoMariposa = "O estalo do cadeado atraiu alguma coisa.";
        armarioArrombar.proximo = armarioArrombar2;
        // Depois da chave de vela: o que falta (a vela? o fusível? a dica do Seu Valdir?)
        var cFaltaVela = NoAtoDeQuemJoga("cas_08_falta_vela", "A chave de vela. Agora falta a vela nova, na caçamba da caminhonete do Seu Valdir, no fim da estrada ao norte.", Expressao.Determinado);
        Faz(cFaltaVela, Consequencia.NovoObjetivo("Pegue a vela na caçamba da caminhonete (fim da estrada, ao norte)"));
        var cGuarda = NoAtoDeQuemJoga("cas_09_guarda", "Uma chave de vela. Deve servir no motor do gerador.");
        var cFaltaFusivel = NoAtoDeQuemJoga("cas_10_falta_fusivel", "A chave de vela e a vela. Ainda falta o fusível, no depósito da pousada.", Expressao.Determinado);
        Faz(cFaltaFusivel, Consequencia.NovoObjetivo("Pegue o fusível no depósito da pousada"));
        var cTudoValdir = NoAtoDeQuemJoga("cas_11_tudo_valdir", "Tenho tudo. Mas antes de mexer no painel, o Seu Valdir precisa me dizer o resto.", Expressao.Determinado);
        Faz(cTudoValdir, Consequencia.NovoObjetivo("Volte ao Seu Valdir com as peças (quarto dos fundos da pousada)"));
        var cTudoGerador = NoAtoDeQuemJoga("cas_12_tudo_gerador", "Tenho tudo. Agora é o gerador.", Expressao.Determinado);
        Faz(cTudoGerador, Consequencia.NovoObjetivo("Conserte o gerador: chave geral, fusível e vela"));
        PassoSeguinte(cFaltaVela, cGuarda, cFaltaFusivel, cTudoValdir, cTudoGerador, "pegou_vela");
        armarioCodigo.proximo = cFaltaVela;
        armarioArrombar2.proximo = cFaltaVela;
        var armarioAberto = NoAto("cas_05_aberto", null, "O armário está aberto. O resto são ferramentas que não servem para o motor.");
        // O flash do Rafa revela o código (componente Fotografavel no armário, ligado em LigarAtoGerador)
        var foto = NoAto("cas_06_foto", null, "No clarão do flash, aparecem números riscados na madeira, ao lado do cadeado. Na foto, ficam nítidos: 3, 1, 7.");
        var foto2 = NoAto("cas_07_foto_rafa", rafa, "Alguém anotou o código e esqueceu. Agora abre sem barulho.", Expressao.Determinado);
        foto.proximo = foto2;
        ato.fotoDoCodigo = foto;
        ato.armario = new List<InteracaoPorEtapa.Etapa>
        {
            Etapa("Examinar o armário", armarioAberto, Condicao.Flag("armario_aberto")),
            Etapa("Abrir o armário", armario),
        };

        // ===== Caminhonete do Seu Valdir (exterior, borda norte) =====
        var camVela = NoAto("ext_01_caminhonete", null, "A caminhonete do Seu Valdir, coberta de neve até as rodas. Na caçamba, uma caixa de peças: a vela de ignição nova, ainda na embalagem.");
        Faz(camVela, Consequencia.Dar(ato.vela));

        // Com a vela: o que falta (a chave de vela? o fusível? a dica do Seu Valdir?)
        var eFaltaChave = NoAtoDeQuemJoga("ext_03_falta_chave", "A vela. Agora falta a chave de vela, no armário de ferramentas da casinha.", Expressao.Determinado);
        Faz(eFaltaChave, Consequencia.NovoObjetivo("Abra o armário da casinha: a chave de vela está lá dentro"));
        var eGuarda = NoAtoDeQuemJoga("ext_04_guarda", "Uma vela de ignição nova. Deve ser a do gerador.");
        var eFaltaFusivel = NoAtoDeQuemJoga("ext_06_falta_fusivel", "A vela e a chave de vela. Ainda falta o fusível, no depósito da pousada.", Expressao.Determinado);
        Faz(eFaltaFusivel, Consequencia.NovoObjetivo("Pegue o fusível no depósito da pousada"));
        var eTudoValdir = NoAtoDeQuemJoga("ext_07_tudo_valdir", "Tenho tudo. Mas antes de mexer no painel, o Seu Valdir precisa me dizer o resto.", Expressao.Determinado);
        Faz(eTudoValdir, Consequencia.NovoObjetivo("Volte ao Seu Valdir com as peças (quarto dos fundos da pousada)"));
        var eTudoGerador = NoAtoDeQuemJoga("ext_08_tudo_gerador", "Tenho tudo. Agora é o gerador, na casinha.", Expressao.Determinado);
        Faz(eTudoGerador, Consequencia.NovoObjetivo("Conserte o gerador: chave geral, fusível e vela"));
        PassoSeguinte(eFaltaChave, eGuarda, eFaltaFusivel, eTudoValdir, eTudoGerador, "pegou_chave_vela");
        camVela.proximo = eFaltaChave;

        // Decisão: o rádio da caminhonete. Chamar ajuda pode trazer o resgate de manhã...
        // mas quem chama arrisca ouvir a voz da Luana. Responder faz a criatura caçar, vindo para cá.
        var r0 = NoAto("ext_10_radio", null, "Na cabine, o rádio PX do Seu Valdir ainda tem bateria. Uma luzinha verde pisca no painel.");
        var r1 = NoAtoDeQuemJoga("ext_11_chamar", "Alguém na escuta? Pousada do Morro da Geada. Sem luz, com gente ferida. Precisamos de ajuda. Câmbio.", Expressao.Determinado);
        Faz(r1, Consequencia.Flag("chamou_resgate"));
        var r2 = NoAto("ext_12_voz", null, "Só chiado. Então, no meio da estática, uma voz de menina, bem baixinho: \"...{nome}? É você? Volta pra trilha. Tá tão frio aqui...\"");
        r2.evento = "som:susto";
        r2.fundo = Imagem("Backgrounds/eco_espreita");
        var r3 = NoAtoDeQuemJoga("ext_13_decide", "É a voz da Luana...", Expressao.Medo);
        r3.fundo = r2.fundo;
        var rResp = NoAto("ext_14_respondeu", null, "A voz ri baixinho no rádio. Lá fora, entre as araucárias, alguma coisa grande começa a andar na direção da caminhonete.");
        Faz(rResp, Consequencia.Flag("respondeu_radio"), Consequencia.Disparar("eco_cacando; barulho_aqui; som:susto"));
        rResp.avisoMariposa = "A criatura ouviu você pelo rádio.";
        var rCorre = NoAtoDeQuemJoga("ext_18_corre", "Ela tá vindo. Luz nela e sai daqui, rápido!", Expressao.Medo);
        rResp.proximo = rCorre;
        var rDesl = NoAtoDeQuemJoga("ext_15_desligou", "Não é ela. Não pode ser.", Expressao.Triste);
        Faz(rDesl, Consequencia.Flag("desligou_radio"));
        var rCongela = NoAto("ext_16_congelou", null, "A voz chama mais uma vez... e a estática engole tudo. O rádio fica mudo.");
        Faz(rCongela, Consequencia.Flag("desligou_radio"));
        var rQuieto = NoAtoDeQuemJoga("ext_17_quieto", "Melhor não. Aqui fora, qualquer barulho chama aquela coisa.", Expressao.Medo);
        Faz(rQuieto, Consequencia.Flag("ignorou_radio"));
        Opcao(r0, "Chamar ajuda no rádio", r1);
        Opcao(r0, "Deixar o rádio quieto e voltar em silêncio", rQuieto);
        Construtor.Sequencia(r1, r2, r3);
        r3.tempoLimite = 7f;
        r3.seTempoAcabar = rCongela;
        Opcao(r3, "Responder: \"Luana?! Onde você tá?\"", rResp);
        Opcao(r3, "Desligar o rádio", rDesl);
        foreach (DialogueNode passo in new[] { eFaltaChave, eGuarda, eFaltaFusivel, eTudoValdir, eTudoGerador })
            passo.proximo = r0;
        var rUsado = NoAto("ext_19_radio_mudo", null, "O rádio da caminhonete está mudo agora. Só a luzinha verde, piscando.");
        var camVazia = NoAto("ext_02_caminhonete_vazia", null, "A caçamba está vazia agora. Só neve.");
        ato.caminhonete = new List<InteracaoPorEtapa.Etapa>
        {
            Etapa("Procurar na caçamba", camVela, Condicao.SemFlag("pegou_vela")),
            Etapa("Usar o rádio", r0, Condicao.SemFlag("chamou_resgate"), Condicao.SemFlag("ignorou_radio")),
            Etapa("Usar o rádio", rUsado, Condicao.Flag("chamou_resgate")),
            Etapa("Examinar", camVazia),
        };

        // Ilustrações opcionais (bíblia > Prompts de imagem). Se o arquivo existir em Assets/Art/Backgrounds,
        // ele aparece atrás destas falas; se ainda não existir, a fala continua por cima do mapa.
        ComFundo("bg_quarto_valdir", vDormindo, vDepois, v1a, v1b, v1c, v1d, v1e, v1Luana, v1Luana2, v1Luana3, v1Fim, v1Calmo,
                 v2a, v2b, v2c, v2d, v2e, v2f, v3a, v3b, v3c, v3d, vRep1, vRep2, vRep3,
                 b1, b2, b3, b4, bAnalgesico, bAnalgesico2, bSedativo, bConta, bFaltou, bDorme0, bDorme, bKit, bKitUsa, bKitGuarda);
        ComFundo("bg_casa_gerador_dentro", gExaminar, gExaminar2, gExaminarSabendo0, gExaminarSabendo, gFaltaFusivel, gFaltaVela, gFaltaChave,
                 gReparo, gChaveGeral, gChoque, gChoque2, gChoque3, gTroca, painel, armario, armarioCodigo, armarioArrombar, armarioArrombar2, armarioAberto,
                 cFaltaVela, cGuarda, cFaltaFusivel, cTudoValdir, cTudoGerador);
        ComFundo("bg_deposito", prateleiraFusivel, prateleiraVazia, mantimentos, caixasPe, caixasVazias);
        ComFundo("bg_caminhonete", camVela, camVazia, eFaltaChave, eGuarda, eFaltaFusivel, eTudoValdir, eTudoGerador);
        ComFundo("bg_radio_px", r0, r1, rDesl, rCongela, rQuieto, rUsado);
        return ato;
    }

    // Coloca a ilustração "Backgrounds/<imagem>" atrás dos nós, se o arquivo existir
    static void ComFundo(string imagem, params DialogueNode[] nos)
    {
        Sprite fundo = Imagem("Backgrounds/" + imagem);
        if (fundo == null) return;
        foreach (DialogueNode no in nos)
        {
            if (no == null || no.fundo != null) continue;
            no.fundo = fundo;
            EditorUtility.SetDirty(no);
        }
    }

    // Depois de pegar uma peça, quem joga diz o que falta e o objetivo muda sozinho.
    //   faltaOutra   fala padrão: falta a outra peça (a vela ou a chave de vela)
    //   guarda       ainda não conversou com o Seu Valdir sobre a vela: só guarda a peça, sem objetivo novo
    //   faltaFusivel tem a vela e a chave de vela, mas não o fusível
    //   tudoValdir   tem tudo e o Seu Valdir (acordado) ainda não deu a dica da chave geral
    //   tudoGerador  tem tudo: vai consertar
    // "flagOutra": a flag da outra peça (pegou_vela ou pegou_chave_vela).
    static void PassoSeguinte(DialogueNode faltaOutra, DialogueNode guarda, DialogueNode faltaFusivel,
                              DialogueNode tudoValdir, DialogueNode tudoGerador, string flagOutra)
    {
        Desviar(faltaOutra, "Tudo na mão e o Seu Valdir ainda não deu a dica", tudoValdir, Condicao.Flag(flagOutra),
                Condicao.Flag("pegou_fusivel"), Condicao.SemFlag("valdir_conversa3"), Condicao.SemFlag("valdir_dormindo"));
        Desviar(faltaOutra, "Tudo na mão", tudoGerador, Condicao.Flag(flagOutra), Condicao.Flag("pegou_fusivel"));
        Desviar(faltaOutra, "Falta só o fusível", faltaFusivel, Condicao.Flag(flagOutra));
        Desviar(faltaOutra, "O Seu Valdir ainda não falou da vela", guarda, Condicao.SemFlag("valdir_conversa2"));
    }

    // Coloca as interações do ato nos objetos dos interiores
    static InteracaoPorEtapa ComEtapas(GameObject obj, List<InteracaoPorEtapa.Etapa> etapas, float raio, Vector2 deslocamento)
    {
        var area = obj.AddComponent<CircleCollider2D>();
        area.isTrigger = true;
        area.radius = raio;
        area.offset = deslocamento;
        var inter = obj.AddComponent<InteracaoPorEtapa>();
        inter.acao = "Examinar";
        inter.etapas = etapas;
        return inter;
    }

    static GameObject Enesimo(Interior interior, char letra, int indice)
    {
        return interior.objetos.TryGetValue(letra, out List<GameObject> lista) && lista.Count > indice ? lista[indice] : null;
    }

    static void LigarAtoGerador(Interior pousada, Interior casa, GameObject geradorDeDentro)
    {
        if (geradorDeDentro != null) ComEtapas(geradorDeDentro, ATO.gerador, 1.3f, new Vector2(0f, 0.4f));

        GameObject cama = pousada.Primeiro('Z');
        if (cama != null) ComEtapas(cama, ATO.valdir, 1.4f, new Vector2(0f, 0.6f));

        GameObject cabideiro = pousada.Primeiro('c');
        if (cabideiro != null) ComEtapas(cabideiro, ATO.casaco, 1.1f, new Vector2(0f, 0.1f));

        GameObject porta = pousada.Primeiro('D');
        if (porta != null)
        {
            var trancada = porta.GetComponent<PortaTrancada>();
            trancada.exigeFlag = "";
            trancada.exigeItem = ATO.chaveDeposito;
            trancada.flagAoAbrir = "deposito_aberto";
            trancada.mensagemTrancada = "A porta do depósito está trancada. A chave deve estar com alguém da casa.";
        }

        GameObject prateleira = Enesimo(pousada, 'P', 0);
        if (prateleira != null) ComEtapas(prateleira, ATO.prateleira, 1.2f, new Vector2(0f, 0.1f));
        GameObject mantimentos = Enesimo(pousada, 'P', 1);
        if (mantimentos != null) ComEtapas(mantimentos, ATO.mantimentos, 1.2f, new Vector2(0f, 0.1f));
        GameObject caixas = Enesimo(pousada, 'x', 0);
        if (caixas != null) ComEtapas(caixas, ATO.caixas, 1.1f, new Vector2(0f, 0.2f));

        GameObject armario = casa.Primeiro('A');
        if (armario != null)
        {
            ComEtapas(armario, ATO.armario, 1.2f, new Vector2(0f, 0.1f));
            // Os números riscados só aparecem no flash do Rafa
            var codigo = armario.AddComponent<Fotografavel>();
            codigo.deslocamento = new Vector2(0f, 0.6f);
            codigo.alcance = 4f;
            codigo.flag = "codigo_cadeado";
            codigo.foto = ATO.fotoCadeado;
            codigo.no = ATO.fotoDoCodigo;
            codigo.condicoes = new List<Condicao> { Condicao.SemFlag("armario_aberto") };
        }
        GameObject painel = casa.Primeiro('Q');
        if (painel != null) ComEtapas(painel, ATO.painel, 1.2f, new Vector2(0f, 0.1f));
    }

    // Atalhos de teste (F3 a F9, só no Play do editor): pontos de chegada e itens do ato
    static void CriarAtalhosDeTeste(GameObject diretor)
    {
        var atalhos = diretor.AddComponent<AtalhosDeTeste>();
        var raiz = new GameObject("PontosDeTeste").transform;
        atalhos.pontos = new[]
        {
            PontoDeTeste(raiz, "F5_QuartoDoZelador", OrigemPousada + new Vector2(4.5f, 2.2f)),
            PontoDeTeste(raiz, "F6_CasaDoGerador", OrigemCasaGerador + new Vector2(5.5f, 2.6f)),
            PontoDeTeste(raiz, "F7_Caminhonete", new Vector2(17.6f, 25.6f)),
            // capítulo "O que a Luana viu"
            LUANA != null ? LUANA.pontoTesteQuarto : null,   // F3: porta do quarto da Luana
            LUANA != null ? LUANA.pontoTesteTrilha : null,   // F4: entrada da trilha das araucárias
        };
        atalhos.itens = new[] { ATO.chaveDeposito, ATO.fusivel, ATO.vela, ATO.chaveVela, ATO.peDeCabra };
    }

    static Transform PontoDeTeste(Transform raiz, string nome, Vector2 posicao)
    {
        var ponto = new GameObject(nome).transform;
        ponto.SetParent(raiz, false);
        ponto.position = posicao;
        return ponto;
    }

    // A caminhonete do Seu Valdir, parada no fim da estrada (borda norte do mapa de fora).
    // A arte é de 3/4 e fica na DIAGONAL: a frente embaixo, à esquerda, e a caçamba em cima, à direita.
    // Com uma imagem só, a ordem de desenho teria uma única "linha da frente" e quem andasse ao lado da caçamba
    // ficaria por trás dela (parecendo atravessar a lataria). Por isso a imagem é desenhada em fatias verticais
    // de 0,6 m (Props/caminhonete_fatias/fatia_1, 2, 3...) e cada fatia é ordenada pela frente da base naquele trecho.
    // A colisão é o contorno da base no chão (um paralelogramo), medido na própria arte.
    // Imagem de 6 m x 4,1 m (600 x 411 px, 100 px por metro), com o monte de neve em volta.
    static readonly Vector2 PosicaoDaCaminhonete = new Vector2(14.4f, 25.2f); // longe da araucária da esquerda e da placa da trilha
    static readonly Vector2[] BaseDaCaminhonete =
    {
        new Vector2(-1.30f, 0.43f), // frente, do lado de cá (embaixo do para-choque)
        new Vector2(2.60f, 2.20f),  // traseira, do lado de cá
        new Vector2(1.23f, 2.89f),  // traseira, do lado de lá
        new Vector2(-2.67f, 1.11f), // frente, do lado de lá
    };
    const float LarguraDaFatia = 0.6f;

    static void CriarCaminhonete(Transform objetos)
    {
        var caminhonete = new GameObject("Caminhonete");
        caminhonete.transform.SetParent(objetos, false);
        caminhonete.transform.position = PosicaoDaCaminhonete;

        var fatias = new List<Sprite>();
        for (int i = 1; i <= 40; i++)
        {
            Sprite fatia = Imagem("Props/caminhonete_fatias/fatia_" + i);
            if (fatia == null) break;
            fatias.Add(fatia);
        }
        if (fatias.Count == 0) fatias.Add(Imagem("Props/caminhonete")); // sem as fatias: a imagem inteira
        float largura = fatias.Count == 1 && fatias[0] != null ? fatias[0].bounds.size.x : LarguraDaFatia;
        float inicio = -fatias.Count * largura / 2f;
        for (int i = 0; i < fatias.Count; i++)
        {
            float centro = inicio + (i + 0.5f) * largura;
            var obj = new GameObject("Fatia" + (i + 1));
            obj.transform.SetParent(caminhonete.transform, false);
            obj.transform.localPosition = new Vector2(centro, 0f);
            var render = obj.AddComponent<SpriteRenderer>();
            render.sprite = fatias[i];
            if (materialSprite != null) render.sharedMaterial = materialSprite;
            // um pouco antes da frente: quem encosta na lataria (a colisão do pé fica 0,35 m acima dele) aparece na frente
            render.sortingOrder = Ordem(PosicaoDaCaminhonete.y + FrenteDoContorno(BaseDaCaminhonete, centro) - 0.05f);
        }

        var colisao = caminhonete.AddComponent<PolygonCollider2D>();
        colisao.points = BaseDaCaminhonete;

        // Sombra no chão e sombra da lanterna: ao longo da caminhonete, girada como ela
        Vector2 meio = Vector2.zero;
        foreach (Vector2 p in BaseDaCaminhonete) meio += p / BaseDaCaminhonete.Length;
        Vector2 eixo = BaseDaCaminhonete[1] - BaseDaCaminhonete[0];
        float giro = Mathf.Atan2(eixo.y, eixo.x) * Mathf.Rad2Deg;
        SpriteRenderer sombra = SombraNoChao(caminhonete, eixo.magnitude + 0.6f, 1.4f);
        sombra.transform.localPosition = new Vector3(meio.x, meio.y, 0f);
        sombra.transform.localRotation = Quaternion.Euler(0f, 0f, giro);
        SombraProjetada(caminhonete, new Vector2(eixo.magnitude, 1.1f), Vector2.zero, false);
        Transform sombraDaLuz = caminhonete.transform.Find("SombraProjetada");
        if (sombraDaLuz != null)
        {
            sombraDaLuz.localPosition = new Vector3(meio.x, meio.y, 0f);
            sombraDaLuz.localRotation = Quaternion.Euler(0f, 0f, giro);
        }

        // A área do E cobre a caminhonete inteira, com folga: dá para pegar a vela chegando pela estrada,
        // pela frente ou pela traseira
        var area = caminhonete.AddComponent<BoxCollider2D>();
        area.isTrigger = true;
        area.size = new Vector2(7.6f, 4.8f);
        area.offset = new Vector2(0.3f, 1.6f);
        var inter = caminhonete.AddComponent<InteracaoPorEtapa>();
        inter.acao = "Examinar";
        inter.etapas = ATO.caminhonete;

        // Um reflexo pulsando na caçamba (a embalagem da vela): aparece quando o Seu Valdir fala da vela
        Light2D brilho = NovaLuz("BrilhoDaVela", caminhonete.transform, PosicaoDaCaminhonete + new Vector2(1.6f, 3.3f), Light2D.LightType.Point,
                                 new Color(1f, 0.86f, 0.55f), 1.6f, 2.4f); // mais forte: antes quase não aparecia
        SombraDaLuz(brilho, 0f);
        brilho.pointLightInnerRadius = 0.1f;
        var pista = brilho.gameObject.AddComponent<BrilhoDePista>();
        pista.apareceComFlag = "valdir_conversa2";
        pista.someComFlag = "pegou_vela";
        pista.intensidadeMaxima = 1.6f;
        pista.velocidade = 1f;
    }

    // A borda de baixo (a frente) de um contorno no ponto x: o menor y entre as arestas que passam por ali.
    // Fora do contorno, vale a ponta mais próxima.
    static float FrenteDoContorno(Vector2[] contorno, float x)
    {
        float minX = float.MaxValue, maxX = float.MinValue;
        foreach (Vector2 p in contorno) { minX = Mathf.Min(minX, p.x); maxX = Mathf.Max(maxX, p.x); }
        x = Mathf.Clamp(x, minX, maxX);
        float frente = float.MaxValue;
        for (int i = 0; i < contorno.Length; i++)
        {
            Vector2 a = contorno[i], b = contorno[(i + 1) % contorno.Length];
            if (Mathf.Approximately(a.x, b.x) || x < Mathf.Min(a.x, b.x) || x > Mathf.Max(a.x, b.x)) continue;
            frente = Mathf.Min(frente, Mathf.Lerp(a.y, b.y, (x - a.x) / (b.x - a.x)));
        }
        return frente == float.MaxValue ? 0f : frente;
    }
}
