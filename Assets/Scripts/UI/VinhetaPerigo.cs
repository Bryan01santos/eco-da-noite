using UnityEngine;
using UnityEngine.UI;

// Bordas vermelhas na tela quando a criatura está por perto (mais fortes quando ela está caçando).
// Avisa o jogador ANTES de ele ser pego: quanto mais perto, mais forte, pulsando como um coração
// (mais rápido quanto mais perto). Some dentro de casa (o Eco não entra) e com um diálogo aberto.
// A imagem é uma textura com o centro transparente (Art/UI/ui_vinheta_perigo.png) esticada na tela toda.
[RequireComponent(typeof(Image))]
public class VinhetaPerigo : MonoBehaviour
{
    public InimigoEco eco;
    [Tooltip("A partir desta distância (metros) a vinheta começa a aparecer")]
    public float distanciaMaxima = 9f;
    [Tooltip("Força máxima (0 a 1)")]
    [Range(0f, 1f)] public float forcaMaxima = 0.85f;
    [Tooltip("Força mínima enquanto ele está perseguindo (mesmo de longe)")]
    [Range(0f, 1f)] public float forcaPerseguindo = 0.55f;
    [Tooltip("Ele está por perto, mas só rondando (ainda não ouviu ninguém): a vinheta aparece mais fraca")]
    [Range(0f, 1f)] public float fatorRondando = 0.6f;

    Image imagem;
    float forca;

    void Awake()
    {
        imagem = GetComponent<Image>();
        imagem.raycastTarget = false; // não bloqueia cliques
        Aplicar(0f);
    }

    void Update()
    {
        float alvo = 0f;
        Personagem p = Personagem.Ativo;
        bool dialogoAberto = DialogueManager.Instance != null && DialogueManager.Instance.Aberto;
        bool ativo = eco != null && p != null && !dialogoAberto && !MenuPausa.Pausado &&
                     eco.Visivel && !eco.EmCena && eco.estado != InimigoEco.Estado.Atordoado;
        if (ativo)
        {
            bool dentroDeCasa = Areas.Instancia != null && Areas.Instancia.DentroDeCasa(p.transform.position);
            if (!dentroDeCasa)
            {
                float distancia = Vector2.Distance(eco.transform.position, p.transform.position);
                alvo = Mathf.Clamp01(1f - distancia / distanciaMaxima);
                if (!eco.Cacando) alvo *= fatorRondando;                        // só rondando: aviso mais fraco
                if (eco.Perseguindo) alvo = Mathf.Max(alvo, forcaPerseguindo);  // vindo atrás: aviso forte
            }
        }

        // sobe e desce suave (tempo real: também apaga com o jogo pausado)
        forca = Mathf.MoveTowards(forca, alvo, Time.unscaledDeltaTime * 1.5f);
        float batida = 0.82f + 0.18f * Mathf.Sin(Time.unscaledTime * Mathf.Lerp(4f, 11f, forca));
        Aplicar(forca * forcaMaxima * batida);
    }

    void Aplicar(float alfa)
    {
        Color c = imagem.color;
        c.a = alfa;
        imagem.color = c;
        imagem.enabled = alfa > 0.005f;
    }
}
