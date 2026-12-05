using System.Collections.Generic;
using UnityEngine;

// Um "pedaço" da história: uma fala, com ou sem escolhas.
// A história inteira é uma rede desses nós ligados entre si (o fluxograma do jogo).
// Os diálogos aparecem por cima do mapa e pausam o jogo enquanto estão abertos.
// Para criar um novo: botão direito na pasta > Create > Eco da Noite > Nó de diálogo.
//
// Palavras que mudam conforme quem está jogando (no texto, no aviso e nas escolhas):
//   {nome}   -> o nome de quem o jogador controla (Lena, Bia, Rafa)
//   {guria}  -> como os mais velhos chamam essa pessoa ("guria" ou "guri", campo Tratamento da ficha)
[CreateAssetMenu(fileName = "No", menuName = "Eco da Noite/Nó de diálogo")]
public class DialogueNode : ScriptableObject
{
    [Header("Fala")]
    [Tooltip("Quem fala. Deixe vazio para o narrador.")]
    public CharacterData falante;
    [Tooltip("Marque quando a fala é de quem o jogador estiver controlando (Lena, Bia ou Rafa). " +
             "Ex.: \"E o código do cadeado?\" na conversa com o Seu Valdir. O campo Falante passa a ser ignorado.")]
    public bool falaQuemJoga;
    public Expressao expressao = Expressao.Neutro;
    [TextArea(3, 8)] public string texto;
    [Tooltip("Ilustração em tela cheia (opcional). Vazio = mostra o mapa do jogo atrás do diálogo.")]
    public Sprite fundo;

    [Header("Desvios: testados ANTES de mostrar este nó")]
    [Tooltip("Se todas as condições de um desvio valerem, o jogo vai direto para o destino dele e este nó não aparece. " +
             "Vale o primeiro desvio da lista. Destino vazio = fecha o diálogo. Ex.: o final sem o Rafa, se ele morreu.")]
    public List<Desvio> desvios = new List<Desvio>();

    [Header("Cena no mapa ANTES desta fala")]
    [Tooltip("O diálogo some, a cena acontece no mapa e só depois esta fala aparece. " +
             "Ex.: eco_ataca:rafa (o Eco sai da escuridão e leva o Rafa)")]
    public string cenaAntes;

    [Header("Ao entrar neste nó")]
    [Tooltip("Flag ativada assim que este nó aparece")]
    public string ativarFlag;
    [Tooltip("Personagem que morre neste nó")]
    public CharacterData matarPersonagem;
    [Tooltip("Mensagem do efeito mariposa (aparece no canto da tela)")]
    public string avisoMariposa;
    [Tooltip("Eventos para o mapa, separados por ;  Ex.: apagao; luzes_voltam; eco_patrulha; eco_cacando; barulho_gerador; objetivo:Texto; som:susto; musica:mus_tensao")]
    public string evento;
    [Tooltip("Consequências ao aparecer: dar/tirar item, ferir, curar, flag, objetivo...")]
    public List<Consequencia> consequencias = new List<Consequencia>();

    [Header("Para onde ir depois (quando não há escolhas). Vazio = fecha o diálogo e volta ao mapa")]
    public DialogueNode proximo;
    [Tooltip("Se o jogador tiver esta flag, vai para 'Entao Ir Para' em vez de 'Proximo'.")]
    public string seTiverFlag;
    public DialogueNode entaoIrPara;

    [Header("Escolhas (deixe a lista vazia para só avançar)")]
    public List<Choice> escolhas = new List<Choice>();
    [Tooltip("0 = sem pressa. Maior que 0 = segundos que o jogador tem para escolher.")]
    public float tempoLimite = 0f;
    [Tooltip("Para onde ir se o tempo acabar. Vazio = a última escolha da lista.")]
    public DialogueNode seTempoAcabar;

    [Header("Ação rápida (QTE)")]
    public bool temAcaoRapida;
    [Tooltip("Quantas vezes o jogador precisa apertar ESPAÇO (ou clicar)")]
    public int toquesNecessarios = 6;
    [Tooltip("Segundos para conseguir")]
    public float tempoAcaoRapida = 3f;
    public DialogueNode seConseguir;
    public DialogueNode seFalhar;

    [Header("Final")]
    [Tooltip("Marque no último nó: ao avançar, o jogo vai para a tela de final.")]
    public bool ehFinal;

    public bool TemEscolhas => escolhas != null && escolhas.Count > 0;

    // Quem fala agora (resolve o "fala quem joga")
    public CharacterData FalanteAgora =>
        falaQuemJoga && Personagem.Ativo != null && Personagem.Ativo.dados != null ? Personagem.Ativo.dados : falante;

    // O primeiro desvio cujas condições valem (ou null: mostra este nó normalmente)
    public Desvio DesvioQueVale()
    {
        if (desvios == null) return null;
        foreach (Desvio d in desvios)
            if (d != null && Condicao.Todas(d.condicoes)) return d;
        return null;
    }

    // Decide o próximo nó, levando em conta as flags do jogador.
    public DialogueNode ProximoNo(GameState estado)
    {
        bool desviar = !string.IsNullOrEmpty(seTiverFlag) && estado.TemFlag(seTiverFlag) && entaoIrPara != null;
        return desviar ? entaoIrPara : proximo;
    }
}

// Uma opção que aparece como botão.
[System.Serializable]
public class Choice
{
    public string texto;
    public DialogueNode destino;
    [Tooltip("Flag ativada quando o jogador escolhe esta opção")]
    public string flagQueAtiva;
    [Tooltip("A opção só aparece se o jogador tiver esta flag")]
    public string flagNecessaria;
    [Tooltip("A opção só aparece se este personagem estiver vivo")]
    public CharacterData personagemPrecisaEstarVivo;
    [Tooltip("A opção só aparece se todas estas condições valerem (ex.: ter o pé de cabra)")]
    public List<Condicao> condicoes = new List<Condicao>();
    [Tooltip("Mensagem do efeito mariposa depois de escolher")]
    public string avisoMariposa;
    [Tooltip("Consequências de escolher esta opção")]
    public List<Consequencia> consequencias = new List<Consequencia>();
}

// Um desvio: "se estas condições valerem, vá para lá em vez de mostrar este nó".
[System.Serializable]
public class Desvio
{
    [Tooltip("Só para organizar no Inspector (ex.: \"Rafa morreu\")")]
    public string nota;
    public List<Condicao> condicoes = new List<Condicao>();
    [Tooltip("Para onde ir. Vazio = fecha o diálogo")]
    public DialogueNode destino;
}
