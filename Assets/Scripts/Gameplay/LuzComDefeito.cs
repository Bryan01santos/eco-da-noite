using System.Collections;
using UnityEngine;
using UnityEngine.Rendering.Universal;

// Poste com defeito: de vez em quando a lâmpada pisca e quase apaga.
// Mexe só na intensidade, então o apagão (que desliga a luz) continua funcionando.
[RequireComponent(typeof(Light2D))]
public class LuzComDefeito : MonoBehaviour
{
    [Tooltip("Segundos entre uma crise de piscadas e outra (mínimo e máximo)")]
    public Vector2 intervalo = new Vector2(4f, 11f);

    Light2D luz;
    float intensidade;
    float proximaCrise;
    bool piscando;

    void Awake()
    {
        luz = GetComponent<Light2D>();
        intensidade = luz.intensity;
        proximaCrise = Time.time + Random.Range(intervalo.x, intervalo.y);
    }

    void Update()
    {
        if (piscando) return;
        if (Time.time >= proximaCrise) { StartCoroutine(Piscar()); return; }
        luz.intensity = intensidade * (0.93f + 0.07f * Mathf.PerlinNoise(Time.time * 4f, 0.3f)); // zumbido leve
    }

    IEnumerator Piscar()
    {
        piscando = true;
        if (luz.enabled) AudioManager.Instance.SomEm("poste_falha", transform.position, 0.9f, 12f, 0.08f);
        int vezes = Random.Range(3, 8);
        for (int i = 0; i < vezes; i++)
        {
            luz.intensity = intensidade * Random.Range(0f, 0.2f);
            yield return new WaitForSeconds(Random.Range(0.04f, 0.14f));
            luz.intensity = intensidade * Random.Range(0.7f, 1f);
            yield return new WaitForSeconds(Random.Range(0.05f, 0.25f));
        }
        luz.intensity = intensidade;
        proximaCrise = Time.time + Random.Range(intervalo.x, intervalo.y);
        piscando = false;
    }
}
