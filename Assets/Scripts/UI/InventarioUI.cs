using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Mostra no canto da tela o que o personagem CONTROLADO está carregando (ícone + nome).
// Atualiza sozinho quando alguém pega, usa ou entrega um item, e quando o jogador troca de personagem.
// O montador cria o rótulo "ITENS" e uma linha modelo (escondida) que é copiada para cada item.
// Some enquanto um diálogo está aberto.
public class InventarioUI : MonoBehaviour
{
    public GameObject rotulo;
    [Tooltip("Linha modelo: um Image (ícone) e um Text (nome) como filhos")]
    public RectTransform modeloLinha;
    public float alturaLinha = 46f;

    readonly List<GameObject> linhas = new List<GameObject>();
    CanvasGroup grupo;

    void Awake()
    {
        grupo = GetComponent<CanvasGroup>();
        if (grupo == null) grupo = gameObject.AddComponent<CanvasGroup>();
        grupo.blocksRaycasts = false;
        grupo.interactable = false;
    }

    // Com um diálogo aberto, a lista de itens some (o retrato de quem fala aparece no mesmo canto)
    void Update()
    {
        bool dialogo = DialogueManager.Instance != null && DialogueManager.Instance.Aberto;
        grupo.alpha = Mathf.MoveTowards(grupo.alpha, dialogo ? 0f : 1f, Time.unscaledDeltaTime * 6f);
    }

    void OnEnable()
    {
        Inventario.AoMudar += AoMudarInventario;
        Personagem.AoTrocar += AoTrocar;
        Atualizar();
    }

    void OnDisable()
    {
        Inventario.AoMudar -= AoMudarInventario;
        Personagem.AoTrocar -= AoTrocar;
    }

    void Start() => Atualizar();

    void AoMudarInventario(Inventario inv)
    {
        if (Personagem.Ativo != null && inv.Dono == Personagem.Ativo) Atualizar();
    }

    void AoTrocar(Personagem novo) => Atualizar();

    public void Atualizar()
    {
        foreach (GameObject linha in linhas) Destroy(linha);
        linhas.Clear();
        if (modeloLinha != null) modeloLinha.gameObject.SetActive(false);

        Inventario inv = Personagem.Ativo != null ? Personagem.Ativo.Inventario : null;
        int total = inv != null ? inv.Itens.Count : 0;
        if (rotulo != null) rotulo.SetActive(total > 0);
        if (modeloLinha == null) return;

        for (int i = 0; i < total; i++)
        {
            ItemData item = inv.Itens[i];
            RectTransform linha = Instantiate(modeloLinha, modeloLinha.parent);
            linha.gameObject.SetActive(true);
            linha.name = "Item_" + item.id;
            linha.anchoredPosition = modeloLinha.anchoredPosition + new Vector2(0f, -alturaLinha * i);

            Image icone = linha.GetComponentInChildren<Image>(true);
            if (icone != null)
            {
                icone.sprite = item.icone;
                icone.enabled = item.icone != null;
            }
            Text nome = linha.GetComponentInChildren<Text>(true);
            if (nome != null) nome.text = item.nome;
            linhas.Add(linha.gameObject);
        }
    }
}
