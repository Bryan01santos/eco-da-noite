using System.Collections.Generic;
using UnityEngine;

// Uma condição que a história testa: "tem a flag X", "a personagem tem o fusível", "o Rafa está vivo"...
// Aparece como lista no Inspector (nas escolhas e nas interações por etapa). Todas precisam valer.
// Os tipos são fixos de propósito: nada de texto livre que quebra com um erro de digitação.
public enum TipoCondicao
{
    TemFlag,            // flag
    TemItem,            // item (com o personagem controlado, ou com "personagem" se preenchido)
    GrupoTemItem,       // item com qualquer um dos amigos
    PersonagemVivo,     // personagem
    PersonagemFerido,   // personagem (vazio = o controlado)
    PersonagemAtivo,    // personagem é quem o jogador está controlando
    TemAlgoParaEntregar,// o personagem controlado carrega algum item que pode passar a outro (não pessoal)
}

[System.Serializable]
public class Condicao
{
    public TipoCondicao tipo;
    [Tooltip("Inverte a condição: \"NÃO tem a flag\", \"NÃO tem o item\"...")]
    public bool nao;
    public string flag;
    public ItemData item;
    public CharacterData personagem;

    public bool Vale()
    {
        bool resultado = Avaliar();
        return nao ? !resultado : resultado;
    }

    bool Avaliar()
    {
        GameState estado = GameManager.Instance != null ? GameManager.Instance.Estado : null;
        switch (tipo)
        {
            case TipoCondicao.TemFlag:
                return estado != null && estado.TemFlag(flag);

            case TipoCondicao.TemItem:
            {
                Personagem p = personagem != null ? Personagem.De(personagem) : Personagem.Ativo;
                return p != null && p.Inventario != null && p.Inventario.Tem(item);
            }

            case TipoCondicao.GrupoTemItem:
                foreach (Personagem p in Personagem.Todos)
                    if (p.Inventario != null && p.Inventario.Tem(item)) return true;
                return false;

            case TipoCondicao.PersonagemVivo:
                return estado != null && estado.EstaVivo(personagem);

            case TipoCondicao.PersonagemFerido:
            {
                string id = personagem != null ? personagem.id : (Personagem.Ativo != null ? Personagem.Ativo.Id : null);
                return estado != null && estado.EstaFerido(id);
            }

            case TipoCondicao.PersonagemAtivo:
                return Personagem.Ativo != null && Personagem.Ativo.dados == personagem;

            case TipoCondicao.TemAlgoParaEntregar:
                return Personagem.Ativo != null && Personagem.Ativo.Inventario != null && Personagem.Ativo.Inventario.TemAlgoParaEntregar;
        }
        return false;
    }

    // Todas as condições da lista valem? (lista vazia = sim)
    public static bool Todas(List<Condicao> lista)
    {
        if (lista == null) return true;
        foreach (Condicao c in lista)
            if (c != null && !c.Vale()) return false;
        return true;
    }

    // Atalhos (usados pelo montador)
    public static Condicao Flag(string flag) => new Condicao { tipo = TipoCondicao.TemFlag, flag = flag };
    public static Condicao SemFlag(string flag) => new Condicao { tipo = TipoCondicao.TemFlag, flag = flag, nao = true };
    public static Condicao Item(ItemData item) => new Condicao { tipo = TipoCondicao.TemItem, item = item };
    public static Condicao SemItem(ItemData item) => new Condicao { tipo = TipoCondicao.TemItem, item = item, nao = true };
    public static Condicao Ativo(CharacterData p) => new Condicao { tipo = TipoCondicao.PersonagemAtivo, personagem = p };
    public static Condicao NaoAtivo(CharacterData p) => new Condicao { tipo = TipoCondicao.PersonagemAtivo, personagem = p, nao = true };
    public static Condicao Ferido(CharacterData p) => new Condicao { tipo = TipoCondicao.PersonagemFerido, personagem = p };
    public static Condicao Morto(CharacterData p) => new Condicao { tipo = TipoCondicao.PersonagemVivo, personagem = p, nao = true };
    public static Condicao Vivo(CharacterData p) => new Condicao { tipo = TipoCondicao.PersonagemVivo, personagem = p };
    public static Condicao GrupoTem(ItemData item) => new Condicao { tipo = TipoCondicao.GrupoTemItem, item = item };
    public static Condicao AlgoParaEntregar() => new Condicao { tipo = TipoCondicao.TemAlgoParaEntregar };
}
