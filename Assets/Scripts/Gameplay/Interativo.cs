using UnityEngine;

// Objeto que abre um diálogo quando o personagem aperta E (pistas, móveis, o gerador...).
// Precisa de um Collider2D marcado como "Is Trigger" para saber quando o personagem está perto.
public class Interativo : InteracaoBase
{
    public DialogueNode no;

    [Header("Condições (opcional)")]
    [Tooltip("Se preenchido: sem esta flag, usa o 'No Sem Flag' no lugar do nó principal")]
    public string exigeFlag;
    public DialogueNode noSemFlag;
    [Tooltip("Para de funcionar quando o jogador tiver esta flag")]
    public string desativaComFlag;
    public bool somenteUmaVez;

    bool usado;

    protected override bool Disponivel
    {
        get
        {
            if (usado) return false;
            if (!string.IsNullOrEmpty(desativaComFlag) && GameManager.Instance.Estado.TemFlag(desativaComFlag)) return false;
            return true;
        }
    }

    protected override void Usar(Personagem quem)
    {
        bool temFlag = string.IsNullOrEmpty(exigeFlag) || GameManager.Instance.Estado.TemFlag(exigeFlag);
        DialogueNode escolhido = temFlag ? no : noSemFlag;
        if (escolhido == null) return;

        if (somenteUmaVez) usado = true;
        DialogueManager.Instance.Iniciar(escolhido);
    }
}
