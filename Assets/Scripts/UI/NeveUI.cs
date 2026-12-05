using UnityEngine;
using UnityEngine.UI;

// Neve caindo, feita com pequenas imagens da interface. Só decoração.
// Usa o tempo "sem escala" para continuar nevando mesmo com o jogo pausado nos diálogos.
// Coloque em um objeto que ocupe a tela toda dentro do Canvas.
public class NeveUI : MonoBehaviour
{
    public Sprite floco;
    public int quantidade = 110;
    public float velocidadeMinima = 25f;
    public float velocidadeMaxima = 90f;

    RectTransform area;
    RectTransform[] flocos;
    float[] velocidades;
    float[] fases;

    void Start()
    {
        area = (RectTransform)transform;
        Rect r = area.rect;
        flocos = new RectTransform[quantidade];
        velocidades = new float[quantidade];
        fases = new float[quantidade];

        for (int i = 0; i < quantidade; i++)
        {
            var obj = new GameObject("Floco", typeof(RectTransform), typeof(Image));
            obj.transform.SetParent(transform, false);

            var imagem = obj.GetComponent<Image>();
            imagem.sprite = floco;
            imagem.raycastTarget = false;
            imagem.color = new Color(0.9f, 0.93f, 0.97f, Random.Range(0.25f, 0.85f));

            float tamanho = Random.Range(2f, 7f);
            flocos[i] = (RectTransform)obj.transform;
            flocos[i].sizeDelta = new Vector2(tamanho, tamanho);
            flocos[i].anchoredPosition = new Vector2(Random.Range(r.xMin, r.xMax), Random.Range(r.yMin, r.yMax));

            // flocos maiores parecem mais perto, então caem mais rápido
            velocidades[i] = Mathf.Lerp(velocidadeMinima, velocidadeMaxima, (tamanho - 2f) / 5f);
            fases[i] = Random.Range(0f, 10f);
        }
    }

    void Update()
    {
        Rect r = area.rect;
        for (int i = 0; i < flocos.Length; i++)
        {
            Vector2 p = flocos[i].anchoredPosition;
            p.y -= velocidades[i] * Time.unscaledDeltaTime;
            p.x += Mathf.Sin(Time.unscaledTime * 0.8f + fases[i]) * 12f * Time.unscaledDeltaTime;

            if (p.y < r.yMin - 10f) // saiu por baixo: volta para o topo
            {
                p.y = r.yMax + 10f;
                p.x = Random.Range(r.xMin, r.xMax);
            }
            flocos[i].anchoredPosition = p;
        }
    }
}
