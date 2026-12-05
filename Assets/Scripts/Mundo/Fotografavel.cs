using System.Collections.Generic;
using UnityEngine;

// Algo que só se revela no clarão do flash do Rafa (HabilidadeCamera).
// Exemplos: o código do cadeado riscado na madeira do armário; a própria criatura (a foto vira prova).
//
// Ao ser fotografado: ativa a "flag", dá a "foto" (item) a quem tirou e mostra o "no" (ou a "legenda").
// Depois que a flag existe, não aparece de novo.
public class Fotografavel : MonoBehaviour
{
    static readonly List<Fotografavel> todos = new List<Fotografavel>();
    public static IReadOnlyList<Fotografavel> Todos => todos;

    [Tooltip("Ponto que precisa estar no clarão, em relação ao objeto (ex.: a altura do cadeado)")]
    public Vector2 deslocamento = new Vector2(0f, 0.6f);
    [Tooltip("Distância máxima da câmera (metros)")]
    public float alcance = 4f;

    [Header("O que acontece")]
    [Tooltip("Flag ativada ao fotografar (ex.: codigo_cadeado). Também impede fotografar de novo.")]
    public string flag;
    [Tooltip("Foto que fica com quem fotografou (opcional)")]
    public ItemData foto;
    [Tooltip("Diálogo mostrado (opcional)")]
    public DialogueNode no;
    [Tooltip("Aviso rápido no canto da tela, quando não há diálogo (opcional)")]
    public string legenda;

    [Header("Quando pode ser fotografado")]
    [Tooltip("Só se este desenho estiver visível (ex.: o Eco escondido não aparece na foto)")]
    public SpriteRenderer exigeVisivel;
    public List<Condicao> condicoes = new List<Condicao>();

    void OnEnable() { if (!todos.Contains(this)) todos.Add(this); }
    void OnDisable() => todos.Remove(this);

    public Vector2 Ponto => (Vector2)transform.position + deslocamento;

    public bool Disponivel
    {
        get
        {
            GameState estado = GameManager.Instance != null ? GameManager.Instance.Estado : null;
            if (!string.IsNullOrEmpty(flag) && estado != null && estado.TemFlag(flag)) return false;
            if (exigeVisivel != null && !exigeVisivel.enabled) return false;
            return Condicao.Todas(condicoes);
        }
    }

    public void Revelar(Personagem quem)
    {
        if (!string.IsNullOrEmpty(flag)) GameManager.Instance.Estado.AtivarFlag(flag);
        if (foto != null && quem != null && quem.Inventario != null) quem.Inventario.Adicionar(foto);
        if (no != null) DialogueManager.Instance.Iniciar(no);
        else if (!string.IsNullOrEmpty(legenda)) DialogueManager.Instance.MostrarAviso(legenda, false);
    }

    void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, 1f, 0.6f, 0.8f);
        Gizmos.DrawWireSphere(Ponto, 0.15f);
        Gizmos.color = new Color(1f, 1f, 0.6f, 0.25f);
        Gizmos.DrawWireSphere(Ponto, alcance);
    }
}
