using UnityEngine;

// Um dos amigos no mapa (Lena, Caio, Rafa, Bia). Fica no personagem o tempo todo,
// sendo controlado ou não, e diz quem ele é.
//
// Só um personagem por vez é o ATIVO: é ele que o jogador controla, que a câmera segue
// e que o Eco caça. Os outros ficam parados onde a história (ou o jogador) os deixou.
// Quem troca com TAB é o TrocaDePersonagem.
//   Personagem.Ativo           -> quem está sendo controlado agora
//   Personagem.Controlar(p)    -> passa o controle para "p"
//   Personagem.AoTrocar        -> avisa quem precisa saber (câmera, HUD, áreas)
public class Personagem : MonoBehaviour
{
    [Tooltip("Ficha do personagem (nome, cor, retratos)")]
    public CharacterData dados;

    public static Personagem Ativo { get; private set; }
    public static event System.Action<Personagem> AoTrocar;

    // Todos os amigos que estão na cena (controlados ou não)
    static readonly System.Collections.Generic.List<Personagem> todos = new System.Collections.Generic.List<Personagem>();
    public static System.Collections.Generic.IReadOnlyList<Personagem> Todos => todos;

    // O personagem da cena que tem esta ficha (ou null)
    public static Personagem De(CharacterData ficha)
    {
        if (ficha == null) return null;
        foreach (Personagem p in todos) if (p.dados == ficha) return p;
        return null;
    }

    public string Id => dados != null ? dados.id : name.ToLowerInvariant();
    public string Nome => dados != null ? dados.nome : name;

    // Peças do personagem (cada uma é opcional: a Bia não tem lanterna, só a Lena tem; a câmera é do Rafa)
    public ControlePersonagem Controle { get; private set; }
    public HabilidadeLanterna Lanterna { get; private set; }
    public HabilidadeCamera CameraFoto { get; private set; }
    public Inventario Inventario { get; private set; }

    public bool EhAtivo => Ativo == this;

    void Awake()
    {
        Controle = GetComponent<ControlePersonagem>();
        Lanterna = GetComponent<HabilidadeLanterna>();
        CameraFoto = GetComponent<HabilidadeCamera>();
        Inventario = GetComponent<Inventario>();
    }

    void OnEnable() { if (!todos.Contains(this)) todos.Add(this); }
    void OnDisable() => todos.Remove(this);

    void OnDestroy()
    {
        if (Ativo == this) Ativo = null;
    }

    public static void Controlar(Personagem novo)
    {
        if (novo == null || Ativo == novo) return;
        Ativo = novo;
        AoTrocar?.Invoke(novo);
    }
}
