using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.UI;

// Sistema de diálogo e decisões (critério "Mecânica Básica").
// Aparece POR CIMA do mapa e pausa o jogo (Time.timeScale = 0) enquanto está aberto.
// Quem abre um diálogo: o GameDirector (abertura), objetos Interativos (tecla E)
// e Zonas de Gatilho (quando a personagem entra numa área).
//
// Controles: clique, ESPAÇO ou ENTER avançam o texto. Mouse escolhe as opções.
public class DialogueManager : MonoBehaviour
{
    public static DialogueManager Instance { get; private set; }

    // Avisa o mapa sobre eventos escritos nos nós (ex.: "apagao"). O GameDirector escuta.
    public static event System.Action<string> AoEvento;

    public bool Aberto { get; private set; }

    // Quem sabe tocar as cenas no mapa (campo "Cena Antes" dos nós). O GameDirector preenche.
    public static System.Func<string, IEnumerator> ExecutarCena;

    [Header("Painel do diálogo (some quando fecha)")]
    public CanvasGroup painelDialogo;
    public Image ilustracao;
    public Image retrato;

    [Header("Caixa de diálogo")]
    public Text nome;
    public Text fala;
    public GameObject indicadorContinuar;
    public Font fonteFala;
    public Font fonteNarrador;
    public float letrasPorSegundo = 45f;

    [Header("Escolhas")]
    public RectTransform painelEscolhas;
    [Tooltip("Botão desativado que é copiado para cada escolha")]
    public Button modeloBotao;
    [Tooltip("Image do tipo Filled que mostra o tempo restante")]
    public Image barraTempo;

    [Header("Ação rápida (QTE)")]
    public GameObject painelAcaoRapida;
    public Text textoAcaoRapida;
    public Image barraAcaoRapida;

    [Header("Efeito mariposa")]
    public CanvasGroup avisoMariposa;
    public Text textoMariposa;

    [Header("Cores")]
    public Color corNarrador = new Color(0.72f, 0.78f, 0.85f);
    public Color corFala = new Color(0.93f, 0.95f, 0.97f);
    public Color corPerigo = new Color(0.88f, 0.33f, 0.37f);

    // Em que momento o diálogo está. Evita, por exemplo, que um clique
    // avance o texto enquanto os botões de escolha estão na tela.
    enum Etapa { Fechado, Digitando, EsperandoAvancar, Escolhendo, AcaoRapida, Cena, Saindo }

    Etapa etapa = Etapa.Fechado;
    DialogueNode atual;
    string textoAtual; // o texto do nó atual já com {nome} e {guria} trocados
    Coroutine digitacao, contagem, aviso, transicaoIlustracao;
    readonly List<GameObject> botoesCriados = new List<GameObject>();

    GameState Estado => GameManager.Instance.Estado;

    void Awake()
    {
        Instance = this;
        modeloBotao.gameObject.SetActive(false);
        painelAcaoRapida.SetActive(false);
        avisoMariposa.alpha = 0f;
        ilustracao.color = new Color(1f, 1f, 1f, 0f);
        MostrarPainel(false);
    }

    void Update()
    {
        if (MenuPausa.Pausado || !Aberto || !ApertouAvancar()) return; // pausado (ESC): o diálogo espera

        if (etapa == Etapa.Digitando) TerminarDigitacao();     // 1º toque: mostra o texto todo
        else if (etapa == Etapa.EsperandoAvancar) Avancar();   // 2º toque: vai para o próximo nó
    }

    // Input System novo: lê teclado e mouse diretamente.
    bool ApertouAvancar()
    {
        var teclado = Keyboard.current;
        var mouse = Mouse.current;
        bool tecla = teclado != null && (teclado.spaceKey.wasPressedThisFrame || teclado.enterKey.wasPressedThisFrame);
        bool clique = mouse != null && mouse.leftButton.wasPressedThisFrame;
        return tecla || clique;
    }

    // Quanto tempo passou neste quadro para os cronômetros do diálogo (escolha com tempo e ação rápida).
    // Com o menu de pausa aberto, o relógio para.
    static float PassoDoRelogio => MenuPausa.Pausado ? 0f : Time.unscaledDeltaTime;

    // ---------- Abrir e fechar ----------

    public void Iniciar(DialogueNode no)
    {
        if (no == null) return;
        Aberto = true;
        Time.timeScale = 0f; // pausa o mapa: personagem e criatura param
        MostrarPainel(true);
        Mostrar(no);
    }

    void Fechar()
    {
        LimparEscolhas();
        etapa = Etapa.Fechado;
        Aberto = false;
        MostrarPainel(false);
        TrocarIlustracao(null);
        Time.timeScale = 1f;
    }

    void MostrarPainel(bool visivel)
    {
        painelDialogo.alpha = visivel ? 1f : 0f;
        painelDialogo.blocksRaycasts = visivel;
        painelDialogo.interactable = visivel;
    }

    // ---------- Mostrar um nó ----------

    void Mostrar(DialogueNode no)
    {
        no = Desviar(no);
        if (no == null) { Fechar(); return; } // fim deste trecho: volta para o mapa

        // Este nó pede uma cena no mapa antes da fala: o diálogo some enquanto ela acontece
        if (!string.IsNullOrEmpty(no.cenaAntes) && ExecutarCena != null && etapa != Etapa.Cena)
        {
            StartCoroutine(CenaAntes(no));
            return;
        }

        atual = no;
        LimparEscolhas();

        // Efeitos que acontecem assim que o nó aparece
        Estado.AtivarFlag(no.ativarFlag);
        if (no.matarPersonagem != null) Estado.Matar(no.matarPersonagem);
        if (no.consequencias != null) foreach (Consequencia c in no.consequencias) c?.Aplicar();
        if (!string.IsNullOrEmpty(no.avisoMariposa)) MostrarAviso(Preencher(no.avisoMariposa), no.matarPersonagem != null);
        DispararEventos(no.evento);
        TrocarIlustracao(no.fundo);

        // Narrador (sem falante) não tem retrato nem nome, e o texto fica em itálico.
        // "Fala quem joga": o falante é o personagem controlado agora.
        CharacterData falante = no.FalanteAgora;
        bool narrador = falante == null;
        Sprite imagem = narrador ? null : falante.Retrato(no.expressao);
        retrato.gameObject.SetActive(imagem != null);
        retrato.sprite = imagem;

        nome.gameObject.SetActive(!narrador);
        if (!narrador)
        {
            nome.text = falante.nome;
            nome.color = falante.cor;
        }

        fala.font = narrador ? fonteNarrador : fonteFala;
        fala.color = narrador ? corNarrador : corFala;

        textoAtual = Preencher(no.texto ?? "");
        if (digitacao != null) StopCoroutine(digitacao);
        digitacao = StartCoroutine(Digitar(textoAtual));
    }

    // Desvios do nó (DialogueNode.desvios): se as condições de um deles valem, o nó é trocado pelo destino.
    // O limite evita um laço infinito se dois nós desviarem um para o outro por engano.
    static DialogueNode Desviar(DialogueNode no)
    {
        for (int i = 0; i < 10 && no != null; i++)
        {
            Desvio desvio = no.DesvioQueVale();
            if (desvio == null) return no;
            no = desvio.destino;
        }
        return no;
    }

    // Troca as palavras que dependem de quem está jogando: {nome} e {guria}
    public static string Preencher(string texto)
    {
        if (string.IsNullOrEmpty(texto) || texto.IndexOf('{') < 0) return texto;
        Personagem p = Personagem.Ativo;
        string nomeAtivo = p != null ? p.Nome : "";
        string tratamento = p != null && p.dados != null && !string.IsNullOrEmpty(p.dados.tratamento) ? p.dados.tratamento : "guria";
        return texto.Replace("{nome}", nomeAtivo).Replace("{guria}", tratamento);
    }

    IEnumerator CenaAntes(DialogueNode no)
    {
        etapa = Etapa.Cena;
        LimparEscolhas();
        indicadorContinuar.SetActive(false);
        MostrarPainel(false);
        TrocarIlustracao(null);
        Time.timeScale = 1f; // o mapa volta a se mexer (a Lena continua parada: o diálogo segue "aberto")

        yield return StartCoroutine(ExecutarCena(no.cenaAntes));

        Time.timeScale = 0f;
        MostrarPainel(true);
        Mostrar(no);          // agora mostra a fala normalmente
    }

    void DispararEventos(string eventos)
    {
        if (string.IsNullOrEmpty(eventos)) return;
        foreach (string evento in eventos.Split(';'))
        {
            string limpo = evento.Trim();
            if (limpo.Length > 0) AoEvento?.Invoke(limpo);
        }
    }

    // Efeito de máquina de escrever: uma letra por vez.
    // Usa tempo "Realtime" porque o jogo está pausado durante o diálogo.
    IEnumerator Digitar(string texto)
    {
        etapa = Etapa.Digitando;
        indicadorContinuar.SetActive(false);
        fala.text = "";

        int letras = 0;
        for (int i = 1; i <= texto.Length; i++)
        {
            fala.text = texto.Substring(0, i);
            if (char.IsLetterOrDigit(texto[i - 1]) && ++letras % 3 == 1)
                AudioManager.Instance.Som("ui_texto", 0.18f, 0.08f); // tique suave de máquina de escrever
            yield return new WaitForSecondsRealtime(1f / letrasPorSegundo);
        }
        digitacao = null;
        TextoCompleto();
    }

    void TerminarDigitacao()
    {
        if (digitacao != null) StopCoroutine(digitacao);
        digitacao = null;
        fala.text = textoAtual;
        TextoCompleto();
    }

    // O texto terminou de aparecer: decide o que vem agora
    void TextoCompleto()
    {
        if (atual.TemEscolhas) MostrarEscolhas();
        else if (atual.temAcaoRapida) contagem = StartCoroutine(AcaoRapida());
        else
        {
            etapa = Etapa.EsperandoAvancar;
            indicadorContinuar.SetActive(true);
        }
    }

    void Avancar()
    {
        if (atual.ehFinal)
        {
            etapa = Etapa.Saindo;
            GameManager.Instance.IrParaFinal();
            return;
        }
        Mostrar(atual.ProximoNo(Estado));
    }

    // ---------- Escolhas ----------

    void MostrarEscolhas()
    {
        etapa = Etapa.Escolhendo;

        foreach (Choice escolha in atual.escolhas)
        {
            // Algumas opções só aparecem se uma decisão anterior foi tomada
            if (!string.IsNullOrEmpty(escolha.flagNecessaria) && !Estado.TemFlag(escolha.flagNecessaria)) continue;
            // ...ou se um personagem ainda estiver vivo
            if (escolha.personagemPrecisaEstarVivo != null && !Estado.EstaVivo(escolha.personagemPrecisaEstarVivo)) continue;
            // ...ou se as condições da opção valerem (ex.: ter um item)
            if (!Condicao.Todas(escolha.condicoes)) continue;

            Button botao = Instantiate(modeloBotao, painelEscolhas);
            botao.gameObject.SetActive(true);
            botao.GetComponentInChildren<Text>().text = Preencher(escolha.texto);

            Choice escolhida = escolha; // cópia local para o botão lembrar qual escolha ele representa
            botao.onClick.AddListener(() => Escolher(escolhida));
            botoesCriados.Add(botao.gameObject);
        }

        if (botoesCriados.Count == 0)
        {
            // Nenhuma opção disponível: segue para o "proximo" normalmente
            etapa = Etapa.EsperandoAvancar;
            indicadorContinuar.SetActive(true);
            return;
        }

        painelEscolhas.gameObject.SetActive(true);
        if (atual.tempoLimite > 0f) contagem = StartCoroutine(Cronometro(atual.tempoLimite));
    }

    void Escolher(Choice escolha)
    {
        if (etapa != Etapa.Escolhendo) return;
        if (contagem != null) { StopCoroutine(contagem); contagem = null; }

        AudioManager.Instance.Som("ui_clique");
        Estado.AtivarFlag(escolha.flagQueAtiva);
        if (escolha.consequencias != null) foreach (Consequencia c in escolha.consequencias) c?.Aplicar();
        if (!string.IsNullOrEmpty(escolha.avisoMariposa)) MostrarAviso(Preencher(escolha.avisoMariposa), false);

        Mostrar(escolha.destino);
    }

    // Escolha com tempo: se acabar, o jogo decide pelo jogador
    IEnumerator Cronometro(float total)
    {
        barraTempo.gameObject.SetActive(true);
        float proximoTique = total;
        for (float resta = total; resta > 0f; resta -= PassoDoRelogio)
        {
            barraTempo.fillAmount = resta / total;
            if (resta <= proximoTique) // tique-taque: a cada segundo, e mais rápido no fim
            {
                AudioManager.Instance.Som("ui_relogio", resta < 2f ? 0.75f : 0.55f, 0.03f);
                proximoTique = resta - (resta < 2f ? 0.5f : 1f);
            }
            yield return null;
        }
        contagem = null;

        if (atual.seTempoAcabar != null)
        {
            MostrarAviso("O tempo acabou.", true);
            Mostrar(atual.seTempoAcabar);
        }
        else
        {
            Escolher(atual.escolhas[atual.escolhas.Count - 1]);
        }
    }

    void LimparEscolhas()
    {
        foreach (GameObject botao in botoesCriados) Destroy(botao);
        botoesCriados.Clear();
        painelEscolhas.gameObject.SetActive(false);
        barraTempo.gameObject.SetActive(false);
        painelAcaoRapida.SetActive(false);
    }

    // ---------- Ação rápida (QTE) ----------

    IEnumerator AcaoRapida()
    {
        etapa = Etapa.AcaoRapida;
        painelAcaoRapida.SetActive(true);

        int toques = 0;
        float total = atual.tempoAcaoRapida;
        yield return null; // espera um quadro para não contar o toque que terminou o texto

        for (float resta = total; resta > 0f && toques < atual.toquesNecessarios; resta -= PassoDoRelogio)
        {
            if (!MenuPausa.Pausado && ApertouAvancar())
            {
                toques++;
                AudioManager.Instance.Som("ui_clique", 0.7f, 0.25f);
            }
            textoAcaoRapida.text = "APERTE ESPAÇO!   " + toques + "/" + atual.toquesNecessarios;
            barraAcaoRapida.fillAmount = resta / total;
            yield return null;
        }

        contagem = null;
        painelAcaoRapida.SetActive(false);
        bool conseguiu = toques >= atual.toquesNecessarios;
        Mostrar(conseguiu ? atual.seConseguir : atual.seFalhar);
    }

    // ---------- Efeitos visuais ----------

    // Público: o mapa também usa (ex.: ao pegar pilhas ou quando a luz afasta a criatura)
    public void MostrarAviso(string mensagem, bool perigo)
    {
        if (aviso != null) StopCoroutine(aviso);
        aviso = StartCoroutine(Aviso(mensagem, perigo));
        if (!perigo) AudioManager.Instance.Som("mariposa", 0.8f);
    }

    IEnumerator Aviso(string mensagem, bool perigo)
    {
        textoMariposa.text = mensagem;
        textoMariposa.color = perigo ? corPerigo : corFala;
        yield return FadeGrupo(avisoMariposa, 1f, 0.4f);
        yield return new WaitForSecondsRealtime(3f);
        yield return FadeGrupo(avisoMariposa, 0f, 0.8f);
        aviso = null;
    }

    IEnumerator FadeGrupo(CanvasGroup grupo, float para, float duracao)
    {
        float de = grupo.alpha;
        for (float t = 0f; t < duracao; t += Time.unscaledDeltaTime)
        {
            grupo.alpha = Mathf.Lerp(de, para, t / duracao);
            yield return null;
        }
        grupo.alpha = para;
    }

    // Ilustração em tela cheia: aparece suavemente quando o nó tem uma, e some quando não tem
    void TrocarIlustracao(Sprite nova)
    {
        if (nova == ilustracao.sprite && (nova != null) == (ilustracao.color.a > 0.5f)) return;
        if (transicaoIlustracao != null) StopCoroutine(transicaoIlustracao);
        transicaoIlustracao = StartCoroutine(FadeIlustracao(nova));
    }

    IEnumerator FadeIlustracao(Sprite nova)
    {
        const float duracao = 0.7f;
        float de = ilustracao.color.a;
        if (nova != null) ilustracao.sprite = nova;
        float para = nova != null ? 1f : 0f;
        for (float t = 0f; t < duracao; t += Time.unscaledDeltaTime)
        {
            ilustracao.color = new Color(1f, 1f, 1f, Mathf.Lerp(de, para, t / duracao));
            yield return null;
        }
        ilustracao.color = new Color(1f, 1f, 1f, para);
        if (nova == null) ilustracao.sprite = null;
        transicaoIlustracao = null;
    }
}
