using System.Collections.Generic;
using System.Text;
using UnityEngine;
using UnityEngine.UI;

// Tela final: quem sobreviveu (e quem saiu ferido), um título e frases que dependem do que aconteceu.
//
// O título vem de dois eixos:
//   - o gerador: ligado (flag gerador_ligado) ou a noite inteira no escuro;
//   - quem sobreviveu (todos, alguns, nenhum, ou a Lena morreu).
// Se a Lena morre no meio da noite, a tela mostra um texto curto e uma dica para a próxima tentativa,
// e os outros aparecem como "Sem notícias" (a noite deles não terminou).
// As frases (epílogos) têm condições. Frases do mesmo "grupo" se excluem: aparece só a primeira da lista
// que vale (ex.: o destino do Seu Valdir depende do remédio e do kit, mas só uma frase fala dele).
public class EndingScreen : MonoBehaviour
{
    [System.Serializable]
    public class Epilogo
    {
        [Tooltip("Frases do mesmo grupo se excluem: vale a primeira da lista (ex.: valdir, gerador, foto)")]
        public string grupo;
        [Tooltip("Atalho: só aparece com esta flag (vazio = não testa flag)")]
        public string flag;
        [Tooltip("Condições extras (ex.: o Rafa está vivo)")]
        public List<Condicao> condicoes = new List<Condicao>();
        [TextArea] public string frase;

        public bool Vale(GameState estado) =>
            (string.IsNullOrEmpty(flag) || estado.TemFlag(flag)) && Condicao.Todas(condicoes);
    }

    public CharacterData[] personagens;
    public Text titulo;
    public Text resumo;
    public Transform listaPersonagens;
    [Tooltip("Cartão desativado com os filhos Retrato (Image), Nome (Text) e Status (Text)")]
    public GameObject modeloCartao;
    public Epilogo[] epilogos;
    [Tooltip("Quantas frases de epílogo cabem embaixo do título")]
    public int maximoDeFrases = 5;
    [Tooltip("Título quando a protagonista (o primeiro da lista Personagens) morre e os outros não")]
    public string tituloProtagonistaMorta = "A Lena não viu o amanhecer";
    [Tooltip("Quando a protagonista morre, a noite acaba para o jogador antes do amanhecer: no lugar das frases, " +
             "este texto e uma dica para a próxima tentativa")]
    [TextArea] public string resumoProtagonistaMorta =
        "A noite acabou cedo demais para a Lena. Ninguém sabe se os outros viram o amanhecer.";
    [TextArea] public string dicaProtagonistaMorta =
        "Dica: a criatura não enxerga, ela ouve. Ande devagar perto dela, corra (SHIFT) só para fugir " +
        "e lembre da lanterna (F). Bordas vermelhas na tela = ela está perto.";

    void Start()
    {
        GameState estado = GameManager.Instance.Estado;
        modeloCartao.SetActive(false);
        bool protagonistaMorreu = personagens.Length > 0 && !estado.EstaVivo(personagens[0]);

        int vivos = 0;
        foreach (CharacterData personagem in personagens)
        {
            bool vivo = estado.EstaVivo(personagem);
            if (vivo) vivos++;

            GameObject cartao = Instantiate(modeloCartao, listaPersonagens);
            cartao.SetActive(true);

            var foto = cartao.transform.Find("Retrato").GetComponent<Image>();
            foto.sprite = personagem.retratoNeutro;
            foto.color = vivo ? Color.white : new Color(0.22f, 0.22f, 0.26f); // morto fica escuro

            var nome = cartao.transform.Find("Nome").GetComponent<Text>();
            nome.text = personagem.nome;
            nome.color = vivo ? personagem.cor : new Color(0.45f, 0.45f, 0.5f);

            var status = cartao.transform.Find("Status").GetComponent<Text>();
            // Se a Lena morreu no meio da noite, ninguém sabe o que aconteceu com quem ficou
            status.text = !vivo ? "Morreu"
                        : protagonistaMorreu ? "Sem notícias"
                        : estado.EstaFerido(personagem.id) ? "Sobreviveu, " + Ferido(personagem) : "Sobreviveu";
        }

        bool comLuz = estado.TemFlag("gerador_ligado");
        if (vivos == 0) titulo.text = "A montanha venceu";
        else if (personagens.Length > 0 && !estado.EstaVivo(personagens[0])) titulo.text = tituloProtagonistaMorta;
        else if (!comLuz) titulo.text = "A noite inteira no escuro";
        else if (vivos == personagens.Length) titulo.text = "Todos viram o amanhecer";
        else titulo.text = "Nem todos voltaram";

        if (protagonistaMorreu && vivos > 0)
        {
            resumo.text = resumoProtagonistaMorta + "\n\n" + dicaProtagonistaMorta;
            return;
        }

        var texto = new StringBuilder();
        texto.Append(vivos).Append(" de ").Append(personagens.Length).Append(" sobreviveram à noite.");
        var gruposUsados = new HashSet<string>();
        int frases = 0;
        foreach (Epilogo epilogo in epilogos)
        {
            if (epilogo == null || frases >= maximoDeFrases || !epilogo.Vale(estado)) continue;
            if (!string.IsNullOrEmpty(epilogo.grupo) && !gruposUsados.Add(epilogo.grupo)) continue;
            texto.Append('\n').Append(epilogo.frase);
            frases++;
        }
        resumo.text = texto.ToString();
    }

    // "ferida" ou "ferido", pelo tratamento da ficha (guria / guri)
    static string Ferido(CharacterData p) => p.tratamento == "guri" ? "ferido" : "ferida";

    // Botões
    public void JogarDeNovo()
    {
        AudioManager.Instance.Som("ui_clique");
        GameManager.Instance.NovoJogo();
    }

    public void VoltarAoMenu()
    {
        AudioManager.Instance.Som("ui_clique");
        GameManager.Instance.VoltarAoMenu();
    }
}
