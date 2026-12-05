using UnityEngine;

// Balanço leve das árvores com o vento. Gira um pouquinho em volta da base (o "pé" da imagem).
// Cada árvore usa uma fase diferente (pela posição), então elas não balançam todas juntas.
public class BalancoVento : MonoBehaviour
{
    [Tooltip("Graus para cada lado")]
    public float amplitude = 0.7f;
    public float velocidade = 0.8f;

    Quaternion rotacaoInicial;
    float fase;

    void Start()
    {
        rotacaoInicial = transform.localRotation;
        fase = transform.position.x * 0.37f + transform.position.y * 0.19f;
    }

    void Update()
    {
        float t = Time.time * velocidade + fase;
        float angulo = (Mathf.Sin(t) + 0.35f * Mathf.Sin(t * 2.3f + 1.7f)) * amplitude;
        transform.localRotation = rotacaoInicial * Quaternion.Euler(0f, 0f, angulo);
    }
}
