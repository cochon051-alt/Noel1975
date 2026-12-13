/// <summary>
/// Tout objet que le joueur peut utiliser avec la touche E (portes, trappe, tonneaux, cachettes, échelle...).
/// </summary>
public interface IInteractable
{
    void Interagir();
}

/// <summary>
/// Optionnel : un objet utilisable qui veut un autre texte que « E - utiliser » sous le curseur (par exemple « E - parler »).
/// Le texte est le texte FRANÇAIS (traduit par Langue.T).
/// </summary>
public interface IEtiquette
{
    string Etiquette { get; }
}
