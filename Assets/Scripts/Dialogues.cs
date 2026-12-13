using System.Collections.Generic;

/// <summary>
/// Toutes les répliques du jeu qui se disent À VOIX HAUTE, EN RUSSE (sous-titres en français, anglais ou russe selon le choix du joueur : voir Langue.cs).
/// Chaque réplique a un identifiant : pour mettre une vraie voix, déposer un fichier audio nommé comme l'identifiant
/// dans Assets/Resources/Voix/ (par exemple maman_reveil_1.wav). Voir VOIX_A_ENREGISTRER.md.
/// Sans fichier, le jeu fait entendre une voix de remplacement (murmure) pour garder le rythme des dialogues.
/// Le texte français doit être IDENTIQUE à celui du sous-titre dans le jeu : c'est lui qui retrouve la réplique. La colonne « ru » est le sous-titre russe (= la réplique dite), la colonne « en » le sous-titre anglais.
/// </summary>
public static class Dialogues
{
    public class Replique
    {
        public string id, locuteur, ru, fr, en;
    }

    static Replique R(string id, string locuteur, string ru, string fr, string en)
    {
        return new Replique { id = id, locuteur = locuteur, ru = ru, fr = fr, en = en };
    }

    public static readonly Replique[] Toutes =
    {
        // Moscou : le réveil
        R("maman_reveil_1", "Maman", "…Вадим. Вадим, просыпайся, мой хороший. Пора!", "…Vadim. Vadim, réveille-toi, mon chéri. Il est l'heure !", "…Vadim. Vadim, wake up, sweetheart. It's time!"),
        R("maman_reveil_2", "Maman", "Возьми чемодан и шарф. Я жду тебя в машине.", "Prends ta valise et ton écharpe. Je t'attends dans la voiture.", "Take your suitcase and your scarf. I'll wait for you in the car."),
        R("vadim_valise", "Vadim", "Сначала мне нужен мой чемодан.", "Il me faut ma valise d'abord.", "I need my suitcase first."),
        // Arrivée en voiture devant la maison
        R("papa_arrivee", "Papa", "Ну вот, мы приехали. Дорога заканчивается у забора.", "Voilà, c'est ici. La route s'arrête devant la clôture.", "Well, here we are. The road ends at the fence."),
        R("maman_arrivee", "Maman", "Веди себя хорошо с дядей Пётровым, милый. Мы приедем к тебе, как только сможем.", "Sois sage avec l'oncle Piotrov, mon chéri. On te rejoint dès que possible.", "Be good for Uncle Piotrov, sweetheart. We'll join you as soon as we can."),
        R("vadim_arrivee", "Vadim", "Спасибо, папа. До скорого, мама!", "Merci papa. À bientôt, maman !", "Thanks, Dad. See you soon, Mom!"),
        // Téléphone
        R("tel_allo", "Vadim", "Алло?", "Allô ?", "Hello?"),
        R("tel_pompiers_1", "Pompiers", "Пожарная, слушаю. Где пожар?", "Pompiers, j'écoute. Où est le feu ?", "Fire brigade, go ahead. Where's the fire?"),
        R("tel_pompiers_2", "Vadim", "Э-э… нет, ничего. Простите, я ошибся номером.", "Euh… non, rien. Pardon, je me suis trompé de numéro.", "Um… no, nothing. Sorry, I dialed the wrong number."),
        R("tel_pompiers_3", "Pompiers", "Тогда освободи линию, малыш. Она нужна для срочных вызовов.", "Alors libère la ligne, petit. Elle est réservée aux urgences.", "Then free up the line, kid. It's for emergencies."),
        R("tel_milice_1", "Milice", "Милиция района, слушаю вас.", "Milice du district, j'écoute.", "District militia, I'm listening."),
        R("tel_milice_2", "Vadim", "Добрый вечер… Я у дяди, в лесу. Я хотел бы…", "Bonsoir… Je suis chez mon oncle, dans la forêt. Je voudrais…", "Good evening… I'm at my uncle's, in the forest. I would like to…"),
        R("tel_milice_3", "Milice", "Вас очень плохо слышно… снег повредил линию… перезвоните завтра утром…", "Je vous entends très mal… la neige a abîmé la ligne… rappelez demain matin…", "I can barely hear you… the snow damaged the line… call back tomorrow morning…"),
        R("tel_secours_1", "Secours", "Скорая помощь, что у вас случилось?", "Secours, quelle est votre urgence ?", "Ambulance service, what is your emergency?"),
        R("tel_secours_2", "Vadim", "Я пока не знаю… Вы можете приехать к лесу?", "Je ne sais pas encore… Est-ce que vous pouvez venir jusqu'à la forêt ?", "I don't know yet… Can you come out to the forest?"),
        R("tel_secours_3", "Secours", "С таким снегом никакая машина туда не поднимется до завтра. Сидите в тепле и не выходите на улицу.", "Avec cette neige, aucune voiture ne monte là-haut avant demain. Restez au chaud et ne sortez pas.", "With this snow, no vehicle will get up there before tomorrow. Stay warm and don't go outside."),
        R("tel_maman_1", "Maman", "Алло? Вадим? Мой хороший, это ты? Ты добрался?", "Allô ? Vadim ? Mon chéri, c'est toi ? Tu es bien arrivé ?", "Hello? Vadim? Sweetheart, is that you? Did you get there safely?"),
        R("tel_maman_2", "Vadim", "Да, мама… Дядя Пётров какой-то странный, знаешь.", "Oui maman… L'oncle Piotrov est un peu bizarre, tu sais.", "Yes, Mom… Uncle Piotrov is a bit strange, you know."),
        R("tel_maman_3", "Maman", "Не говори глупостей. Будь с ним вежлив. Ну, мне пора, целую. До завтра.", "Ne dis pas de bêtises. Sois gentil avec lui. Je te laisse, je t'embrasse. À demain.", "Don't talk nonsense. Be polite to him. I have to go, love you. Until tomorrow."),
        R("tel_personne", "Vadim", "Никто не отвечает… Наверное, они ещё не вернулись в Москву.", "Personne ne répond… Ils ne sont sûrement pas encore rentrés à Moscou.", "Nobody's answering… They probably haven't got back to Moscow yet."),
        R("tel_occupe", "Vadim", "Занято… Может, я ошибся номером.", "Ça sonne occupé… Je me suis peut-être trompé de numéro.", "It's busy… Maybe I dialed the wrong number."),
        R("tel_reseau", "Opératrice", "Почините интернет, пожалуйста.", "Veuillez réparer l'Internet.", "Please repair the Internet."),
        R("tel_ami_1", "Stepan", "Алло? Кто у телефона?", "Allô ? Qui est à l'appareil ?", "Hello? Who's calling?"),
        R("tel_ami_2", "Vadim", "Добрый вечер… Я Вадим, племянник Пётрова.", "Bonsoir… Je suis Vadim, le neveu de Piotrov.", "Good evening… I'm Vadim, Piotrov's nephew."),
        R("tel_ami_3", "Stepan", "Племянник? Он мне о тебе никогда не говорил. Будь осторожен, малыш: он не любит, когда у него роются.", "Le neveu ? Il ne m'a jamais parlé de toi. Fais attention, petit : il n'aime pas qu'on fouille chez lui.", "The nephew? He never mentioned you. Be careful, kid: he doesn't like people poking around his place."),
        // Piotrov explique les règles de la maison (PresentationPiotrov.cs)
        R("piotrov_regles_1", "Piotrov", "А, Вадим. Чемодан положил? Хорошо. Подойди и слушай внимательно.", "Ah, Vadim. Tu as posé ta valise ? Bien. Approche, et écoute-moi attentivement.", "Ah, Vadim. Have you put your suitcase down? Good. Come closer and listen carefully."),
        R("piotrov_regles_2", "Piotrov", "В этом доме есть правила. Я не стану менять ни одно из них ради тебя.", "Dans cette maison, il y a des règles. Je n'en changerai aucune pour toi.", "In this house there are rules. I won't change a single one for you."),
        R("piotrov_regles_3", "Piotrov", "В гостиную, на кухню, в столовую и в твою комнату можно. Но не везде.", "Tu peux aller dans le salon, la cuisine, la salle à manger et ta chambre. Mais pas partout.", "You may go into the living room, the kitchen, the dining room and your bedroom. But not everywhere."),
        R("piotrov_regles_4", "Piotrov", "В мою спальню ты не заходишь.", "Ma chambre : tu n'y mets pas les pieds.", "My bedroom: you don't set foot in there."),
        R("piotrov_regles_5", "Piotrov", "Инструментальная, охотничья комната, мастерская — туда нельзя. Это не место для ребёнка.", "La salle des outils, la salle de chasse, l'atelier : interdit. Ce ne sont pas des endroits pour un enfant.", "The tool room, the hunting room, the workshop: forbidden. Those are no places for a child."),
        R("piotrov_regles_6", "Piotrov", "И из дома ты не выходишь. Дверь остаётся запертой: снаружи мороз, и лес небезопасен.", "Et tu ne sors pas de la maison. La porte reste fermée à clé : dehors, il gèle et la forêt n'est pas sûre.", "And you don't leave the house. The door stays locked: it's freezing outside and the forest isn't safe."),
        R("piotrov_regles_7", "Piotrov", "Если я застану тебя в одной из этих комнат… всё закончится плохо.", "Si je te surprends dans l'une de ces pièces… ça se passera mal.", "If I catch you in one of those rooms… it won't end well."),
        R("piotrov_regles_8", "Piotrov", "И главное…", "Et surtout…", "And above all…"),
        R("piotrov_regles_9", "Piotrov", "Ни в коем случае — не в подвал.", "Surtout pas la cave.", "Whatever you do, not the cellar."),
        R("vadim_regles", "Vadim", "…Хорошо, дядя Пётров.", "…D'accord, oncle Piotrov.", "…All right, Uncle Piotrov."),
        // L'oncle Piotrov (quand il croise Vadim)
        R("piotrov_1", "Piotrov", "Ну что, Вадим… осваиваешься в доме?", "Alors, Vadim… tu t'habitues à la maison ?", "So, Vadim… getting used to the house?"),
        R("piotrov_2", "Piotrov", "Не броди по коридорам слишком долго, здесь быстро темнеет.", "Ne traîne pas trop dans les couloirs, la nuit tombe vite ici.", "Don't wander the hallways too long, night falls quickly here."),
        R("piotrov_3", "Piotrov", "Есть комнаты, где мальчику нечего делать. Понимаешь?", "Il y a des pièces où un garçon n'a rien à faire. Tu comprends ?", "There are rooms where a boy has no business. You understand?"),
        R("piotrov_4", "Piotrov", "Поешь что-нибудь, ты весь бледный.", "Mange quelque chose, tu es tout pâle.", "Eat something, you're all pale."),
        R("piotrov_5", "Piotrov", "Тут слышно только снег. Ты привыкнешь.", "Ici, on n'entend rien d'autre que la neige. Tu t'y feras.", "All you can hear here is the snow. You'll get used to it."),
        // Les fins du jeu et la soupe de Piotrov
        R("fin_police_vadim", "Vadim", "Алло, милиция? В подвале у моего дяди труп!", "Allô, la milice ? Il y a un corps dans la cave de mon oncle !", "Hello, police? There's a body in my uncle's cellar!"),
        R("fin_police_milice", "Milice", "Оставайся на месте, мальчик. Мы едем.", "Reste où tu es, petit. On arrive.", "Stay where you are, kid. We're coming."),
        R("fin_police_arret", "Milice", "Пётров! Руки вверх. Вы арестованы.", "Piotrov ! Les mains en l'air. Vous êtes en état d'arrestation.", "Piotrov! Hands up. You're under arrest."),
        R("fin_police_piotrov", "Piotrov", "Этот мальчишка… Не надо было ему спускаться в подвал.", "Ce garçon… Il n'aurait jamais dû descendre à la cave.", "That boy… He should never have gone down to the cellar."),
        R("fin_sans_courant", "Piotrov", "Кому ты звонишь, Вадим?", "À qui tu téléphones, Vadim ?", "Who are you calling, Vadim?"),
        R("fin_foret", "Piotrov", "Я же говорил тебе не выходить.", "Je t'avais dit de ne pas sortir.", "I told you not to go out."),
        R("fin_vu", "Piotrov", "Я тебя видел.", "Je t'ai vu.", "I saw you."),
        R("fin_soupe_ratee", "Piotrov", "Порошок в моём супе… Ты хотел меня отравить!", "De la poudre dans ma soupe… Tu as voulu m'empoisonner !", "Powder in my soup… You tried to poison me!"),
        R("fin_poison", "Piotrov", "У этого супа странный вкус…", "Cette soupe a un drôle de goût…", "This soup tastes strange…"),
        R("piotrov_soupe_1", "Piotrov", "Суп томится. Я вернусь его съесть.", "La soupe mijote. Je reviendrai la manger.", "The soup is simmering. I'll be back to eat it."),
        R("piotrov_soupe_2", "Piotrov", "Хороший суп.", "Elle est bonne, cette soupe.", "Good soup."),
        // Règle n°4 du carnet : Piotrov remarque un désordre
        R("piotrov_desordre_1", "Piotrov", "Эта дверь была закрыта… Кто оставил её открытой?", "Cette porte était fermée… Qui l'a laissée ouverte ?", "That door was closed… Who left it open?"),
        R("piotrov_desordre_2", "Piotrov", "Кто-то трогал мои вещи.", "Quelqu'un a touché à mes affaires.", "Someone has touched my things."),
        R("piotrov_desordre_3", "Piotrov", "Не люблю, когда трогают мои вещи. Я буду за тобой присматривать.", "Je n'aime pas qu'on touche à mes affaires. Je vais garder un œil sur toi.", "I don't like people touching my things. I'm going to keep an eye on you.")
    };

    static Dictionary<string, Replique> parFrancais;

    /// <summary>Retrouve une réplique d'après son texte français (identique au sous-titre).</summary>
    public static Replique Trouver(string fr)
    {
        if (parFrancais == null)
        {
            parFrancais = new Dictionary<string, Replique>();
            foreach (var r in Toutes) parFrancais[r.fr] = r;
        }
        Replique x;
        if (parFrancais.TryGetValue(fr, out x)) return x;
        // tolérant : apostrophes typographiques et espaces en début ou fin
        string n = Norm(fr);
        foreach (var r in Toutes) if (Norm(r.fr) == n) return r;
        return null;
    }

    static string Norm(string s)
    {
        return s == null ? "" : s.Replace('\u2019', '\'').Trim();
    }
}
