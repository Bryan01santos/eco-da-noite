using UnityEngine;

// Animação simples por troca de imagens (sem Animator).
// Cada direção tem os quadros:
//   [0] parado  [1] passo 1  [2] passo 2
//   [3] passagem (corpo no ponto mais alto)  [4] meio do passo 1  [5] meio do passo 2   (opcionais)
// Com os 6 quadros, a caminhada usa um ciclo de 8: passo 1, meio, passagem, meio, passo 2, meio, passagem, meio.
// Sem eles, alterna só os passos 1 e 2.
// A troca de quadro acompanha a DISTÂNCIA andada: os pés não "patinam" em nenhuma velocidade.
// Também ajusta a ordem de desenho pela altura (Y): quem está mais embaixo na tela
// aparece na frente. Assim a personagem passa atrás das árvores e na frente delas.
public class AnimadorSprite : MonoBehaviour
{
    public SpriteRenderer spriteRenderer;
    public Sprite[] baixo = new Sprite[3];
    public Sprite[] esquerda = new Sprite[3];
    public Sprite[] direita = new Sprite[3];
    public Sprite[] cima = new Sprite[3];

    [Tooltip("Quadros por metro andado (ciclo completo de 8 quadros = 2 passos)")]
    public float quadrosPorMetro = 5.3f;
    [Tooltip("Correndo, as passadas são mais longas: menos quadros por metro")]
    public float fatorCorrida = 0.8f;
    [Tooltip("Só para personagens com 3 quadros por direção")]
    public float quadrosPorSegundo = 7f;

    [Tooltip("Sombra da lua no chão: copia o quadro atual do personagem")]
    public SpriteRenderer sombraLua;
    float alfaSombra = 0.34f;

    static readonly int[] Ciclo = { 1, 4, 3, 5, 2, 5, 3, 4 };

    Sprite[] atual;
    float tempo;
    Vector2 ultimaPosicao;

    void Awake()
    {
        if (spriteRenderer == null) spriteRenderer = GetComponent<SpriteRenderer>();
        if (atual == null) atual = baixo;
        ultimaPosicao = transform.position;
        if (sombraLua != null) alfaSombra = sombraLua.color.a;
    }

    // direcao: para onde olhar. andando: se deve animar os passos. rapido: correndo.
    public void Atualizar(Vector2 direcao, bool andando, bool rapido = false)
    {
        Vector2 posicao = transform.position;
        float andou = Vector2.Distance(posicao, ultimaPosicao);
        ultimaPosicao = posicao;

        if (direcao.sqrMagnitude > 0.0001f)
        {
            if (Mathf.Abs(direcao.x) > Mathf.Abs(direcao.y)) atual = direcao.x < 0f ? esquerda : direita;
            else atual = direcao.y < 0f ? baixo : cima;
        }
        if (atual == null || atual.Length == 0) return;

        if (!andando || atual.Length < 3)
        {
            tempo = 0f;
            spriteRenderer.sprite = atual[0];
            return;
        }

        if (TemCicloCompleto(atual))
        {
            tempo += andou * quadrosPorMetro * (rapido ? fatorCorrida : 1f);
            spriteRenderer.sprite = atual[Ciclo[(int)tempo % Ciclo.Length]];
        }
        else
        {
            tempo += Time.deltaTime * quadrosPorSegundo * (rapido ? 1.6f : 1f);
            spriteRenderer.sprite = atual[1 + (int)tempo % 2];
        }
    }

    static bool TemCicloCompleto(Sprite[] quadros)
    {
        if (quadros.Length < 6) return false;
        for (int i = 3; i < 6; i++) if (quadros[i] == null) return false;
        return true;
    }

    void LateUpdate()
    {
        spriteRenderer.sortingOrder = Mathf.RoundToInt(-transform.position.y * 10f);

        if (sombraLua != null)
        {
            sombraLua.sprite = spriteRenderer.sprite;
            sombraLua.flipX = spriteRenderer.flipX;
            sombraLua.enabled = spriteRenderer.enabled;
            Color c = sombraLua.color;
            c.a = alfaSombra * spriteRenderer.color.a; // some junto quando o personagem some
            sombraLua.color = c;
        }
    }
}
