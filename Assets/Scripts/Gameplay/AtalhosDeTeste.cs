using UnityEngine;
using UnityEngine.InputSystem;

// Atalhos para TESTAR o jogo mais rápido. Só funcionam no Play dentro do Unity,
// nunca no jogo exportado (Application.isEditor).
//   F3  leva o personagem controlado até a porta do quarto da Luana (andar de cima da pousada)
//   F4  leva até a entrada da trilha das araucárias
//   F5  leva o personagem controlado até o quarto do Seu Valdir (pousada)
//   F6  leva para dentro da casa do gerador
//   F7  leva para perto da caminhonete do Seu Valdir (vela de ignição)
//   F8  enche a bateria da lanterna (Lena) ou o filme da câmera (Rafa)
//   F9  dá todos os itens do ato do gerador ao personagem controlado
//   F10 a criatura aparece 4,5 m à frente do personagem controlado (para testar a lanterna e o flash)
//   F11/F12 salva uma captura da tela do jogo em <pasta do projeto>/Screenshots (para o README e a documentação)
public class AtalhosDeTeste : MonoBehaviour
{
    [Tooltip("Destinos de F5, F6, F7, F3 e F4 (nesta ordem)")]
    public Transform[] pontos = new Transform[5];
    [Tooltip("Itens dados com F9")]
    public ItemData[] itens;

    void Update()
    {
        if (!Application.isEditor) return;
        var t = Keyboard.current;
        if (t != null && (t.f12Key.wasPressedThisFrame || t.f11Key.wasPressedThisFrame)) Capturar(); // funciona até com o diálogo aberto
        Personagem p = Personagem.Ativo;
        if (t == null || p == null || Time.timeScale == 0f) return;
        if (DialogueManager.Instance != null && DialogueManager.Instance.Aberto) return;
        if (GameManager.Instance != null && GameManager.Instance.EmTransicao) return;

        if (t.f5Key.wasPressedThisFrame) Ir(0, "quarto do Seu Valdir");
        if (t.f6Key.wasPressedThisFrame) Ir(1, "casa do gerador");
        if (t.f7Key.wasPressedThisFrame) Ir(2, "caminhonete");
        if (t.f3Key.wasPressedThisFrame) Ir(3, "porta do quarto da Luana");
        if (t.f4Key.wasPressedThisFrame) Ir(4, "entrada da trilha das araucárias");
        if (t.f8Key.wasPressedThisFrame && p.Lanterna != null)
        {
            p.Lanterna.Recarregar(p.Lanterna.bateriaMaxima);
            Avisar("lanterna carregada");
        }
        if (t.f8Key.wasPressedThisFrame && p.CameraFoto != null)
        {
            p.CameraFoto.Recarregar();
            Avisar("filme novo na câmera");
        }
        if (t.f10Key.wasPressedThisFrame && GameDirector.Instance != null && GameDirector.Instance.eco != null && p.Controle != null)
        {
            Vector2 frente = (Vector2)p.transform.position + p.Controle.DirecaoMira * 4.5f;
            GameDirector.Instance.eco.AparecerEm(frente);
            Avisar("a criatura apareceu à sua frente");
        }
        if (t.f9Key.wasPressedThisFrame && p.Inventario != null && itens != null)
        {
            foreach (ItemData item in itens) p.Inventario.Adicionar(item);
            Avisar("itens do ato do gerador");
        }
    }

    void Ir(int indice, string lugar)
    {
        if (pontos == null || indice >= pontos.Length || pontos[indice] == null || Areas.Instancia == null) return;
        Vector2 destino = pontos[indice].position;
        Personagem quem = Personagem.Ativo;
        GameManager.Instance.Transicao(() => Areas.Instancia.Levar(quem, destino));
        Avisar(lugar);
    }

    // Captura da tela do jogo (sem a interface do Unity), na resolução escolhida na aba Game
    static void Capturar()
    {
        string pasta = System.IO.Path.Combine(System.IO.Directory.GetParent(Application.dataPath).FullName, "Screenshots");
        System.IO.Directory.CreateDirectory(pasta);
        string arquivo = System.IO.Path.Combine(pasta, "eco_" + System.DateTime.Now.ToString("yyyyMMdd_HHmmss") + ".png");
        ScreenCapture.CaptureScreenshot(arquivo);
        Debug.Log("[Atalho de teste] Captura salva em " + arquivo);
    }

    static void Avisar(string texto)
    {
        if (GameDirector.Instance != null) GameDirector.Instance.Legenda("Atalho de teste: " + texto, 2f);
    }
}
