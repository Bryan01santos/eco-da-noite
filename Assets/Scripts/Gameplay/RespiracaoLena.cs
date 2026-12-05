using UnityEngine;

// Respiração do personagem controlado (só toca enquanto ele é o ativo):
//   - calma: respiração leve e contínua
//   - correndo (e alguns segundos depois de parar): ofegante
//   - com o Eco perto: respiração de pânico (tem prioridade)
[RequireComponent(typeof(ControlePersonagem))]
public class RespiracaoLena : MonoBehaviour
{
    public InimigoEco eco;
    [Tooltip("Distância em que a Lena começa a respirar em pânico")]
    public float distanciaPanico = 7f;
    [Range(0f, 1f)] public float volumeCalma = 0.22f;
    [Range(0f, 1f)] public float volumeOfegante = 0.5f;
    [Range(0f, 1f)] public float volumePanico = 0.55f;

    ControlePersonagem jogador;
    Personagem personagem;
    AudioSource calma;
    float proxima, cansaco;

    void Start()
    {
        jogador = GetComponent<ControlePersonagem>();
        personagem = GetComponent<Personagem>();
        calma = gameObject.AddComponent<AudioSource>();
        calma.clip = AudioManager.Instance.Clip("respiracao");
        calma.loop = true;
        calma.playOnAwake = false;
        calma.spatialBlend = 0f;
        calma.volume = 0f;
        if (calma.clip != null) calma.Play();
    }

    void Update()
    {
        bool pausado = Time.timeScale == 0f || !personagem.EhAtivo;
        bool correndo = !pausado && jogador.RaioDeBarulho >= jogador.barulhoCorrendo;
        cansaco = correndo ? 3f : Mathf.Max(0f, cansaco - Time.deltaTime); // segue ofegante uns segundos
        bool panico = !pausado && eco != null && eco.Visivel &&
                      (Areas.Instancia == null || !Areas.Instancia.DentroDeCasa(transform.position)) &&
                      Vector2.Distance(eco.transform.position, transform.position) < distanciaPanico;

        // a respiração calma some quando outra entra
        float alvo = (panico || cansaco > 0f || !personagem.EhAtivo) ? 0f : volumeCalma * AudioManager.Instance.volumeEfeitos;
        calma.volume = Mathf.MoveTowards(calma.volume, alvo, Time.unscaledDeltaTime * 0.5f);

        if (pausado || Time.time < proxima) return;
        if (panico)
        {
            AudioManager.Instance.Som("respiracao_eco_proximo", volumePanico, 0.04f);
            proxima = Time.time + Random.Range(1.7f, 2.1f);
        }
        else if (cansaco > 0f)
        {
            AudioManager.Instance.Som("respiracao_correndo", volumeOfegante, 0.05f);
            proxima = Time.time + Random.Range(1.5f, 1.8f);
        }
    }
}
