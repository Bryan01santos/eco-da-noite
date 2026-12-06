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

// Parte do montador: as cenas MainMenu e Ending.
public static partial class MontarJogo
{
    // ====================================================================
    // CENA: MENU PRINCIPAL
    // ====================================================================

    static void CriarCenaMenu()
    {
        Scene cena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CriarCamera(5f);
        Transform canvas = CriarCanvas();
        var menu = canvas.gameObject.AddComponent<MainMenu>();

        Esticar(NovaImagem("Fundo", canvas, Color.white, Imagem("UI/ui_menu_fundo")));
        CriarNeve(canvas);

        Posicionar(NovoTexto("Titulo", canvas, "Eco da Noite", fonteTitulo, 150, Neve, TextAnchor.MiddleLeft),
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(160f, 170f), new Vector2(1100f, 190f));
        Posicionar(NovoTexto("Subtitulo", canvas, "Sobreviva até o amanhecer.", fonteItalico, 38, Geada, TextAnchor.MiddleLeft),
            new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(166f, 60f), new Vector2(1000f, 60f));

        Button iniciar = NovoBotao("BotaoIniciar", canvas, "Iniciar");
        Posicionar(iniciar, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(160f, -80f), new Vector2(440f, 86f));
        UnityEventTools.AddPersistentListener(iniciar.onClick, new UnityAction(menu.Iniciar));

        Button comoJogar = NovoBotao("BotaoComoJogar", canvas, "Como jogar");
        Posicionar(comoJogar, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(160f, -186f), new Vector2(440f, 86f));
        UnityEventTools.AddPersistentListener(comoJogar.onClick, new UnityAction(menu.ComoJogar));
        menu.botaoComoJogar = comoJogar.gameObject;

        Button sair = NovoBotao("BotaoSair", canvas, "Sair");
        Posicionar(sair, new Vector2(0f, 0.5f), new Vector2(0f, 0.5f), new Vector2(160f, -292f), new Vector2(440f, 86f));
        UnityEventTools.AddPersistentListener(sair.onClick, new UnityAction(menu.Sair));

        Posicionar(NovoTexto("Rodape", canvas, "Use fones de ouvido. Jogue no escuro.", fonteItalico, 24, Nevoa, TextAnchor.MiddleLeft),
            Vector2.zero, Vector2.zero, new Vector2(160f, 50f), new Vector2(1000f, 40f));

        // Créditos em pixel art no canto inferior direito (tamanhos múltiplos de 8 = pixels inteiros)
        Text creditos = NovoTexto("Creditos", canvas,
            "<size=16><color=#6D7F97>desenvolvido por:</color></size>\nBryan Abner Santos\nGuilherme Benjamim Sordi",
            fontePixel, 24, Geada, TextAnchor.LowerRight);
        creditos.supportRichText = true;
        creditos.horizontalOverflow = HorizontalWrapMode.Overflow;
        creditos.lineSpacing = 1.5f;
        var sombraPixel = creditos.gameObject.AddComponent<Shadow>(); // sombra dura de 3 px, estilo retrô
        sombraPixel.effectColor = new Color(0f, 0f, 0f, 0.85f);
        sombraPixel.effectDistance = new Vector2(3f, -3f);
        Posicionar(creditos, new Vector2(1f, 0f), new Vector2(1f, 0f), new Vector2(-48f, 44f), new Vector2(760f, 140f));

        // Tela "Como jogar" (por cima de tudo, começa escondida)
        GameObject painelComoJogar = CriarPainelComoJogar(canvas, out Button voltar);
        UnityEventTools.AddPersistentListener(voltar.onClick, new UnityAction(menu.FecharComoJogar));
        menu.painelComoJogar = painelComoJogar;

        CriarEventSystem(iniciar.gameObject);
        EditorSceneManager.SaveScene(cena, PastaCenas + "/MainMenu.unity");
    }

    // ====================================================================
    // CENA: FINAL
    // ====================================================================

    static void CriarCenaFinal(Dictionary<string, CharacterData> elenco)
    {
        Scene cena = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single);
        CriarCamera(5f);
        Transform canvas = CriarCanvas();
        // Esta tela é empilhada de cima para baixo (título, texto, cartões, botões): ajusta pela ALTURA,
        // assim em telas mais largas que 16:9 os cartões não descem em cima dos botões.
        canvas.GetComponent<CanvasScaler>().matchWidthOrHeight = 1f;
        var tela = canvas.gameObject.AddComponent<EndingScreen>();
        CharacterData lena = Ficha("lena"), caio = Ficha("caio"), rafa = Ficha("rafa"), bia = Ficha("bia");
        tela.personagens = new[] { lena, caio, rafa, bia };
        // Frases do final, na ordem de importância. Do mesmo grupo, aparece só a primeira que vale.
        tela.epilogos = new[]
        {
            Frase("gerador", "gerador_ligado", "O gerador aguentou até o amanhecer. A pousada não ficou mais no escuro."),
            Frase("gerador", "noite_no_escuro", "Sem o gerador, vocês esperaram o sol em volta do fogo."),

            // Capítulo "O que a Luana viu" (quarto da Luana e trilha das araucárias)
            Frase("verdade", "pegou_pingente", "Lena voltou para casa com o pingente da Luana e uma certeza: a criatura do abrigo nunca foi a irmã dela.", Condicao.Flag("sabe_que_nao_e_luana"), Condicao.Vivo(lena)),
            Frase("verdade", "pegou_pingente", "Lena voltou para casa com o pingente e o diário da Luana. Leu a última página de novo e de novo, até decorar.", Condicao.Flag("guardou_diario"), Condicao.Vivo(lena)),
            Frase("verdade", "pegou_pingente", "Lena voltou para casa com o pingente da Luana apertado na mão. Era tudo o que tinha sobrado dela.", Condicao.Vivo(lena)),
            Frase("verdade", "sabe_que_nao_e_luana", "No abrigo velho, a criatura disse que não era a Luana. Pela primeira vez em um ano, Lena acreditou que a irmã não estava presa lá."),
            Frase("verdade", "saiu_em_silencio", "O pingente da Luana ficou no abrigo velho. Lena sabe exatamente onde."),
            Frase("verdade", "guardou_diario", "Lena guardou o diário da Luana. Na última página: “Amanhã eu peço desculpa.”", Condicao.Vivo(lena)),
            Frase("verdade", "deixou_diario", "O diário da Luana ficou aberto na escrivaninha, na última página. Era o lugar dele."),

            Frase("caio", "caio_vai_contar", "Na delegacia, o Caio contou o que aconteceu na trilha. Pela primeira vez, a história da Luana fez sentido.", Condicao.Vivo(caio)),
            Frase("caio", "caio_perdoado", "Lena e Caio desceram a serra lado a lado. O segredo da trilha ficou entre os dois.", Condicao.Vivo(caio)),
            Frase("caio", "caio_confrontado", "Lena não olhou para o Caio na descida da serra. Ele também não pediu que olhasse.", Condicao.Vivo(caio)),
            Frase("caio", "caio_confessou", "O Caio levou para a mata o que sabia da Luana. Pelo menos contou à Lena antes.", Condicao.Morto(caio)),

            Frase("abrigo", "caio_no_abrigo", "Na entrada do abrigo velho, um cachecol mostarda continua amarrado na viga. O Caio voltou lá. Desta vez, até o fim.", Condicao.Vivo(caio)),
            Frase("abrigo", "caio_no_abrigo", "O cachecol do Caio continua amarrado na entrada do abrigo velho.", Condicao.Morto(caio)),
            Frase("abrigo", "foto_do_abrigo", "No filme da Luana, revelado na cidade: o abrigo velho e marcas de mãos que nenhuma pessoa tem.", Condicao.Vivo(rafa)),
            Frase("abrigo", "foto_do_abrigo", "O filme da Luana voltou para a mata com o Rafa.", Condicao.Morto(rafa)),
            Frase("abrigo", "marca_trilha_1", "Tiras de um cachecol mostarda ainda marcam o caminho na trilha das araucárias."),

            Frase("valdir", "kit_no_valdir", "Com a tala da Bia, o Seu Valdir desceu a serra andando."),
            Frase("valdir", "deu_sedativo", "O Seu Valdir dormiu a noite inteira. Nunca soube o quanto aquele remédio custou."),
            Frase("valdir", "deu_analgesico", "O Seu Valdir passou a noite acordado, de ouvido no rádio, contando os barulhos lá fora."),
            Frase("valdir", "valdir_conversa1", "O Seu Valdir esperou o sol sozinho, no quarto dos fundos."),

            Frase("ferida", "kit_em_lena", "O curativo da Bia na mão da Lena aguentou até o hospital."),
            Frase("ferida", "kit_em_rafa", "O curativo da Bia no braço do Rafa aguentou até o hospital."),
            Frase("ferida", "kit_em_caio", "O curativo da Bia no ombro do Caio aguentou até o hospital.", Condicao.Vivo(caio),
                  new Condicao { tipo = TipoCondicao.PersonagemFerido, personagem = caio, nao = true }), // ferido de novo: vale a frase do Caio mancando
            Frase("ferida", "escapou_do_eco", "A Lena desceu a serra com três cortes no ombro. Nunca contou a ninguém o que a segurou na neve.", Condicao.Ferido(lena), Condicao.Vivo(lena)),
            Frase("ferida", "ferida_no_abrigo", "A Lena desceu a serra com o braço enfaixado e o pingente da Luana no pescoço.", Condicao.Ferido(lena), Condicao.Vivo(lena)),
            Frase("ferida", null, "A Lena desceu a serra com a mão ainda formigando do choque.", Condicao.Ferido(lena), Condicao.Vivo(lena)),
            Frase("ferida", null, "O Rafa desceu a serra com o braço queimado pelo painel.", Condicao.Ferido(rafa), Condicao.Vivo(rafa)),
            Frase("ferida", null, "A Bia desceu a serra com o braço queimado pelo painel.", Condicao.Ferido(bia), Condicao.Vivo(bia)),
            Frase("ferida", null, "O Caio desceu a serra mancando, com o cachecol rasgado e marcas de dedos compridos demais no ombro.", Condicao.Ferido(caio), Condicao.Vivo(caio)),

            Frase("radio", "chamou_resgate", "Às seis da manhã, o rádio da caminhonete chiou: a Defesa Civil tinha ouvido o chamado e estava subindo a serra.", Condicao.SemFlag("respondeu_radio")),
            Frase("radio", "respondeu_radio", "No rádio da caminhonete, a voz da Luana chamou a noite inteira. Ninguém respondeu de novo."),

            Frase("foto", "foto_do_eco", "Na mochila do Rafa, uma foto que ninguém vai conseguir explicar.", Condicao.Vivo(rafa)),
            Frase("foto", "foto_do_eco", "A câmera do Rafa nunca foi encontrada. A foto da criatura, também não.", Condicao.Morto(rafa)),

            Frase("voz", "respondeu_voz", "Lena respondeu à voz. A criatura agora sabe o nome dela."),
            Frase("voz", "ficou_em_silencio", "Ninguém respondeu à voz. Por enquanto, a criatura não sabe seus nomes.", Condicao.SemFlag("respondeu_radio")),
            Frase("luana", "camera_luana", "Lena guardou a câmera da Luana. A última foto mostra o que vive na trilha."),
            Frase("luz", "sabe_da_luz", "Agora eles sabem: a luz afasta a criatura."),
            Frase("luz", "sabe_do_flash", "Agora eles sabem: um clarão cega a criatura."),
        };

        Esticar(NovaImagem("Fundo", canvas, Color.white, Imagem("Backgrounds/bg_mirante_amanhecer")));
        Esticar(NovaImagem("Escurecer", canvas, new Color(0.03f, 0.04f, 0.08f, 0.6f)));

        tela.maximoDeFrases = 6; // 1 linha de sobreviventes + até 6 frases cabem acima dos cartões
        tela.titulo = NovoTexto("Titulo", canvas, "Todos viram o amanhecer", fonteTitulo, 104, Neve, TextAnchor.MiddleCenter);
        Posicionar(tela.titulo, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -80f), new Vector2(1700f, 150f));
        // O texto (até 7 linhas) termina antes dos cartões: antes a última frase ficava escondida atrás dos retratos
        tela.resumo = NovoTexto("Resumo", canvas, "", fonteItalico, 26, Geada, TextAnchor.UpperCenter);
        tela.resumo.lineSpacing = 1f;
        Posicionar(tela.resumo, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -205f), new Vector2(1640f, 260f));

        GameObject lista = NovoUI("ListaPersonagens", canvas);
        Posicionar(lista, new Vector2(0.5f, 0.5f), new Vector2(0.5f, 0.5f), new Vector2(0f, -152f), new Vector2(1600f, 400f));
        var layout = lista.AddComponent<HorizontalLayoutGroup>();
        layout.spacing = 48f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = false;
        layout.childControlHeight = false;
        layout.childForceExpandWidth = false;
        layout.childForceExpandHeight = false;
        tela.listaPersonagens = lista.transform;

        Image cartao = NovaImagem("ModeloCartao", lista.transform, new Color(0f, 0f, 0f, 0.35f));
        ((RectTransform)cartao.transform).sizeDelta = new Vector2(300f, 400f);
        Image foto = NovaImagem("Retrato", cartao.transform, Color.white);
        foto.preserveAspect = true;
        Posicionar(foto, new Vector2(0.5f, 1f), new Vector2(0.5f, 1f), new Vector2(0f, -10f), new Vector2(280f, 280f));
        Posicionar(NovoTexto("Nome", cartao.transform, "Nome", fonteTitulo, 44, Neve, TextAnchor.MiddleCenter),
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 58f), new Vector2(300f, 56f));
        Posicionar(NovoTexto("Status", cartao.transform, "Sobreviveu", fonteItalico, 26, Geada, TextAnchor.MiddleCenter),
            new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 16f), new Vector2(300f, 40f));
        tela.modeloCartao = cartao.gameObject;
        cartao.gameObject.SetActive(false);

        Button denovo = NovoBotao("BotaoJogarDeNovo", canvas, "Jogar de novo");
        Posicionar(denovo, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(-240f, 80f), new Vector2(440f, 86f));
        UnityEventTools.AddPersistentListener(denovo.onClick, new UnityAction(tela.JogarDeNovo));

        Button menu = NovoBotao("BotaoMenu", canvas, "Menu principal");
        Posicionar(menu, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(240f, 80f), new Vector2(440f, 86f));
        UnityEventTools.AddPersistentListener(menu.onClick, new UnityAction(tela.VoltarAoMenu));

        CriarEventSystem(denovo.gameObject);
        EditorSceneManager.SaveScene(cena, PastaCenas + "/Ending.unity");
    }

    static EndingScreen.Epilogo Frase(string grupo, string flag, string frase, params Condicao[] condicoes)
    {
        return new EndingScreen.Epilogo { grupo = grupo, flag = flag, frase = frase, condicoes = new List<Condicao>(condicoes) };
    }
}
