using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// Menu de pausa (tecla ESC) da cena Game: Continuar, Como jogar, Menu principal e Sair.
//
// Pausar = Time.timeScale 0 (personagem e criatura param) + som pausado (AudioListener.pause).
// Funciona também com um diálogo aberto: o DialogueManager olha "MenuPausa.Pausado" e para de aceitar
// cliques, e os cronômetros (escolha com tempo, ação rápida) congelam até o jogador voltar.
// O montador cria este menu num Canvas próprio, por cima do HUD e do diálogo.
public class MenuPausa : MonoBehaviour
{
    // Outros scripts consultam isto (ex.: o diálogo não avança com o jogo pausado)
    public static bool Pausado { get; private set; }

    public GameObject painel;
    public GameObject painelComoJogar;
    [Tooltip("Botão selecionado ao abrir (dá para navegar com as setas e o ENTER)")]
    public GameObject primeiroBotao;

    float escalaAntes = 1f; // o diálogo também usa timeScale 0: na volta, devolve o que estava antes

    void Awake()
    {
        Pausado = false;
        if (painel != null) painel.SetActive(false);
        if (painelComoJogar != null) painelComoJogar.SetActive(false);
    }

    void OnDestroy()
    {
        // a cena acabou (menu principal, final): nada pode continuar pausado
        Pausado = false;
        AudioListener.pause = false;
    }

    void Update()
    {
        var teclado = Keyboard.current;
        if (teclado == null || !teclado.escapeKey.wasPressedThisFrame) return;

        if (painelComoJogar != null && painelComoJogar.activeSelf) FecharComoJogar(); // ESC volta um passo
        else if (Pausado) Continuar();
        else Pausar();
    }

    public void Pausar()
    {
        if (Pausado) return;
        if (GameManager.Instance != null && GameManager.Instance.EmTransicao) return; // no meio de um fade
        Pausado = true;
        escalaAntes = Time.timeScale;
        Time.timeScale = 0f;
        AudioListener.pause = true;
        painel.SetActive(true);
        Selecionar(primeiroBotao);
    }

    // Botão "Continuar"
    public void Continuar()
    {
        if (!Pausado) return;
        Pausado = false;
        Time.timeScale = escalaAntes;
        AudioListener.pause = false;
        painelComoJogar.SetActive(false);
        painel.SetActive(false);
    }

    // Botão "Como jogar"
    public void ComoJogar()
    {
        painelComoJogar.SetActive(true);
    }

    // Botão "Voltar" da tela Como jogar
    public void FecharComoJogar()
    {
        painelComoJogar.SetActive(false);
        Selecionar(primeiroBotao);
    }

    // Botão "Menu principal": continua pausado até a cena trocar (a criatura não anda durante o fade)
    public void MenuPrincipal()
    {
        AudioListener.pause = false;
        AudioManager.Instance.Som("ui_clique");
        GameManager.Instance.VoltarAoMenu();
    }

    // Botão "Sair do jogo"
    public void Sair()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false; // dentro do Unity, só para o Play
#else
        Application.Quit();
#endif
    }

    static void Selecionar(GameObject botao)
    {
        if (botao != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(botao);
    }
}
