using System.Collections.Generic;

// Guarda tudo o que o jogador decidiu até agora: é a "memória" do efeito mariposa.
// Não é um componente (MonoBehaviour). O GameManager guarda uma instância dela
// e ela sobrevive à troca de cenas junto com ele.
[System.Serializable]
public class GameState
{
    // Marcações das escolhas feitas. Ex.: "respondeu_voz", "foto_do_eco".
    public List<string> flags = new List<string>();

    // Ids dos personagens que morreram. Ex.: "caio".
    public List<string> mortos = new List<string>();

    // Ids dos personagens feridos (choque no painel, ataque...). Ferido anda mais devagar.
    public List<string> feridos = new List<string>();

    public bool TemFlag(string flag)
    {
        return !string.IsNullOrEmpty(flag) && flags.Contains(flag);
    }

    public void AtivarFlag(string flag)
    {
        if (!string.IsNullOrEmpty(flag) && !flags.Contains(flag))
            flags.Add(flag);
    }

    public bool EstaVivo(CharacterData personagem)
    {
        return personagem != null && !mortos.Contains(personagem.id);
    }

    public void Matar(CharacterData personagem)
    {
        if (personagem == null || mortos.Contains(personagem.id)) return;
        mortos.Add(personagem.id);

        // Também cria a flag "morto_<id>", para a história poder testar,
        // por exemplo, "morto_caio" em um nó mais adiante.
        AtivarFlag("morto_" + personagem.id);
    }

    public bool EstaFerido(string id) => !string.IsNullOrEmpty(id) && feridos.Contains(id);

    // Também cria a flag "ferido_<id>" (fica mesmo depois de curar: a história lembra)
    public void Ferir(string id)
    {
        if (string.IsNullOrEmpty(id) || feridos.Contains(id)) return;
        feridos.Add(id);
        AtivarFlag("ferido_" + id);
    }

    public void Curar(string id)
    {
        if (!string.IsNullOrEmpty(id)) feridos.Remove(id);
    }
}
