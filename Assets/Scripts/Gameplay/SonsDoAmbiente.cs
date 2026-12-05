using UnityEngine;

// Sons soltos da noite, em momentos aleatórios:
//   - rajadas de vento (na cabeça)
//   - galhos estalando na mata, em volta da Lena (sustos falsos)
//   - coruja ao longe
//   - o gelo do lago rangendo, quando a Lena está perto do lago
// Fica no objeto "Diretor" da cena do jogo.
public class SonsDoAmbiente : MonoBehaviour
{
    [Tooltip("Vazio = acompanha o personagem controlado")]
    public Transform jogador;
    [Tooltip("Centro do lago congelado (calculado pelo montador a partir do MAPA)")]
    public Vector2 centroDoLago;
    [Tooltip("Distância do centro do lago em que o gelo começa a ranger")]
    public float raioDoLago = 7f;

    float proximaRajada, proximoGalho, proximaCoruja, proximoGelo;

    void Start()
    {
        proximaRajada = Time.time + Random.Range(8f, 16f);
        proximoGalho = Time.time + Random.Range(12f, 20f);
        proximaCoruja = Time.time + Random.Range(25f, 40f);
        proximoGelo = Time.time + Random.Range(4f, 8f);
    }

    void Update()
    {
        Transform quem = jogador != null ? jogador : (Personagem.Ativo != null ? Personagem.Ativo.transform : null);
        if (Time.timeScale == 0f || quem == null) return; // diálogo aberto: silêncio
        Vector2 lena = quem.position;
        AudioManager audio = AudioManager.Instance;

        // Dentro de casa: só as rajadas, abafadas (galhos, coruja e gelo ficam lá fora)
        if (Areas.Instancia != null && Areas.Instancia.DentroDeCasa(lena))
        {
            if (Time.time >= proximaRajada)
            {
                audio.Som("amb_rajada", Random.Range(0.12f, 0.2f), 0.08f);
                proximaRajada = Time.time + Random.Range(14f, 28f);
            }
            return;
        }

        if (Time.time >= proximaRajada)
        {
            audio.Som("amb_rajada", Random.Range(0.35f, 0.5f), 0.08f);
            proximaRajada = Time.time + Random.Range(14f, 28f);
        }
        if (Time.time >= proximoGalho)
        {
            audio.SomEm("galho_estalo", lena + Random.insideUnitCircle.normalized * Random.Range(6f, 10f), 1f, 16f, 0.1f);
            proximoGalho = Time.time + Random.Range(10f, 22f);
        }
        if (Time.time >= proximaCoruja)
        {
            audio.SomEm("amb_coruja", lena + Random.insideUnitCircle.normalized * Random.Range(11f, 15f), 0.7f, 26f, 0.04f);
            proximaCoruja = Time.time + Random.Range(30f, 60f);
        }
        if (Time.time >= proximoGelo)
        {
            if (Vector2.Distance(lena, centroDoLago) < raioDoLago)
                audio.SomEm("gelo_range", centroDoLago + Random.insideUnitCircle * 2.5f, 1f, 12f, 0.1f);
            proximoGelo = Time.time + Random.Range(6f, 14f);
        }
    }
}
