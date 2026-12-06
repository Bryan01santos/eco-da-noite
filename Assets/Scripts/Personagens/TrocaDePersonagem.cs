using UnityEngine;
using UnityEngine.InputSystem;

// Troca de personagem (TAB). Lena, Bia e Rafa existem no mapa o tempo todo; só um recebe o controle.
// Quem fica para trás continua parado onde estava, com os itens e os ferimentos.
//   - A troca livre começa quando a história divide o grupo (flag "troca_livre").
//   - Não dá para trocar com a criatura perseguindo: ninguém escapa do Eco apertando TAB.
//   - Quem morreu sai da roda.
// A história também passa o controle sozinha (consequência "Controlar", ex.: depois que o Eco leva a Bia)
// e reúne o grupo na fogueira para o final (evento "reunir_grupo").
// Fica no objeto "Diretor" da cena Game.
public class TrocaDePersonagem : MonoBehaviour
{
    public static TrocaDePersonagem Instancia { get; private set; }

    [Tooltip("Personagens jogáveis, na ordem do TAB. O primeiro é a protagonista (Lena)")]
    public Personagem[] jogaveis;
    [Tooltip("Onde cada um fica quando o grupo se reúne na fogueira (mesma ordem de 'Jogaveis')")]
    public Transform[] lugaresNaFogueira;
    public Transform fogueira;
    public InimigoEco eco;
    public string flagTrocaLivre = "troca_livre";
    [Tooltip("Mesma ordem de 'Jogaveis': flag que libera cada um no TAB (vazio = desde a divisão do grupo). " +
             "Ex.: o Caio só entra na roda com \"caio_guia\" (depois que a Lena pede para ele guiar até o abrigo)")]
    public string[] flagParaJogar;

    void Awake() => Instancia = this;

    void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
    }

    public bool TrocaLivre => GameManager.Instance != null && GameManager.Instance.Estado.TemFlag(flagTrocaLivre);

    // Pode receber o controle? (está na cena e vivo)
    public bool Disponivel(Personagem p)
    {
        if (p == null || !p.gameObject.activeInHierarchy) return false;
        int i = jogaveis != null ? System.Array.IndexOf(jogaveis, p) : -1;
        if (i >= 0 && flagParaJogar != null && i < flagParaJogar.Length && !string.IsNullOrEmpty(flagParaJogar[i]) &&
            (GameManager.Instance == null || !GameManager.Instance.Estado.TemFlag(flagParaJogar[i]))) return false;
        return p.dados == null || GameManager.Instance == null || GameManager.Instance.Estado.EstaVivo(p.dados);
    }

    public int QuantosDisponiveis
    {
        get
        {
            int n = 0;
            if (jogaveis != null) foreach (Personagem p in jogaveis) if (Disponivel(p)) n++;
            return n;
        }
    }

    void Update()
    {
        var t = Keyboard.current;
        if (t == null || !t.tabKey.wasPressedThisFrame) return;
        if (Time.timeScale == 0f || !TrocaLivre) return;
        if (DialogueManager.Instance != null && DialogueManager.Instance.Aberto) return;
        if (GameManager.Instance != null && GameManager.Instance.EmTransicao) return;

        if (eco != null && eco.Perseguindo)
        {
            if (GameDirector.Instance != null) GameDirector.Instance.Legenda("Agora não: a criatura está perto demais!", 2f);
            return;
        }

        Personagem proximo = Proximo();
        if (proximo == null) return;
        string som = AudioManager.Instance.Existe("troca_personagem") ? "troca_personagem" : "ui_clique";
        AudioManager.Instance.Som(som, 0.5f, 0.05f);
        Controlar(proximo, true);
    }

    // O próximo da roda depois do controlado agora
    Personagem Proximo()
    {
        if (jogaveis == null || jogaveis.Length == 0) return null;
        int atual = System.Array.IndexOf(jogaveis, Personagem.Ativo);
        for (int i = 1; i <= jogaveis.Length; i++)
        {
            Personagem p = jogaveis[((atual + i) % jogaveis.Length + jogaveis.Length) % jogaveis.Length];
            if (p != Personagem.Ativo && Disponivel(p)) return p;
        }
        return null;
    }

    // Passa o controle para "p" (com um fade curto: a câmera chega lá no escuro)
    public void Controlar(Personagem p, bool comFade)
    {
        if (p == null || p == Personagem.Ativo || !Disponivel(p)) return;
        if (comFade && GameManager.Instance != null) GameManager.Instance.Transicao(() => Personagem.Controlar(p), 0.25f);
        else Personagem.Controlar(p);
    }

    // Final: todos os vivos aparecem em volta da fogueira, olhando para o fogo, e a Lena volta ao controle
    public void ReunirNaFogueira()
    {
        if (GameManager.Instance == null || jogaveis == null) return;
        GameManager.Instance.Transicao(() =>
        {
            Personagem protagonista = jogaveis != null && jogaveis.Length > 0 ? jogaveis[0] : null;
            if (Disponivel(protagonista)) Personagem.Controlar(protagonista);
            for (int i = 0; i < jogaveis.Length; i++)
            {
                Personagem p = jogaveis[i];
                if (!Disponivel(p) || lugaresNaFogueira == null || i >= lugaresNaFogueira.Length || lugaresNaFogueira[i] == null) continue;
                Vector2 lugar = lugaresNaFogueira[i].position;
                if (Areas.Instancia != null) Areas.Instancia.Levar(p, lugar);
                else if (p.Controle != null) p.Controle.Teleportar(lugar);
                if (p.Controle != null && fogueira != null) p.Controle.Olhar((Vector2)fogueira.position - lugar);
            }
        }, 0.45f);
    }
}
