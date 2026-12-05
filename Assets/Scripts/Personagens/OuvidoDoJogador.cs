using UnityEngine;

// O "ouvido" do jogo (AudioListener) acompanha o personagem controlado.
// Assim os sons do mapa (galhos, passos do Eco, gerador) soam de onde estão em relação a ele,
// mesmo quando o jogador troca de personagem.
[RequireComponent(typeof(AudioListener))]
public class OuvidoDoJogador : MonoBehaviour
{
    void LateUpdate()
    {
        if (Personagem.Ativo != null) transform.position = Personagem.Ativo.transform.position;
    }
}
