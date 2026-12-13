using System.Collections.Generic;

/// <summary>
/// Textes des journaux et de la note manuscrite à lire dans la maison (touche E sur l'objet).
/// À MODIFIER LIBREMENT : l'identité de la personne disparue, les dates et les indices sont des idées de départ.
/// </summary>
public static class Journaux
{
    public class Texte
    {
        public string id, entete, titre, corps;
    }

    static Texte T(string id, string entete, string titre, string corps)
    {
        return new Texte { id = id, entete = entete, titre = titre, corps = corps };
    }

    public static readonly Texte[] Tous =
    {
        T("journal_salon",
          "LE MESSAGER DU DISTRICT — 14 novembre 1975",
          "UN GÉOMÈTRE DISPARAÎT DANS LA FORÊT",
          "Depuis le 9 novembre, la milice recherche Anatoli Kovalev, 34 ans, géomètre du district, vu pour la dernière fois sur le chemin qui mène aux hameaux de chasse, au nord.\n\n" +
          "Sa voiture a été retrouvée près d'une barrière forestière, les portières fermées, les clés absentes. Les battues n'ont rien donné : la neige a effacé toutes les traces.\n\n" +
          "Toute personne ayant des informations est priée de s'adresser à la milice du district."),
        T("journal_cuisine",
          "LE MESSAGER DU DISTRICT — 28 novembre 1975",
          "LES RECHERCHES SONT SUSPENDUES",
          "Faute d'indices, la milice suspend les recherches de l'arpenteur disparu. La neige interdit désormais l'accès aux hameaux du nord.\n\n" +
          "Le géomètre devait mesurer une parcelle de forêt, à l'orée du bois, où vit seul un chasseur du secteur. Entendu comme simple témoin, celui-ci affirme n'avoir rien vu ni entendu.\n\n" +
          "La famille de M. Kovalev a annoncé qu'elle ne perdait pas espoir. (Un nom est entouré au crayon dans la marge.)"),
        T("note_grenier",
          "Feuille arrachée à un carnet — écriture serrée, au crayon",
          "(sans titre)",
          "9 nov. — Il est venu mesurer. Il a vu la cave. Il n'aurait pas dû.\n\n" +
          "La voiture : dans le ravin, avant la neige. Les clés : dans le poêle.\n\n" +
          "Personne ne montera jusqu'ici avant le dégel.\n\n" +
          "Ne rien dire au garçon quand il viendra pour Noël."),
        T("journal_piotrov",
          "Journal intime de Piotrov — page déchirée, encre noire, écriture nerveuse",
          "9 novembre (la suite est arrachée)",
          "…Anatoli Kovalev, le géomètre. Il chassait aussi sur mes terres, avec son permis du district, comme si la forêt appartenait à tout le monde. Un autre chasseur sur mon territoire.\n\n" +
          "Il est venu frapper à ma porte, soi-disant pour ses mesures. Je l'ai laissé entrer. Il a demandé quelque chose de chaud à boire. Il a posé ses instruments sur la table et il a ri.\n\n" +
          "Puis il a ouvert la porte de la cave. Il n'aurait pas dû.\n\n" +
          "Je l'ai suivi dans l'escalier. Il s'est retourné trop tard. Un seul coup, avec le manche de la hache, derrière la tête. Il est tombé sans un mot. Je suis resté longtemps à écouter le silence de la maison.\n\n" +
          "Mes mains ne tremblaient pas. Cela m'a fait plus peur que le reste.\n\n" +
          "(le papier est déchiré ici)"),
        T("album_1",
          "Octobre 1971",
          "La chasse",
          "Premier matin de la saison. De la brume, pas un bruit dans la forêt. J'aime attendre : c'est là que je pense le mieux.\n\nLe cerf est passé vers sept heures. Je n'ai pas eu besoin de tirer deux fois."),
        T("album_2",
          "Novembre 1972",
          "Stepan et moi",
          "Avec Stepan, après la battue. Il rit trop fort, mais il ne pose jamais de questions. C'est rare, un homme comme lui.\n\nIl m'a promis de ne jamais venir sans prévenir. Je lui fais confiance."),
        T("album_3",
          "Janvier 1973",
          "La galerie",
          "Enfin terminée. Chaque tête à sa place, chaque regard tourné vers la porte.\n\nJe n'aime pas qu'on déplace mes affaires. Tout doit rester à sa place. Toujours."),
        T("album_4",
          "Décembre 1974",
          "La maison l'hiver",
          "La route est coupée dès la mi-décembre. Plus personne ne monte jusqu'ici, et c'est très bien comme ça.\n\nLe silence me va. La maison aussi."),
        T("album_5",
          "Novembre 1975",
          "À la cave",
          "Le géomètre a trop fouillé. Il est en bas, sous la bâche. Personne ne viendra le chercher ici avant le dégel.\n\nLa clé de la pièce d'en face est scotchée ici, contre la photo. Je ne la range plus ailleurs : personne ne lit ces pages."),
        T("postit_ami",
          "Post-it jaune — écriture au feutre",
          "Stepan",
          "Stepan\n\n318-50-42\n\n(le soir, après 19 h)"),
        T("carnet_atelier",
          "Carnet de Piotrov — couverture de cuir noir, écriture serrée, à l'encre noire",
          "Le courant",
          "L'électricité, c'est moi qui l'ai coupée. Exprès. Le noir, je le connais par cœur : les visiteurs, eux, s'y perdent.\n\n" +
          "Le fusible, je l'ai caché quelque part dans la maison, là où personne ne pense à regarder. La borne électrique est derrière la maison, contre le mur. Sans fusible, pas de courant, pas de téléphone, rien.\n\n" +
          "Si le garçon s'obstine à vouloir réparer, il ne faudra pas qu'il fouille dans mes affaires.\n\n" +
          "Pour la trappe : un manche du bac, le crochet de l'établi, un peu de colle. Un bâton est vite refait.\n\n" +
          "Je range tout après usage."),
        T("carnet_maman",
          "Carnet de maman — belle écriture, à l'encre bleue",
          "Règles chez l'oncle Piotrov",
          "Mon chéri,\n\n" +
          "Quelques règles pour chez l'oncle Piotrov. Ce n'est pas un homme très facile : fais-moi plaisir et respecte-les.\n\n" +
          "1. Ne va pas dans les pièces interdites. Si une porte est fermée, laisse-la fermée.\n\n" +
          "2. Ne sors pas de la maison. La nuit tombe tôt et la forêt est grande.\n\n" +
          "3. Sois poli, mange ce qu'on te donne et couche-toi de bonne heure.\n\n" +
          "4. Remets toujours tout bien en place. Ton oncle remarque tout, et il n'aime pas qu'on touche à ses affaires.\n\n" +
          "Papa et moi viendrons te chercher dès que la route sera dégagée. Je t'embrasse très fort.\n\n" +
          "Maman\n\n" +
          "P.-S. N'oublie pas ton écharpe !")
    };

    // Traductions des journaux : [0] = anglais, [1] = russe (le texte d'origine ci-dessus est en français)
    static readonly Dictionary<string, Texte[]> Traductions = new Dictionary<string, Texte[]>
    {
        { "journal_salon", new[] {
            T("journal_salon",
              "THE DISTRICT MESSENGER — 14 November 1975",
              "SURVEYOR DISAPPEARS IN THE FOREST",
              "Since 9 November, the militia has been searching for Anatoly Kovalev, 34, district surveyor, last seen on the road leading to the hunting hamlets in the north.\n\n" +
              "His car was found near a forest gate, doors closed, keys missing. The searches turned up nothing: the snow erased every trace.\n\n" +
              "Anyone with information is asked to contact the district militia."),
            T("journal_salon",
              "ВЕСТНИК РАЙОНА — 14 ноября 1975",
              "ЗЕМЛЕМЕР ПРОПАЛ В ЛЕСУ",
              "С 9 ноября милиция разыскивает Анатолия Ковалёва, 34 года, районного землемера, которого в последний раз видели на дороге к охотничьим хуторам на севере.\n\n" +
              "Его машину нашли у лесного шлагбаума: дверцы закрыты, ключей нет. Облавы ничего не дали: снег замёл все следы.\n\n" +
              "Всех, кто располагает какими-либо сведениями, просят обратиться в районную милицию.") } },
        { "journal_cuisine", new[] {
            T("journal_cuisine",
              "THE DISTRICT MESSENGER — 28 November 1975",
              "THE SEARCH IS SUSPENDED",
              "For lack of leads, the militia is suspending the search for the missing surveyor. The snow now blocks access to the northern hamlets.\n\n" +
              "The surveyor was to measure a plot of forest, at the edge of the woods, where a hunter of the area lives alone. Questioned as a mere witness, he claims to have seen and heard nothing.\n\n" +
              "Mr. Kovalev's family has announced that it is not losing hope. (A name is circled in pencil in the margin.)"),
            T("journal_cuisine",
              "ВЕСТНИК РАЙОНА — 28 ноября 1975",
              "ПОИСКИ ПРИОСТАНОВЛЕНЫ",
              "За неимением улик милиция приостанавливает поиски пропавшего землемера. Из-за снега северные хутора теперь недоступны.\n\n" +
              "Землемер должен был обмерить участок леса на опушке, где живёт один охотник из этих мест. Допрошенный как простой свидетель, тот утверждает, что ничего не видел и не слышал.\n\n" +
              "Семья Ковалёва заявила, что не теряет надежды. (На полях карандашом обведено чьё-то имя.)") } },
        { "journal_piotrov", new[] {
            T("journal_piotrov",
              "Piotrov's private diary — torn page, black ink, nervous handwriting",
              "9 November (the rest is torn away)",
              "…Anatoly Kovalev, the surveyor. He hunted on my land too, with his district permit, as if the forest belonged to everyone. Another hunter on my ground.\n\n" +
              "He knocked at my door, supposedly for his measurements. I let him in. He asked for something hot to drink. He set his instruments on the table and laughed.\n\n" +
              "Then he opened the cellar door. He shouldn't have.\n\n" +
              "I followed him onto the stairs. He turned around too late. One blow, with the handle of the axe, to the back of the head. He fell without a word. I stood for a long time, listening to the silence of the house.\n\n" +
              "My hands were not shaking. That frightened me more than the rest.\n\n" +
              "(the paper is torn here)"),
            T("journal_piotrov",
              "Личный дневник Пётрова — оторванная страница, чёрные чернила, нервный почерк",
              "9 ноября (продолжение оторвано)",
              "…Анатолий Ковалёв, землемер. Он тоже охотился на моей земле, с районным разрешением, как будто лес принадлежит всем. Ещё один охотник на моей территории.\n\n" +
              "Он постучал в мою дверь, якобы ради замеров. Я впустил его. Он попросил чего-нибудь горячего. Положил свои приборы на стол и рассмеялся.\n\n" +
              "Потом он открыл дверь в подвал. Не стоило ему.\n\n" +
              "Я пошёл за ним на лестницу. Он обернулся слишком поздно. Один удар рукоятью топора по затылку. Он упал, не сказав ни слова. Я долго стоял, слушая тишину дома.\n\n" +
              "Руки у меня не дрожали. Это напугало меня больше всего остального.\n\n" +
              "(здесь бумага оторвана)") } },
        { "carnet_maman", new[] {
            T("carnet_maman",
              "Mom's notebook — neat handwriting, in blue ink",
              "Rules at Uncle Piotrov's",
              "My darling,\n\n" +
              "A few rules for Uncle Piotrov's house. He is not an easy man, so please do me a favor and follow them.\n\n" +
              "1. Do not go into the forbidden rooms. If a door is closed, leave it closed.\n\n" +
              "2. Do not leave the house. Night falls early and the forest is big.\n\n" +
              "3. Be polite, eat what you are given and go to bed early.\n\n" +
              "4. Always put everything back exactly where it was. Your uncle notices everything, and he doesn't like people touching his things.\n\n" +
              "Dad and I will come for you as soon as the road is clear. I send you a big kiss.\n\n" +
              "Mom\n\n" +
              "P.S. Don't forget your scarf!"),
            T("carnet_maman",
              "Мамин блокнот — аккуратный почерк, синие чернила",
              "Правила в доме дяди Пётрова",
              "Мой дорогой,\n\n" +
              "Несколько правил для дома дяди Пётрова. Он человек непростой, так что сделай мне одолжение и соблюдай их.\n\n" +
              "1. Не заходи в запретные комнаты. Если дверь закрыта, пусть остаётся закрытой.\n\n" +
              "2. Не выходи из дома. Ночь наступает рано, а лес большой.\n\n" +
              "3. Будь вежлив, ешь то, что дают, и ложись спать пораньше.\n\n" +
              "4. Всегда клади всё на место. Твой дядя всё замечает и не любит, когда трогают его вещи.\n\n" +
              "Мы с папой приедем за тобой, как только расчистят дорогу. Крепко целую.\n\n" +
              "Мама\n\n" +
              "P.S. Не забудь шарф!") } },
        { "album_1", new[] {
            T("album_1",
              "October 1971",
              "The hunt",
              "First morning of the season. Mist, not a sound in the forest. I like waiting: that's when I think best.\n\nThe stag came by around seven. I didn't need a second shot."),
            T("album_1",
              "Октябрь 1971",
              "Охота",
              "Первое утро сезона. Туман, в лесу ни звука. Люблю ждать: именно тогда мне лучше всего думается.\n\nОлень вышел около семи. Второй выстрел не понадобился.") } },
        { "album_2", new[] {
            T("album_2",
              "November 1972",
              "Stepan and me",
              "With Stepan, after the drive. He laughs too loud, but he never asks questions. A man like that is rare.\n\nHe promised never to turn up unannounced. I trust him."),
            T("album_2",
              "Ноябрь 1972",
              "Степан и я",
              "Со Степаном, после облавы. Он слишком громко смеётся, но никогда не задаёт вопросов. Такие люди — редкость.\n\nОн обещал никогда не приходить без предупреждения. Я ему доверяю.") } },
        { "album_3", new[] {
            T("album_3",
              "January 1973",
              "The gallery",
              "Finally finished. Every head in its place, every gaze turned toward the door.\n\nI don't like people moving my things. Everything must stay in its place. Always."),
            T("album_3",
              "Январь 1973",
              "Галерея",
              "Наконец закончена. Каждая голова на своём месте, каждый взгляд обращён к двери.\n\nНе люблю, когда трогают мои вещи. Всё должно оставаться на своих местах. Всегда.") } },
        { "album_4", new[] {
            T("album_4",
              "December 1974",
              "The house in winter",
              "The road is cut off from mid-December. Nobody comes up here anymore, and that suits me fine.\n\nThe silence suits me. So does the house."),
            T("album_4",
              "Декабрь 1974",
              "Дом зимой",
              "С середины декабря дорогу заметает. Сюда больше никто не поднимается, и меня это устраивает.\n\nТишина мне подходит. Дом тоже.") } },
        { "album_5", new[] {
            T("album_5",
              "November 1975",
              "In the cellar",
              "The surveyor poked around too much. He's downstairs, under the tarp. Nobody will come looking for him here before the thaw.\n\nThe key to the room across the way is taped here, next to the photo. I don't keep it anywhere else now: nobody reads these pages."),
            T("album_5",
              "Ноябрь 1975",
              "В подвале",
              "Землемер слишком много копал. Он внизу, под брезентом. До оттепели его здесь никто не станет искать.\n\nКлюч от комнаты напротив приклеен здесь, рядом с фотографией. Больше я его нигде не держу: эти страницы никто не читает.") } },
        { "carnet_atelier", new[] {
            T("carnet_atelier",
              "Piotrov's notebook — black leather cover, tight handwriting, in black ink",
              "The power",
              "The electricity, I cut it myself. On purpose. I know the dark by heart: visitors just get lost in it.\n\n" +
              "The fuse, I hid somewhere in the house, where nobody thinks to look. The electrical box is behind the house, against the wall. Without the fuse, no power, no telephone, nothing.\n\n" +
              "If the boy insists on fixing it, he'd better not go through my things.\n\n" +
              "For the hatch: a handle from the bin, the hook from the workbench, a little glue. A stick is quickly made again.\n\n" +
              "I put everything away after use."),
            T("carnet_atelier",
              "Блокнот Петрова — чёрная кожаная обложка, убористый почерк, чёрные чернила",
              "Электричество",
              "Электричество отключил я сам. Нарочно. Темноту я знаю наизусть, а гости в ней теряются.\n\n" +
              "Предохранитель я спрятал где-то в доме, там, куда никто не догадается заглянуть. Электрический щиток — за домом, у стены. Без предохранителя нет ни света, ни телефона, ничего.\n\n" +
              "Если мальчик упрётся и захочет чинить, пусть не роется в моих вещах.\n\n" +
              "Для люка: ручка из ящика, крюк с верстака, немного клея. Палку сделать недолго.\n\n" +
              "После работы я всё убираю на место.") } },
        { "postit_ami", new[] {
            T("postit_ami",
              "Yellow sticky note — marker handwriting",
              "Stepan",
              "Stepan\n\n318-50-42\n\n(evenings, after 7 p.m.)"),
            T("postit_ami",
              "Жёлтый стикер — почерк маркером",
              "Степан",
              "Степан\n\n318-50-42\n\n(вечером, после 19 часов)") } },
        { "note_grenier", new[] {
            T("note_grenier",
              "Page torn from a notebook — tight handwriting, in pencil",
              "(untitled)",
              "9 Nov. — He came to measure. He saw the cellar. He shouldn't have.\n\n" +
              "The car: in the ravine, before the snow. The keys: in the stove.\n\n" +
              "Nobody will come up here before the thaw.\n\n" +
              "Say nothing to the boy when he comes for Christmas."),
            T("note_grenier",
              "Листок, вырванный из блокнота — убористый почерк, карандаш",
              "(без названия)",
              "9 нояб. — Он приходил мерить. Он видел подвал. Не стоило ему.\n\n" +
              "Машина — в овраге, до снега. Ключи — в печке.\n\n" +
              "До оттепели сюда никто не поднимется.\n\n" +
              "Мальчику ничего не говорить, когда он приедет на Рождество.") } },
    };

    /// <summary>Version du texte dans la langue choisie par le joueur (voir Langue.cs).</summary>
    public static Texte Localiser(Texte t)
    {
        if (t == null || Langue.Courante == LangueId.Francais) return t;
        Texte[] x;
        return Traductions.TryGetValue(t.id, out x) ? x[Langue.Courante == LangueId.Russe ? 1 : 0] : t;
    }

    public static Texte Trouver(string id)
    {
        foreach (var t in Tous) if (t.id == id) return t;
        return null;
    }
}
