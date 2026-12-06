using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

// Base de tudo que o personagem usa apertando E: objetos para examinar, portas, itens.
// Precisa de um Collider2D marcado como "Is Trigger" (a área em que a dica aparece).
//
// Quando dois objetos estão perto ao mesmo tempo, só o mais próximo mostra a dica e
// responde ao E (assim uma porta e um armário lado a lado não disparam juntos).
//
// Para criar um tipo novo: herde desta classe e escreva Usar() (e, se quiser, Disponivel).
[RequireComponent(typeof(Collider2D))]
public abstract class InteracaoBase : MonoBehaviour
{
    [Tooltip("Texto da dica. Ex.: Examinar, Entrar, Abrir")]
    public string acao = "Examinar";

    // Pode ser usado agora? (ex.: já foi usado, ou falta uma flag)
    protected virtual bool Disponivel => true;

    // Texto da dica na tela (pode mudar conforme a situação, ex.: "Examinar" -> "Consertar")
    protected virtual string TextoAcao => acao;

    // O que acontece ao apertar E
    protected abstract void Usar(Personagem quem);

    readonly HashSet<Personagem> dentro = new HashSet<Personagem>();

    // Escolha do mais próximo, refeita a cada quadro
    static InteracaoBase escolhida;
    static float distanciaEscolhida;
    static int quadroDaEscolha = -1;
    static bool dicaNaTela;

    void OnTriggerEnter2D(Collider2D outro)
    {
        var p = outro.GetComponent<Personagem>();
        if (p != null) dentro.Add(p);
    }

    void OnTriggerExit2D(Collider2D outro)
    {
        var p = outro.GetComponent<Personagem>();
        if (p != null) dentro.Remove(p);
    }

    void OnDisable() => dentro.Clear();

    bool PodeUsarAgora()
    {
        Personagem ativo = Personagem.Ativo;
        if (ativo == null || !dentro.Contains(ativo) || !Disponivel) return false;
        // a conversa de um amigo fica nele mesmo: quem está sendo controlado não "fala consigo mesmo"
        if (transform.IsChildOf(ativo.transform)) return false;
        if (DialogueManager.Instance != null && DialogueManager.Instance.Aberto) return false;
        if (GameManager.Instance != null && GameManager.Instance.EmTransicao) return false;
        return Time.timeScale > 0f;
    }

    void Update()
    {
        if (!PodeUsarAgora()) return;
        if (quadroDaEscolha != Time.frameCount)
        {
            quadroDaEscolha = Time.frameCount;
            escolhida = null;
            distanciaEscolhida = float.MaxValue;
        }
        float d = Vector2.Distance(transform.position, Personagem.Ativo.transform.position);
        if (d < distanciaEscolhida) { escolhida = this; distanciaEscolhida = d; }
    }

    void LateUpdate()
    {
        bool alguemEscolhido = quadroDaEscolha == Time.frameCount && escolhida != null;
        if (!alguemEscolhido)
        {
            if (dicaNaTela) MostrarDica(null);
            return;
        }
        if (escolhida != this) return;

        MostrarDica("E  —  " + TextoAcao);
        var teclado = Keyboard.current;
        if (teclado != null && teclado.eKey.wasPressedThisFrame)
        {
            MostrarDica(null);
            quadroDaEscolha = -1; // ninguém mais responde a este E
            Usar(Personagem.Ativo);
        }
    }

    static void MostrarDica(string texto)
    {
        dicaNaTela = texto != null;
        if (GameDirector.Instance != null) GameDirector.Instance.MostrarDica(texto);
    }
}
