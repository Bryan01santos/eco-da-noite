using UnityEngine;

// Câmera que segue o personagem controlado suavemente, sem mostrar além das bordas da área.
// Os limites mudam quando o personagem passa por uma porta (Areas.cs cuida disso).
// Se a área for menor que a tela (um cômodo pequeno), a câmera fica centralizada nela.
[RequireComponent(typeof(Camera))]
public class CameraSegue : MonoBehaviour
{
    [Tooltip("Vazio = segue sempre o personagem controlado (Personagem.Ativo)")]
    public Transform alvo;
    public float suavidade = 6f;
    [Tooltip("Canto de baixo/esquerda da área")]
    public Vector2 limiteMinimo = Vector2.zero;
    [Tooltip("Canto de cima/direita da área")]
    public Vector2 limiteMaximo = new Vector2(40f, 30f);

    Camera cam;

    void Awake()
    {
        cam = GetComponent<Camera>();
    }

    Transform Alvo => alvo != null ? alvo : (Personagem.Ativo != null ? Personagem.Ativo.transform : null);

    void LateUpdate()
    {
        Transform quem = Alvo;
        if (quem == null) return;
        Vector3 desejada = Vector3.Lerp(transform.position, quem.position, 1f - Mathf.Exp(-suavidade * Time.unscaledDeltaTime));
        transform.position = Limitar(desejada);
    }

    // Pula direto para o personagem (depois de atravessar uma porta)
    public void Encaixar()
    {
        Transform quem = Alvo;
        if (quem != null) transform.position = Limitar(quem.position);
    }

    Vector3 Limitar(Vector3 p)
    {
        // Metade do tamanho da tela em unidades do mundo
        float meiaAltura = cam.orthographicSize;
        float meiaLargura = meiaAltura * cam.aspect;
        p.x = Prender(p.x, limiteMinimo.x, limiteMaximo.x, meiaLargura);
        p.y = Prender(p.y, limiteMinimo.y, limiteMaximo.y, meiaAltura);
        p.z = -10f;
        return p;
    }

    static float Prender(float valor, float minimo, float maximo, float meia)
    {
        if (maximo - minimo <= meia * 2f) return (minimo + maximo) / 2f; // área menor que a tela: centraliza
        return Mathf.Clamp(valor, minimo + meia, maximo - meia);
    }
}
