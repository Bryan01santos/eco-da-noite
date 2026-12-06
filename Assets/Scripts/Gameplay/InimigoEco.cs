using System.Collections;
using UnityEngine;

// O Eco: a criatura. Regras (as mesmas do documento do jogo):
//  - OUVE, mas não enxerga: se a personagem corre perto, ele vai até o barulho.
//  - Muito perto, ele persegue direto.
//  - A LUZ da lanterna faz ele recuar por alguns segundos. O FLASH da câmera do Rafa, por mais tempo.
//  - Atravessa a mata (não bate em árvores): o corpo dele é "Kinematic".
//  - Se alcançar a Lena, ela tem UMA segunda chance (ação rápida para se soltar); na segunda vez, morre.
//  - Caça sempre o personagem CONTROLADO (Personagem.Ativo). Se o jogador troca de personagem,
//    ele vai até o último lugar onde ouviu o anterior (não "pula" para o novo).
//  - Não entra em casa: quem está dentro de casa fica fora do alcance dele.
//  - Lá fora, segue quem ele caça de uma área para outra (do exterior para a trilha e de volta),
//    chegando alguns segundos depois pelo ponto da área mais longe da pessoa.
[RequireComponent(typeof(Rigidbody2D))]
public class InimigoEco : MonoBehaviour
{
    public enum Estado { Escondido, Patrulhando, Investigando, Perseguindo, Atordoado }

    public Estado estado = Estado.Escondido;
    public Transform[] pontosPatrulha;

    [Header("Velocidades")]
    public float velocidadePatrulha = 1.3f;
    public float velocidadeInvestigar = 2.4f;
    public float velocidadePerseguir = 3.4f;

    [Header("Distâncias e tempos")]
    public float distanciaPerseguir = 3f;
    public float distanciaPegar = 0.6f;
    public float tempoAtordoado = 2.5f;
    [Tooltip("1 = normal. Maior = ouve de mais longe")]
    public float audicao = 1f;

    [Header("Áreas ao ar livre (o exterior e a trilha das araucárias)")]
    [Tooltip("Segundos até o Eco chegar à área ao ar livre onde está quem ele caça. Na cena, as áreas ficam " +
             "longe umas das outras: ele não atravessa o vazio, aparece por um dos 'pontos do Eco' da área")]
    public float atrasoTrocarDeArea = 8f;

    [Header("Visual")]
    public AnimadorSprite animador;
    public SpriteRenderer spriteRenderer;
    public SpriteRenderer sombra; // sombra oval no chão (some junto com o Eco)

    [Header("Sussurros (com a voz da Luana)")]
    [Tooltip("{nome} vira o nome de quem está sendo caçado (a voz chama a Lena, o Caio, a Bia ou o Rafa)")]
    public string[] sussurros =
    {
        "“{nome}... volta pra cá...”",
        "“Por que você me deixou sozinha?”",
        "“Tá tão frio aqui, {nome}...”",
    };

    Rigidbody2D rb;
    int pontoAtual;
    Vector2 alvo;
    Vector2 ultimoRastro; // onde o personagem estava da última vez que o Eco o tinha ao alcance
    float timerAtordoado;
    float timerSussurro = 3f;
    float timerOutraArea;
    bool jaRecuouComLuz;
    bool jaCegouComFlash;

    // Durante uma cena da história (ex.: atacar um amigo), quem move o Eco é o GameDirector
    public bool EmCena { get; private set; }
    public bool Visivel => estado != Estado.Escondido;
    // Está em cima de alguém (o TAB fica bloqueado: ninguém escapa trocando de personagem)
    public bool Perseguindo => !EmCena && estado == Estado.Perseguindo;
    // Está atrás de alguém ou de um barulho (a vinheta vermelha da tela usa isto)
    public bool Cacando => !EmCena && (estado == Estado.Investigando || estado == Estado.Perseguindo);

    // Sons do Eco
    float distanciaPassos, timerRespira = 3f, timerUivo = 50f;
    void SonsDoCorpo(float andou, bool rapido)
    {
        distanciaPassos += andou;
        if (distanciaPassos >= 1.1f) // passadas longas e pesadas
        {
            distanciaPassos = 0f;
            AudioManager.Instance.SomEm("eco_passos", rb.position, rapido ? 0.8f : 0.55f, 16f, 0.08f);
        }
    }

    void Awake()
    {
        rb = GetComponent<Rigidbody2D>();
        AtualizarVisibilidade();
    }

    void OnEnable() => Personagem.AoTrocar += AoTrocarPersonagem;
    void OnDisable() => Personagem.AoTrocar -= AoTrocarPersonagem;

    // O jogador passou o controle para outro amigo: o Eco segue o rastro do anterior, não o novo
    void AoTrocarPersonagem(Personagem novo)
    {
        if (EmCena) return;
        if (estado == Estado.Perseguindo) { estado = Estado.Investigando; alvo = ultimoRastro; }
    }

    // Atalho de teste (F10): a criatura aparece num ponto, rondando (ainda não perseguindo)
    public void AparecerEm(Vector2 posicao)
    {
        if (EmCena) return;
        rb.position = posicao;
        transform.position = posicao;
        estado = Estado.Patrulhando;
        timerAtordoado = 0f;
        AtualizarVisibilidade();
    }

    // O flash da câmera do Rafa: cego por alguns segundos, foge da luz
    public void Atordoar(float segundos)
    {
        if (EmCena || estado == Estado.Escondido) return;
        estado = Estado.Atordoado;
        timerAtordoado = Mathf.Max(timerAtordoado, segundos);
        AudioManager.Instance.Som("eco_grito", 0.9f, 0.1f);
        if (!jaCegouComFlash)
        {
            jaCegouComFlash = true;
            GameManager.Instance.Estado.AtivarFlag("sabe_do_flash");
            DialogueManager.Instance.MostrarAviso("O flash cega a criatura por alguns segundos. Mas o filme acaba.", false);
        }
    }

    // Segunda chance (evento "eco_repelido"): a Lena se soltou da mão dele. O Eco é empurrado para
    // longe dela e fica atordoado alguns segundos, sem os avisos de luz/flash (não foi a luz que o afastou).
    public void Repelir(float segundos)
    {
        if (EmCena || estado == Estado.Escondido) return;
        Personagem p = Personagem.Ativo;
        if (p != null)
        {
            Vector2 daPresa = (Vector2)transform.position - (Vector2)p.transform.position;
            if (daPresa.sqrMagnitude < 0.01f) daPresa = Vector2.up;
            Vector2 novaPos = (Vector2)p.transform.position + daPresa.normalized * 2.5f;
            rb.position = novaPos;
            transform.position = novaPos;
        }
        estado = Estado.Atordoado;
        timerAtordoado = Mathf.Max(timerAtordoado, segundos);
        AudioManager.Instance.Som("eco_grito", 0.9f, 0.1f);
    }

    // Chamado pelos eventos da história
    public void Ativar(bool cacando)
    {
        if (cacando) AudioManager.Instance.SomEm("eco_uivo", transform.position, 1f, 45f, 0.04f); // ele anuncia que está caçando
        estado = cacando ? Estado.Investigando : Estado.Patrulhando;
        audicao = cacando ? 1.6f : 1f; // se a Lena respondeu à voz, ele ouve melhor
        if (cacando && Personagem.Ativo != null) alvo = Personagem.Ativo.transform.position;
        AtualizarVisibilidade();
    }

    // O personagem sumiu de vista (entrou em casa). Se o Eco estava atrás dele, vai até o último
    // lugar onde o ouviu (a porta) e depois volta a patrulhar. Se estava indo atrás de um barulho
    // (ex.: o motor do gerador), continua indo: o barulho não para só porque alguém entrou.
    void PerdeuAPresa()
    {
        if (estado == Estado.Perseguindo) { estado = Estado.Investigando; alvo = ultimoRastro; }
        else if (estado == Estado.Atordoado) estado = Estado.Patrulhando;
    }

    public void OuvirBarulho(Vector2 posicao)
    {
        if (estado == Estado.Escondido || estado == Estado.Atordoado) return;
        // o barulho veio de outra área ao ar livre (ex.: o motor do gerador, com o Eco na trilha)
        Area doBarulho = AreaDe(posicao);
        if (doBarulho != null && !doBarulho.dentroDeCasa && doBarulho != AreaDe(rb.position)) ChegarNaArea(doBarulho, posicao);
        alvo = posicao;
        if (estado != Estado.Perseguindo) estado = Estado.Investigando;
    }

    void AtualizarVisibilidade()
    {
        if (spriteRenderer != null) spriteRenderer.enabled = estado != Estado.Escondido;
        if (sombra != null) sombra.enabled = estado != Estado.Escondido;
    }

    // Quem ele está caçando: o personagem controlado, se estiver ao alcance (fora de casa)
    Personagem Presa
    {
        get
        {
            Personagem p = Personagem.Ativo;
            if (p == null) return null;
            if (Areas.Instancia != null && Areas.Instancia.DentroDeCasa(p.transform.position)) return null;
            return p;
        }
    }

    void Update()
    {
        if (EmCena || estado == Estado.Escondido || Time.timeScale == 0f) return;

        Personagem presa = Presa;
        if (presa == null)
        {
            // Ninguém ao alcance (o personagem entrou em casa)
            PerdeuAPresa();
            AudioManager.Instance.DefinirTensao(false);
            AudioManager.Instance.Coracao(0f);
            return;
        }

        // A presa está em outra área ao ar livre: ele vai até lá (depois de alguns segundos)
        if (SeguirParaOutraArea(presa))
        {
            AudioManager.Instance.DefinirTensao(false);
            AudioManager.Instance.Coracao(0f);
            return;
        }

        Vector2 pos = rb.position;
        Vector2 posJogador = presa.transform.position;
        ultimoRastro = posJogador;
        float distancia = Vector2.Distance(pos, posJogador);
        float barulho = presa.Controle != null ? presa.Controle.RaioDeBarulho : 0f;

        // 1) A luz da lanterna faz ele recuar (mira no peito dele, não nos pés)
        if (estado != Estado.Atordoado && presa.Lanterna != null && presa.Lanterna.Ilumina(pos + Vector2.up * 1.2f))
        {
            estado = Estado.Atordoado;
            timerAtordoado = tempoAtordoado;
            AudioManager.Instance.Som("eco_grito", 0.8f, 0.1f);
            if (!jaRecuouComLuz)
            {
                jaRecuouComLuz = true;
                GameManager.Instance.Estado.AtivarFlag("sabe_da_luz");
                DialogueManager.Instance.MostrarAviso("A luz afasta a criatura. Mas a bateria acaba.", false);
            }
        }

        // 2) Ouvir e perseguir
        if (estado != Estado.Atordoado)
        {
            if (distancia < distanciaPerseguir) estado = Estado.Perseguindo;
            else if (distancia < barulho * audicao) { estado = Estado.Investigando; alvo = posJogador; }
            else if (estado == Estado.Perseguindo) { estado = Estado.Investigando; alvo = posJogador; }
        }

        // Som: música de tensão enquanto caça e coração acelerando quando está perto
        AudioManager.Instance.DefinirTensao(estado == Estado.Investigando || estado == Estado.Perseguindo);
        AudioManager.Instance.Coracao(Mathf.Clamp01(1f - distancia / 9f));

        // 3) Pegou a personagem
        if (estado != Estado.Atordoado && distancia < distanciaPegar)
        {
            GameDirector.Instance.JogadorPego();
            return;
        }

        // 4) Respiração quando está caçando por perto, e um uivo de vez em quando quando está longe
        timerRespira -= Time.deltaTime;
        if (timerRespira <= 0f && distancia < 12f && (estado == Estado.Investigando || estado == Estado.Perseguindo))
        {
            AudioManager.Instance.SomEm("eco_respira", pos, 0.7f, 12f, 0.06f);
            timerRespira = Random.Range(4f, 7f);
        }
        timerUivo -= Time.deltaTime;
        if (timerUivo <= 0f)
        {
            if (distancia > 12f) AudioManager.Instance.SomEm("eco_uivo", pos, 0.8f, 45f, 0.06f);
            timerUivo = Random.Range(45f, 80f);
        }

        // 5) Sussurros quando está por perto
        timerSussurro -= Time.deltaTime;
        if (timerSussurro <= 0f && distancia < 10f && sussurros.Length > 0)
        {
            timerSussurro = Random.Range(6f, 10f);
            GameDirector.Instance.Legenda(DialogueManager.Preencher(sussurros[Random.Range(0, sussurros.Length)]), 3f);
            AudioManager.Instance.Som("eco_sussurro", Mathf.Lerp(1f, 0.4f, distancia / 10f), 0.08f);
        }
    }

    // ---------- Áreas ao ar livre ----------

    static Area AreaDe(Vector2 ponto) => Areas.Instancia != null ? Areas.Instancia.De(ponto) : null;

    // Devolve true enquanto a presa está em outra área ao ar livre (o Eco ainda "está a caminho")
    bool SeguirParaOutraArea(Personagem presa)
    {
        Area daPresa = AreaDe(presa.transform.position);
        if (daPresa == null || daPresa.dentroDeCasa || daPresa == AreaDe(rb.position))
        {
            timerOutraArea = 0f;
            return false;
        }
        timerOutraArea += Time.deltaTime;
        bool cacando = estado == Estado.Investigando || estado == Estado.Perseguindo;
        if (timerOutraArea >= (cacando ? atrasoTrocarDeArea * 0.75f : atrasoTrocarDeArea * 1.5f))
        {
            timerOutraArea = 0f;
            ChegarNaArea(daPresa, presa.transform.position);
        }
        return true;
    }

    // Aparece no ponto da área mais longe de "perto" e passa a rondar os pontos dela.
    // Se estava caçando, vai investigar onde ouviu a presa pela última vez.
    void ChegarNaArea(Area area, Vector2 perto)
    {
        Vector2 destino = (area.limiteMinimo + area.limiteMaximo) / 2f;
        if (area.pontosDoEco != null && area.pontosDoEco.Length > 0)
        {
            float maisLonge = -1f;
            foreach (Transform t in area.pontosDoEco)
            {
                if (t == null) continue;
                float d = Vector2.Distance(t.position, perto);
                if (d > maisLonge) { maisLonge = d; destino = t.position; }
            }
            pontosPatrulha = area.pontosDoEco;
            pontoAtual = 0;
        }
        rb.position = destino;
        transform.position = destino;
        timerAtordoado = 0f;
        if (estado != Estado.Patrulhando) { estado = Estado.Investigando; alvo = perto; }
    }

    // ---------- Cenas da história ----------

    public void ComecarCena(Vector2 inicio)
    {
        EmCena = true;
        estado = Estado.Perseguindo;
        rb.position = inicio;
        transform.position = inicio;
        if (spriteRenderer != null) spriteRenderer.color = Color.white;
        AtualizarVisibilidade();
    }

    // Anda até o destino. Se "carregando" não for nulo, leva junto (mantendo a distância).
    public IEnumerator AndarAte(Vector2 destino, float velocidade, Transform carregando = null)
    {
        Vector2 distanciaCarga = carregando != null ? (Vector2)carregando.position - rb.position : Vector2.zero;
        while (Vector2.Distance(rb.position, destino) > 0.05f)
        {
            yield return new WaitForFixedUpdate();
            Vector2 pos = rb.position;
            Vector2 novaPos = Vector2.MoveTowards(pos, destino, velocidade * Time.fixedDeltaTime);
            rb.MovePosition(novaPos);
            if (carregando != null) carregando.position = novaPos + distanciaCarga;
            if (animador != null) animador.Atualizar(novaPos - pos, true, velocidade > velocidadeInvestigar);
            SonsDoCorpo((novaPos - pos).magnitude, velocidade > velocidadeInvestigar);
        }
    }

    public void TerminarCena()
    {
        EmCena = false;
        estado = Estado.Escondido;
        if (spriteRenderer != null) spriteRenderer.color = Color.white;
        if (sombra != null) sombra.color = new Color(sombra.color.r, sombra.color.g, sombra.color.b, 0.55f);
        AtualizarVisibilidade();
    }

    void FixedUpdate()
    {
        if (EmCena || estado == Estado.Escondido) return;
        Personagem presa = Presa;
        if (presa == null) PerdeuAPresa();

        Vector2 pos = rb.position;
        Vector2 destino = pos;
        float velocidade = 0f;

        switch (estado)
        {
            case Estado.Atordoado:
                destino = pos + (pos - (Vector2)presa.transform.position).normalized; // foge da luz
                velocidade = velocidadePerseguir;
                timerAtordoado -= Time.fixedDeltaTime;
                if (timerAtordoado <= 0f) estado = Estado.Patrulhando;
                break;

            case Estado.Perseguindo:
                destino = presa.transform.position;
                velocidade = velocidadePerseguir;
                break;

            case Estado.Investigando:
                destino = alvo;
                velocidade = velocidadeInvestigar;
                if (Vector2.Distance(pos, alvo) < 0.3f) estado = Estado.Patrulhando;
                break;

            case Estado.Patrulhando:
                if (pontosPatrulha == null || pontosPatrulha.Length == 0) break;
                destino = pontosPatrulha[pontoAtual].position;
                velocidade = velocidadePatrulha;
                if (Vector2.Distance(pos, destino) < 0.2f) pontoAtual = (pontoAtual + 1) % pontosPatrulha.Length;
                break;
        }

        Vector2 novaPos = Vector2.MoveTowards(pos, destino, velocidade * Time.fixedDeltaTime);
        Vector2 movimento = novaPos - pos;
        rb.MovePosition(novaPos);
        if (animador != null) animador.Atualizar(movimento, movimento.sqrMagnitude > 0.000001f, estado == Estado.Perseguindo);
        SonsDoCorpo(movimento.magnitude, estado == Estado.Perseguindo);
    }
}
