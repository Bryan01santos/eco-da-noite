using UnityEngine;

// Uma consequência que um nó da história (ou uma escolha) causa ao aparecer:
// ativar uma flag, dar ou tirar um item, ferir, curar, mudar o objetivo...
// Aparece como lista no Inspector. Como as condições, os tipos são fixos.
public enum TipoConsequencia
{
    AtivarFlag,   // texto = nome da flag
    DarItem,      // item (para o personagem controlado, ou para "personagem")
    TirarItem,    // item (de quem estiver com ele: controlado ou "personagem")
    Ferir,        // personagem (vazio = o controlado)
    Curar,        // personagem (vazio = o controlado)
    Matar,        // personagem
    Objetivo,     // texto = novo objetivo no canto da tela
    Evento,       // texto = evento do mapa (barulho_gerador, luzes_voltam, som:susto...)
    EntregarItens,// personagem = quem recebe tudo o que o controlado carrega (menos os itens pessoais)
    Controlar,    // personagem = passa a ser o controlado (com um fade curto)
}

[System.Serializable]
public class Consequencia
{
    public TipoConsequencia tipo;
    public string texto;
    public ItemData item;
    public CharacterData personagem;

    public void Aplicar()
    {
        GameState estado = GameManager.Instance.Estado;
        Personagem alvo = personagem != null ? Personagem.De(personagem) : Personagem.Ativo;
        string idAlvo = personagem != null ? personagem.id : (alvo != null ? alvo.Id : null);

        switch (tipo)
        {
            case TipoConsequencia.AtivarFlag:
                estado.AtivarFlag(texto);
                break;

            case TipoConsequencia.DarItem:
                if (alvo != null && alvo.Inventario != null && item != null)
                {
                    alvo.Inventario.Adicionar(item);
                    string som = AudioManager.Instance.Existe("item_pegar") ? "item_pegar" : "pilhas";
                    AudioManager.Instance.Som(som, 0.7f, 0.05f);
                }
                break;

            case TipoConsequencia.TirarItem:
                if (alvo != null && alvo.Inventario != null) alvo.Inventario.Remover(item);
                break;

            case TipoConsequencia.Ferir:
                estado.Ferir(idAlvo);
                break;

            case TipoConsequencia.Curar:
                estado.Curar(idAlvo);
                break;

            case TipoConsequencia.Matar:
                estado.Matar(personagem);
                break;

            case TipoConsequencia.Objetivo:
                if (GameDirector.Instance != null) GameDirector.Instance.Evento("objetivo:" + texto);
                break;

            case TipoConsequencia.Evento:
                if (GameDirector.Instance != null && !string.IsNullOrEmpty(texto))
                    foreach (string e in texto.Split(';'))
                        if (e.Trim().Length > 0) GameDirector.Instance.Evento(e.Trim());
                break;

            case TipoConsequencia.EntregarItens:
            {
                Personagem quemDa = Personagem.Ativo;
                if (alvo == null || quemDa == null || alvo == quemDa || quemDa.Inventario == null || alvo.Inventario == null) break;
                string entregues = quemDa.Inventario.EntregarTudoPara(alvo.Inventario);
                if (entregues.Length > 0 && GameDirector.Instance != null)
                    GameDirector.Instance.Legenda(alvo.Nome + " agora carrega: " + entregues + ".", 3.5f);
                break;
            }

            case TipoConsequencia.Controlar:
                if (alvo == null) break;
                if (TrocaDePersonagem.Instancia != null) TrocaDePersonagem.Instancia.Controlar(alvo, true);
                else Personagem.Controlar(alvo);
                break;
        }
    }

    // Atalhos (usados pelo montador)
    public static Consequencia Flag(string flag) => new Consequencia { tipo = TipoConsequencia.AtivarFlag, texto = flag };
    public static Consequencia Dar(ItemData item) => new Consequencia { tipo = TipoConsequencia.DarItem, item = item };
    public static Consequencia Tirar(ItemData item) => new Consequencia { tipo = TipoConsequencia.TirarItem, item = item };
    public static Consequencia Ferir() => new Consequencia { tipo = TipoConsequencia.Ferir };
    public static Consequencia Curar(CharacterData p) => new Consequencia { tipo = TipoConsequencia.Curar, personagem = p };
    public static Consequencia Entregar(CharacterData p) => new Consequencia { tipo = TipoConsequencia.EntregarItens, personagem = p };
    public static Consequencia Controlar(CharacterData p) => new Consequencia { tipo = TipoConsequencia.Controlar, personagem = p };
    public static Consequencia NovoObjetivo(string texto) => new Consequencia { tipo = TipoConsequencia.Objetivo, texto = texto };
    public static Consequencia Disparar(string evento) => new Consequencia { tipo = TipoConsequencia.Evento, texto = evento };
}
