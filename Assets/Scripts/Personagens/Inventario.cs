using System.Collections.Generic;
using UnityEngine;

// O que um personagem carrega. Cada amigo tem o seu: o que a Lena pegou está com a Lena.
// Para passar itens a outro personagem: EntregarPara (um item) ou EntregarTudoPara (tudo que não é pessoal).
// No jogo, isso acontece ao chegar perto de um amigo e apertar E ("Entregar os seus itens").
//
// Ao pegar um item pela primeira vez, o jogo ativa a flag "pegou_<id>" (ex.: pegou_fusivel).
// Assim a história sabe que o item já foi encontrado, mesmo que depois ele seja usado ou entregue.
[RequireComponent(typeof(Personagem))]
public class Inventario : MonoBehaviour
{
    [SerializeField] List<ItemData> itens = new List<ItemData>();

    // Avisa o HUD sempre que algum inventário muda
    public static event System.Action<Inventario> AoMudar;

    public IReadOnlyList<ItemData> Itens => itens;
    public Personagem Dono { get; private set; }

    void Awake() => Dono = GetComponent<Personagem>();

    public bool Tem(ItemData item) => item != null && itens.Contains(item);

    public bool Tem(string id)
    {
        foreach (ItemData i in itens) if (i != null && i.id == id) return true;
        return false;
    }

    public void Adicionar(ItemData item)
    {
        if (item == null || itens.Contains(item)) return;
        itens.Add(item);
        if (GameManager.Instance != null) GameManager.Instance.Estado.AtivarFlag("pegou_" + item.id);
        AoMudar?.Invoke(this);
    }

    public bool Remover(ItemData item)
    {
        if (item == null || !itens.Remove(item)) return false;
        AoMudar?.Invoke(this);
        return true;
    }

    public bool EntregarPara(Inventario outro, ItemData item)
    {
        if (outro == null || outro == this || !Remover(item)) return false;
        outro.Adicionar(item);
        return true;
    }

    // Carrega algum item que pode passar a outro personagem? (itens pessoais não contam)
    public bool TemAlgoParaEntregar
    {
        get
        {
            foreach (ItemData i in itens) if (i != null && !i.pessoal) return true;
            return false;
        }
    }

    // Tira do inventário tudo o que não é pessoal e devolve numa lista.
    // Usado quando a criatura leva o dono: o que ele carregava vai para a mochila que cai na neve (MochilaCaida).
    public List<ItemData> TirarItensNaoPessoais()
    {
        var tirados = new List<ItemData>();
        for (int i = 0; i < itens.Count; )
        {
            ItemData item = itens[i];
            if (item == null || item.pessoal) { i++; continue; }
            itens.RemoveAt(i);
            tirados.Add(item);
        }
        if (tirados.Count > 0) AoMudar?.Invoke(this);
        return tirados;
    }

    // Passa tudo o que não é pessoal para "outro". Devolve os nomes entregues ("Fusível, Vela de ignição").
    public string EntregarTudoPara(Inventario outro)
    {
        if (outro == null || outro == this) return "";
        var nomes = new List<string>();
        for (int i = 0; i < itens.Count; )
        {
            ItemData item = itens[i];
            if (item == null || item.pessoal) { i++; continue; }
            itens.RemoveAt(i);
            outro.Adicionar(item);
            nomes.Add(item.nome);
        }
        if (nomes.Count > 0) AoMudar?.Invoke(this);
        return string.Join(", ", nomes);
    }
}
