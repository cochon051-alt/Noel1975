using System.Collections.Generic;
using UnityEngine;

public enum LangueId { Anglais = 0, Francais = 1, Russe = 2 }

/// <summary>
/// Langue des SOUS-TITRES (les voix restent en russe). Choisie sur l'écran du début du jeu (script IntroMoscou).
///  - Langue.Sous("texte français") renvoie le sous-titre dans la langue choisie (en français : le texte tel quel).
///    Les répliques viennent de Dialogues.cs (colonnes ru / en) ; les autres textes (titres, objectifs) du tableau UI ci-dessous.
///  - Langue.Nom("Maman") renvoie le nom du personnage dans la langue choisie.
/// Pour ajouter un texte : une ligne dans UI (clé = le texte français exact). Un texte absent du tableau reste en français.
/// </summary>
public static class Langue
{
    const string CLE = "langue_sous_titres";

    static LangueId courante = LangueId.Francais;
    static bool chargee;

    public static LangueId Courante
    {
        get
        {
            if (!chargee)
            {
                courante = (LangueId)Mathf.Clamp(PlayerPrefs.GetInt(CLE, (int)LangueId.Francais), 0, 2);
                chargee = true;
            }
            return courante;
        }
        set
        {
            courante = value;
            chargee = true;
            PlayerPrefs.SetInt(CLE, (int)value);
            PlayerPrefs.Save();
        }
    }

    // Réinitialise l'état statique si Unity est réglé pour ne pas recharger le code à chaque Play
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void Reinitialiser()
    {
        chargee = false;
    }

    // Textes de l'interface : { anglais, russe }
    static readonly Dictionary<string, string[]> UI = new Dictionary<string, string[]>
    {
        { "MOSCOU", new[] { "MOSCOW", "МОСКВА" } },
        { "Décembre 1975", new[] { "December 1975", "Декабрь 1975" } },
        { "NOËL 1975", new[] { "CHRISTMAS 1975", "РОЖДЕСТВО 1975" } },
        { "Chez l'oncle Piotrov", new[] { "At Uncle Piotrov's", "У дяди Пётрова" } },
        { "Objectif :", new[] { "Objective:", "Задача:" } },
        { "Prends ta valise (E)", new[] { "Take your suitcase (E)", "Возьми чемодан (E)" } },
        { "Sors de l'appartement et descends dans la rue", new[] { "Leave the apartment and go down to the street", "Выйди из квартиры и спустись на улицу" } },
        { "Monte dans la voiture (E)", new[] { "Get in the car (E)", "Садись в машину (E)" } },
        { "Entre dans la maison de l'oncle Piotrov", new[] { "Go into Uncle Piotrov's house", "Зайди в дом дяди Пётрова" } },
        { "Dépose ta valise sur ton lit : en haut de l'escalier, 1re porte à gauche", new[] { "Put your suitcase on your bed: top of the stairs, first door on the left", "Положи чемодан на кровать: наверху лестницы, первая дверь слева" } },
        { "Va voir l'oncle Piotrov : il t'attend au salon", new[] { "Go and see Uncle Piotrov: he's waiting in the living room", "Сходи к дяде Пётрову: он ждёт в гостиной" } },
        { "Explore la maison de l'oncle Piotrov", new[] { "Explore Uncle Piotrov's house", "Осмотри дом дяди Пётрова" } },
        { "… On entend quelqu'un respirer, tout près du combiné.", new[] { "… Someone is breathing, very close to the receiver.", "… Кто-то дышит совсем рядом с трубкой." } },

        // Boutons et étiquettes en jeu
        { "E - utiliser", new[] { "E - use", "E - использовать" } },
        { "E - parler", new[] { "E - talk", "E - говорить" } },
        { "Espace : passer", new[] { "Space: skip", "Пробел: пропустить" } },
        { "Je devrais d'abord poser ma valise sur mon lit.", new[] { "I should put my suitcase on my bed first.", "Сначала нужно положить чемодан на кровать." } },
        { "E - sortir", new[] { "E - get out", "E - выйти" } },
        { "E : refermer", new[] { "E: close", "E: закрыть" } },

        // Inventaire, objets et messages
        { "Inventaire plein", new[] { "Inventory full", "Инвентарь полон" } },
        { "Ramassé :", new[] { "Picked up:", "Подобрано:" } },
        { "Valise", new[] { "Suitcase", "Чемодан" } },
        { "Lampe de poche", new[] { "Flashlight", "Фонарик" } },
        { "F : allumer / éteindre", new[] { "F: turn on / off", "F: включить / выключить" } },
        { "Radio allumée", new[] { "Radio on", "Радио включено" } },
        { "Radio éteinte", new[] { "Radio off", "Радио выключено" } },
        { "Je n'arrive pas à lire ça.", new[] { "I can't read this.", "Я не могу это прочесть." } },
        { "Ma valise est déjà sur mon lit.", new[] { "My suitcase is already on my bed.", "Мой чемодан уже лежит на кровати." } },
        { "C'est mon lit pour les vacances.", new[] { "This is my bed for the holidays.", "Это моя кровать на каникулы." } },
        { "Valise posée sur ton lit.", new[] { "Suitcase put down on your bed.", "Чемодан положен на кровать." } },

        // Énigmes : objets, étiquettes et messages
        { "Trousseau de clés", new[] { "Key ring", "Связка ключей" } },
        { "Clé de la galerie", new[] { "Gallery key", "Ключ от галереи" } },
        { "Scie", new[] { "Saw", "Пила" } },
        { "Colle", new[] { "Glue", "Клей" } },
        { "Tournevis", new[] { "Screwdriver", "Отвёртка" } },
        { "E - ouvrir", new[] { "E - open", "E - открыть" } },
        { "E - fermer", new[] { "E - close", "E - закрыть" } },
        { "E - prendre la scie", new[] { "E - take the saw", "E - взять пилу" } },
        { "E - ranger la scie", new[] { "E - put the saw back", "E - убрать пилу" } },
        { "E - soulever la planche", new[] { "E - lift the plank", "E - приподнять доску" } },
        { "E - remettre la planche", new[] { "E - put the plank back", "E - вернуть доску на место" } },
        { "E - scier la tête", new[] { "E - saw off the head", "E - отпилить голову" } },
        { "E - recoller la tête", new[] { "E - glue the head back", "E - приклеить голову обратно" } },
        { "La boîte à outils est fermée à clé.", new[] { "The toolbox is locked.", "Ящик с инструментами заперт на ключ." } },
        { "Le trousseau ouvre la boîte à outils.", new[] { "The key ring opens the toolbox.", "Связка ключей открывает ящик с инструментами." } },
        { "Scie rangée dans la boîte à outils.", new[] { "Saw put back in the toolbox.", "Пила убрана в ящик с инструментами." } },
        { "La galerie est fermée à clé.", new[] { "The gallery is locked.", "Галерея заперта на ключ." } },
        { "Tu déverrouilles la porte.", new[] { "You unlock the door.", "Ты отпираешь дверь." } },
        { "Une clé était cachée sous la planche.", new[] { "A key was hidden under the plank.", "Под доской был спрятан ключ." } },
        { "Il me faudrait une scie.", new[] { "I would need a saw.", "Мне нужна пила." } },
        { "Il me faudrait de la colle pour la recoller.", new[] { "I would need glue to stick it back.", "Мне нужен клей, чтобы приклеить её обратно." } },
        { "Tu scies la tête du cerf.", new[] { "You saw off the stag's head.", "Ты отпиливаешь голову оленя." } },
        { "Quelque chose est tombé de la tête.", new[] { "Something fell out of the head.", "Из головы что-то выпало." } },
        { "Tête recollée.", new[] { "Head glued back.", "Голова приклеена на место." } },

        { "Bâton", new[] { "Stick", "Палка" } },
        { "Manche en bois", new[] { "Wooden handle", "Деревянная ручка" } },
        { "Coupe-verre", new[] { "Glass cutter", "Стеклорез" } },
        { "Tu décroches la trappe avec le bâton. Le bâton se casse.", new[] { "You unhook the hatch with the stick. The stick breaks.", "Ты снимаешь крюк люка палкой. Палка ломается." } },
        { "Vis retirée. Le tournevis se casse.", new[] { "Screw removed. The screwdriver breaks.", "Винт откручен. Отвёртка ломается." } },
        { "Tu fais sauter la vis avec le pied de biche. Le pied de biche se casse.", new[] { "You pry the screw out with the crowbar. The crowbar breaks.", "Ты выдёргиваешь винт ломом. Лом ломается." } },
        { "Tu découpes le verre du cadran. Le coupe-verre se casse.", new[] { "You cut out the dial's glass. The glass cutter breaks.", "Ты вырезаешь стекло циферблата. Стеклорез ломается." } },
        { "Pied de biche", new[] { "Crowbar", "Лом" } },
        { "Radio", new[] { "Radio", "Радио" } },
        { "Il me faudrait un pied de biche.", new[] { "I'd need a crowbar.", "Мне нужен лом." } },
        { "Tu fais sauter la vis avec le pied de biche.", new[] { "You pry the screw out with the crowbar.", "Ты выдёргиваешь винт ломом." } },
        { "E - arracher la vis", new[] { "E - pry out the screw", "E - выдернуть винт" } },
        { "Il faudrait une radio.", new[] { "I'd need a radio.", "Нужно радио." } },
        { "Il faut d'abord remettre les fusibles dans la borne.", new[] { "First, put the fuses back in the box.", "Сначала нужно вставить предохранители в щиток." } },
        { "La radio grésille, puis capte la centrale électrique. Le courant revient.", new[] { "The radio crackles, then picks up the power station. The power comes back.", "Радио трещит, затем ловит электростанцию. Свет возвращается." } },
        { "E - poser la radio", new[] { "E - place the radio", "E - поставить радио" } },
        { "Corde", new[] { "Rope", "Верёвка" } },
        { "Clé du cadenas", new[] { "Padlock key", "Ключ от замка" } },
        { "Les tonneaux sont trop lourds. Il me faudrait une corde.", new[] { "The barrels are too heavy. I'd need a rope.", "Бочки слишком тяжёлые. Нужна верёвка." } },
        { "Tu attaches la corde et tu tires les tonneaux.", new[] { "You tie the rope and drag the barrels.", "Ты привязываешь верёвку и тянешь бочки." } },
        { "Il faut le code et la clé du cadenas.", new[] { "I need the code and the padlock key.", "Нужны код и ключ от замка." } },
        { "Le code est bon. Il reste le cadenas.", new[] { "The code is right. Now the padlock.", "Код верный. Остался замок." } },
        { "Le cadenas s'ouvre. Il reste le code.", new[] { "The padlock opens. Now the code.", "Замок открыт. Остался код." } },
        { "La porte est déverrouillée.", new[] { "The door is unlocked.", "Дверь отперта." } },
        { "Un gros cadenas. Il me faut sa clé.", new[] { "A big padlock. I need its key.", "Большой замок. Нужен ключ." } },
        { "Mauvais code.", new[] { "Wrong code.", "Неверный код." } },
        { "E - ouvrir le cadenas", new[] { "E - open the padlock", "E - открыть замок" } },
        { "E - composer le code", new[] { "E - enter the code", "E - ввести код" } },
        { "E - soulever la tête", new[] { "E - lift the head", "E - поднять голову" } },
        { "E - soulever la bâche", new[] { "E - lift the tarp", "E - поднять брезент" } },
        { "Il y a une autre tête, plus petite, à l'intérieur...", new[] { "There's another, smaller head inside...", "Внутри ещё одна голова, поменьше..." } },
        { "Une clé !", new[] { "A key!", "Ключ!" } },
        { "Un corps... C'est le géomètre disparu. Il faut appeler la police.", new[] { "A body... It's the missing surveyor. I have to call the police.", "Тело... Это пропавший геодезист. Надо звонить в милицию." } },
        { "Mort-aux-rats", new[] { "Rat poison", "Крысиный яд" } },
        { "Cuillère en bois", new[] { "Wooden spoon", "Деревянная ложка" } },
        { "E - regarder la marmite", new[] { "E - look in the pot", "E - заглянуть в кастрюлю" } },
        { "E - verser dans la soupe", new[] { "E - pour into the soup", "E - насыпать в суп" } },
        { "E - mélanger", new[] { "E - stir", "E - перемешать" } },
        { "Pas pendant que Piotrov cuisine.", new[] { "Not while Piotrov is cooking.", "Только не пока Пётров готовит." } },
        { "La marmite est vide.", new[] { "The pot is empty.", "Кастрюля пуста." } },
        { "La soupe de Piotrov. Il reviendra la manger.", new[] { "Piotrov's soup. He'll come back to eat it.", "Суп Пётрова. Он вернётся его есть." } },
        { "Tu verses la mort-aux-rats. Il faut mélanger.", new[] { "You pour in the rat poison. It needs stirring.", "Ты сыплешь яд. Надо размешать." } },
        { "La poudre flotte. Il me faut la cuillère en bois.", new[] { "The powder is floating. I need the wooden spoon.", "Порошок плавает. Нужна деревянная ложка." } },
        { "Tu mélanges. On ne voit plus rien.", new[] { "You stir. Nothing shows now.", "Ты мешаешь. Ничего не видно." } },
        { "On ne voit plus rien.", new[] { "Nothing shows.", "Ничего не видно." } },
        { "La soupe mijote. Je reviendrai la manger.", new[] { "The soup is simmering. I'll be back to eat it.", "Суп томится. Я вернусь поесть." } },
        { "Elle est bonne, cette soupe.", new[] { "Good soup.", "Хороший суп." } },
        { "Cette soupe a un drôle de goût…", new[] { "This soup tastes strange…", "У этого супа странный вкус…" } },
        { "De la poudre dans ma soupe… Tu as voulu m'empoisonner !", new[] { "Powder in my soup… You tried to poison me!", "Порошок в моём супе… Ты хотел меня отравить!" } },
        { "Je t'avais dit de ne pas sortir.", new[] { "I told you not to go out.", "Я же говорил не выходить." } },
        { "Je t'ai vu.", new[] { "I saw you.", "Я тебя видел." } },
        { "À qui tu téléphones, Vadim ?", new[] { "Who are you calling, Vadim?", "Кому ты звонишь, Вадим?" } },
        { "Allô, la milice ? Il y a un corps dans la cave de mon oncle !", new[] { "Hello, police? There's a body in my uncle's cellar!", "Алло, милиция? В подвале у дяди труп!" } },
        { "Reste où tu es, petit. On arrive.", new[] { "Stay where you are, kid. We're coming.", "Оставайся на месте, мальчик. Едем." } },
        { "Piotrov ! Les mains en l'air. Vous êtes en état d'arrestation.", new[] { "Piotrov! Hands up. You're under arrest.", "Пётров! Руки вверх. Вы арестованы." } },
        { "Ce garçon… Il n'aurait jamais dû descendre à la cave.", new[] { "That boy… He should never have gone down to the cellar.", "Этот мальчишка… Не надо было ему лезть в подвал." } },
        { "Milicien", new[] { "Officer", "Милиционер" } },
        { "Fins", new[] { "Endings", "Концовки" } },
        { "Fin débloquée", new[] { "Ending unlocked", "Открыта концовка" } },
        { "Rejouer", new[] { "Play again", "Играть снова" } },
        { "Temps de la partie", new[] { "Play time", "Время игры" } },
        { "Perdu", new[] { "Game over", "Проигрыш" } },
        { "Perdu dans la forêt", new[] { "Lost in the Forest", "Пропавший в лесу" } },
        { "Le dernier repas", new[] { "The Last Meal", "Последний ужин" } },
        { "Justice pour Anatoli", new[] { "Justice for Anatoli", "Правосудие для Анатолия" } },
        { "Piotrov t'a retrouvé entre les arbres.", new[] { "Piotrov found you among the trees.", "Пётров нашёл тебя среди деревьев." } },
        { "Il fallait mélanger la soupe.", new[] { "You should have stirred the soup.", "Надо было размешать суп." } },
        { "Sans électricité, la ligne était morte.", new[] { "Without power, the line was dead.", "Без электричества линия не работала." } },
        { "Piotrov ne fera plus de mal à personne.", new[] { "Piotrov will never hurt anyone again.", "Пётров больше никому не причинит зла." } },
        { "La milice a arrêté Piotrov. Joyeux Noël, Vadim.", new[] { "The police arrested Piotrov. Merry Christmas, Vadim.", "Милиция арестовала Пётрова. С Рождеством, Вадим." } },
        { "Clé de la cave", new[] { "Cellar key", "Ключ от подвала" } },
        { "La cave est fermée à clé.", new[] { "The cellar is locked.", "Подвал заперт." } },
        { "Sauvegarder la partie", new[] { "Save game", "Сохранить игру" } },
        { "Partie sauvegardée.", new[] { "Game saved.", "Игра сохранена." } },
        { "Partie chargée.", new[] { "Game loaded.", "Игра загружена." } },
        { "Impossible de sauvegarder maintenant.", new[] { "You can't save right now.", "Сейчас нельзя сохраниться." } },
        { "La sauvegarde ne correspond plus à la maison.", new[] { "This save no longer matches the house.", "Сохранение не подходит к этому дому." } },
        { "Nouvelle partie", new[] { "New game", "Новая игра" } },
        { "Continuer", new[] { "Continue", "Продолжить" } },
        { "Tu peux tous les obtenir !", new[] { "You can earn them all!", "Все можно получить!" } },
        { "à débloquer", new[] { "locked", "не открыто" } },
        { "Indices", new[] { "Hints", "Подсказки" } },
        { "Verre du cadran", new[] { "Dial glass", "Стекло циферблата" } },
        { "Le cadran est protégé par un verre. Il faudrait le découper.", new[] { "The dial is covered by a pane of glass. I'd have to cut it out.", "Циферблат закрыт стеклом. Его нужно вырезать." } },
        { "Tu découpes le verre du cadran avec le coupe-verre.", new[] { "You cut out the dial's glass with the glass cutter.", "Ты вырезаешь стекло циферблата стеклорезом." } },
        { "Tu prends le fusible.", new[] { "You take the fuse.", "Ты берёшь предохранитель." } },
        { "Tu remets le verre en place. Attention, c'est fragile.", new[] { "You put the glass back. Careful, it's fragile.", "Ты ставишь стекло на место. Осторожно, оно хрупкое." } },
        { "Le cadran est vide.", new[] { "The dial is empty.", "Циферблат пуст." } },
        { "E - découper le verre", new[] { "E - cut the glass", "E - вырезать стекло" } },
        { "E - examiner le cadran", new[] { "E - examine the dial", "E - осмотреть циферблат" } },
        { "E - prendre le fusible", new[] { "E - take the fuse", "E - взять предохранитель" } },
        { "E - remettre le verre", new[] { "E - put the glass back", "E - вернуть стекло" } },
        { "Crochet", new[] { "Hook", "Крюк" } },
        { "Bâton à crochet", new[] { "Hooked stick", "Палка с крюком" } },
        { "E - assembler le bâton", new[] { "E - assemble the stick", "E - собрать палку" } },
        { "Il me faut un manche en bois, un crochet et de la colle.", new[] { "I need a wooden handle, a hook and some glue.", "Мне нужны деревянная ручка, крюк и клей." } },
        { "Tu colles le crochet au bout du manche. Le pot de colle se brise.", new[] { "You glue the hook to the end of the handle. The glue pot shatters.", "Ты приклеиваешь крюк к концу ручки. Банка с клеем разбивается." } },
        { "Le bâton est déjà prêt.", new[] { "The stick is already done.", "Палка уже готова." } },
        { "Fusible", new[] { "Fuse", "Предохранитель" } },
        { "E - reposer", new[] { "E - put back", "E - положить на место" } },
        { "Reposé :", new[] { "Put back:", "Положено на место:" } },
        { "La trappe est maintenue par un crochet. Il me faudrait un bâton.", new[] { "The hatch is held shut by a hook. I would need a stick.", "Люк удерживается крючком. Мне нужна палка." } },
        { "Tu décroches la trappe avec le bâton.", new[] { "You unhook the hatch with the stick.", "Ты снимаешь люк с крючка палкой." } },
        { "Le boîtier est fermé par des vis.", new[] { "The box is held shut by screws.", "Щиток закрыт на винты." } },
        { "Referme d'abord le boîtier.", new[] { "Close the box first.", "Сначала закрой щиток." } },
        { "Il me faudrait un tournevis.", new[] { "I would need a screwdriver.", "Мне нужна отвёртка." } },
        { "Vis retirée.", new[] { "Screw removed.", "Винт вывернут." } },
        { "Vis remise.", new[] { "Screw put back.", "Винт закручен." } },
        { "E - dévisser", new[] { "E - unscrew", "E - выкрутить" } },
        { "E - revisser", new[] { "E - screw back in", "E - закрутить" } },
        { "Il manque un fusible.", new[] { "A fuse is missing.", "Не хватает предохранителя." } },
        { "Fusible placé.", new[] { "Fuse inserted.", "Предохранитель вставлен." } },
        { "Fusible retiré.", new[] { "Fuse removed.", "Предохранитель вынут." } },
        { "E - placer un fusible", new[] { "E - insert a fuse", "E - вставить предохранитель" } },
        { "E - retirer le fusible", new[] { "E - remove the fuse", "E - вынуть предохранитель" } },
        { "E - ouvrir la trappe", new[] { "E - open the hatch", "E - открыть люк" } },
        { "E - fermer la trappe", new[] { "E - close the hatch", "E - закрыть люк" } },
        { "Pas assez d'Internet pour appeler.", new[] { "Not enough Internet to make a call.", "Недостаточно интернета для звонка." } },
        // Menu pause et succès
        { "Pause", new[] { "Pause", "Пауза" } },
        { "Reprendre", new[] { "Resume", "Продолжить" } },
        { "Sous-titres", new[] { "Subtitles", "Субтитры" } },
        { "Volume", new[] { "Volume", "Громкость" } },
        { "Sensibilité de la souris", new[] { "Mouse sensitivity", "Чувствительность мыши" } },
        { "Touches", new[] { "Controls", "Управление" } },
        { "Succès", new[] { "Achievements", "Достижения" } },
        { "Quitter le jeu", new[] { "Quit the game", "Выйти из игры" } },
        { "Confirmer : quitter le jeu ?", new[] { "Confirm: quit the game?", "Подтвердить выход из игры?" } },
        { "Retour", new[] { "Back", "Назад" } },
        { "P ou Échap : reprendre", new[] { "P or Esc: resume", "P или Esc: продолжить" } },
        { "Succès débloqué", new[] { "Achievement unlocked", "Достижение получено" } },
        { "Succès caché : à découvrir.", new[] { "Hidden achievement: yet to be discovered.", "Скрытое достижение: предстоит найти." } },
        { "Z Q S D / flèches : marcher", new[] { "W A S D / arrows: walk", "W A S D / стрелки: ходить" } },
        { "Souris : regarder", new[] { "Mouse: look around", "Мышь: осмотреться" } },
        { "C (maintenir) : s'accroupir", new[] { "C (hold): crouch", "C (удерживать): присесть" } },
        { "E : utiliser, ramasser, ouvrir", new[] { "E: use, pick up, open", "E: использовать, взять, открыть" } },
        { "P ou Échap : pause et options", new[] { "P or Esc: pause and options", "P или Esc: пауза и настройки" } },
        { "Album photo : A / D pour tourner les pages, F pour prendre la clé", new[] { "Photo album: A / D to turn pages, F to take the key", "Фотоальбом: A / D — листать, F — взять ключ" } },
        // Qualité graphique (F10)
        { "Qualité graphique : Élevée", new[] { "Graphics quality: High", "Качество графики: высокое" } },
        { "Qualité graphique : Moyenne", new[] { "Graphics quality: Medium", "Качество графики: среднее" } },
        { "Qualité graphique : Basse", new[] { "Graphics quality: Low", "Качество графики: низкое" } },
        { "F10 : changer la qualité graphique", new[] { "F10: change graphics quality", "F10: изменить качество графики" } },
        // Album photo de Piotrov, clé de l'atelier
        { "E - feuilleter l'album", new[] { "E - leaf through the album", "E - листать альбом" } },
        { "F : prendre la clé", new[] { "F: take the key", "F: взять ключ" } },
        { "A / D ou flèches : tourner les pages   |   E : refermer", new[] { "A / D or arrows: turn the pages   |   E: close", "A / D или стрелки: листать   |   E: закрыть" } },
        { "Clé de l'atelier", new[] { "Workshop key", "Ключ от мастерской" } },
        { "L'atelier est fermé à clé.", new[] { "The workshop is locked.", "Мастерская заперта на ключ." } },
        // Clés qui se cassent, miroir de la salle de bain, post-it, perron
        { "La clé s'est cassée.", new[] { "The key broke.", "Ключ сломался." } },
        { "Clé de la salle des outils", new[] { "Tool room key", "Ключ от инструментальной" } },
        { "Clé de la porte d'entrée", new[] { "Front door key", "Ключ от входной двери" } },
        { "La salle des outils est fermée à clé.", new[] { "The tool room is locked.", "Инструментальная заперта на ключ." } },
        { "Tu déverrouilles la porte d'entrée.", new[] { "You unlock the front door.", "Ты отпираешь входную дверь." } },
        { "Le miroir est vissé au mur.", new[] { "The mirror is screwed to the wall.", "Зеркало привинчено к стене." } },
        { "Referme d'abord le miroir.", new[] { "Close the mirror first.", "Сначала закрой зеркало." } },
        { "E - ouvrir le miroir", new[] { "E - open the mirror", "E - открыть зеркало" } },
        { "E - fermer le miroir", new[] { "E - close the mirror", "E - закрыть зеркало" } },
        { "Une clé était cachée derrière le miroir.", new[] { "A key was hidden behind the mirror.", "За зеркалом был спрятан ключ." } },
        { "Veuillez réparer l'Internet.", new[] { "Please repair the Internet.", "Почините интернет, пожалуйста." } },
        // Portes
        { "C'est verrouillé.", new[] { "It's locked.", "Заперто." } },
        { "La porte d'entrée est fermée à clé.", new[] { "The front door is locked.", "Входная дверь заперта на ключ." } },
        { "La porte d'entrée s'est refermée. Elle est fermée à clé.", new[] { "The front door closed behind me. It's locked.", "Входная дверь захлопнулась. Она заперта на ключ." } },

        // Limites de la zone
        { "Papa m'attend dans la voiture.", new[] { "Dad is waiting for me in the car.", "Папа ждёт меня в машине." } },
        { "Il fait trop sombre... je ne devrais pas m'éloigner davantage de la maison.", new[] { "It's too dark... I shouldn't go any farther from the house.", "Слишком темно… не стоит уходить дальше от дома." } },

        // Piotrov t'a vu
        { "PIOTROV T'A VU", new[] { "PIOTROV SAW YOU", "ПЁТРОВ ТЕБЯ УВИДЕЛ" } },
        { "R : recommencer", new[] { "R: restart", "R: начать заново" } },

        // Téléphone
        { "Numéros utiles", new[] { "Useful numbers", "Полезные номера" } },
        { "Pompiers", new[] { "Fire brigade", "Пожарная" } },
        { "Milice (police)", new[] { "Militia (police)", "Милиция (полиция)" } },
        { "Secours (ambulance)", new[] { "Ambulance", "Скорая помощь" } },
        { "Maman :", new[] { "Mom:", "Мама:" } },
        { "Tonalité… composez un numéro", new[] { "Dial tone… dial a number", "Гудок… наберите номер" } },
        { "Ça sonne…", new[] { "Ringing…", "Идут гудки…" } },
        { "On a raccroché.", new[] { "They hung up.", "Бросили трубку." } },
        { "Effacer", new[] { "Clear", "Стереть" } },
        { "Appeler", new[] { "Call", "Позвонить" } },
        { "Raccrocher", new[] { "Hang up", "Повесить трубку" } },
        { "Clique sur le cadran ou tape les chiffres  ·  Retour arrière : effacer  ·  Entrée : appeler  ·  Échap : raccrocher",
          new[] { "Click the dial or type the digits  ·  Backspace: clear  ·  Enter: call  ·  Esc: hang up",
                  "Нажимай на диск или набирай цифры  ·  Backspace: стереть  ·  Enter: позвонить  ·  Esc: повесить трубку" } },
    };

    // Noms des personnages : { anglais, russe }
    static readonly Dictionary<string, string[]> NOMS = new Dictionary<string, string[]>
    {
        { "Maman", new[] { "Mom", "Мама" } },
        { "Papa", new[] { "Dad", "Папа" } },
        { "Vadim", new[] { "Vadim", "Вадим" } },
        { "Piotrov", new[] { "Piotrov", "Пётров" } },
        { "Pompiers", new[] { "Fire brigade", "Пожарная" } },
        { "Milice", new[] { "Militia", "Милиция" } },
        { "Secours", new[] { "Ambulance", "Скорая" } },
        { "Stepan", new[] { "Stepan", "Степан" } },
        { "Opératrice", new[] { "Operator", "Оператор" } },
    };

    /// <summary>Sous-titre (ou texte d'interface) dans la langue choisie. Le paramètre est le texte FRANÇAIS.</summary>
    public static string Sous(string francais)
    {
        if (string.IsNullOrEmpty(francais)) return francais;
        LangueId l = Courante;
        if (l == LangueId.Francais) return francais;

        var r = Dialogues.Trouver(francais);
        if (r != null)
        {
            string t = l == LangueId.Russe ? r.ru : r.en;
            return string.IsNullOrEmpty(t) ? francais : t;
        }
        string[] x;
        if (UI.TryGetValue(francais, out x)) return x[l == LangueId.Russe ? 1 : 0];
        return francais;
    }

    /// <summary>Même chose que Sous : pour tous les textes d'interface (boutons, messages, étiquettes).</summary>
    public static string T(string francais)
    {
        return Sous(francais);
    }

    /// <summary>Nom du personnage dans la langue choisie. Le paramètre est le nom FRANÇAIS (« Maman »).</summary>
    public static string Nom(string locuteur)
    {
        if (string.IsNullOrEmpty(locuteur)) return locuteur;
        LangueId l = Courante;
        if (l == LangueId.Francais) return locuteur;
        string[] x;
        if (NOMS.TryGetValue(locuteur, out x)) return x[l == LangueId.Russe ? 1 : 0];
        return locuteur;
    }
}
