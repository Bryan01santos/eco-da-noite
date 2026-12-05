using UnityEngine;
using UnityEngine.Rendering.Universal;

// Um brilho fraco que pulsa onde há algo importante para pegar (ex.: a vela na caçamba da caminhonete).
// Só aparece depois que a história fala do lugar ("apareceComFlag") e some quando o item é pego ("someComFlag").
// Assim o jogador acha o ponto certo no escuro, sem setas na tela.
[RequireComponent(typeof(Light2D))]
public class BrilhoDePista : MonoBehaviour
{
    [Tooltip("O brilho só aparece com esta flag (vazio = desde o começo). Ex.: valdir_conversa2")]
    public string apareceComFlag;
    [Tooltip("O brilho some com esta flag. Ex.: pegou_vela")]
    public string someComFlag;
    public float intensidadeMaxima = 1.6f;
    [Tooltip("Pulsos por segundo")]
    public float velocidade = 0.8f;

    Light2D luz;

    void Awake()
    {
        luz = GetComponent<Light2D>();
        luz.intensity = 0f;
    }

    void Update()
    {
        GameState estado = GameManager.Instance != null ? GameManager.Instance.Estado : null;
        bool visivel = estado != null &&
                       (string.IsNullOrEmpty(apareceComFlag) || estado.TemFlag(apareceComFlag)) &&
                       (string.IsNullOrEmpty(someComFlag) || !estado.TemFlag(someComFlag));
        float alvo = 0f;
        if (visivel)
        {
            // pulso suave entre 30% e 100% (como um reflexo de embalagem na neve)
            float onda = 0.5f + 0.5f * Mathf.Sin(Time.time * velocidade * Mathf.PI * 2f);
            alvo = intensidadeMaxima * (0.3f + 0.7f * onda);
        }
        luz.intensity = Mathf.MoveTowards(luz.intensity, alvo, Time.deltaTime * 2f);
        luz.enabled = luz.intensity > 0.001f;
    }
}
