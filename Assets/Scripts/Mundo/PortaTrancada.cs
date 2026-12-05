using UnityEngine;

// Porta entre dois cômodos que começa trancada (ex.: o depósito da pousada).
// Fechada, ela bloqueia a passagem. Com a flag exigida, apertar E abre a porta de vez.
//   bloqueio: o Collider2D sólido que impede a passagem
//   fechada:  o desenho da porta fechada (some quando abre)
public class PortaTrancada : InteracaoBase
{
    [Tooltip("Flag que destranca. Vazio = não precisa de flag")]
    public string exigeFlag;
    [Tooltip("Item que destranca (ex.: a chave do depósito), com o personagem controlado. Vazio = não precisa de item")]
    public ItemData exigeItem;
    public string mensagemTrancada = "Está trancada.";
    [Tooltip("Flag ativada quando a porta é aberta (ex.: deposito_aberto). A história usa para saber que a chave não faz mais falta")]
    public string flagAoAbrir;
    public Collider2D bloqueio;
    public GameObject fechada;

    bool aberta;

    protected override bool Disponivel => !aberta;

    protected override void Usar(Personagem quem)
    {
        bool semFlag = !string.IsNullOrEmpty(exigeFlag) && !GameManager.Instance.Estado.TemFlag(exigeFlag);
        bool semItem = exigeItem != null && (quem.Inventario == null || !quem.Inventario.Tem(exigeItem));
        if (semFlag || semItem)
        {
            if (AudioManager.Instance.Existe("porta_trancada")) AudioManager.Instance.Som("porta_trancada", 0.7f, 0.05f);
            DialogueManager.Instance.MostrarAviso(mensagemTrancada, false);
            return;
        }
        Abrir();
        if (exigeItem != null) GameDirector.Instance?.Legenda("Você destrancou a porta com: " + exigeItem.nome + ".", 3f);
    }

    public void Abrir()
    {
        aberta = true;
        if (!string.IsNullOrEmpty(flagAoAbrir) && GameManager.Instance != null) GameManager.Instance.Estado.AtivarFlag(flagAoAbrir);
        if (bloqueio != null) bloqueio.enabled = false;
        if (fechada != null) fechada.SetActive(false);
        if (AudioManager.Instance.Existe("porta_abrir")) AudioManager.Instance.Som("porta_abrir", 0.7f, 0.05f);
    }
}
