using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

// Toca música, som ambiente e efeitos. Assim como o GameManager, é criado sozinho
// quando o jogo começa e não é destruído ao trocar de cena.
//
// Os sons ficam em Assets/Resources/Audio e são encontrados PELO NOME do arquivo
// (sem a extensão). Para trocar um som provisório, salve o novo arquivo com o mesmo
// nome nessa pasta (pode ser .wav, .ogg ou .mp3) e apague o antigo.
//
// VARIAÇÕES: "galho_estalo1", "galho_estalo2"... são variações de "galho_estalo".
// Som("galho_estalo") sorteia uma delas a cada vez, sem repetir a anterior.
// SomEm(...) toca o som num LUGAR do mapa: mais alto de perto e do lado certo (esquerda/direita).
public class AudioManager : MonoBehaviour
{
    public static AudioManager Instance { get; private set; }

    [Range(0f, 1f)] public float volumeMusica = 0.55f;
    [Range(0f, 1f)] public float volumeAmbiente = 0.7f;
    [Range(0f, 1f)] public float volumeEfeitos = 0.9f;

    AudioSource musica, ambiente, tensao, coracao;
    readonly List<AudioSource> efeitos = new List<AudioSource>();
    readonly List<AudioSource> efeitosNoMapa = new List<AudioSource>();
    readonly Dictionary<string, AudioClip> cache = new Dictionary<string, AudioClip>();
    readonly Dictionary<string, AudioClip[]> variacoes = new Dictionary<string, AudioClip[]>();
    readonly Dictionary<string, int> ultimaVariacao = new Dictionary<string, int>();
    Coroutine fadeMusica, fadeAmbiente, fadeTensao;
    bool emTensao;
    float tempoSemTensao;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    static void Criar()
    {
        var objeto = new GameObject("AudioManager");
        Instance = objeto.AddComponent<AudioManager>();
        DontDestroyOnLoad(objeto);
    }

    void Awake()
    {
        musica = NovaFonte(true);
        ambiente = NovaFonte(true);
        tensao = NovaFonte(true);
        coracao = NovaFonte(true);
        for (int i = 0; i < 8; i++) efeitos.Add(NovaFonte(false));
        for (int i = 0; i < 12; i++)
        {
            var obj = new GameObject("SomNoMapa " + i);
            obj.transform.SetParent(transform, false);
            var fonte = obj.AddComponent<AudioSource>();
            fonte.playOnAwake = false;
            fonte.spatialBlend = 1f;
            fonte.rolloffMode = AudioRolloffMode.Linear;
            fonte.minDistance = 1.5f;
            fonte.dopplerLevel = 0f;
            efeitosNoMapa.Add(fonte);
        }
        SceneManager.sceneLoaded += AoCarregarCena;
    }

    void OnDestroy()
    {
        SceneManager.sceneLoaded -= AoCarregarCena;
    }

    AudioSource NovaFonte(bool repetir)
    {
        var fonte = gameObject.AddComponent<AudioSource>();
        fonte.loop = repetir;
        fonte.playOnAwake = false;
        fonte.spatialBlend = 0f; // som "na cabeça", não vem de um lugar do mapa
        fonte.volume = 0f;
        return fonte;
    }

    // Procura o som em Assets/Resources/Audio pelo nome (e guarda para não carregar de novo)
    public AudioClip Clip(string nome)
    {
        if (string.IsNullOrEmpty(nome)) return null;
        if (!cache.TryGetValue(nome, out AudioClip clip))
        {
            clip = Resources.Load<AudioClip>("Audio/" + nome);
            if (clip == null) Debug.LogWarning("Som não encontrado: Assets/Resources/Audio/" + nome);
            cache[nome] = clip;
        }
        return clip;
    }

    // Todas as variações de um som: "nome" (se existir) + "nome1", "nome2"...
    AudioClip[] Variacoes(string nome)
    {
        if (variacoes.TryGetValue(nome, out AudioClip[] lista)) return lista;
        var achados = new List<AudioClip>();
        AudioClip exato = Resources.Load<AudioClip>("Audio/" + nome);
        if (exato != null) achados.Add(exato);
        for (int i = 1; i <= 12; i++)
        {
            AudioClip c = Resources.Load<AudioClip>("Audio/" + nome + i);
            if (c != null) achados.Add(c);
        }
        if (achados.Count == 0) Debug.LogWarning("Som não encontrado: Assets/Resources/Audio/" + nome);
        lista = achados.ToArray();
        variacoes[nome] = lista;
        return lista;
    }

    // Sorteia uma variação, sem repetir a última que tocou
    public AudioClip Sortear(string nome)
    {
        if (string.IsNullOrEmpty(nome)) return null;
        AudioClip[] lista = Variacoes(nome);
        if (lista.Length == 0) return null;
        if (lista.Length == 1) return lista[0];
        int anterior = ultimaVariacao.TryGetValue(nome, out int u) ? u : -1;
        int escolha = Random.Range(0, lista.Length - 1);
        if (escolha >= anterior && anterior >= 0) escolha++;
        ultimaVariacao[nome] = escolha;
        return lista[escolha];
    }

    // ---------- Trilha de cada cena ----------

    void AoCarregarCena(Scene cena, LoadSceneMode modo)
    {
        DefinirTensao(false, true);
        Coracao(0f);
        switch (cena.name)
        {
            case GameManager.CenaMenu: TocarMusica("mus_menu"); TocarAmbiente(null); break;
            case GameManager.CenaJogo: TocarMusica(null); TocarAmbiente("amb_vento"); break;
            case GameManager.CenaFinal: TocarMusica("mus_final"); TocarAmbiente(null); break;
        }
    }

    // nome vazio ou null = silêncio
    public void TocarMusica(string nome, float fade = 1.5f) => Trocar(musica, nome, volumeMusica, fade, ref fadeMusica);
    public void TocarAmbiente(string nome, float fade = 2f) => Trocar(ambiente, nome, volumeAmbiente * fatorAmbiente, fade, ref fadeAmbiente);

    // Dentro de casa o vento lá fora fica abafado
    float fatorAmbiente = 1f;
    public void AbafarAmbiente(bool dentro)
    {
        fatorAmbiente = dentro ? 0.3f : 1f;
        if (ambiente.clip == null) return;
        if (fadeAmbiente != null) StopCoroutine(fadeAmbiente);
        fadeAmbiente = StartCoroutine(Fade(ambiente, volumeAmbiente * fatorAmbiente, 0.6f));
    }

    // Existe pelo menos uma versão deste som em Resources/Audio? (sem aviso no Console)
    public bool Existe(string nome)
    {
        if (string.IsNullOrEmpty(nome)) return false;
        if (variacoes.TryGetValue(nome, out AudioClip[] lista)) return lista.Length > 0;
        return Resources.Load<AudioClip>("Audio/" + nome) != null || Resources.Load<AudioClip>("Audio/" + nome + "1") != null;
    }

    // Chamado pelo Eco a cada quadro: true enquanto ele está caçando a personagem.
    // A música de tensão entra rápido e só sai depois de alguns segundos de calma.
    public void DefinirTensao(bool ativa, bool imediato = false)
    {
        if (ativa) tempoSemTensao = 0f;
        else if (!imediato)
        {
            tempoSemTensao += Time.unscaledDeltaTime;
            if (tempoSemTensao < 4f) return;
        }
        if (ativa == emTensao && !imediato) return;

        emTensao = ativa;
        Trocar(tensao, ativa ? "mus_tensao" : null, volumeMusica, ativa ? 2f : 3f, ref fadeTensao);
    }

    // Batimento cardíaco: 0 = criatura longe (silêncio), 1 = colada na personagem
    public void Coracao(float intensidade)
    {
        if (intensidade <= 0.01f)
        {
            if (coracao.isPlaying) coracao.Stop();
            return;
        }
        if (!coracao.isPlaying)
        {
            coracao.clip = Clip("coracao");
            if (coracao.clip == null) return;
            coracao.Play();
        }
        coracao.volume = intensidade * volumeEfeitos;
        coracao.pitch = Mathf.Lerp(0.9f, 1.8f, intensidade); // mais perto, mais rápido
    }

    // Efeito curto (um "tiro"). variacaoTom deixa sons repetidos, como passos, menos robóticos.
    public void Som(string nome, float volume = 1f, float variacaoTom = 0f)
    {
        AudioClip clip = Sortear(nome);
        if (clip == null) return;

        AudioSource livre = efeitos.Find(f => !f.isPlaying);
        if (livre == null) livre = efeitos[0];
        livre.pitch = 1f + Random.Range(-variacaoTom, variacaoTom);
        livre.PlayOneShot(clip, volume * volumeEfeitos);
    }

    // Efeito que vem de um lugar do mapa (galho, coruja, passos do Eco).
    // alcance: distância (metros) em que o som some.
    public void SomEm(string nome, Vector2 posicao, float volume = 1f, float alcance = 15f, float variacaoTom = 0.05f)
    {
        AudioClip clip = Sortear(nome);
        if (clip == null) return;

        AudioSource livre = efeitosNoMapa.Find(f => !f.isPlaying);
        if (livre == null) livre = efeitosNoMapa[0];
        livre.transform.position = posicao;
        livre.maxDistance = alcance;
        livre.clip = clip;
        livre.pitch = 1f + Random.Range(-variacaoTom, variacaoTom);
        livre.volume = Mathf.Clamp01(volume * volumeEfeitos);
        livre.Play();
    }

    // ---------- Troca com fade ----------

    void Trocar(AudioSource fonte, string nome, float volume, float fade, ref Coroutine atual)
    {
        AudioClip clip = Clip(nome);
        if (clip != null && fonte.clip == clip && fonte.isPlaying) return; // já está tocando
        if (atual != null) StopCoroutine(atual);
        atual = StartCoroutine(TrocarClip(fonte, clip, volume, fade));
    }

    IEnumerator TrocarClip(AudioSource fonte, AudioClip clip, float volume, float fade)
    {
        if (fonte.isPlaying) yield return Fade(fonte, 0f, fade * 0.5f);
        fonte.Stop();
        fonte.clip = clip;
        if (clip == null) yield break;

        fonte.volume = 0f;
        fonte.Play();
        yield return Fade(fonte, volume, fade);
    }

    IEnumerator Fade(AudioSource fonte, float para, float duracao)
    {
        float de = fonte.volume;
        for (float tempo = 0f; tempo < duracao; tempo += Time.unscaledDeltaTime)
        {
            fonte.volume = Mathf.Lerp(de, para, tempo / duracao);
            yield return null;
        }
        fonte.volume = para;
    }
}
