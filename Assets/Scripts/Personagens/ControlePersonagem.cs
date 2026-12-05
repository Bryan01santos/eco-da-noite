using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Movimento de um personagem em visão de cima. Todos os amigos jogáveis têm este componente;
// ele só lê o teclado quando o personagem é o ATIVO (Personagem.Ativo).
// Quem não está sendo controlado vira uma "estátua" (corpo Kinematic): fica onde foi deixado e não é
// empurrado por quem passa.
//   WASD ou setas: andar        SHIFT: correr (mais rápido, mas faz MUITO barulho)
//   Mouse: para onde o personagem olha (a lanterna e a câmera do Rafa apontam para lá)
[RequireComponent(typeof(Rigidbody2D))]
[RequireComponent(typeof(Personagem))]
public class ControlePersonagem : MonoBehaviour
{
    [Header("Movimento")]
    public float velocidade = 3f;
    public float velocidadeCorrendo = 5.5f;
    [Tooltip("Ferido (choque, ataque) anda mais devagar: velocidade multiplicada por este valor")]
    public float fatorFerido = 0.75f;

    [Header("Barulho que o Eco consegue ouvir (raio em metros)")]
    public float barulhoAndando = 3f;
    public float barulhoCorrendo = 9f;

    [Header("Ajuda em portas e quinas")]
    [Tooltip("Andando reto contra uma quina (ex.: batente de porta), o personagem desliza sozinho até alinhar com a passagem")]
    public bool ajudaNasQuinas = true;
    [Tooltip("Quanto o personagem pode escorregar para o lado procurando a passagem (metros)")]
    public float alcanceDaAjuda = 0.45f;

    public AnimadorSprite animador;
    [Tooltip("Para onde o personagem olha antes de o jogador mexer nele (ex.: para a fogueira)")]
    public Vector2 olharInicial = Vector2.down;

    public float RaioDeBarulho { get; private set; }
    public Vector2 DirecaoMira { get; private set; } = Vector2.down;
    public bool Andando { get; private set; }
    public bool Correndo { get; private set; }

    // O jogador está controlando este personagem e o jogo permite andar agora?
    public bool PodeAndar
    {
        get
        {
            if (!personagem.EhAtivo || Time.timeScale == 0f) return false;
            if (DialogueManager.Instance != null && DialogueManager.Instance.Aberto) return false;
            if (GameManager.Instance != null && GameManager.Instance.EmTransicao) return false;
            return true;
        }
    }

    Personagem personagem;
    Rigidbody2D rb;
    Collider2D corpoSolido;
    ContactFilter2D soSolidos; // ignora gatilhos (áreas de interação, zonas da história)
    readonly List<RaycastHit2D> acertos = new List<RaycastHit2D>();
    Vector2 entrada;
    float timerPassos;

    void Awake()
    {
        personagem = GetComponent<Personagem>();
        rb = GetComponent<Rigidbody2D>();
        foreach (Collider2D c in GetComponents<Collider2D>())
            if (!c.isTrigger) { corpoSolido = c; break; }
        soSolidos = new ContactFilter2D { useTriggers = false };
        if (olharInicial.sqrMagnitude > 0.01f) DirecaoMira = olharInicial.normalized;
    }

    void OnEnable() => Personagem.AoTrocar += AoTrocar;
    void OnDisable() => Personagem.AoTrocar -= AoTrocar;
    void Start() => AtualizarCorpo();
    void AoTrocar(Personagem novo) => AtualizarCorpo();

    void AtualizarCorpo()
    {
        bool ativo = personagem.EhAtivo;
        if (!ativo) rb.linearVelocity = Vector2.zero;
        rb.bodyType = ativo ? RigidbodyType2D.Dynamic : RigidbodyType2D.Kinematic;
    }

    // Vira o personagem para uma direção (ex.: todos olhando para a fogueira no final)
    public void Olhar(Vector2 direcao)
    {
        if (direcao.sqrMagnitude < 0.0001f) return;
        DirecaoMira = direcao.normalized;
        if (animador != null) animador.Atualizar(DirecaoMira, false, false);
    }

    void Update()
    {
        if (!PodeAndar)
        {
            entrada = Vector2.zero;
            Andando = Correndo = false;
            RaioDeBarulho = 0f;
            if (!personagem.EhAtivo && animador != null) animador.Atualizar(DirecaoMira, false, false);
            return;
        }

        LerTeclado();
        Mirar();

        Andando = entrada.sqrMagnitude > 0.01f;
        string chao = GameDirector.Instance != null ? GameDirector.Instance.Superficie(transform.position) : "neve";
        RaioDeBarulho = !Andando ? 0f : (Correndo ? barulhoCorrendo : barulhoAndando);
        if (chao == "gelo") RaioDeBarulho *= 1.5f; // o gelo range: o Eco ouve de mais longe
        Passos(chao);

        // Andando, olha para onde anda. Parado, olha para onde o mouse aponta.
        if (animador != null) animador.Atualizar(Andando ? entrada : DirecaoMira, Andando, Correndo);
    }

    void FixedUpdate()
    {
        float v = Correndo ? velocidadeCorrendo : velocidade;
        if (GameManager.Instance != null && GameManager.Instance.Estado.EstaFerido(personagem.Id)) v *= fatorFerido;
        Vector2 direcao = entrada.normalized;
        if (ajudaNasQuinas) direcao = DesviarDaQuina(direcao);
        rb.linearVelocity = direcao * v;
    }

    // Portas têm 1 ou 2 metros e o personagem tem 0,6 m de largura: sem ajuda, é fácil "enganchar"
    // no batente. Se o personagem anda reto (só vertical ou só horizontal), está quase encostado em
    // algo e existe uma passagem livre a poucos centímetros para o lado, ele escorrega até ela.
    Vector2 DesviarDaQuina(Vector2 direcao)
    {
        if (corpoSolido == null) return direcao;
        bool vertical = direcao.x == 0f && direcao.y != 0f;
        bool horizontal = direcao.y == 0f && direcao.x != 0f;
        if (!vertical && !horizontal) return direcao;

        Bounds b = corpoSolido.bounds;
        Vector2 centro = b.center;
        Vector2 lado = vertical ? Vector2.right : Vector2.up;
        float meiaLargura = (vertical ? b.extents.x : b.extents.y) * 0.95f;
        float alcance = (vertical ? b.extents.y : b.extents.x) + 0.1f;

        if (Livre(centro, lado, meiaLargura, direcao, alcance)) return direcao; // caminho livre: segue reto
        for (float desvio = 0.1f; desvio <= alcanceDaAjuda + 0.001f; desvio += 0.1f)
        {
            if (Livre(centro + lado * desvio, lado, meiaLargura, direcao, alcance)) return lado;
            if (Livre(centro - lado * desvio, lado, meiaLargura, direcao, alcance)) return -lado;
        }
        return direcao; // parede de verdade: continua empurrando e não sai do lugar
    }

    bool Livre(Vector2 centro, Vector2 lado, float meiaLargura, Vector2 direcao, float alcance)
    {
        return !Bate(centro, direcao, alcance) &&
               !Bate(centro + lado * meiaLargura, direcao, alcance) &&
               !Bate(centro - lado * meiaLargura, direcao, alcance);
    }

    bool Bate(Vector2 origem, Vector2 direcao, float distancia)
    {
        int n = Physics2D.Raycast(origem, direcao, soSolidos, acertos, distancia);
        for (int i = 0; i < n; i++)
            if (acertos[i].rigidbody != rb) return true; // o próprio corpo não conta
        return false;
    }

    void LerTeclado()
    {
        entrada = Vector2.zero;
        var t = Keyboard.current;
        if (t == null) return;

        if (t.wKey.isPressed || t.upArrowKey.isPressed) entrada.y += 1f;
        if (t.sKey.isPressed || t.downArrowKey.isPressed) entrada.y -= 1f;
        if (t.aKey.isPressed || t.leftArrowKey.isPressed) entrada.x -= 1f;
        if (t.dKey.isPressed || t.rightArrowKey.isPressed) entrada.x += 1f;
        Correndo = t.leftShiftKey.isPressed || t.rightShiftKey.isPressed;
    }

    // O personagem olha para o mouse
    void Mirar()
    {
        var mouse = Mouse.current;
        Camera cam = Camera.main;
        if (mouse == null || cam == null) return;

        Vector3 noMundo = cam.ScreenToWorldPoint(mouse.position.ReadValue());
        Vector2 direcao = (Vector2)noMundo - ((Vector2)transform.position + Vector2.up * 0.35f);
        if (direcao.sqrMagnitude > 0.05f) DirecaoMira = direcao.normalized;
    }

    // Som de passos: muda com o chão (neve, trilha, gelo, madeira...). Mais rápidos e altos correndo.
    void Passos(string chao)
    {
        if (!Andando) { timerPassos = 0f; return; }
        timerPassos -= Time.deltaTime;
        if (timerPassos > 0f) return;
        timerPassos = Correndo ? 0.28f : 0.45f;
        float volume = Correndo ? 0.9f : 0.55f;
        var audio = AudioManager.Instance;

        if (chao == "gelo")
        {
            audio.Som("passos_gelo", Mathf.Min(1f, volume * 1.5f), 0.08f);
            if (Random.value < (Correndo ? 0.35f : 0.15f)) // às vezes o gelo racha embaixo
                audio.SomEm("gelo_range", transform.position, 0.9f, 12f, 0.1f);
            return;
        }
        // Dentro de casa: "passos_madeira", "passos_cimento"... Enquanto o som não existir, usa o da trilha.
        string som = "passos_" + chao;
        if (!audio.Existe(som)) som = "passos_trilha";
        audio.Som(som, volume, 0.1f);
    }

    // Leva o personagem para outro lugar na hora (porta, cena da história)
    public void Teleportar(Vector2 posicao)
    {
        rb.position = posicao;
        rb.linearVelocity = Vector2.zero;
        transform.position = posicao;
    }
}
