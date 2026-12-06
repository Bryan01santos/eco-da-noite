using UnityEngine;

// Caminho errado numa bifurcação da trilha das araucárias.
// Quem entra aqui (o personagem controlado) se perde na neblina: a tela escurece e ele volta
// para a bifurcação. O galho que estala no caminho chama a criatura até onde ele estava.
// Nada trava o jogo: é só tentar o outro lado. O Caio (que conhece a trilha) ou o mural da Luana
// dizem qual é o caminho certo; as tiras do cachecol do Caio ficam marcando para os outros.
// Precisa de um Collider2D "Is Trigger" no fim do caminho errado.
[RequireComponent(typeof(Collider2D))]
public class TrilhaErrada : MonoBehaviour
{
    [Tooltip("Para onde o personagem volta (a bifurcação)")]
    public Transform voltarPara;
    [TextArea] public string legenda = "A neblina fecha. Você andou em círculos e voltou para o mesmo lugar.";
    [Tooltip("O barulho de quem se perdeu atrai a criatura")]
    public bool fazBarulho = true;

    bool ocupado;

    void OnTriggerStay2D(Collider2D outro)
    {
        var p = outro.GetComponent<Personagem>();
        if (p == null || !p.EhAtivo || ocupado || voltarPara == null || Areas.Instancia == null) return;
        if (DialogueManager.Instance.Aberto || GameManager.Instance.EmTransicao || Time.timeScale == 0f) return;

        ocupado = true;
        Vector2 onde = p.transform.position;
        Vector2 volta = voltarPara.position;
        if (AudioManager.Instance.Existe("galho_estalo")) AudioManager.Instance.Som("galho_estalo", 0.8f, 0.05f);
        GameManager.Instance.Transicao(() =>
        {
            Areas.Instancia.Levar(p, volta);
            ocupado = false;
        }, 0.6f);
        if (GameDirector.Instance != null)
        {
            GameDirector.Instance.Legenda(legenda, 3.5f);
            if (fazBarulho && GameDirector.Instance.eco != null) GameDirector.Instance.eco.OuvirBarulho(onde);
        }
    }
}
