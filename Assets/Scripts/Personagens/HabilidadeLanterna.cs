using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.Rendering.Universal;

// Habilidade da Lena: a lanterna.
//   F liga/desliga.  A luz aponta para o mouse.  A bateria acaba; pilhas recarregam.
//   O cone de luz faz o Eco recuar (ele pergunta com Ilumina()).
// Começa apagada e acende sozinha na primeira vez em que a Lena pode andar.
[RequireComponent(typeof(ControlePersonagem))]
public class HabilidadeLanterna : MonoBehaviour
{
    public Light2D lanterna;
    [Tooltip("Segundos de luz com a bateria cheia (só gasta com a lanterna acesa)")]
    public float bateriaMaxima = 180f;
    public float bateria = 180f;
    [Tooltip("Abaixo desta fração da bateria, a luz pisca e a lanterna chia")]
    [Range(0.05f, 0.5f)] public float avisoBateriaFraca = 0.12f;
    public bool ligada;

    public bool Ativa => ligada && bateria > 0f;

    ControlePersonagem controle;
    Personagem personagem;
    float intensidade;
    bool liberada;     // a Lena já pôde andar alguma vez?
    float faseBalanco; // a luz balança com os passos
    float timerFalha;  // chiado quando a bateria está acabando

    void Awake()
    {
        controle = GetComponent<ControlePersonagem>();
        personagem = GetComponent<Personagem>();
        ligada = false;
        if (lanterna != null)
        {
            intensidade = lanterna.intensity;
            lanterna.enabled = false; // apagada durante a abertura
        }
    }

    void Update()
    {
        if (lanterna == null) return;

        if (controle.PodeAndar)
        {
            // Primeira vez que o jogo libera o mapa: a Lena acende a lanterna
            if (!liberada)
            {
                liberada = true;
                ligada = true;
                AudioManager.Instance.Som("lanterna_click");
            }
            var t = Keyboard.current;
            if (t != null && t.fKey.wasPressedThisFrame)
            {
                ligada = !ligada;
                AudioManager.Instance.Som("lanterna_click");
            }
        }

        // Só gasta bateria (e só acende) enquanto a Lena está sendo controlada
        bool acesa = Ativa && personagem.EhAtivo;
        if (acesa && Time.timeScale > 0f) bateria = Mathf.Max(0f, bateria - Time.deltaTime);
        lanterna.enabled = acesa;
        if (!acesa) return;

        // A luz do tipo "Point" com ângulo aponta para o "cima" (eixo Y) do objeto
        Vector2 mira = controle.DirecaoMira;
        float angulo = Mathf.Atan2(mira.y, mira.x) * Mathf.Rad2Deg - 90f;

        // Lanterna na mão: balança com os passos (mais forte correndo) e treme um pouco parada
        faseBalanco += Time.deltaTime * (controle.Andando ? (controle.Correndo ? 11f : 7f) : 1.3f);
        float balanco = controle.Andando ? (controle.Correndo ? 5f : 2.5f) : 0.7f;
        angulo += Mathf.Sin(faseBalanco) * balanco;
        lanterna.transform.rotation = Quaternion.Euler(0f, 0f, angulo);

        // Com pouca bateria, a luz pisca e a lanterna chia
        bool fraca = bateria < bateriaMaxima * avisoBateriaFraca;
        lanterna.intensity = fraca ? intensidade * Random.Range(0.3f, 1f) : intensidade;
        if (fraca)
        {
            timerFalha -= Time.deltaTime;
            if (timerFalha <= 0f)
            {
                AudioManager.Instance.Som("lanterna_falha", 0.5f, 0.06f);
                timerFalha = Random.Range(2.5f, 4.5f);
            }
        }
    }

    // O ponto está dentro do cone de luz?
    public bool Ilumina(Vector2 ponto)
    {
        if (lanterna == null || !lanterna.enabled) return false;
        Vector2 ate = ponto - (Vector2)lanterna.transform.position;
        if (ate.magnitude > lanterna.pointLightOuterRadius) return false;
        return Vector2.Angle(controle.DirecaoMira, ate) < lanterna.pointLightOuterAngle * 0.5f;
    }

    public void Recarregar(float segundos)
    {
        bateria = Mathf.Min(bateriaMaxima, bateria + segundos);
    }
}
