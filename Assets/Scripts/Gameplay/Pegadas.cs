using System.Collections.Generic;
using UnityEngine;

// Deixa pegadas na neve por onde o personagem anda. Elas somem devagar.
// Usado na Lena (botas) e no Eco (pés com garras).
public class Pegadas : MonoBehaviour
{
    public Sprite pegada;
    public Material material;
    [Tooltip("Metros entre uma pegada e a próxima")]
    public float passo = 0.42f;
    [Tooltip("Distância de cada pé até o centro do corpo")]
    public float afastamento = 0.09f;
    public float tamanho = 1f;
    public Color cor = new Color(0.10f, 0.14f, 0.24f, 0.5f);
    [Tooltip("Segundos até a pegada sumir")]
    public float duracao = 30f;
    public int maximo = 90;
    [Tooltip("ID da camada de desenho do chão")]
    public int camadaChao;
    [Tooltip("Se este sprite estiver invisível (ex.: o Eco escondido), não deixa pegadas")]
    public SpriteRenderer corpo;

    class Marca
    {
        public SpriteRenderer render;
        public float idade;
    }

    readonly List<Marca> marcas = new List<Marca>();
    Transform pasta;
    Vector2 ultimaPosicao;
    float andou;
    bool peEsquerdo;
    int proxima;

    void Start()
    {
        ultimaPosicao = transform.position;
        pasta = new GameObject("Pegadas de " + name).transform; // ficam no mundo, não seguem o personagem
    }

    void Update()
    {
        Vector2 posicao = transform.position;
        Vector2 movimento = posicao - ultimaPosicao;
        ultimaPosicao = posicao;
        float distancia = movimento.magnitude;

        bool visivel = corpo == null || (corpo.enabled && corpo.color.a > 0.5f);
        // Dentro de casa não há neve: nada de pegadas no piso
        if (Areas.Instancia != null && Areas.Instancia.DentroDeCasa(posicao)) visivel = false;
        if (distancia > 1.5f) andou = 0f; // pulou de lugar (cena da história): não marca
        else if (distancia > 0.0001f && visivel)
        {
            andou += distancia;
            if (andou >= passo)
            {
                andou -= passo;
                Carimbar(posicao, movimento / distancia);
            }
        }

        // As pegadas vão sumindo
        foreach (Marca marca in marcas)
        {
            if (!marca.render.enabled) continue;
            marca.idade += Time.deltaTime;
            float resta = 1f - Mathf.Clamp01((marca.idade - duracao * 0.6f) / (duracao * 0.4f));
            Color c = cor;
            c.a *= resta;
            marca.render.color = c;
            if (marca.idade >= duracao) marca.render.enabled = false;
        }
    }

    void Carimbar(Vector2 posicao, Vector2 direcao)
    {
        Marca marca;
        if (marcas.Count < maximo)
        {
            var obj = new GameObject("Pegada");
            obj.transform.SetParent(pasta, false);
            var render = obj.AddComponent<SpriteRenderer>();
            render.sprite = pegada;
            if (material != null) render.sharedMaterial = material;
            render.sortingLayerID = camadaChao;
            render.sortingOrder = 8;
            marca = new Marca { render = render };
            marcas.Add(marca);
        }
        else
        {
            marca = marcas[proxima]; // reaproveita a mais antiga
            proxima = (proxima + 1) % maximo;
        }

        peEsquerdo = !peEsquerdo;
        Vector2 lado = new Vector2(-direcao.y, direcao.x) * (peEsquerdo ? afastamento : -afastamento);
        float angulo = Mathf.Atan2(direcao.y, direcao.x) * Mathf.Rad2Deg - 90f + Random.Range(-6f, 6f);

        Transform t = marca.render.transform;
        t.position = posicao + lado;
        t.rotation = Quaternion.Euler(0f, 0f, angulo);
        t.localScale = Vector3.one * tamanho;
        marca.render.flipX = !peEsquerdo;
        marca.render.color = cor;
        marca.render.enabled = true;
        marca.idade = 0f;
    }
}
