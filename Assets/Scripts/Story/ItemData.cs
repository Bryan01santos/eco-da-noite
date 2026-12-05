using UnityEngine;

// Um item que um personagem pode carregar (fusível, vela de ignição, chave do depósito...).
// É um arquivo de dados, como os personagens e os nós da história.
// Para criar um novo: botão direito na pasta > Create > Eco da Noite > Item.
[CreateAssetMenu(fileName = "NovoItem", menuName = "Eco da Noite/Item")]
public class ItemData : ScriptableObject
{
    [Tooltip("Identificador curto, sem espaço nem acento. Ex.: fusivel. Vira a flag pegou_<id> quando alguém pega o item.")]
    public string id;
    public string nome;
    [TextArea(2, 4)] public string descricao;
    [Tooltip("Ícone do inventário (quadrado, fundo transparente). Arquivo em Assets/Art/Itens/<id>.png")]
    public Sprite icone;
    [Tooltip("Item pessoal: fica sempre com o dono e não é passado a outro personagem (ex.: o kit da Bia, as fotos do Rafa)")]
    public bool pessoal;
}
