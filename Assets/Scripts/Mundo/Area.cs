using UnityEngine;

// Um lugar do jogo: o exterior, a pousada por dentro, a casa do gerador por dentro...
// Todas as áreas ficam na mesma cena (Game), longe umas das outras. A câmera mostra
// uma por vez e as portas levam o personagem de uma para outra.
//
// A área define, para quem está nela:
//   - até onde a câmera pode ir (limites);
//   - se é dentro de casa (sem neve, vento abafado, o Eco não entra);
//   - a luz ambiente com e sem energia;
//   - o chão padrão para o som dos passos.
public class Area : MonoBehaviour
{
    [Tooltip("Identificador curto. Ex.: exterior, pousada, casa_gerador")]
    public string id;
    public string nome;

    [Header("Limites (canto de baixo/esquerda e de cima/direita, em metros)")]
    public Vector2 limiteMinimo;
    public Vector2 limiteMaximo;

    [Header("Ambiente")]
    public bool dentroDeCasa;
    [Tooltip("Som dos passos: neve, madeira, cimento, ceramica... (lá fora quem decide é o mapa)")]
    public string piso = "neve";
    [Tooltip("Luz ambiente (luz global) quando a pousada tem energia")]
    public float luzComEnergia = 0.45f;
    [Tooltip("Luz ambiente no apagão")]
    public float luzSemEnergia = 0.12f;
    [Tooltip("Só lá fora: multiplica a luz da lua (ex.: 0,7 = a mata fechada da trilha é mais escura)")]
    public float fatorLuzLaFora = 1f;

    [Header("A criatura (só nas áreas ao ar livre)")]
    [Tooltip("Por onde o Eco ronda quando está nesta área. Também é por um destes pontos que ele chega " +
             "quando segue alguém que entrou aqui (o mais longe da pessoa)")]
    public Transform[] pontosDoEco;

    public bool Contem(Vector2 ponto)
    {
        return ponto.x >= limiteMinimo.x && ponto.x <= limiteMaximo.x &&
               ponto.y >= limiteMinimo.y && ponto.y <= limiteMaximo.y;
    }

    // Desenha o retângulo da área na janela Scene (só no editor)
    void OnDrawGizmosSelected()
    {
        Gizmos.color = dentroDeCasa ? new Color(0.9f, 0.6f, 0.3f) : new Color(0.5f, 0.7f, 1f);
        Vector2 centro = (limiteMinimo + limiteMaximo) / 2f;
        Gizmos.DrawWireCube(centro, limiteMaximo - limiteMinimo);
    }
}
