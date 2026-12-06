using UnityEngine;

// Mostra objetos só depois que uma flag existe (e, se quiser, esconde de novo com outra flag).
// Ex.: a tira do cachecol do Caio aparece na bifurcação quando ele marca o caminho ("marca_trilha_1").
// Fica num objeto que está sempre ativo; os "objetos" são os que aparecem e somem.
public class MostrarComFlag : MonoBehaviour
{
    [Tooltip("Os objetos aparecem com esta flag")]
    public string flag;
    [Tooltip("E somem de novo com esta (vazio = nunca somem)")]
    public string someComFlag;
    public GameObject[] objetos;

    void Start() => Atualizar();
    void Update() => Atualizar();

    void Atualizar()
    {
        GameState estado = GameManager.Instance != null ? GameManager.Instance.Estado : null;
        bool visivel = estado != null && (string.IsNullOrEmpty(flag) || estado.TemFlag(flag)) &&
                       (string.IsNullOrEmpty(someComFlag) || !estado.TemFlag(someComFlag));
        if (objetos == null) return;
        foreach (GameObject o in objetos)
            if (o != null && o.activeSelf != visivel) o.SetActive(visivel);
    }
}
