using UnityEngine;

// Som que vem de um lugar do mapa (fogueira, gerador): fica mais alto quanto mais
// perto a personagem está, e muda de lado (esquerda/direita) conforme a posição.
// O "ouvido" do jogo (AudioListener) fica na personagem.
[RequireComponent(typeof(AudioSource))]
public class SomNoMapa : MonoBehaviour
{
    [Tooltip("Nome do arquivo em Assets/Resources/Audio, sem extensão")]
    public string som = "amb_fogueira";
    [Range(0f, 1f)] public float volume = 0.8f;
    [Tooltip("Distância (em metros) em que o som some")]
    public float alcance = 9f;
    [Tooltip("Só toca quando o jogador tiver esta flag (vazio = sempre)")]
    public string exigeFlag;
    [Tooltip("Só toca enquanto este componente estiver ligado (ex.: a luz do poste; some no apagão)")]
    public Behaviour exigeLigado;

    AudioSource fonte;

    void Start()
    {
        fonte = GetComponent<AudioSource>();
        fonte.loop = true;
        fonte.playOnAwake = false;
        fonte.spatialBlend = 1f;                     // som posicionado no mapa
        fonte.rolloffMode = AudioRolloffMode.Linear; // diminui de forma simples até o alcance
        fonte.minDistance = 1f;
        fonte.maxDistance = alcance;
        fonte.dopplerLevel = 0f;
        fonte.volume = volume;
        fonte.clip = AudioManager.Instance.Clip(som);
    }

    void Update()
    {
        bool deveTocar = fonte.clip != null &&
                         (string.IsNullOrEmpty(exigeFlag) || GameManager.Instance.Estado.TemFlag(exigeFlag)) &&
                         (exigeLigado == null || exigeLigado.isActiveAndEnabled);
        if (deveTocar && !fonte.isPlaying) fonte.Play();
        else if (!deveTocar && fonte.isPlaying) fonte.Stop();
    }
}
