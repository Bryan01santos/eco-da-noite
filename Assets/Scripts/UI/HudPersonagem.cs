using UnityEngine;
using UnityEngine.UI;

// Canto de cima, à direita: quem o jogador está controlando (nome na cor do personagem),
// se está ferido, e a dica do TAB quando a troca está liberada.
// No lugar da lanterna (à esquerda), mostra o filme da câmera quando o controlado é o Rafa.
public class HudPersonagem : MonoBehaviour
{
    public Text nome;
    [Tooltip("Linha que aparece quando o personagem controlado está ferido")]
    public Text ferido;
    public GameObject dicaTroca;

    [Header("Câmera do Rafa")]
    public GameObject hudCamera;
    public Text textoFotos;

    void Update()
    {
        Personagem p = Personagem.Ativo;
        if (nome != null) nome.gameObject.SetActive(p != null);
        if (p == null)
        {
            if (ferido != null) ferido.gameObject.SetActive(false);
            if (dicaTroca != null) dicaTroca.SetActive(false);
            if (hudCamera != null) hudCamera.SetActive(false);
            return;
        }

        if (nome != null)
        {
            nome.text = p.Nome.ToUpperInvariant();
            nome.color = p.dados != null ? p.dados.cor : Color.white;
        }

        GameState estado = GameManager.Instance != null ? GameManager.Instance.Estado : null;
        if (ferido != null) ferido.gameObject.SetActive(estado != null && estado.EstaFerido(p.Id));

        TrocaDePersonagem troca = TrocaDePersonagem.Instancia;
        if (dicaTroca != null) dicaTroca.SetActive(troca != null && troca.TrocaLivre && troca.QuantosDisponiveis > 1);

        HabilidadeCamera camera = p.CameraFoto;
        if (hudCamera != null) hudCamera.SetActive(camera != null);
        if (camera != null && textoFotos != null)
            textoFotos.text = camera.fotos > 0 ? "Fotos: " + camera.fotos + " de " + camera.fotosMaximas : "Sem filme";
    }
}
