using System.Collections;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

// Habilidade do Rafa: a câmera com flash.
//   F tira uma foto. O clarão sai na direção do mouse e alcança alguns metros.
//   - A criatura no clarão fica cega por mais tempo do que com a lanterna (tempoAtordoado).
//   - Algumas coisas só aparecem no clarão (componente Fotografavel): o código riscado ao lado
//     do cadeado, a própria criatura (a foto vira prova).
//   Cada foto gasta filme. Defesa ou evidência: o jogador escolhe onde gastar.
// O clarão não atravessa paredes: só vale para o que está na mesma área do Rafa (dentro ou fora de casa).
[RequireComponent(typeof(ControlePersonagem))]
public class HabilidadeCamera : MonoBehaviour
{
    [Tooltip("Luz que pisca na frente do Rafa no momento da foto")]
    public Light2D luzFlash;
    public int fotosMaximas = 6;
    public int fotos = 6;
    [Tooltip("Até onde o clarão alcança (metros)")]
    public float alcance = 6f;
    [Tooltip("Abertura do clarão (graus)")]
    public float abertura = 100f;
    [Tooltip("Segundos que a criatura fica cega depois de um flash (a lanterna: 2,5 s)")]
    public float tempoAtordoado = 4.5f;
    [Tooltip("Segundos entre uma foto e a próxima (o flash recarrega)")]
    public float recarga = 1.2f;

    ControlePersonagem controle;
    Personagem personagem;
    float espera;
    float intensidadeFlash;
    Coroutine clarao;

    void Awake()
    {
        controle = GetComponent<ControlePersonagem>();
        personagem = GetComponent<Personagem>();
        if (luzFlash != null)
        {
            intensidadeFlash = luzFlash.intensity;
            luzFlash.enabled = false;
        }
    }

    void Update()
    {
        if (espera > 0f) espera -= Time.deltaTime;
        if (!controle.PodeAndar || espera > 0f) return;
        var t = Keyboard.current;
        if (t != null && t.fKey.wasPressedThisFrame) Disparar();
    }

    // Onde fica a câmera: na altura do peito do Rafa
    Vector2 Origem => (Vector2)transform.position + Vector2.up * 0.6f;

    public void Disparar()
    {
        if (fotos <= 0)
        {
            AudioManager.Instance.Som(AudioManager.Instance.Existe("camera_vazia") ? "camera_vazia" : "lanterna_click", 0.7f, 0.05f);
            if (GameDirector.Instance != null) GameDirector.Instance.Legenda("Acabou o filme.", 2f);
            espera = 0.5f;
            return;
        }

        fotos--;
        espera = recarga;
        AudioManager.Instance.Som("camera_flash", 0.9f, 0.05f);
        Vector2 origem = Origem;
        Vector2 mira = controle.DirecaoMira;
        if (luzFlash != null)
        {
            if (clarao != null) StopCoroutine(clarao);
            clarao = StartCoroutine(Clarao(mira));
        }

        // A criatura no clarão fica cega (mira no peito dela, como a lanterna)
        InimigoEco eco = GameDirector.Instance != null ? GameDirector.Instance.eco : null;
        if (eco != null && eco.Visivel && NoClarao(origem, mira, (Vector2)eco.transform.position + Vector2.up * 1.2f, alcance))
            eco.Atordoar(tempoAtordoado);

        // O que só aparece no flash: vale o mais perto
        Fotografavel revelado = null;
        float menor = float.MaxValue;
        foreach (Fotografavel f in Fotografavel.Todos)
        {
            if (f == null || !f.Disponivel) continue;
            if (!NoClarao(origem, mira, f.Ponto, Mathf.Min(alcance, f.alcance))) continue;
            float d = Vector2.Distance(origem, f.Ponto);
            if (d < menor) { menor = d; revelado = f; }
        }
        if (revelado != null) revelado.Revelar(personagem);
        else if (fotos == 0 && GameDirector.Instance != null) GameDirector.Instance.Legenda("Essa foi a última foto do filme.", 2.5f);
    }

    public void Recarregar() => fotos = fotosMaximas;

    // O ponto está no clarão? Perto, dentro da abertura e na mesma área (o flash não atravessa paredes)
    bool NoClarao(Vector2 origem, Vector2 mira, Vector2 ponto, float distanciaMaxima)
    {
        Vector2 ate = ponto - origem;
        if (ate.magnitude > distanciaMaxima) return false;
        if (ate.sqrMagnitude > 0.01f && Vector2.Angle(mira, ate) > abertura * 0.5f) return false;
        if (Areas.Instancia != null && Areas.Instancia.De(origem) != Areas.Instancia.De(ponto)) return false;
        return true;
    }

    // A luz do flash acende forte e apaga rápido (em tempo real: termina mesmo se um diálogo abrir)
    IEnumerator Clarao(Vector2 mira)
    {
        float angulo = Mathf.Atan2(mira.y, mira.x) * Mathf.Rad2Deg - 90f; // a luz aponta para o "cima" do objeto
        luzFlash.transform.rotation = Quaternion.Euler(0f, 0f, angulo);
        luzFlash.enabled = true;
        const float duracao = 0.35f;
        for (float t = 0f; t < duracao; t += Time.unscaledDeltaTime)
        {
            float k = 1f - t / duracao;
            luzFlash.intensity = intensidadeFlash * k * k;
            yield return null;
        }
        luzFlash.enabled = false;
        luzFlash.intensity = intensidadeFlash;
        clarao = null;
    }
}
