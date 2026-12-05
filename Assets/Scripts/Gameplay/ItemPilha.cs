using UnityEngine;

// Pilhas no chão: recarregam a lanterna quando um personagem com lanterna passa por cima.
[RequireComponent(typeof(Collider2D))]
public class ItemPilha : MonoBehaviour
{
    [Tooltip("Quantos segundos de lanterna as pilhas devolvem (a bateria cheia tem 180 s)")]
    public float segundosDeLuz = 90f;

    void OnTriggerEnter2D(Collider2D outro)
    {
        var p = outro.GetComponent<Personagem>();
        if (p == null || !p.EhAtivo || p.Lanterna == null) return;

        p.Lanterna.Recarregar(segundosDeLuz);
        AudioManager.Instance.Som("pilhas");
        DialogueManager.Instance.MostrarAviso("Pilhas novas: +" + segundosDeLuz + " s de lanterna.", false);
        Destroy(gameObject);
    }
}
