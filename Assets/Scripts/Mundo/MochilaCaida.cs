using System.Collections.Generic;
using UnityEngine;

// A mochila que cai na neve quando a criatura leva um amigo (a Bia ou o Rafa).
// Dentro dela fica tudo o que ele carregava, menos os itens pessoais (o kit da Bia, as fotos do Rafa).
// Quem chegar perto e apertar E pega tudo de uma vez. Um brilho fraco (BrilhoDePista, filho do objeto)
// mostra no escuro onde ela caiu.
//
// Antes, as peças do gerador sumiam junto com o amigo e a única saída era esperar o amanhecer no escuro.
// Agora dá para voltar e buscar, correndo o risco de encontrar a criatura, que costuma rondar por ali.
//
// Quem cria: o GameDirector (DeixarMochila) faz uma cópia do modelo desativado que o montador deixa na cena.
public class MochilaCaida : InteracaoBase
{
    readonly List<ItemData> itens = new List<ItemData>();
    string idDono = "";
    string deQuem = "";   // "do Rafa", "da Bia"

    // Só aceita o E enquanto tiver alguma coisa dentro
    protected override bool Disponivel => itens.Count > 0;

    protected override string TextoAcao => string.IsNullOrEmpty(deQuem) ? acao : "Pegar a mochila " + deQuem;

    // Recebe as coisas de quem foi levado (o inventário dele fica vazio, menos os itens pessoais)
    public void Encher(Personagem vitima)
    {
        idDono = vitima.Id;
        string nome = vitima.dados != null ? vitima.dados.nome : vitima.Id;
        bool ela = vitima.dados != null && vitima.dados.tratamento == "guria";
        deQuem = (ela ? "da " : "do ") + nome;
        itens.Clear();
        if (vitima.Inventario != null) itens.AddRange(vitima.Inventario.TirarItensNaoPessoais());
    }

    void Start()
    {
        // A mesma conta de ordem de desenho dos personagens (AnimadorSprite): mais embaixo = mais na frente.
        // O modelo foi criado em outro lugar do mapa, então a ordem é refeita onde a mochila caiu.
        var render = GetComponent<SpriteRenderer>();
        if (render != null) render.sortingOrder = Mathf.RoundToInt(-transform.position.y * 10f);
    }

    protected override void Usar(Personagem quem)
    {
        if (quem == null || quem.Inventario == null || itens.Count == 0) return;

        var nomes = new List<string>();
        foreach (ItemData item in itens)
        {
            quem.Inventario.Adicionar(item);
            nomes.Add(item.nome);
        }
        itens.Clear();

        if (GameManager.Instance != null) GameManager.Instance.Estado.AtivarFlag("pegou_mochila_" + idDono);
        string som = AudioManager.Instance.Existe("item_pegar") ? "item_pegar" : "pilhas";
        AudioManager.Instance.Som(som, 0.7f, 0.05f);
        string quemPegou = quem.dados != null ? quem.dados.nome : quem.Id;
        DialogueManager.Instance.MostrarAviso(quemPegou + " pegou a mochila " + deQuem + ": " + string.Join(", ", nomes) + ".", false);
        Destroy(gameObject);
    }
}
