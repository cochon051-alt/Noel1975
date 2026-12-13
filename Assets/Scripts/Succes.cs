using UnityEngine;

/// <summary>
/// Les succès (« achievements ») du jeu. Débloqués une fois pour toutes (mémorisés dans PlayerPrefs, clé « succes_<id> »).
/// Pour en ajouter un :
///   1. une ligne D(...) dans la liste ci-dessous (identifiant, titre et description en français / anglais / russe) ;
///   2. un appel Succes.Debloquer("identifiant") à l'endroit du jeu où il doit se débloquer.
/// Un petit encadré « Succès débloqué » apparaît en haut de l'écran, et la liste est dans le menu pause (P ou Échap) > Succès.
/// </summary>
public static class Succes
{
    public class Def
    {
        public string id;
        public string[] titre;    // français, anglais, russe
        public string[] desc;
    }

    static Def D(string id, string tf, string te, string tr, string df, string de, string dr)
    {
        return new Def { id = id, titre = new[] { tf, te, tr }, desc = new[] { df, de, dr } };
    }

    public static readonly Def[] Liste =
    {
        D("miroir", "Derrière le miroir", "Behind the Mirror", "За зеркалом",
          "Tu as dévissé le miroir de la salle de bain.", "You unscrewed the bathroom mirror.", "Ты отвинтил зеркало в ванной."),
        D("outils", "La salle des outils", "The Tool Room", "Инструментальная",
          "Tu as ouvert la porte de la salle des outils.", "You opened the tool room door.", "Ты открыл дверь инструментальной."),
        D("courant", "Le courant est revenu", "Power's Back", "Свет вернулся",
          "Tu as rétabli l'électricité avec la radio.", "You restored the power with the radio.", "Ты вернул электричество с помощью радио."),
        D("stepan", "Allô, Stepan ?", "Hello, Stepan?", "Алло, Степан?",
          "Tu as appelé l'ami de Piotrov.", "You called Piotrov's friend.", "Ты позвонил другу Пётрова."),
        D("album", "Le dernier cliché", "The Last Snapshot", "Последний снимок",
          "Tu as feuilleté l'album de Piotrov jusqu'à la dernière page.", "You went through Piotrov's album to the last page.", "Ты долистал альбом Пётрова до последней страницы."),
        D("atelier", "La pièce d'en face", "The Room Across", "Комната напротив",
          "Tu as ouvert l'atelier de taxidermie.", "You opened the taxidermy workshop.", "Ты открыл мастерскую таксидермиста."),
        D("cle_cassee", "Clé cassée", "Broken Key", "Сломанный ключ",
          "Une clé s'est cassée dans une serrure.", "A key snapped in a lock.", "Ключ сломался в замке."),
        D("entree", "Porte de sortie", "Way Out", "Выход",
          "Tu as ouvert la porte d'entrée avec sa clé.", "You opened the front door with its key.", "Ты открыл входную дверь ключом.")
    };

    // Les fins du jeu (onglet « Fins » du menu des succès)
    public static readonly Def[] Fins =
    {
        D("fin_police", "Justice pour Anatoli", "Justice for Anatoli", "Правосудие для Анатолия",
          "Tu as appelé la milice : Piotrov est arrêté.", "You called the police: Piotrov is arrested.", "Ты вызвал милицию: Пётров арестован."),
        D("fin_foret", "Perdu dans la forêt", "Lost in the Forest", "Пропавший в лесу",
          "Tu t'es aventuré hors du jardin.", "You wandered beyond the garden.", "Ты вышел за пределы сада."),
        D("fin_poison", "Le dernier repas", "The Last Meal", "Последний ужин",
          "Tu as empoisonné la soupe de Piotrov.", "You poisoned Piotrov's soup.", "Ты отравил суп Пётрова.")
    };

    public static bool EstUneFin(Def d) { return System.Array.IndexOf(Fins, d) >= 0; }
    public static int FinsDebloquees
    {
        get { int n = 0; foreach (var d in Fins) if (EstDebloque(d.id)) n++; return n; }
    }

    const string PREFIXE = "succes_";

    static int Indice()
    {
        var l = Langue.Courante;
        return l == LangueId.Francais ? 0 : l == LangueId.Anglais ? 1 : 2;
    }

    public static string Titre(Def d) { return d.titre[Indice()]; }
    public static string Description(Def d) { return d.desc[Indice()]; }

    public static bool EstDebloque(string id)
    {
        return PlayerPrefs.GetInt(PREFIXE + id, 0) == 1;
    }

    public static int Debloques
    {
        get
        {
            int n = 0;
            foreach (var d in Liste) if (EstDebloque(d.id)) n++;
            return n;
        }
    }

    public static void Debloquer(string id)
    {
        if (EstDebloque(id)) return;
        Def trouve = null;
        foreach (var d in Liste) if (d.id == id) { trouve = d; break; }
        foreach (var d in Fins) if (d.id == id) { trouve = d; break; }
        if (trouve == null) return;
        PlayerPrefs.SetInt(PREFIXE + id, 1);
        PlayerPrefs.Save();
        MenuOptions.Annoncer(trouve);
    }

    // Pour les tests : tout reverrouiller (appelable depuis le menu pause en gardant Maj enfoncé, ou depuis du code)
    public static void Reinitialiser()
    {
        foreach (var d in Liste) PlayerPrefs.DeleteKey(PREFIXE + d.id);
        foreach (var d in Fins) PlayerPrefs.DeleteKey(PREFIXE + d.id);
        PlayerPrefs.Save();
    }
}
