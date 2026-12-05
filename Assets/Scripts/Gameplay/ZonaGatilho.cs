using UnityEngine;

// Área invisível: quando o personagem controlado entra, um diálogo começa sozinho (uma vez só).
// Precisa de um Collider2D marcado como "Is Trigger".
[RequireComponent(typeof(Collider2D))]
public class ZonaGatilho : MonoBehaviour
{
    public DialogueNode no;
    [Tooltip("Só dispara se o jogador tiver esta flag (vazio = sempre)")]
    public string exigeFlag;

    bool usado;

    void OnTriggerStay2D(Collider2D outro)
    {
        if (usado) return;
        var p = outro.GetComponent<Personagem>();
        if (p == null || !p.EhAtivo) return;
        if (DialogueManager.Instance.Aberto || GameManager.Instance.EmTransicao) return;
        if (!string.IsNullOrEmpty(exigeFlag) && !GameManager.Instance.Estado.TemFlag(exigeFlag)) return;

        usado = true;
        DialogueManager.Instance.Iniciar(no);
    }
}
