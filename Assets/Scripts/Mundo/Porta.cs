using UnityEngine;

// Porta que leva o personagem para outra área (entrar na pousada, sair da casa do gerador...).
// Apertando E, a tela escurece, o personagem aparece em "destino" e a tela clareia.
// Precisa de um Collider2D "Is Trigger" na frente da porta.
public class Porta : InteracaoBase
{
    [Tooltip("Onde o personagem aparece do outro lado")]
    public Transform destino;

    [Header("Trancada (opcional)")]
    [Tooltip("Sem esta flag a porta não abre")]
    public string exigeFlag;
    [Tooltip("Sem este item (com o personagem controlado) a porta não abre")]
    public ItemData exigeItem;
    public string mensagemTrancada = "Está trancada.";

    [Header("Sons")]
    public string somAbrir = "porta_abrir";
    public string somTrancada = "porta_trancada";

    protected override void Usar(Personagem quem)
    {
        if (destino == null || Areas.Instancia == null) return;

        bool semFlag = !string.IsNullOrEmpty(exigeFlag) && !GameManager.Instance.Estado.TemFlag(exigeFlag);
        bool semItem = exigeItem != null && (quem.Inventario == null || !quem.Inventario.Tem(exigeItem));
        if (semFlag || semItem)
        {
            TocarSe(somTrancada);
            DialogueManager.Instance.MostrarAviso(mensagemTrancada, false);
            return;
        }

        TocarSe(somAbrir);
        Vector2 para = destino.position;
        GameManager.Instance.Transicao(() => Areas.Instancia.Levar(quem, para));
    }

    static void TocarSe(string som)
    {
        if (AudioManager.Instance.Existe(som)) AudioManager.Instance.Som(som, 0.7f, 0.05f);
    }
}
