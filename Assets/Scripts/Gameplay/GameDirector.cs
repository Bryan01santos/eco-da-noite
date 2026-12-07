using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering.Universal;
using UnityEngine.UI;

// "Diretor" da cena Game: conecta a história com o mapa.
//  - Abre o diálogo de abertura.
//  - Executa os eventos escritos nos nós (apagão, luzes, criatura, objetivo).
//  - Atualiza a interface (objetivo, bateria, dicas, legendas).
//  - Controla a energia da pousada e a luz ambiente de cada área.
//  - Decide o que acontece quando o Eco alcança alguém: a Lena = segunda chance (uma vez) e depois fim de jogo; a Bia ou o Rafa = o Eco
//    leva o amigo, ele morre (com os itens que carregava) e o controle volta para a Lena.
//  - Toca as cenas no mapa pedidas pelos nós (campo "Cena Antes"), como o Eco levando um amigo.
public class GameDirector : MonoBehaviour
{
    public static GameDirector Instance { get; private set; }

    [Header("Personagens")]
    [Tooltip("Quem o jogador controla no começo (a Lena)")]
    public Personagem jogadora;
    public InimigoEco eco;

    [Header("História")]
    public DialogueNode noAbertura;
    [Tooltip("Nó mostrado quando o Eco alcança a Lena (fim de jogo)")]
    public DialogueNode noPego;
    [Tooltip("Segunda chance: na PRIMEIRA vez que o Eco alcança a Lena, este nó (com ação rápida) aparece no lugar do fim de jogo. " +
             "Se ela se soltar, ativa a flag escapou_do_eco; na próxima vez, é o noPego.")]
    public DialogueNode noSegundaChance;
    [Tooltip("Nó mostrado quando o Eco alcança outro amigo jogável (a Bia, o Rafa)")]
    public List<NoDoPersonagem> nosPegoAmigo = new List<NoDoPersonagem>();

    [System.Serializable]
    public class NoDoPersonagem
    {
        public CharacterData personagem;
        public DialogueNode no;
    }

    [Tooltip("Modelo (desativado) da mochila que cai na neve quando a criatura leva um amigo. " +
             "O montador cria; o diretor faz uma cópia no lugar onde o amigo foi pego (ver MochilaCaida).")]
    public GameObject modeloMochila;

    [Header("Luzes")]
    public Light2D luzGlobal;
    public float luzNoite = 0.45f;
    public float luzApagao = 0.12f;
    public float luzComGerador = 0.3f;
    [Tooltip("Luzes elétricas: apagam no apagão e voltam com o gerador")]
    public Light2D[] luzesEletricas;
    [Tooltip("Janelas acesas da pousada (objetos ligados/desligados junto com a energia)")]
    public GameObject[] janelasAcesas;

    [Header("Lugares")]
    public Transform gerador;

    [Header("Interface")]
    public Text textoObjetivo;
    public Text textoLegenda;
    public Text textoDica;
    public Image barraBateria;
    [Tooltip("Rótulo + barra da lanterna: some quando o personagem controlado não tem lanterna")]
    public GameObject hudLanterna;
    public GameObject painelControles;

    [Tooltip("Cópia do MAPA em texto (preenchida pelo montador). Serve para saber o chão embaixo da Lena.")]
    public string[] mapa;

    bool pego;
    float tempoLegenda;
    bool clarao;
    bool energiaLigada = true;
    float luzExterior;

    void Awake()
    {
        Instance = this;
        DialogueManager.AoEvento += Evento;
        DialogueManager.ExecutarCena = ExecutarCena;
    }

    void OnDestroy()
    {
        DialogueManager.AoEvento -= Evento;
        DialogueManager.ExecutarCena = null;
    }

    void Start()
    {
        Time.timeScale = 1f;
        luzExterior = luzNoite;
        Personagem.Controlar(jogadora);
        if (Areas.Instancia != null) Areas.Instancia.Aplicar(Areas.Instancia.De(jogadora.transform.position));
        AtualizarLuz();
        textoLegenda.text = "";
        textoObjetivo.text = "";
        MostrarDica(null);
        DialogueManager.Instance.Iniciar(noAbertura);
    }

    void Update()
    {
        HabilidadeLanterna lanterna = Personagem.Ativo != null ? Personagem.Ativo.Lanterna : null;
        if (hudLanterna != null) hudLanterna.SetActive(lanterna != null);
        if (lanterna != null)
        {
            float carga = lanterna.bateria / lanterna.bateriaMaxima;
            barraBateria.fillAmount = carga;
            barraBateria.color = carga < lanterna.avisoBateriaFraca ? new Color(0.88f, 0.33f, 0.37f) : new Color(0.89f, 0.64f, 0.29f);
        }

        // A legenda (sussurros, avisos curtos) fica na mesma faixa da caixa de diálogo: com um diálogo aberto ela
        // espera escondida e aparece quando ele fecha (ex.: "O filme da Luana serve na câmera do Rafa")
        bool dialogoAberto = DialogueManager.Instance != null && DialogueManager.Instance.Aberto;
        textoLegenda.enabled = !dialogoAberto;
        if (tempoLegenda > 0f && !dialogoAberto)
        {
            tempoLegenda -= Time.unscaledDeltaTime;
            if (tempoLegenda <= 0f) textoLegenda.text = "";
        }
    }

    // Eventos que os nós de diálogo podem disparar (campo "Evento" do nó)
    public void Evento(string evento)
    {
        if (evento.StartsWith("objetivo:"))
        {
            textoObjetivo.text = evento.Substring("objetivo:".Length).Trim();
            return;
        }
        if (evento.StartsWith("som:")) // ex.: som:susto
        {
            AudioManager.Instance.Som(evento.Substring("som:".Length).Trim());
            return;
        }
        if (evento.StartsWith("musica:")) // ex.: musica:mus_tensao   (musica: vazio = silêncio)
        {
            AudioManager.Instance.TocarMusica(evento.Substring("musica:".Length).Trim());
            return;
        }
        if (evento.StartsWith("pilhas:")) // ex.: pilhas:90  (alguém deu pilhas para a lanterna da Lena)
        {
            float segundos;
            if (!float.TryParse(evento.Substring("pilhas:".Length).Trim(), System.Globalization.NumberStyles.Float,
                                System.Globalization.CultureInfo.InvariantCulture, out segundos)) segundos = 90f;
            var lanternaDaLena = FindAnyObjectByType<HabilidadeLanterna>();
            if (lanternaDaLena != null) lanternaDaLena.Recarregar(segundos);
            AudioManager.Instance.Som("pilhas");
            Legenda("Pilhas novas na lanterna: +" + segundos.ToString("0") + " s de luz.", 3f);
            return;
        }

        switch (evento)
        {
            case "apagao": Energia(false, luzApagao); break;
            case "luzes_voltam": Energia(true, luzComGerador); break;
            case "eco_patrulha": eco.Ativar(false); break;
            case "eco_cacando": eco.Ativar(true); break;
            case "barulho_gerador": eco.OuvirBarulho(gerador.position); break;
            case "eco_repelido": eco.Repelir(4f); break; // a Lena se soltou (segunda chance)
            case "filme_luana": FilmeDaLuana(); break;    // o rolo de filme achado no abrigo volta para a câmera do Rafa
            case "eco_surge": EcoSurge(); break;          // a criatura sai do abrigo velho atrás de quem pegou o pingente
            // barulho onde está quem o jogador controla (ex.: responder à voz no rádio da caminhonete)
            case "barulho_aqui": if (Personagem.Ativo != null) eco.OuvirBarulho(Personagem.Ativo.transform.position); break;
            case "esconder_controles": painelControles.SetActive(false); break;
            case "flash": if (!clarao) StartCoroutine(Flash()); break;
            case "reunir_grupo": if (TrocaDePersonagem.Instancia != null) TrocaDePersonagem.Instancia.ReunirNaFogueira(); break;
            default: Debug.LogWarning("Evento desconhecido no diálogo: " + evento); break;
        }
    }

    // A criatura aparece atrás de quem está sendo controlado (saindo do abrigo) e vai atrás do barulho.
    // Se ela ainda não apareceu na história (escondida), fica só o uivo: o susto sem mudar o ritmo da noite.
    void EcoSurge()
    {
        Personagem quem = Personagem.Ativo;
        if (eco == null || quem == null) return;
        Vector2 aqui = quem.transform.position;
        if (!eco.Visivel)
        {
            AudioManager.Instance.SomEm("eco_uivo", aqui + Vector2.up * 6f, 1f, 45f, 0.04f);
            return;
        }
        // vem por trás de quem foge (do lado contrário à mira): a lanterna não pega a criatura de cara
        Vector2 atras = quem.Controle != null ? -quem.Controle.DirecaoMira : Vector2.up;
        if (atras.sqrMagnitude < 0.01f) atras = Vector2.up;
        eco.AparecerEm(aqui + atras.normalized * 4.5f);
        eco.OuvirBarulho(aqui);
    }

    void Energia(bool ligada, float intensidadeLaFora)
    {
        energiaLigada = ligada;
        luzExterior = intensidadeLaFora;
        foreach (Light2D luz in luzesEletricas) if (luz != null) luz.enabled = ligada;
        foreach (GameObject janela in janelasAcesas) if (janela != null) janela.SetActive(ligada);
        AtualizarLuz();
    }

    public bool EnergiaLigada => energiaLigada;

    // Luz ambiente (a "lua" lá fora; dentro de casa, a claridade que entra pelas janelas)
    // depende da área em que está o personagem controlado e de a pousada ter energia.
    public void AtualizarLuz()
    {
        if (clarao) return; // o flash devolve a luz certa quando termina
        Area area = Areas.Instancia != null ? Areas.Instancia.AreaAtiva : null;
        if (area != null && area.dentroDeCasa)
            luzGlobal.intensity = energiaLigada ? area.luzComEnergia : area.luzSemEnergia;
        else
            luzGlobal.intensity = luzExterior * (area != null ? area.fatorLuzLaFora : 1f);
    }

    // Que chão está nesta posição? Lá fora: "trilha", "gelo" ou "neve" (pelo mapa).
    // Dentro de casa: o piso da área ("madeira", "cimento"...). Usado pelo som dos passos.
    public string Superficie(Vector2 posicao)
    {
        if (Areas.Instancia != null)
        {
            Area area = Areas.Instancia.De(posicao);
            if (area != null && area.dentroDeCasa) return area.piso;
        }
        if (mapa == null || mapa.Length == 0) return "neve";
        int x = Mathf.FloorToInt(posicao.x);
        int linha = mapa.Length - 1 - Mathf.FloorToInt(posicao.y); // a primeira linha do texto é o topo
        if (linha < 0 || linha >= mapa.Length || x < 0 || x >= mapa[linha].Length) return "neve";
        char c = mapa[linha][x];
        return c == '=' ? "trilha" : c == '~' ? "gelo" : "neve";
    }

    // Clarão do flash da câmera: a cena inteira fica branca por um instante e volta
    IEnumerator Flash()
    {
        clarao = true;
        float normal = luzGlobal.intensity;
        for (float t = 0f; t < 0.6f; t += Time.unscaledDeltaTime) // tempo real: funciona com o diálogo aberto
        {
            float k = t < 0.05f ? 1f : 1f - (t - 0.05f) / 0.55f;
            luzGlobal.intensity = normal + 2.6f * k * k;
            yield return null;
        }
        luzGlobal.intensity = normal;
        clarao = false;
        AtualizarLuz();
    }

    // O rolo de filme que a Luana deixou no abrigo: a câmera do Rafa (onde ele estiver) ganha o filme de volta
    void FilmeDaLuana()
    {
        foreach (Personagem p in Personagem.Todos)
            if (p.CameraFoto != null)
            {
                p.CameraFoto.Recarregar();
                Legenda("O filme da Luana serve na câmera do Rafa: filme cheio de novo.", 3f);
                return;
            }
    }

    public void Legenda(string texto, float segundos)
    {
        textoLegenda.text = texto;
        tempoLegenda = segundos;
    }

    public void MostrarDica(string texto)
    {
        bool mostrar = !string.IsNullOrEmpty(texto);
        textoDica.gameObject.SetActive(mostrar);
        if (mostrar) textoDica.text = texto;
    }

    // ---------- Cenas no mapa (campo "Cena Antes" dos nós) ----------

    IEnumerator ExecutarCena(string cena)
    {
        string[] partes = cena.Split(':');
        string tipo = partes[0].Trim();
        string quem = partes.Length > 1 ? partes[1].Trim() : "";

        if (tipo == "eco_ataca") yield return EcoAtaca(quem);
        else if (tipo == "eco_leva") yield return EcoLeva(quem);
        else Debug.LogWarning("Cena desconhecida: " + cena);
    }

    // O Eco sai da escuridão, avança até o amigo, agarra e arrasta para a mata.
    IEnumerator EcoAtaca(string id)
    {
        Transform vitima = AcharPersonagem(id);
        if (vitima == null || eco == null) { Debug.LogWarning("Cena eco_ataca: personagem não encontrado: " + id); yield break; }

        // Ele vem do lado oposto à Lena, de fora da tela
        Vector2 alvo = vitima.position;
        Vector2 direcao = alvo - (Vector2)Personagem.Ativo.transform.position;
        if (direcao.sqrMagnitude < 0.01f) direcao = Vector2.right;
        direcao.Normalize();
        Vector2 inicio = alvo + direcao * 11f;

        AudioManager.Instance.DefinirTensao(true, true);
        AudioManager.Instance.Som("eco_sussurro", 1f, 0.05f);
        eco.ComecarCena(inicio);

        // 1) Aproxima devagar...
        yield return eco.AndarAte(alvo + direcao * 2.2f, 2.4f);
        // 2) ...e avança de uma vez
        AudioManager.Instance.Som("susto");
        AudioManager.Instance.Coracao(1f);
        yield return eco.AndarAte(alvo + direcao * 0.5f, 6f);
        yield return new WaitForSeconds(0.4f);

        // 3) Arrasta o amigo para a escuridão; os dois somem aos poucos
        AudioManager.Instance.Som("eco_grito", 0.9f, 0.05f);
        AudioManager.Instance.SomEm("eco_arrasta", vitima.position, 0.9f, 20f, 0.04f); // o corpo sendo arrastado na neve
        foreach (Collider2D c in vitima.GetComponentsInChildren<Collider2D>()) c.enabled = false;
        Coroutine someVitima = StartCoroutine(Sumir(vitima.GetComponentsInChildren<SpriteRenderer>(), 2f));
        Coroutine someEco = StartCoroutine(Sumir(eco.GetComponentsInChildren<SpriteRenderer>(), 2f));
        yield return eco.AndarAte(alvo + direcao * 5.5f, 2.6f, vitima);
        yield return someVitima;
        yield return someEco;

        vitima.gameObject.SetActive(false);
        eco.TerminarCena();
        AudioManager.Instance.Coracao(0f);
        AudioManager.Instance.DefinirTensao(false);
        yield return new WaitForSeconds(0.6f);
    }

    // O Eco alcançou um amigo jogável (a Bia, o Rafa): agarra e arrasta para a mata, e os dois somem.
    // A mochila do amigo cai na neve, no lugar em que ele foi pego, com o que ele carregava (menos os itens
    // pessoais): dá para voltar e buscar as peças, correndo o risco de encontrar a criatura por perto.
    // A criatura volta a rondar alguns segundos depois.
    IEnumerator EcoLeva(string id)
    {
        Personagem vitima = null;
        foreach (Personagem p in Personagem.Todos) if (p.Id == id) vitima = p;
        if (vitima == null || eco == null) { Debug.LogWarning("Cena eco_leva: personagem não encontrado: " + id); yield break; }

        DeixarMochila(vitima, vitima.transform.position);
        eco.ComecarCena(eco.transform.position);
        var corpo = vitima.GetComponent<Rigidbody2D>();
        if (corpo != null) { corpo.linearVelocity = Vector2.zero; corpo.bodyType = RigidbodyType2D.Kinematic; }
        foreach (Collider2D c in vitima.GetComponentsInChildren<Collider2D>()) c.enabled = false;

        AudioManager.Instance.DefinirTensao(true, true);
        AudioManager.Instance.Coracao(1f);
        AudioManager.Instance.Som("eco_grito", 0.9f, 0.05f);
        yield return new WaitForSeconds(0.6f);

        // Arrasta para longe, na direção de onde o Eco veio
        Vector2 direcao = (Vector2)eco.transform.position - (Vector2)vitima.transform.position;
        if (direcao.sqrMagnitude < 0.01f) direcao = Vector2.up;
        direcao.Normalize();
        AudioManager.Instance.SomEm("eco_arrasta", vitima.transform.position, 0.9f, 20f, 0.04f);
        Coroutine someVitima = StartCoroutine(Sumir(vitima.GetComponentsInChildren<SpriteRenderer>(), 2f));
        Coroutine someEco = StartCoroutine(Sumir(eco.GetComponentsInChildren<SpriteRenderer>(), 2f));
        yield return eco.AndarAte((Vector2)eco.transform.position + direcao * 5f, 2.6f, vitima.transform);
        yield return someVitima;
        yield return someEco;

        vitima.gameObject.SetActive(false);
        eco.TerminarCena();
        AudioManager.Instance.Coracao(0f);
        AudioManager.Instance.DefinirTensao(false);
        StartCoroutine(EcoVoltaDepois(10f));
        yield return new WaitForSeconds(0.5f);
    }

    // Cria a mochila no chão (cópia do modelo) e passa para ela tudo o que o amigo carregava e pode ser entregue.
    // Ativa a flag "mochila_<id>" (ex.: mochila_rafa): a história usa para contar que a mochila ficou na neve.
    // Se ele não carregava nada (ou só itens pessoais, como o kit da Bia), nenhuma mochila aparece.
    void DeixarMochila(Personagem vitima, Vector3 onde)
    {
        if (modeloMochila == null || vitima.Inventario == null || !vitima.Inventario.TemAlgoParaEntregar) return;

        GameObject obj = Instantiate(modeloMochila, onde, Quaternion.identity, modeloMochila.transform.parent);
        obj.name = "Mochila_" + vitima.Id;
        obj.GetComponent<MochilaCaida>().Encher(vitima);
        obj.SetActive(true);
        if (GameManager.Instance != null) GameManager.Instance.Estado.AtivarFlag("mochila_" + vitima.Id);
    }

    IEnumerator EcoVoltaDepois(float segundos)
    {
        yield return new WaitForSeconds(segundos); // tempo de jogo: não conta enquanto um diálogo está aberto
        if (eco != null && !eco.EmCena && !eco.Visivel) eco.Ativar(false);
    }

    Transform AcharPersonagem(string id)
    {
        foreach (AnimadorSprite p in FindObjectsByType<AnimadorSprite>())
        {
            if (Personagem.Ativo != null && p.gameObject == Personagem.Ativo.gameObject) continue;
            if (p.gameObject == eco.gameObject) continue;
            if (string.Equals(p.name, id, System.StringComparison.OrdinalIgnoreCase)) return p.transform;
        }
        return null;
    }

    IEnumerator Sumir(SpriteRenderer[] sprites, float duracao)
    {
        var alfaInicial = new float[sprites.Length];
        for (int i = 0; i < sprites.Length; i++) alfaInicial[i] = sprites[i].color.a;
        for (float t = 0f; t < duracao; t += Time.deltaTime)
        {
            for (int i = 0; i < sprites.Length; i++)
            {
                Color c = sprites[i].color;
                c.a = Mathf.Lerp(alfaInicial[i], 0f, t / duracao);
                sprites[i].color = c;
            }
            yield return null;
        }
        foreach (SpriteRenderer sprite in sprites)
        {
            Color c = sprite.color;
            c.a = 0f;
            sprite.color = c;
        }
    }

    // O Eco alcançou o personagem controlado
    public void JogadorPego()
    {
        if (pego || DialogueManager.Instance.Aberto) return; // já está acontecendo
        Personagem quem = Personagem.Ativo;
        if (quem != null && quem != jogadora)
        {
            foreach (NoDoPersonagem n in nosPegoAmigo)
                if (n != null && n.personagem == quem.dados && n.no != null)
                {
                    DialogueManager.Instance.Iniciar(n.no); // o nó leva o amigo (eco_leva) e devolve o controle à Lena
                    return;
                }
        }
        // A Lena: na primeira vez, uma ação rápida para se soltar (morrer de surpresa e recomeçar a
        // história do zero era frustrante). Na segunda vez, fim de jogo.
        if (noSegundaChance != null && !GameManager.Instance.Estado.TemFlag("escapou_do_eco"))
        {
            DialogueManager.Instance.Iniciar(noSegundaChance); // se falhar, o próprio nó segue para o noPego
            return;
        }
        pego = true; // fim de jogo
        DialogueManager.Instance.Iniciar(noPego);
    }

    // A dica "E — ..." fica logo acima da cabeça de quem o jogador controla (antes ficava fixa embaixo
    // da tela e, perto da borda do mapa, caía em cima do personagem).
    void LateUpdate()
    {
        if (textoDica == null || !textoDica.gameObject.activeSelf) return;
        Camera cam = Camera.main;
        Personagem p = Personagem.Ativo;
        if (cam == null || p == null) return;

        var rt = textoDica.rectTransform;
        var pai = rt.parent as RectTransform;
        if (pai == null) return;
        Vector2 tela = cam.WorldToScreenPoint(p.transform.position + Vector3.up * 1.9f);
        if (!RectTransformUtility.ScreenPointToLocalPointInRectangle(pai, tela, null, out Vector2 local)) return;

        // não deixa a dica sair da tela nem subir até o HUD do topo
        Rect area = pai.rect;
        local.x = Mathf.Clamp(local.x, area.xMin + rt.rect.width * 0.5f, area.xMax - rt.rect.width * 0.5f);
        local.y = Mathf.Clamp(local.y, area.yMin + 60f, area.yMax - 260f);
        rt.anchorMin = rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0f);
        rt.anchoredPosition = local;
    }
}
