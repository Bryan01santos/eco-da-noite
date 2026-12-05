using System.Collections.Generic;
using UnityEngine;

// Objeto que reage de um jeito diferente conforme o momento da história.
// Ex.: o Seu Valdir tem uma conversa antes do fusível, outra depois, outra com as peças na mão;
// o gerador pede para examinar, depois avisa o que falta, depois deixa consertar.
//
// Cada etapa tem condições e um nó de diálogo. Ao apertar E, vale a PRIMEIRA etapa da lista
// cujas condições são verdadeiras (por isso as mais específicas vêm primeiro).
// Se nenhuma vale, a dica nem aparece.
public class InteracaoPorEtapa : InteracaoBase
{
    [System.Serializable]
    public class Etapa
    {
        [Tooltip("Só para organizar no Inspector (ex.: \"conversa 2\")")]
        public string nota;
        [Tooltip("Texto da dica nesta etapa. Vazio = usa o texto geral (campo Acao)")]
        public string acao;
        public List<Condicao> condicoes = new List<Condicao>();
        public DialogueNode no;
    }

    public List<Etapa> etapas = new List<Etapa>();

    Etapa Atual
    {
        get
        {
            foreach (Etapa e in etapas)
                if (e != null && e.no != null && Condicao.Todas(e.condicoes)) return e;
            return null;
        }
    }

    protected override bool Disponivel => Atual != null;

    protected override string TextoAcao
    {
        get
        {
            Etapa e = Atual;
            return e != null && !string.IsNullOrEmpty(e.acao) ? e.acao : acao;
        }
    }

    protected override void Usar(Personagem quem)
    {
        Etapa e = Atual;
        if (e != null) DialogueManager.Instance.Iniciar(e.no);
    }
}
