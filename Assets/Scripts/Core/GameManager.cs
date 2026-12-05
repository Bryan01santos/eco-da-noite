using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Existe uma única vez durante o jogo inteiro (padrão "singleton")
// e não é destruído quando a cena muda (DontDestroyOnLoad).
// Ele é criado sozinho quando o jogo começa: não precisa colocá-lo em nenhuma cena.
//
// Responsabilidades:
//  - guardar o GameState (flags e mortes) entre as cenas;
//  - trocar de cena com um fade para preto (critério "Passagem de Cena");
//  - escurecer a tela sem trocar de cena (passar por uma porta, trocar de personagem).
public class GameManager : MonoBehaviour
{
    // Nomes das cenas. Precisam ser iguais aos arquivos em Assets/Scenes
    // e estar na lista de cenas do build (o montador já faz isso).
    public const string CenaMenu = "MainMenu";
    public const string CenaJogo = "Game";
    public const string CenaFinal = "Ending";

    public static GameManager Instance { get; private set; }

    public GameState Estado { get; private set; } = new GameState();

    CanvasGroup telaFade;
    bool trocandoCena;

    // Verdadeiro enquanto a tela está escurecendo/clareando (os personagens não andam)
    public bool EmTransicao { get; private set; }

    // O Unity chama este método automaticamente antes da primeira cena carregar.
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Criar()
    {
        var objeto = new GameObject("GameManager");
        Instance = objeto.AddComponent<GameManager>();
        DontDestroyOnLoad(objeto);
        Instance.CriarTelaDeFade();
    }

    // Cria por código um Canvas com uma imagem preta que cobre a tela toda.
    void CriarTelaDeFade()
    {
        var canvasObj = new GameObject("TelaFade", typeof(Canvas), typeof(CanvasGroup), typeof(GraphicRaycaster));
        canvasObj.transform.SetParent(transform, false);

        var canvas = canvasObj.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000; // fica na frente de tudo

        telaFade = canvasObj.GetComponent<CanvasGroup>();
        telaFade.alpha = 0f;
        telaFade.blocksRaycasts = false;

        var preto = new GameObject("Preto", typeof(RectTransform), typeof(Image));
        preto.transform.SetParent(canvasObj.transform, false);
        var rt = (RectTransform)preto.transform;
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.offsetMin = Vector2.zero;
        rt.offsetMax = Vector2.zero;
        preto.GetComponent<Image>().color = Color.black;
    }

    public void NovoJogo()
    {
        Estado = new GameState(); // apaga as escolhas da partida anterior
        CarregarCena(CenaJogo);
    }

    public void IrParaFinal() => CarregarCena(CenaFinal);

    public void VoltarAoMenu() => CarregarCena(CenaMenu);

    public void CarregarCena(string nome)
    {
        if (!trocandoCena) StartCoroutine(TrocarCena(nome));
    }

    // Escurece a tela, executa "noEscuro" (ex.: levar a personagem para dentro da pousada) e clareia.
    // Usado pelas portas e pela troca de personagem. Não troca de cena.
    public void Transicao(System.Action noEscuro, float duracao = 0.35f)
    {
        if (!EmTransicao && !trocandoCena) StartCoroutine(Escurecer(noEscuro, duracao));
    }

    IEnumerator Escurecer(System.Action noEscuro, float duracao)
    {
        EmTransicao = true;
        telaFade.blocksRaycasts = true;
        yield return Fade(0f, 1f, duracao);
        noEscuro?.Invoke();
        yield return null; // um quadro no escuro: a câmera já chega no lugar novo
        yield return Fade(1f, 0f, duracao);
        telaFade.blocksRaycasts = false;
        EmTransicao = false;
    }

    // Escurece a tela, carrega a cena nova e clareia de novo.
    IEnumerator TrocarCena(string nome)
    {
        trocandoCena = true;
        EmTransicao = false;
        telaFade.blocksRaycasts = true; // impede cliques durante a troca

        yield return Fade(0f, 1f, 0.6f);
        yield return SceneManager.LoadSceneAsync(nome);
        Time.timeScale = 1f; // garante que o jogo não fique pausado ao trocar de cena
        yield return Fade(1f, 0f, 0.8f);

        telaFade.blocksRaycasts = false;
        trocandoCena = false;
    }

    IEnumerator Fade(float de, float para, float duracao)
    {
        for (float t = 0f; t < duracao; t += Time.unscaledDeltaTime)
        {
            telaFade.alpha = Mathf.Lerp(de, para, t / duracao);
            yield return null;
        }
        telaFade.alpha = para;
    }
}
