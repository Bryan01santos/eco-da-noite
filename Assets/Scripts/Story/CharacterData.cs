using UnityEngine;

public enum Expressao { Neutro, Medo, Determinado, Triste }

// Ficha de um personagem. É um ScriptableObject: um arquivo de dados que fica no projeto.
// Para criar um novo: botão direito na pasta > Create > Eco da Noite > Personagem.
[CreateAssetMenu(fileName = "NovoPersonagem", menuName = "Eco da Noite/Personagem")]
public class CharacterData : ScriptableObject
{
    [Tooltip("Identificador curto, sem espaço nem acento. Ex.: lena. Também é o começo do nome dos arquivos de retrato (lena_neutro.png).")]
    public string id;

    public string nome;

    [Tooltip("Cor-assinatura. Aparece no nome durante o diálogo e na tela final.")]
    public Color cor = Color.white;

    [Tooltip("Como os mais velhos chamam este personagem (\"guria\", \"guri\"). Nos textos da história, {guria} vira esta palavra.")]
    public string tratamento = "guria";

    [Header("Retratos (do peito para cima, 1024x1024, fundo transparente)")]
    public Sprite retratoNeutro;
    public Sprite retratoMedo;
    public Sprite retratoDeterminado;
    public Sprite retratoTriste;

    // Devolve o retrato da expressão pedida.
    // Se essa expressão ainda não tiver imagem, usa o retrato neutro.
    public Sprite Retrato(Expressao expressao)
    {
        Sprite escolhido;
        switch (expressao)
        {
            case Expressao.Medo: escolhido = retratoMedo; break;
            case Expressao.Determinado: escolhido = retratoDeterminado; break;
            case Expressao.Triste: escolhido = retratoTriste; break;
            default: escolhido = retratoNeutro; break;
        }
        return escolhido != null ? escolhido : retratoNeutro;
    }
}
