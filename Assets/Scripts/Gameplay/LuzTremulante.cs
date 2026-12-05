using UnityEngine;
using UnityEngine.Rendering.Universal;

// Faz uma luz 2D tremer como fogo (fogueira, lampião).
[RequireComponent(typeof(Light2D))]
public class LuzTremulante : MonoBehaviour
{
    public float variacao = 0.25f;
    public float velocidade = 3f;

    Light2D luz;
    float intensidadeBase;
    float semente;

    void Awake()
    {
        luz = GetComponent<Light2D>();
        intensidadeBase = luz.intensity;
        semente = Random.Range(0f, 100f);
    }

    void Update()
    {
        float ruido = Mathf.PerlinNoise(semente, Time.unscaledTime * velocidade); // 0 a 1
        luz.intensity = intensidadeBase * (1f - variacao + ruido * variacao * 2f);
    }
}
