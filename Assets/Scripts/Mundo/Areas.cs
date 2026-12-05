using UnityEngine;

// Conhece todas as áreas da cena e cuida da passagem de uma para outra.
// Fica no objeto "Diretor" da cena Game.
//
// Quando o personagem controlado muda de área (porta ou troca de personagem):
//   - a câmera passa a usar os limites da nova área e pula direto para ele;
//   - a luz ambiente é recalculada (GameDirector);
//   - a neve que cai na frente da câmera some dentro de casa e o vento fica abafado.
public class Areas : MonoBehaviour
{
    public static Areas Instancia { get; private set; }

    public Area[] areas;
    [Tooltip("Neve que cai na frente da câmera (desligada dentro de casa)")]
    public GameObject neveCaindo;
    [Tooltip("Cor do fundo da câmera dentro de casa (o que aparece em volta de um cômodo pequeno)")]
    public Color fundoDentroDeCasa = Color.black;

    Color fundoLaFora;
    bool fundoGuardado;

    public Area AreaAtiva { get; private set; }
    public static event System.Action<Area> AoMudarDeArea;

    void Awake()
    {
        Instancia = this;
        Personagem.AoTrocar += AoTrocarPersonagem;
    }

    void OnDestroy()
    {
        Personagem.AoTrocar -= AoTrocarPersonagem;
        if (Instancia == this) Instancia = null;
    }

    // Em que área fica este ponto? (dentro de casa tem prioridade)
    public Area De(Vector2 ponto)
    {
        Area achada = null;
        foreach (Area a in areas)
        {
            if (a == null || !a.Contem(ponto)) continue;
            if (a.dentroDeCasa) return a;
            achada = a;
        }
        return achada;
    }

    public bool DentroDeCasa(Vector2 ponto)
    {
        Area a = De(ponto);
        return a != null && a.dentroDeCasa;
    }

    // Leva um personagem para "destino" (chamado pelas portas, no meio do fade)
    public void Levar(Personagem quem, Vector2 destino)
    {
        if (quem.Controle != null) quem.Controle.Teleportar(destino);
        else quem.transform.position = destino;
        if (quem.EhAtivo) Aplicar(De(destino));
    }

    void AoTrocarPersonagem(Personagem novo)
    {
        if (novo != null) Aplicar(De(novo.transform.position));
    }

    // Ajusta câmera, luz, neve e som para a área do personagem controlado
    public void Aplicar(Area area)
    {
        if (area == null) return;
        AreaAtiva = area;

        Camera principal = Camera.main;
        var cam = principal != null ? principal.GetComponent<CameraSegue>() : null;
        if (cam != null)
        {
            cam.limiteMinimo = area.limiteMinimo;
            cam.limiteMaximo = area.limiteMaximo;
            cam.Encaixar();
        }
        if (principal != null)
        {
            // Lá fora o fundo é a cor da noite; dentro de casa, em volta do cômodo, é breu
            if (!fundoGuardado) { fundoLaFora = principal.backgroundColor; fundoGuardado = true; }
            principal.backgroundColor = area.dentroDeCasa ? fundoDentroDeCasa : fundoLaFora;
        }
        if (neveCaindo != null) neveCaindo.SetActive(!area.dentroDeCasa);
        if (AudioManager.Instance != null) AudioManager.Instance.AbafarAmbiente(area.dentroDeCasa);
        if (GameDirector.Instance != null) GameDirector.Instance.AtualizarLuz();
        AoMudarDeArea?.Invoke(area);
    }
}
