using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;

// Página inicial (critério "UI - Página Inicial").
// Os métodos públicos abaixo estão ligados ao OnClick() dos botões no Inspector.
public class MainMenu : MonoBehaviour
{
    [Tooltip("Tela com os controles e as dicas (começa escondida)")]
    public GameObject painelComoJogar;
    [Tooltip("Botão selecionado quando a tela Como jogar fecha")]
    public GameObject botaoComoJogar;

    void Start()
    {
        if (painelComoJogar != null) painelComoJogar.SetActive(false);
    }

    void Update()
    {
        // ESC fecha a tela Como jogar
        var teclado = Keyboard.current;
        if (teclado != null && teclado.escapeKey.wasPressedThisFrame && painelComoJogar != null && painelComoJogar.activeSelf)
            FecharComoJogar();
    }

    // Botão "Iniciar": começa uma partida nova e carrega a cena Game com fade
    public void Iniciar()
    {
        AudioManager.Instance.Som("ui_clique");
        GameManager.Instance.NovoJogo();
    }

    // Botão "Como jogar"
    public void ComoJogar()
    {
        AudioManager.Instance.Som("ui_clique");
        painelComoJogar.SetActive(true);
    }

    // Botão "Voltar" da tela Como jogar
    public void FecharComoJogar()
    {
        painelComoJogar.SetActive(false);
        if (botaoComoJogar != null && EventSystem.current != null) EventSystem.current.SetSelectedGameObject(botaoComoJogar);
    }

    // Botão "Sair"
    public void Sair()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false; // dentro do Unity, só para o Play
#else
        Application.Quit();
#endif
    }
}
