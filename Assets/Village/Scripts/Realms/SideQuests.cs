using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Character;
using Village.Combat;
using Village.Life;
using Village.Player;
using Village.Spirits;
using Village.Plus;
using Village.UI;

namespace Village.Realms
{
    public enum QuestKind { Apporter, Vaincre, Capturer, Especes, Boss, Donjon, Visiter, Livrer, Yokai, Construire, Explorer }

    /// <summary>Une quête secondaire.</summary>
    public class SideQuest
    {
        public string id, giver, title, ask, done;
        public QuestKind kind;
        public ItemId item;        // Apporter
        public int amount = 1;     // combien (ou le numéro du monde, du grand ennemi)
        public string target;      // Vaincre, Capturer : une espèce ou un monde (null = n'importe où) ; Livrer : à qui
        public string mid;         // Livrer : ce que dit celui qui reçoit
        public BuildingId building; // Construire
        // La récompense
        public int coins, armor = -1, extraAmount;
        public ItemId gear, extra;
    }

    /// <summary>Un personnage qui donne des quêtes, tient une boutique, ou les deux.</summary>
    public class Giver
    {
        public string id, name, role, world, sheet;
        public Color tint = Color.white;
        public Vector2 spot;       // dans son monde, en cases ; au village : autour de la place
        public string hello;
        public string[] lines;
        public int since;          // il n'arrive qu'à partir de cette quête de l'histoire (0 = dès le début)
    }

    /// <summary>
    /// Les personnages qu'on croise et leurs quêtes.
    /// - Ceux de la grande histoire (« since ») arrivent peu à peu, puis passent à tour de rôle.
    /// - Au village : Yoru le passeur, toujours là, et six voyageurs. L'un d'eux passe chaque jour
    ///   (et ceux dont la quête est prête à rendre sont toujours là).
    /// - Dans la mine : Dosan, le vieux mineur. Au volcan : Homura, la forgeronne des cendres.
    /// - Dans la mer : Nami, Isao, Nagi et Shiho.
    /// - Dans les mondes : Iwao, Yuna et Sōgen à la montagne ; Kaito-9, Nova, Mei, le docteur Rin et Pixel en ville.
    /// </summary>
    public class SideQuests : MonoBehaviour
    {
        static SideQuests instance;
        static Color Hex(string h) => PixelCanvas.Hex(h);

        public static readonly Giver[] Givers =
        {
            new Giver { id = "yoru", name = "Yoru", role = "passeur des mondes", world = "village", sheet = "Monk2", tint = Hex("c8b4ff"), spot = new Vector2(8.5f, -4.5f),
                hello = "« Tu me vois ? Bien. Beaucoup passent devant moi sans me voir. Je suis Yoru. J'emmène les gens ailleurs : la montagne, une ville qui brille, des lieux sans nom… Tiens, prends ce sifflet. Souffle dedans (touche G), et le chemin s'ouvrira. »",
                lines = new[] { "« On ne se perd jamais entre les mondes. On arrive juste ailleurs que prévu. »", "« Le temps s'arrête ici quand tu es là-bas. Tes radis ne t'en voudront pas. »", "« Ton renard connaît le chemin. Il l'a fait dans l'autre sens, il y a très longtemps. »", "« Prends des talismans. On en a toujours un de moins que ce qu'il faudrait. »" } },
            new Giver { id = "tama", name = "Tama", role = "colporteuse", world = "village", sheet = "Woman", tint = Hex("ffe8d0"),
                hello = "« Pfiou, quelle route ! Moi c'est Tama. Je vends un peu de tout, je collectionne le reste. Tu as l'air débrouillard, toi… »",
                lines = new[] { "« Mon sac pèse plus lourd que moi. Je n'ai jamais osé regarder au fond. »", "« Dans le village d'à côté, ils n'ont pas de renard. Ils sont très jaloux. »" } },
            new Giver { id = "goro", name = "Gorō", role = "chasseur d'esprits", world = "village", sheet = "Hunter",
                hello = "« Gorō. Chasseur. Enfin… je les calme, je ne leur fais pas de mal. Il y a des créatures ensorcelées dans les autres mondes. Tu te bats ? »",
                lines = new[] { "« Une créature rose, c'est une créature ensorcelée. Elle se sentira mieux après. »", "« Regarde le rouge au sol. Puis ne sois plus dessus. Voilà, tu sais tout. »" } },
            new Giver { id = "mizuki", name = "Mizuki", role = "herboriste", world = "village", sheet = "Princess",
                hello = "« Oh, bonjour ! Je suis Mizuki, je prépare des remèdes. Fais attention, mon panier mord un peu. »",
                lines = new[] { "« Une fleur de lune se cueille en chuchotant. Sinon elle boude. »", "« J'ai un remède contre tout, sauf contre le lundi. »" } },
            new Giver { id = "kenzo", name = "Kenzo", role = "samouraï errant", world = "village", sheet = "Samurai",
                hello = "« Je suis Kenzo. Je cherche un adversaire à ma taille depuis onze ans. Toi, peut-être ? Commence par me montrer ce que tu vaux. »",
                lines = new[] { "« Une bonne lame ne coupe pas. Elle décide. »", "« La hache ? Trop lente, dit-on. Jusqu'à ce qu'elle arrive. »", "« Lance pour la distance, faux pour la foule, hache pour les têtes dures. »" } },
            new Giver { id = "ayame", name = "Ayame", role = "peintre", world = "village", sheet = "Villager3",
                hello = "« Ne bouge plus ! … Voilà. J'avais besoin de ta couleur. Je suis Ayame, je peins les endroits où je n'ai pas le courage d'aller. »",
                lines = new[] { "« Le plus dur, dans un paysage, c'est de savoir quoi laisser dehors. »", "« Décris-moi le bleu de là-bas. Non, pas avec tes mains. »" } },
            new Giver { id = "baku", name = "Professeur Baku", role = "savant des créatures", world = "village", sheet = "Master",
                hello = "« Fascinant, fascinant ! Professeur Baku. J'écris l'encyclopédie complète des créatures. Pour l'instant, j'ai la couverture. Tu m'aiderais ? »",
                lines = new[] { "« Une créature épuisée se laisse capturer bien plus facilement. Moi aussi, d'ailleurs. »", "« On dit qu'un phénix niche à la montagne, et qu'un dragon d'eau dort dans le monde sauvage. »", "« Boulotte : taille, 14 centimètres. Ambition : aucune. J'adore. »" } },

            // Ceux que l'histoire amène au village
            new Giver { id = "shiori", name = "Shiori", role = "lectrice des stèles", world = "village", sheet = "Shiori", since = 22,
                hello = "« Chut. Je lis ton puits. »",
                lines = new[] { "« Le papier croit. La pierre sait. »", "« J'ai relu le panneau du village. Il y a une faute. Elle est charmante. »", "« Si je disparais trois jours, c'est que j'ai trouvé un bon caillou. »" } },
            new Giver { id = "akari", name = "Akari", role = "apprentie gardienne", world = "village", sheet = "Akari", since = 22,
                hello = "« Chef ! Enfin, pas chef. Maître ? … Salut ! »",
                lines = new[] { "« Aujourd'hui : cent coups d'épée, et une sieste. J'ai commencé par la sieste. »", "« Kurama m'a laissé toucher une queue. UNE. C'est un honneur. »", "« Quand je serai gardienne, je planterai un cerisier. »" } },
            new Giver { id = "botan", name = "Botan", role = "jardinier géant", world = "village", sheet = "Botan", since = 25,
                hello = "« Bonjour. Attention où tu marches, il y a une pâquerette. »",
                lines = new[] { "« Les oiseaux me prennent pour un arbre. Je ne dis rien. Ça leur ferait de la peine. »", "« Une graine, c'est une promesse qui a de la terre sur la tête. »", "« Chut. Les radis dorment. »" } },
            new Giver { id = "mikan", name = "Mikan", role = "terrible petit oni", world = "village", sheet = "Mikan", since = 37,
                hello = "« BOUH ! … T'as eu peur ? Un peu ? Dis oui. »",
                lines = new[] { "« J'ai porté TROIS bûches ! Et une tortue ! Elle voulait descendre. »", "« J'ai appris un mot : « succulent ». C'est comme bon, mais avec un chapeau. »", "« Les vrais oni mangent des cailloux. Moi j'ai essayé. Je préfère les radis. »" } },
            new Giver { id = "kuro", name = "Kuro", role = "ancien rival", world = "village", sheet = "Kuro", since = 47,
                hello = "« … Salut. »",
                lines = new[] { "« Je ne souris pas. C'est le soleil. »", "« Ton renard m'a mis une couverture, cette nuit. Ne lui dis pas que je le sais. »", "« Une libellule s'est posée sur mon épaule, ce matin. Voilà. C'est tout. »" } },
            new Giver { id = "umi", name = "Umi", role = "musicienne de passage", world = "village", sheet = "Umi", since = 47,
                hello = "« Attends, finis ta phrase en do. Voilà. Bonjour ! »",
                lines = new[] { "« Ce village est en la majeur. Sauf Genzo. Genzo est une percussion. »", "« Je suis de passage depuis longtemps. C'est ma façon de rester. »" } },
            new Giver { id = "sora", name = "Sora", role = "celui qui est rentré", world = "village", sheet = "Sora", since = 59,
                hello = "« Bonjour. Je m'appelle Sora. … Pardon, j'aime bien le dire. »",
                lines = new[] { "« Petit feu dort sur mes pieds. Je ne peux plus bouger. Je suis très heureux. »", "« J'ai refait de la soupe. Tout le monde l'a finie. Tout le monde a bu beaucoup d'eau. »", "« Il y avait une grenouille près du puits. Je suis passé par les toits. »" } },

            new Giver { id = "yukime", name = "Yukime", role = "enfant des neiges", world = "montagne", sheet = "Yukime", spot = new Vector2(38.5f, 23.2f), since = 30,
                hello = "« T'es revenu ! Regarde, j'ai fait un bonhomme. C'est toi. Il a pas de jambes, mais c'est toi. »",
                lines = new[] { "« Maman dit que la neige, c'est le ciel qui fait un câlin. »", "« J'ai prêté un flocon à Sōgen. Il a dit qu'il me le rendrait dans cent ans. »" } },
            new Giver { id = "renji", name = "Renji", role = "coursier", world = "ville", sheet = "Renji", spot = new Vector2(27f, 7.6f), since = 37,
                hello = "« Yo ! Pas le temps ! … Bon, d'accord, dix secondes. »",
                lines = new[] { "« Le secret, c'est les semelles. Et la panique. Surtout la panique. »", "« J'ai livré une pizza à un nuage, une fois. Pourboire nul. »" } },
            new Giver { id = "aiko", name = "Aiko", role = "archiviste", world = "ville", sheet = "Aiko", spot = new Vector2(26f, 34.6f), since = 39,
                hello = "« Bonjour. C'est notre 1re conversation. Elle sera bien notée. »",
                lines = new[] { "« Je me souviens de tout. Même de ce que tu n'as pas encore dit. C'était drôle. »", "« Dans les archives, il y a un mot d'excuse avec sept fautes. C'est le document le plus consulté de la ville. »" } },
            new Giver { id = "tetsu", name = "Tetsu", role = "chef de chantier", world = "ville", sheet = "Tetsu", spot = new Vector2(54.2f, 19.4f), since = 40,
                hello = "« TON CASQUE ! Ah, non, c'est tes cheveux. »",
                lines = new[] { "« Mon arrière-arrière-arrière-grand-père était forgeron. Dans un village. Il tapait fort, paraît-il. »", "« Un mur droit, c'est du respect pour celui qui dort derrière. »" } },

            new Giver { id = "yoru2", name = "Yoru", role = "passeur des mondes", world = "carrefour", sheet = "Monk2", tint = Hex("c8b4ff"), spot = new Vector2(16.5f, 6.5f),
                hello = "« Te voilà au carrefour. Chaque portail garde une place pour toi. »",
                lines = new[] { "« Tout à gauche, la mine, puis la neige, la ville, la mer au milieu, les donjons, et la forêt sauvage. Tu ne peux pas te tromper. Enfin, si. Mais ce sera beau. »", "« Les donjons changent de chanson à chaque visite. Écoute bien. »" } },

            new Giver { id = "iwao", name = "Iwao", role = "gardien du refuge", world = "montagne", sheet = "OldMan2", spot = new Vector2(12f, 13.6f),
                hello = "« Entre, entre, tu vas geler ! Iwao, gardien du refuge. Trempe-toi dans la source, juste en bas : elle répare tout, même l'humeur. »",
                lines = new[] { "« La glace éternelle repousse en une nuit. Ne me demande pas comment. »", "« Les loups blancs ne sont pas méchants. Les roses, si. »" } },
            new Giver { id = "yuna", name = "Yuna", role = "forgeronne des cimes", world = "montagne", sheet = "Villager5", spot = new Vector2(17.6f, 14.9f),
                hello = "« Yuna. Je forge le fer qui tombe du ciel. Plus c'est tombé de haut, plus c'est solide. Regarde mes modèles, si tu veux. »",
                lines = new[] { "« Trois pièces de la même famille, et l'armure se réveille. Cinq, et elle chante. »", "« Mon marteau s'appelle Pierre. Parce qu'il est en fer. C'est de l'humour de forge. »" } },
            new Giver { id = "sogen", name = "Sōgen", role = "ermite du lac", world = "montagne", sheet = "OldMan3", spot = new Vector2(37f, 21.5f),
                hello = "« … Ah. Quelqu'un. Ça doit faire… quel siècle sommes-nous ? Peu importe. Assieds-toi. Je suis Sōgen. »",
                lines = new[] { "« Le lac est gelé, mais il n'est pas endormi. Écoute. »", "« Là-haut, Ryūzan ne garde pas un trésor. Il garde un souvenir. Le trésor est en plus. »" } },

            new Giver { id = "kaito", name = "Kaito-9", role = "armurier de Néo-Kaze", world = "ville", sheet = "Samurai", tint = Hex("a8f0ff"), spot = new Vector2(19.2f, 12.72f),
                hello = "« Bienvenue chez Lame & Néon. Je suis Kaito, neuvième du nom. Les huit autres étaient des prototypes. Apporte les pièces, je monte l'arme. »",
                lines = new[] { "« Satisfait ou désintégré. C'est une blague. Nous sommes assurés. »", "« Le canon à plasma explose. C'est dans la notice. Page un. En rouge. »" } },
            new Giver { id = "mei", name = "Mei", role = "cuisinière de rue", world = "ville", sheet = "Village6", spot = new Vector2(24.6f, 12.72f),
                hello = "« Nouilles chaudes ! Nouilles lumineuses ! Je suis Mei. Non, elles ne brillent pas après. Enfin, presque pas. »",
                lines = new[] { "« Ma grand-mère cuisinait au feu de bois. Moi, au néon. Elle aurait adoré. »" } },
            new Giver { id = "nova", name = "Nova", role = "récupératrice", world = "ville", sheet = "Villager2", tint = Hex("ffe0a8"), spot = new Vector2(29.5f, 12.72f),
                hello = "« Salut ! Nova. Ce que la ville jette, je le revends. Même à la ville. Tu as quelque chose à échanger ? »",
                lines = new[] { "« Les chantiers de l'est, c'est une mine d'or. Enfin, de circuits. Fais gaffe aux robots roses. »" } },
            new Giver { id = "rin", name = "Docteur Rin", role = "chercheuse", world = "ville", sheet = "Villager6", tint = Hex("e8f4ff"), spot = new Vector2(38.5f, 12.72f),
                hello = "« Docteur Rin, laboratoire d'énergie. Ne touche à rien. … Trop tard. Bon, puisque tu es là, j'ai besoin de bras. »",
                lines = new[] { "« Le Titan-9 devait construire des ponts. Puis quelqu'un a mis à jour son logiciel un vendredi soir. »", "« Les Méduvolts mangent la lumière. J'en ai une au plafond du labo. Elle s'appelle Plafonnier. »" } },
            new Giver { id = "pixel", name = "Pixel", role = "enfant de la ville", world = "ville", sheet = "Boy", spot = new Vector2(22f, 33.5f),
                hello = "« Waaah, une vraie épée ! T'es un vrai de l'ancien temps ? Moi c'est Pixel ! Dis, dis, t'as un robot ? »",
                lines = new[] { "« J'ai vu un chat qui clignote ! Personne me croit. »", "« Quand je serai grand, je serai un drone. »" } },

            new Giver { id = "nami", name = "Nami", role = "gardienne des perles", world = "mer", sheet = "Woman", tint = Hex("b8f4ff"), spot = new Vector2(15.6f, 14.4f),
                hello = "« Un visiteur avec des pieds ! Ça faisait longtemps. Je suis Nami. J'habite ce coquillage, et je soigne tout ce qui nage. Tes créatures aussi, si elles sont fatiguées. »",
                lines = new[] { "« Une perle, c'est un grain de sable à qui on a laissé le temps. »", "« Ici, on ne dit pas « au revoir ». On dit « à la prochaine vague ». »", "« Le loyer est parfait. Le précédent locataire était un bernard-l'ermite. Très propre. »" } },
            new Giver { id = "isao", name = "Isao", role = "vieux pêcheur", world = "mer", sheet = "OldMan", tint = Hex("d8f0e0"), spot = new Vector2(32.4f, 9.4f),
                hello = "« Je suis tombé de ma barque il y a trente ans. J'ai trouvé ça joli, alors je suis resté. Isao. Enchanté. »",
                lines = new[] { "« Je ne pêche plus. Je dis bonjour aux poissons, c'est plus long, mais on s'attache. »", "« Ma barque est toujours là-haut. Elle doit se demander ce que je fais. »" } },
            new Giver { id = "nagi", name = "Nagi", role = "petite plongeuse", world = "mer", sheet = "Boy", tint = Hex("a8ffe8"), spot = new Vector2(25.4f, 18.6f),
                hello = "« Attends, je compte ! Cent douze, cent treize… Je retiens ma respiration. Moi c'est Nagi ! … Ah mince. J'ai perdu. »",
                lines = new[] { "« Les Bullotins, si tu leur fais « bouh », ils deviennent énormes. Après ils roulent. »", "« J'ai un ami dans la fosse. Il fait de la lumière. Personne me croit. »" } },
            new Giver { id = "shiho", name = "Shiho", role = "chasseuse d'épaves", world = "mer", sheet = "Villager4", tint = Hex("ffe8c8"), spot = new Vector2(39.4f, 16.6f),
                hello = "« Ne touche pas au mât, il est plus vieux que nous deux. Shiho, chasseuse d'épaves. Ce bateau est parti chercher un monde nouveau. Il l'a trouvé, dans un sens. »",
                lines = new[] { "« Le journal de bord s'arrête à : « Tiens, il y a deux lunes sous l'eau. » »", "« La cargaison ? Du thé. Cette mer est très, très détendue. »" } },

            new Giver { id = "dosan", name = "Dosan", role = "vieux mineur", world = "mine", sheet = "OldMan2", tint = Hex("ffd0a0"), spot = new Vector2(21.4f, 5.2f),
                hello = "« Hé ! De la visite ! Et les mains vides, en plus. Moi c'est Dosan. Quarante ans que je creuse, et pas une fois je n'ai trouvé la sortie. … Je plaisante, elle est derrière toi. Reviens me voir quand tu veux fabriquer quelque chose. »",
                lines = new[] { "« La pierre ouvre le fer. Le fer ouvre l'or. L'or ouvre le diamant. C'est une chanson, mais j'ai oublié l'air. »", "« Les filons repoussent chaque nuit. Je dors à côté, et je n'ai jamais rien entendu. »", "« Au cinquième, il y a quelqu'un. Avec beaucoup, BEAUCOUP de chaussures. »", "« Mets du charbon avec ton minerai. Un peu de noir, ça fait briller. »" } },

            new Giver { id = "homura", name = "Homura", role = "forgeronne des cendres", world = "volcan", sheet = "Woman", tint = Hex("ffb890"), spot = new Vector2(13.8f, 13.8f),
                hello = "« Recule d'un pas. … Voilà, tu étais en train de fondre. Homura. Je campe ici pour la grande forge, à l'est : c'est la dernière qui sait fondre l'acier de lave. Elle ronfle un peu, mais on s'y fait. »",
                lines = new[] { "« Trois pierres de feu, un lingot d'or, un charbon. C'est la recette. Le secret, c'est de ne pas tomber dedans. »", "« Avec l'armure de lave complète, tu peux marcher dans la lave. Sans, non. J'insiste. »", "« La terre fume avant de cracher. Si ça fume sous tes pieds, change de pieds. »", "« Wanyūdō était un seigneur, avant. Il roulait trop vite. Maintenant, il ne sait plus faire que ça. »" } },

            // Les habitants des terres autour du village, et trois voyageurs qui changent de lieu chaque jour (voir Decor/LandLife)
            new Giver { id = "daichi", name = "Daichi", role = "pêcheur du lac", world = "terres", sheet = "OldMan", tint = Hex("d8ecff"), spot = new Vector2(41.6f, 31.8f),
                hello = "« Chut ! … Trop tard, il est parti. Bonjour quand même. Daichi. Je pêche ici depuis que le lac est petit. »",
                lines = new[] { "« Un bon pêcheur a de la patience. Moi, j'ai surtout une bonne chaise. »", "« Le plus gros poisson du lac s'appelle Gérard. On se respecte. »", "« La pluie fait sortir les koïs. Et rentrer les gens. Parfait. »" } },
            new Giver { id = "shizu", name = "Shizu", role = "aubergiste du lac", world = "terres", sheet = "Woman", tint = Hex("ffe0e8"), spot = new Vector2(53.4f, 31.8f),
                hello = "« Entre, entre ! Enfin, reste dehors, j'ai lavé le sol. Je suis Shizu. J'ai de la soupe, et beaucoup trop de bols. »",
                lines = new[] { "« Une chambre avec vue sur le lac. L'autre a vue sur Daichi. Elle est moins chère. »", "« Les voyageurs arrivent fatigués et repartent bavards. C'est la soupe. »" } },
            new Giver { id = "takeo", name = "Takeo", role = "artisan du bambou", world = "terres", sheet = "OldMan3", tint = Hex("e4ffd0"), spot = new Vector2(-39.6f, 32.8f),
                hello = "« Takeo. Je fais tout en bambou. La maison ? En pierre. C'est une longue histoire, et elle brûle à la fin. »",
                lines = new[] { "« Le bambou pousse d'un mètre par jour. J'ai oublié mon chapeau dessus, une fois. »", "« Tape trois fois sur un bambou. S'il répond, pars. »" } },
            new Giver { id = "haruko", name = "Haruko", role = "gardienne du verger", world = "terres", sheet = "Villager3", tint = Hex("ffd8e4"), spot = new Vector2(45.2f, -37.4f),
                hello = "« Tu viens pour les cerisiers ? Ils sont contents d'avoir de la visite. Je suis Haruko. Je leur fais la conversation. »",
                lines = new[] { "« Celui du fond est timide. Regarde-le de côté. »", "« Trois rangs, quatre arbres par rang. Ma grand-mère aimait compter. »" } },
            new Giver { id = "seiran", name = "Seiran", role = "ermite", world = "terres", sheet = "Monk", tint = Hex("e0d8ff"), spot = new Vector2(-53f, -42.4f),
                hello = "« Vingt ans de silence. Et voilà. Tu m'as fait dire bonjour. … Ça fait du bien, en fait. »",
                lines = new[] { "« Les statues attendent quelqu'un. Je leur ai demandé qui. Elles attendent aussi la réponse. »", "« Le vide est plein de choses. Surtout de poussière. »" } },
            new Giver { id = "kinu", name = "Kinu", role = "maîtresse des bains", world = "terres", sheet = "Villager5", tint = Hex("d8fff4"), spot = new Vector2(-49.2f, -19.8f),
                hello = "« Bienvenue aux bains ! Règle numéro un : on se lave avant. Règle numéro deux : on ne saute pas dedans. Je suis Kinu. »",
                lines = new[] { "« L'eau vient du ventre de la montagne. Elle digère, elle aussi. »", "« Un oni vient tous les mardis. Très poli. Il plie sa serviette. »" } },
            new Giver { id = "hanae", name = "Hanae", role = "fleuriste", world = "terres", sheet = "Princess", tint = Hex("ffe6f4"), spot = new Vector2(-14.2f, 41.2f),
                hello = "« Attention, tu marches sur Marguerite ! … Non, c'est bon, elle dit que ça va. Moi c'est Hanae. »",
                lines = new[] { "« Les fleurs de lune s'ouvrent quand on leur dit un secret. Il ne m'en reste plus beaucoup. »", "« Les abeilles travaillent pour moi. Enfin, elles ne sont pas au courant. »" } },
            new Giver { id = "bunta", name = "Bunta", role = "marchand du camp", world = "terres", sheet = "Hunter", tint = Hex("ffe8c0"), spot = new Vector2(13.4f, -47.4f),
                hello = "« Approche, approche ! Bunta, commerce et bonnes affaires ! Mon étalage change tous les jours. Mes blagues, non. »",
                lines = new[] { "« Tout est d'origine. Je ne dis pas laquelle. »", "« J'ai vendu un parapluie à un yokai parapluie. Le sommet de ma carrière. »" } },
            new Giver { id = "ran", name = "Ran", role = "cuisinière du camp", world = "terres", sheet = "Villager4", tint = Hex("fff0d0"), spot = new Vector2(2.6f, -47.2f),
                hello = "« Assieds-toi ! Tu es trop maigre. Je dis ça à tout le monde. Ran, cuisinière des chemins. »",
                lines = new[] { "« Le secret, c'est le feu de camp. Et de ne pas tomber dedans. »", "« Un voyageur qui mange bien raconte mieux. »" } },
            new Giver { id = "itsuki", name = "Itsuki", role = "gardien des portes", world = "terres", sheet = "Samurai", tint = Hex("ffd0c8"), spot = new Vector2(46.6f, -0.3f),
                hello = "« Halte ! Non, pardon, l'habitude. Passe. Je suis Itsuki, je garde les portes rouges. De quoi ? On ne me l'a pas dit. »",
                lines = new[] { "« Cinq portes. La nuit, parfois, j'en compte six. »", "« Si tu passes sous les portes à reculons, il ne se passe rien. J'ai vérifié longtemps. »" } },
            new Giver { id = "momo", name = "Momo", role = "petite messagère", world = "terres", sheet = "Boy", tint = Hex("fff4c8"), spot = new Vector2(0f, 0f),
                hello = "« T'as une lettre ? Non ? Tu veux en envoyer une ? Moi c'est Momo ! Je cours plus vite que les nouvelles ! »",
                lines = new[] { "« J'ai fait le tour de toutes les terres en un jour ! J'ai des ampoules, tu veux voir ? »", "« Demain, je serai ailleurs. Aujourd'hui, je suis là. C'est pratique, les jours. »" } },
            new Giver { id = "fumio", name = "Fumio", role = "conteur errant", world = "terres", sheet = "OldMan2", tint = Hex("dce0ff"), spot = new Vector2(0f, 0f),
                hello = "« Assieds-toi, j'ai une histoire. Elle commence par quelqu'un qui s'assoit. Je suis Fumio. »",
                lines = new[] { "« On dit que le lac est né d'une larme de dragon. Le dragon dit qu'il avait un moucheron dans l'œil. »", "« On dit que les portes rouges mènent là où on a oublié ses clés. »", "« On dit que les statues bougent d'un pas tous les cent ans. Elles sont très en avance. »" } },
            new Giver { id = "ryota", name = "Ryota", role = "forgeron ambulant", world = "terres", sheet = "Villager6", tint = Hex("ffdcc8"), spot = new Vector2(0f, 0f),
                hello = "« Une lame émoussée, c'est une cuillère. Fais voir ton équipement. Ryota, forgeron des chemins ! »",
                lines = new[] { "« Mon enclume pèse cent kilos. Je la porte. Non, je n'ai plus de dos. »", "« Les yokai évitent ton village. Par ici, ils évitent surtout mes marteaux. »" } },
            new Giver { id = "minato", name = "Minato", role = "gardien du port", world = "terres", sheet = "Villager2", tint = Hex("d0ecff"), spot = new Vector2(109f, 5.6f),
                hello = "« Bienvenue au port ! Il n'y a plus de bateau. Enfin, il y en a un, j'habite dedans. Minato. »",
                lines = new[] { "« La mer, c'est un lac qui a de l'ambition. »", "« Les mouettes m'ont volé mon déjeuner. On a négocié. J'ai perdu. »", "« Le corail s'échoue après les tempêtes. Sers-toi, mais laisse-en un peu. »" } },
            new Giver { id = "kaede", name = "Kaede", role = "balayeuse de feuilles", world = "terres", sheet = "Woman", tint = Hex("ffd0b0"), spot = new Vector2(107.6f, 102.4f),
                hello = "« Attention, je viens de balayer ! … Voilà, c'est à refaire. C'est toujours à refaire. Je suis Kaede. »",
                lines = new[] { "« Une feuille tombe, j'en balaie une. On est à égalité depuis douze ans. »", "« Rouge, orange, jaune. Le vert, ici, c'est une rumeur. »" } },
            new Giver { id = "yukio", name = "Yukio", role = "gardien du refuge", world = "terres", sheet = "OldMan2", tint = Hex("e8f4ff"), spot = new Vector2(-4f, 112.2f),
                hello = "« Ferme la porte ! … On est dehors ? Ah oui. Alors tant pis. Yukio. Il fait frais, non ? »",
                lines = new[] { "« J'ai un bonhomme de neige pour ami. On s'entend bien jusqu'en avril. »", "« Ici, en avril, il neige aussi. C'est une belle amitié. »" } },
            new Giver { id = "kinoko", name = "Kinoko", role = "cueilleuse de champignons", world = "terres", sheet = "Villager5", tint = Hex("f0d8ff"), spot = new Vector2(-104.4f, 102.4f),
                hello = "« Ne mange pas le rouge. Ni le bleu. Le violet, on ne sait pas, il refuse de répondre. Moi c'est Kinoko ! »",
                lines = new[] { "« La nuit, ils s'allument. Je n'ai jamais payé de lampe. »", "« J'ai dormi sous un champignon. Je me suis réveillée sur un champignon. »" } },
            new Giver { id = "numa", name = "Numa", role = "ami des grenouilles", world = "terres", sheet = "OldMan3", tint = Hex("d8f0c0"), spot = new Vector2(-114.2f, 7.4f),
                hello = "« Chut. Elles dorment. … Non, celle-là réfléchit. Je suis Numa. Pose tes pieds où je pose les miens. »",
                lines = new[] { "« Le marais n'est pas sale. Il est généreux. »", "« J'ai perdu une botte en hiver. Elle est revenue au printemps, avec un locataire. »" } },
            new Giver { id = "rei", name = "Rei", role = "exploratrice", world = "terres", sheet = "Hunter", tint = Hex("d0ffe0"), spot = new Vector2(-92f, -97.8f),
                hello = "« Ne bouge pas. … C'est bon, c'était une feuille. Rei, exploratrice ! Je cherche l'entrée du temple. Depuis deux ans. »",
                lines = new[] { "« J'ai une carte du temple. Elle montre une porte. Pas où. »", "« Dans la jungle, tout a des yeux. Même certaines fleurs. Sois poli. »" } },
            new Giver { id = "sunao", name = "Sunao", role = "marchande du désert", world = "terres", sheet = "Villager6", tint = Hex("ffe8b8"), spot = new Vector2(0.4f, -110f),
                hello = "« De l'ombre ! De l'eau ! Des prix ! Dans cet ordre. Sunao, marchande. Assieds-toi avant de tomber. »",
                lines = new[] { "« Le désert, c'est une plage qui attend encore la mer. »", "« J'ai vu un mirage, hier. Il m'a acheté deux tapis. »" } },
            new Giver { id = "enji", name = "Enji", role = "dernier forgeron des cendres", world = "terres", sheet = "Samurai", tint = Hex("ffc8a8"), spot = new Vector2(103f, -97.6f),
                hello = "« Elle ronfle, hein ? Cette forge, c'est ma grand-mère qui l'a allumée. Personne n'a osé l'éteindre. Enji. »",
                lines = new[] { "« La cendre, c'est le souvenir du feu. Le feu, lui, n'a aucune mémoire. »", "« Ne marche pas sur l'orange. C'est le seul conseil que je donne. Il est très bon. »" } },

            // Les villages de la grande histoire (Story/SagaVillages, Core/BigMap) : chacun n'est là qu'à partir de son acte
            // Kazeno, dans la prairie du sud (acte IX)
            new Giver { id = "fuku", name = "Fuku", role = "doyenne de Kazeno", world = "terres", sheet = "Villager5", tint = Hex("fff2e6"), spot = new Vector2(-7.4f, -171.2f), since = Story.StoryVillages.Kazeno,
                hello = "« Encore des visiteurs ! Entrez, j'ai du thé. Il est chaud, maintenant. Je ne m'en lasse pas. Fuku, pour vous servir. »",
                lines = new[] { "« Un thé trop chaud, c'est un thé qui a des choses à dire. »", "« Goemon m'a écrit sur un papier. Il croit que je ne sais pas. Je l'ai encadré. »", "« Le vent est revenu, et avec lui, les rhumes. On ne peut pas tout avoir. »" } },
            new Giver { id = "goemon", name = "Goemon", role = "meunier de Kazeno", world = "terres", sheet = "Villager2", tint = Hex("f4ecd8"), spot = new Vector2(-16.4f, -167.2f), since = Story.StoryVillages.Kazeno,
                hello = "« Attention, ça tourne ! Ha ! J'adore dire ça. Goemon, meunier. Ma farine rit, maintenant. »",
                lines = new[] { "« Mille ans à pousser un moulin à la main. J'ai des bras de lutteur et un dos de grand-père. »", "« Une galette aux radis ? C'est la spécialité. Depuis la semaine dernière. »", "« Le vent, c'est comme un ami : on ne le voit pas, mais on sait qu'il est là quand le linge sèche. »" } },
            new Giver { id = "haruka", name = "Haru", role = "gardienne du vent", world = "terres", sheet = "Villager3", tint = Hex("e4f4ff"), spot = new Vector2(-0.4f, -165.2f), since = Story.StoryVillages.Kazeno,
                hello = "« Oh ! Bonjour. Pardon, je regardais le ciel. Je m'appelle Haru… je crois. C'est écrit sur ma porte. »",
                lines = new[] { "« Le vent ne m'appartient pas. C'est moi qui lui appartiens. Mais on s'arrange. »", "« Je siffle toujours aussi faux. Le vent s'en fiche, il vient quand même. »", "« Si tu as besoin de moi, siffle dans la plume. Pas trop fort, ça me décoiffe. »" } },
            new Giver { id = "sui", name = "Sui", role = "petite fille de Kazeno", world = "terres", sheet = "Boy", tint = Hex("ffe4e4"), spot = new Vector2(-14.4f, -177.2f), since = Story.StoryVillages.Kazeno,
                hello = "« T'as un cerf-volant ? Non ? Moi j'en ai un ! Enfin, je crois. Je m'appelle Sui ! »",
                lines = new[] { "« Le nœud qui ne casse jamais, c'est un secret. Tout le monde le connaît. »", "« Grande sœur fait monter douze cerfs-volants à la fois. Moi trois. Bientôt quatre. »", "« Kurama court plus vite que le vent. Le vent n'est pas d'accord. »" } },
            new Giver { id = "yasuke", name = "Yasuke", role = "berger de Kazeno", world = "terres", sheet = "Hunter", tint = Hex("e8e0d0"), spot = new Vector2(12.6f, -171.2f), since = Story.StoryVillages.Kazeno,
                hello = "« Hm. Des étrangers. Yasuke, berger. Ne fais pas peur aux moutons, ils ont eu une longue semaine. Un long millénaire, plutôt. »",
                lines = new[] { "« Mes moutons aiment la chanson de Sora. Je ne le lui dirai jamais. »", "« Au printemps, on tond. Tout le monde. Même les gens qui ont l'air pressés. »", "« Pardonner, c'est comme tondre : on y va doucement, sinon on coupe trop court. »" } },
            // Takemura, dans les bambous de l'ouest (acte X)
            new Giver { id = "seijun", name = "Seijun", role = "gardien des mots", world = "terres", sheet = "OldMan3", tint = Hex("f0ece0"), spot = new Vector2(-238.4f, 34.8f), since = Story.StoryVillages.Takemura,
                hello = "« … »  Le vieil homme ne lève pas les yeux. Il trace un trait au pinceau, le regarde, et recommence.",
                lines = new[] { "« Un nom, c'est une maison. Construis-en beaucoup, pour ceux que tu aimes. »", "« Ton trait est trop pressé. Comme toi. Comme tous les héros. »", "« Haru sifflait pendant la leçon. Je le lui reproche depuis mille ans. Ça me tient en forme. »" } },
            new Giver { id = "kaya", name = "Kaya", role = "calligraphe de Takemura", world = "terres", sheet = "Woman", tint = Hex("e8f0e0"), spot = new Vector2(-244.4f, 28.8f), since = Story.StoryVillages.Takemura,
                hello = "« Bienvenue à Takemura ! Mon panneau te dit bonjour. Je crois. Je suis Kaya, calligraphe. »",
                lines = new[] { "« Mon panneau dit « Bienvenue, et essuyez-vous les pieds ». J'avais oublié la deuxième partie. »", "« Une lettre bien écrite, ça se lit avec les yeux et avec le cœur. Le cœur lit plus lentement. »", "« Je fais des calligraphies de noms. Le tien a un petit renard dedans, tu as vu ? »" } },
            new Giver { id = "tsuru", name = "Tsuru", role = "apprenti calligraphe", world = "terres", sheet = "Boy", tint = Hex("e0f0ff"), spot = new Vector2(-234.4f, 26.8f), since = Story.StoryVillages.Takemura,
                hello = "« Je m'appelle Tsuru ! J'apprends à écrire ! Mes lettres s'enfuient, mais je cours vite ! »",
                lines = new[] { "« J'ai écrit « Tsuru » tout seul ! Le T est un peu penché. C'est mon style. »", "« Le maître dit que mon trait est timide. Moi je dis qu'il est poli. »", "« Je tiens l'encrier. C'est le rôle le plus important. Après le pinceau. Et la feuille. »" } },
            new Giver { id = "bunzo", name = "Bunzō", role = "papetier de Takemura", world = "terres", sheet = "Villager6", tint = Hex("f4f0e4"), spot = new Vector2(-242.4f, 40.8f), since = Story.StoryVillages.Takemura,
                hello = "« Ne touche pas, c'est frais ! … Bon, touche, mais doucement. Bunzō, papetier. Le meilleur papier des bambous. »",
                lines = new[] { "« Un bon papier, ça boit l'encre comme un chat boit le lait : sans en mettre partout. »", "« J'ai fait du papier pour mille ans de lettres. Rokuro dit qu'il en reste à livrer. »", "« Un mot, ça se froisse. Une feuille aussi. Un papetier, non : il a l'habitude. »" } },
            // Sakurazaka, sous les cerisiers du nord-est (acte XI)
            new Giver { id = "sakuya", name = "Sakuya", role = "gardienne des fêtes", world = "terres", sheet = "Princess", tint = Hex("ffe0ec"), spot = new Vector2(157.6f, 142.8f), since = Story.StoryVillages.Sakurazaka,
                hello = "« Bonjour ! Vous avez un ourlet à reprendre ? Je suis Sakuya. Je couds… je crois que je couds. »",
                lines = new[] { "« Une danse, ça ne s'oublie pas. Ça s'endort. »", "« Tessai m'a gardé une place au premier rang pendant mille ans. Je lui dois une danse. Et un ourlet. »", "« Il n'est jamais trop tard pour une fête. Il est parfois un peu tôt. »" } },
            new Giver { id = "mochi", name = "Mochi", role = "pâtissier de Sakurazaka", world = "terres", sheet = "Villager4", tint = Hex("fff0f4"), spot = new Vector2(147.6f, 130.8f), since = Story.StoryVillages.Sakurazaka,
                hello = "« Goûte ! Goûte ! Ensuite on parle ! Mochi, pâtissier ! Oui, comme les gâteaux. Mes parents avaient de la suite dans les idées. »",
                lines = new[] { "« Aujourd'hui ! J'adore dire aujourd'hui ! Mille ans de demain, ça use. »", "« Mochi au radis de Kazeno. C'est meilleur que ça en a l'air. C'est difficile, remarque. »", "« Un mochi par maison. Il y a beaucoup de maisons. J'ai beaucoup de travail. »" } },
            new Giver { id = "ennosuke", name = "Ennosuke", role = "maître du théâtre", world = "terres", sheet = "Master", tint = Hex("ffe8d8"), spot = new Vector2(150f, 136.8f), since = Story.StoryVillages.Sakurazaka,
                hello = "« Silence dans la salle ! … Ah, c'est un visiteur. Pardon. Ennosuke, maître du théâtre des pétales. J'ai crié pendant mille ans, j'ai la voix qui fatigue. »",
                lines = new[] { "« Musique ! Lumières ! … Non, rien, c'est l'habitude. »", "« Un spectacle, c'est mille répétitions pour une seule fois. Nous, on a fait les répétitions. »", "« Les feux d'artifice, c'est comme les applaudissements : on n'en a jamais assez. »" } },
            new Giver { id = "koume", name = "Koume", role = "petite spectatrice", world = "terres", sheet = "Village6", tint = Hex("ffe8f0"), spot = new Vector2(161.6f, 138.8f), since = Story.StoryVillages.Sakurazaka,
                hello = "« J'ai un billet ! Premier rang ! Tu veux le voir ? Ne le touche pas ! Je m'appelle Koume ! »",
                lines = new[] { "« Mon billet est en deux morceaux, maintenant. C'est la preuve que j'y suis allée. »", "« Quand je serai grande, je danserai comme Dame Sakuya. Ou je vendrai des mochi. Les deux, peut-être. »", "« Sous le cerisier, il y avait une petite fille avec une ombrelle. Elle avait l'air seule. »" } },
        };

        // ------------------------------------------------------------------ Les terres autour du village

        /// <summary>Les voyageurs sans maison : chaque jour, un autre lieu (-1 : il a une maison).</summary>
        static int Roamer(Giver g) => g.id == "momo" ? 0 : g.id == "fumio" ? 3 : g.id == "ryota" ? 5 : -1;

        /// <summary>Le lieu où se trouve ce personnage aujourd'hui.</summary>
        static int LandOf(Giver g)
        {
            int r = Roamer(g);
            if (r >= 0) return (LifeManager.Day * 3 + r) % BigMap.Lands.Length;
            int best = 0;
            for (int i = 1; i < BigMap.Lands.Length; i++)
                if (Vector2.Distance(BigMap.Lands[i].center, g.spot) < Vector2.Distance(BigMap.Lands[best].center, g.spot)) best = i;
            return best;
        }

        static Vector2 SpotIn(Giver g)
        {
            if (Roamer(g) < 0) return g.spot;
            var l = BigMap.Lands[LandOf(g)];
            return l.center + l.arrive + new Vector2(Roamer(g) * 0.5f - 1.3f, -0.6f);
        }

        static string LandName(Giver g) => g.since > 0 ? Decor.BiomeMap.VillageNear(g.spot) : BigMap.Lands[LandOf(g)].name + (Roamer(g) >= 0 ? ", aujourd'hui" : "");

        static int LandsFound { get { int n = 0; for (int i = 0; i < BigMap.Lands.Length; i++) if ((P.S.landsSeen & (1 << i)) != 0) n++; return n; } }

        /// <summary>On frappe à sa porte.</summary>
        public static void TalkTo(string id) => Talk(id);

        static Giver Find(string id) => System.Array.Find(Givers, g => g.id == id);

        // ------------------------------------------------------------------ Les quêtes

        public static readonly SideQuest[] All =
        {
            new SideQuest { id = "yoru1", giver = "yoru", title = "Premier voyage", kind = QuestKind.Visiter, amount = 2, coins = 50, extra = ItemId.Talisman, extraAmount = 3,
                ask = "« Commence par la montagne : elle est patiente. Vas-y, regarde, reviens me raconter. »", done = "« Tu as encore de la neige dans les cheveux. C'est bon signe. »" },
            new SideQuest { id = "yoru2", giver = "yoru", title = "La ville qui ne dort pas", kind = QuestKind.Visiter, amount = 3, coins = 60, extra = ItemId.Circuit, extraAmount = 3,
                ask = "« Il existe un endroit où la nuit est plus claire que le jour. Va voir Néo-Kaze. Ne traverse pas sans regarder. »", done = "« Alors ? Tu as goûté les nouilles ? Non ? Il faudra y retourner, alors. »" },
            new SideQuest { id = "yoru3", giver = "yoru", title = "Sous les racines", kind = QuestKind.Donjon, coins = 100, extra = ItemId.EclatPortail, extraAmount = 2,
                ask = "« Les donjons sont des portails malades. Ils se sont refermés sur eux-mêmes. Va jusqu'au bout d'un seul, et il guérira. »", done = "« Je l'ai senti d'ici. Un portail de plus qui respire. »" },
            new SideQuest { id = "yoru4", giver = "yoru", title = "Recoudre le passage", kind = QuestKind.Apporter, item = ItemId.EclatPortail, amount = 8, coins = 150, armor = 2,
                ask = "« Avec huit éclats de portail, je pourrais recoudre celui par lequel je suis arrivé. Je ne repartirai pas. J'aimerais juste savoir que je peux. »", done = "« Il est ouvert. … Et je suis toujours là. Étrange, non ? Tiens. C'est à toi, maintenant. »" },

            new SideQuest { id = "tama1", giver = "tama", title = "Du papier pour Tama", kind = QuestKind.Apporter, item = ItemId.Papier, amount = 6, coins = 45, extra = ItemId.Talisman, extraAmount = 2,
                ask = "« J'emballe tout, et je n'ai plus de papier. Six feuilles, et je te fais un bon prix. »", done = "« Parfait ! Même le papier est joli, ici. »" },
            new SideQuest { id = "tama2", giver = "tama", title = "Une fourrure bien chaude", kind = QuestKind.Apporter, item = ItemId.Fourrure, amount = 4, coins = 110, armor = 0,
                ask = "« L'hiver arrive toujours trop vite pour une colporteuse. À la montagne, on trouve de la fourrure des cimes. Tu m'en rapporterais quatre ? »", done = "« Oh, c'est tout doux ! Prends ça : c'est léger, ça suit le vent, et ça ne me va pas du tout. »" },
            new SideQuest { id = "goro1", giver = "goro", title = "Calmer les ensorcelés", kind = QuestKind.Vaincre, amount = 6, coins = 70, gear = ItemId.HacheGuerre,
                ask = "« Six créatures ensorcelées. Peu importe où. Elles brillent en rose et elles te foncent dessus : tu ne peux pas les rater. »", done = "« Beau travail. Cette hache est trop lourde pour mon dos. Elle est à toi. »" },
            new SideQuest { id = "goro2", giver = "goro", title = "La meute", kind = QuestKind.Vaincre, target = "Givrelune", amount = 3, coins = 110, armor = 1,
                ask = "« Des Givrelunes ensorcelées descendent du sommet. Trois, au moins. Elles chargent en ligne droite. Pas toi. »", done = "« Le silence est revenu là-haut. Merci pour elles. »" },
            new SideQuest { id = "mizuki1", giver = "mizuki", title = "Des fleurs de lune", kind = QuestKind.Apporter, item = ItemId.FleurDeLune, amount = 3, coins = 60, extra = ItemId.ElixirLune, extraAmount = 1,
                ask = "« Il me faut trois fleurs de lune pour un remède contre les cauchemars. Les miens, surtout. »", done = "« Merci. Cette nuit, je rêverai de champs. »" },
            new SideQuest { id = "mizuki2", giver = "mizuki", title = "Le remède glacé", kind = QuestKind.Apporter, item = ItemId.GlaceEternelle, amount = 5, coins = 100, gear = ItemId.FauxMoissons,
                ask = "« Cinq morceaux de glace éternelle, et je pourrai garder mes remèdes au frais toute l'année. On en trouve à la montagne, près du lac. »", done = "« Elle ne fond pas, même dans ma main ! Je n'ai plus l'âge de faucher les herbes. Ma faux te portera chance. »" },
            new SideQuest { id = "kenzo1", giver = "kenzo", title = "L'épreuve de Kenzo", kind = QuestKind.Donjon, amount = 2, coins = 120, armor = 1,
                ask = "« Un donjon, c'est un maître qui ne sourit jamais. Finis-en deux. N'importe lesquels. Puis reviens. »", done = "« Tu as les yeux de quelqu'un qui a lu la dernière page. Bien. »" },
            new SideQuest { id = "kenzo2", giver = "kenzo", title = "Le dragon des cimes", kind = QuestKind.Boss, amount = 3, coins = 250, armor = 1,
                ask = "« Ryūzan. Il m'a vaincu, il y a onze ans. Ce n'est pas lui que je cherchais, en fait. C'est celui qui pourrait le battre. »", done = "« … Tu l'as fait. Alors mon voyage est fini. Je crois que je vais apprendre à pêcher. »" },
            new SideQuest { id = "ayame1", giver = "ayame", title = "Un paysage de neige", kind = QuestKind.Visiter, amount = 2, coins = 50, extra = ItemId.Papier, extraAmount = 5,
                ask = "« Va à la montagne pour moi, et regarde bien le lac. Je le peindrai d'après tes yeux. »", done = "« Ne dis rien. … Voilà. C'était ce bleu-là. »" },
            new SideQuest { id = "ayame2", giver = "ayame", title = "Les couleurs du néon", kind = QuestKind.Apporter, item = ItemId.CelluleEnergie, amount = 3, coins = 110, armor = 2,
                ask = "« J'ai rêvé d'un rose qui n'existe pas ici. On dit qu'en ville, il coule dans des cellules d'énergie. Trois me suffiraient. »", done = "« C'est LUI ! Regarde, il éclaire la toile ! Prends ceci, c'était dans le même rêve. »" },
            new SideQuest { id = "baku1", giver = "baku", title = "Encyclopédie, tome 1", kind = QuestKind.Especes, amount = 4, coins = 100, extra = ItemId.Talisman, extraAmount = 5,
                ask = "« Quatre espèces différentes dans ton carnet, et je peux écrire le premier tome ! Frappe-les doucement, hein. Doucement. »", done = "« Quatre ! Et Boulotte a sa page à elle toute seule. Elle dort dessus. »" },
            new SideQuest { id = "baku2", giver = "baku", title = "Encyclopédie, tome 2", kind = QuestKind.Especes, amount = 10, coins = 220, extra = ItemId.Cristal, extraAmount = 3,
                ask = "« Dix espèces ! On entre dans les rares. Le Néochat disparaît, la Méduvolt plane… Fascinant. »", done = "« J'ai dû acheter une deuxième étagère. Merci, merci ! »" },
            new SideQuest { id = "baku3", giver = "baku", title = "Encyclopédie complète", kind = QuestKind.Especes, amount = 18, coins = 600, gear = ItemId.ArcSolaire,
                ask = "« Dix-huit espèces. Personne ne l'a jamais fait. Même pas moi, et j'ai écrit le livre ! »", done = "« Terminé. Trente ans de travail. Sur la première page, j'ai mis ton nom. Le mien est en petit, en dessous. »" },

            new SideQuest { id = "iwao1", giver = "iwao", title = "La route du sommet", kind = QuestKind.Vaincre, target = "montagne", amount = 6, coins = 80, extra = ItemId.Fourrure, extraAmount = 3,
                ask = "« Plus personne n'ose monter : le sentier du nord est plein de créatures ensorcelées. Si tu en calmais six, on pourrait rouvrir. »", done = "« Les premiers marcheurs sont déjà passés. Ils ont laissé ça pour toi. »" },
            new SideQuest { id = "yuna1", giver = "yuna", title = "Du fer tombé du ciel", kind = QuestKind.Apporter, item = ItemId.FerCeleste, amount = 5, coins = 90, armor = 1,
                ask = "« Il me faut cinq morceaux de fer céleste. Cherche les pierres bleues piquées d'or, dans les bois. Je te forgerai quelque chose. »", done = "« Écoute-le tinter… Voilà, c'est pour toi. Ça protège, et ça fait du bruit quand tu cours. »" },
            new SideQuest { id = "yuna2", giver = "yuna", title = "Le chef-d'œuvre", kind = QuestKind.Boss, amount = 3, coins = 150, gear = ItemId.KatanaCimes,
                ask = "« Je rêve de forger dans le feu d'un dragon. Réveille Ryūzan, tiens bon, et rapporte-moi un peu de sa flamme. »", done = "« Trois jours et trois nuits. Je n'ai jamais rien fait d'aussi beau, et je ne le referai jamais. Prends-en soin. »" },
            new SideQuest { id = "sogen1", giver = "sogen", title = "Un ami pour Sōgen", kind = QuestKind.Capturer, target = "montagne", amount = 2, coins = 90, armor = 0,
                ask = "« J'aimerais entendre parler quelqu'un d'autre que le lac. Apprivoise deux créatures de la montagne, et dis-moi comment elles sont. »", done = "« Ah… Elles ont donc des habitudes. Comme moi. C'est rassurant. »" },

            new SideQuest { id = "kaito1", giver = "kaito", title = "Robots en colère", kind = QuestKind.Vaincre, target = "ville", amount = 8, coins = 110, gear = ItemId.PistoletImpulsion,
                ask = "« Les chantiers de l'est sont pleins de machines ensorcelées. Huit de moins, et mes livraisons arriveront enfin. Je paie en matériel. »", done = "« Livraison reçue, en un seul morceau ! Ce pistolet aussi. Pointe-le de l'autre côté. »" },
            new SideQuest { id = "nova1", giver = "nova", title = "Circuits d'occasion", kind = QuestKind.Apporter, item = ItemId.Circuit, amount = 6, coins = 90, armor = 2,
                ask = "« Six circuits, et je répare l'enseigne du quartier. Les vieilles bornes bleues en contiennent. Tape dessus, ça les ouvre. »", done = "« Et… lumière ! Le quartier te dit merci. Moi je te dis : essaie ça. »" },
            new SideQuest { id = "pixel1", giver = "pixel", title = "Le chat qui clignote", kind = QuestKind.Capturer, target = "Neochat", coins = 80, extra = ItemId.Circuit, extraAmount = 5,
                ask = "« Il existe, je te jure ! Un chat avec des rayures qui brillent ! Attrape-le, et tout le monde me croira ! »", done = "« IL EXISTE ! Je l'avais DIT ! T'es mon héros. Tiens, c'est toute ma collection. »" },
            new SideQuest { id = "rin1", giver = "rin", title = "Panne de courant", kind = QuestKind.Apporter, item = ItemId.CelluleEnergie, amount = 5, coins = 120, extra = ItemId.EclatPortail, extraAmount = 2,
                ask = "« Mon générateur est à plat. Cinq cellules d'énergie, vite, avant que mon café refroidisse. »", done = "« Le café est sauvé. Le laboratoire aussi. Dans cet ordre. »" },
            new SideQuest { id = "rin2", giver = "rin", title = "Éteindre le Titan-9", kind = QuestKind.Boss, amount = 4, coins = 280, armor = 2,
                ask = "« C'est moi qui ai construit le Titan-9. Il faut l'éteindre, et je n'ai pas le courage. La console est au fond du chantier nord. Sois doux. Enfin… sois efficace. »", done = "« Il dort. Merci. Je vais le réparer, sans mise à jour cette fois. Et il construira des ponts. »" },

            // ------------------------------------------------ La suite de ceux qu'on connaît déjà
            new SideQuest { id = "yoru5", giver = "yoru", title = "Trois portes fermées", kind = QuestKind.Donjon, amount = 4, coins = 220, extra = ItemId.Cristal, extraAmount = 3,
                ask = "« Les donjons se rendorment de travers, si on ne les visite pas. Passe en terminer quatre, n'importe lesquels. Considère ça comme… leur tenir la main. »", done = "« Ils ronronnent. Oui, les donjons ronronnent. Non, je ne l'ai pas inventé. »" },
            new SideQuest { id = "tama3", giver = "tama", title = "La lettre oubliée", kind = QuestKind.Livrer, target = "iwao", coins = 90, extra = ItemId.Onigiri, extraAmount = 4,
                ask = "« J'ai enfin regardé au fond de mon sac. Il y avait une lettre. Pour un certain Iwao, au refuge de la montagne. Elle a… trente ans de retard. Tu peux ? »", mid = "Iwao lit la lettre, longtemps. « C'est ma sœur. Elle me disait de mettre une écharpe. … Elle avait raison. »", done = "« Trente ans ! Il n'était pas fâché ? Il a PLEURÉ ? Oh non. Oh oui ? Ah, tant mieux. »" },
            new SideQuest { id = "tama4", giver = "tama", title = "Le grand déballage", kind = QuestKind.Construire, building = BuildingId.Caisses, amount = 4, coins = 120, armor = 0,
                ask = "« Et si je posais enfin mes affaires ? Il me faudrait un coin avec des caisses. Quatre. J'ai dit un coin, pas un palais. »", done = "« C'est la première fois que je range depuis… Tiens, une pièce d'armure ! Depuis quand j'ai ça ? »" },
            new SideQuest { id = "goro3", giver = "goro", title = "Les nuits du village", kind = QuestKind.Yokai, amount = 10, coins = 130, extra = ItemId.Encens, extraAmount = 2,
                ask = "« Je dors mal. Les yokai font du bruit. Calmes-en dix, la nuit, et je te donne mon secret pour dormir. »", done = "« Mon secret ? De l'encens. Et toi dehors, pendant que je dors. Surtout ça. »" },
            new SideQuest { id = "goro4", giver = "goro", title = "La grande chasse", kind = QuestKind.Vaincre, amount = 25, coins = 320, extra = ItemId.PerleFoudre, extraAmount = 3,
                ask = "« Vingt-cinq ensorcelés. C'est ce que mon maître m'a demandé, le jour où il a pris sa retraite. J'en ai fait vingt-quatre. Le dernier était mignon. »", done = "« Vingt-cinq. Alors c'est toi, maintenant, le maître. Moi je vais élever des canards. »" },
            new SideQuest { id = "mizuki3", giver = "mizuki", title = "Un thé pour le docteur", kind = QuestKind.Livrer, target = "rin", coins = 110, extra = ItemId.ElixirLune, extraAmount = 2,
                ask = "« Une amie d'amie m'a dit qu'une savante, en ville, ne boit que du café. Que du café ! Apporte-lui ma tisane. C'est une urgence. »", mid = "Docteur Rin renifle la tasse. « Pas de caféine ? Aucune ? … » Elle boit, et s'endort debout, en souriant.", done = "« Elle a dormi quatorze heures ? Parfait. C'est la dose prévue. »" },
            new SideQuest { id = "mizuki4", giver = "mizuki", title = "Le jardin des remèdes", kind = QuestKind.Construire, building = BuildingId.Hortensia, amount = 5, coins = 130, extra = ItemId.GraineLune, extraAmount = 8,
                ask = "« Je voudrais un jardin qui soigne rien qu'en le regardant. Plante cinq hortensias dans le village, et on verra si ça marche. »", done = "« Je me sens déjà mieux. Toi aussi ? Ne réponds pas, respire. »" },
            new SideQuest { id = "kenzo3", giver = "kenzo", title = "Apprendre à pêcher", kind = QuestKind.Apporter, item = ItemId.Poisson, amount = 5, coins = 120, extra = ItemId.Sushi, extraAmount = 3,
                ask = "« J'ai dégainé devant la rivière. Le poisson ne s'est pas rendu. Montre-moi. Cinq suffiront pour que je comprenne. »", done = "« Donc il faut… attendre. Sans bouger. Sans épée. C'est l'entraînement le plus dur de ma vie. »" },
            new SideQuest { id = "ayame3", giver = "ayame", title = "Un tableau pour Pixel", kind = QuestKind.Livrer, target = "pixel", coins = 120, extra = ItemId.Papier, extraAmount = 8,
                ask = "« Un enfant de la ville n'a jamais vu d'arbre, paraît-il. J'en ai peint un. Grandeur nature. Plie-le, mais gentiment. »", mid = "Pixel déplie, déplie, déplie… « IL EST PLUS GRAND QUE L'ASCENSEUR ! Il fait quel bruit ? » Tu fais le bruit du vent.", done = "« Tu lui as fait le bruit du vent ? … C'est exactement ce qui manquait au tableau. »" },
            new SideQuest { id = "baku4", giver = "baku", title = "Encyclopédie, les géants", kind = QuestKind.Capturer, target = "Kabutron", coins = 240, extra = ItemId.CelluleEnergie, extraAmount = 4,
                ask = "« Le chapitre des insectes est vide ! Il me faut un Kabutron. Il se promène parfois dans la ville du futur. Très grosse corne, très petit caractère. »", done = "« Il a mangé ma plume. ET mon encrier. Quel caractère MAGNIFIQUE ! »" },

            new SideQuest { id = "iwao2", giver = "iwao", title = "La recette du refuge", kind = QuestKind.Apporter, item = ItemId.Ragout, amount = 2, coins = 120, extra = ItemId.Fourrure, extraAmount = 4,
                ask = "« Un marcheur m'a parlé d'un ragoût, dans ton village. Le ragoût de l'esprit. J'y pense depuis. Deux bols. Un pour moi, et un pour moi plus tard. »", done = "« … … … Pardon. J'étais parti loin. Quel voyage. »" },
            new SideQuest { id = "iwao3", giver = "iwao", title = "L'avalanche", kind = QuestKind.Vaincre, target = "Glaciaire", amount = 2, coins = 220, armor = 1,
                ask = "« Deux Glaciaires ensorcelés font trembler la pente. S'ils continuent, c'est tout le sentier qui part. Fais vite, et marche doucement. »", done = "« Plus un bruit. La montagne te remercie. Elle le dit très lentement, il faut être patient. »" },
            new SideQuest { id = "yuna3", giver = "yuna", title = "D'une forge à l'autre", kind = QuestKind.Livrer, target = "kaito", coins = 140, extra = ItemId.FerCeleste, extraAmount = 3,
                ask = "« Il paraît qu'un armurier, en ville, fait des lames en LUMIÈRE. En lumière ! Donne-lui ce clou. Un vrai clou. Qu'il apprenne. »", mid = "Kaito-9 tourne le clou entre ses doigts pendant une longue minute. « Parfait. Il est parfait. Je n'ai jamais rien fait d'aussi simple. »", done = "« Il a dit « parfait » ? … Bon. Je vais peut-être regarder ses lumières, alors. Une fois. »" },
            new SideQuest { id = "sogen2", giver = "sogen", title = "Une partie de go", kind = QuestKind.Livrer, target = "yoru", coins = 130, extra = ItemId.EclatPortail, extraAmount = 2,
                ask = "« Je joue au go avec un passeur. Un coup tous les dix ans. C'est à moi. Dis-lui : pierre noire, en haut à gauche. »", mid = "Yoru ferme les yeux. « En haut à gauche. … Le vieux renard. Il m'a eu. Dis-lui que je réfléchis. Qu'il ne m'attende pas pour dîner. »", done = "« Il réfléchit ? Excellent. J'ai donc dix ans pour trouver la suite. »" },
            new SideQuest { id = "sogen3", giver = "sogen", title = "L'oiseau de l'aube", kind = QuestKind.Capturer, target = "Solyphee", coins = 400, extra = ItemId.Cristal, extraAmount = 4,
                ask = "« Quand j'étais jeune, une Solyphée s'est posée sur mon bâton. Une seule fois. J'aimerais savoir si elle existe encore. »", done = "« Elle existe. … Alors je n'avais pas rêvé. Merci. Je peux recommencer à espérer des choses. »" },

            new SideQuest { id = "kaito2", giver = "kaito", title = "Le dixième du nom", kind = QuestKind.Apporter, item = ItemId.Circuit, amount = 12, coins = 240, armor = 2,
                ask = "« J'ai décidé d'avoir un fils. Kaito-10. Il me faut douze circuits. Je suis nerveux. Est-ce qu'on est censé être nerveux ? »", done = "« Il a dit son premier mot : « facture ». Je suis si fier. »" },
            new SideQuest { id = "mei1", giver = "mei", title = "Les nouilles du passé", kind = QuestKind.Apporter, item = ItemId.Soupe, amount = 3, coins = 130, extra = ItemId.Sushi, extraAmount = 2,
                ask = "« Une soupe de RADIS ? Avec des vrais radis ? Qui ont poussé dans de la vraie TERRE ? Il m'en faut trois. Pour la science. Et pour mon ventre. »", done = "« Je viens de goûter ma grand-mère. Enfin, tu comprends. C'est EXACTEMENT ce goût-là. »" },
            new SideQuest { id = "mei2", giver = "mei", title = "Le client mystère", kind = QuestKind.Livrer, target = "sogen", coins = 150, extra = ItemId.Onigiri, extraAmount = 5,
                ask = "« J'ai une commande à emporter depuis… le système dit « il y a cent ans ». Un certain Sōgen, au bord d'un lac. Elle est encore chaude. Ne demande pas. »", mid = "Sōgen ouvre la boîte. De la vapeur en sort. « Ah. Enfin. Je commençais à avoir un petit creux. »", done = "« Il a donné cinq étoiles ! Et il a écrit : « un peu long ». C'est juste. »" },
            new SideQuest { id = "nova2", giver = "nova", title = "La collection de Nova", kind = QuestKind.Apporter, item = ItemId.GlaceEternelle, amount = 6, coins = 170, extra = ItemId.CelluleEnergie, extraAmount = 4,
                ask = "« De la glace qui ne fond JAMAIS ? Tu réalises le prix d'un soda avec ça dedans ? Six morceaux, et on est riches. Enfin, je suis riche. Tu es payé. »", done = "« Premier client : il a gardé le même soda trois jours. Génial et terrible à la fois. »" },
            new SideQuest { id = "pixel2", giver = "pixel", title = "Cap ou pas cap", kind = QuestKind.Boss, amount = 4, coins = 200, extra = ItemId.Circuit, extraAmount = 6,
                ask = "« T'es pas cap d'éteindre le Titan ! Moi j'suis cap, mais maman veut pas. Alors tu le fais pour moi, d'accord ? Je dirai que c'était nous deux. »", done = "« ON L'A FAIT ! Enfin, toi. Enfin, NOUS ! Je l'ai déjà raconté à toute l'école ! »" },
            new SideQuest { id = "pixel3", giver = "pixel", title = "Le robot qui voulait voir la mer", kind = QuestKind.Capturer, target = "Boulon", coins = 110, extra = ItemId.Talisman, extraAmount = 5,
                ask = "« Y a un petit Boulon qui regarde toujours vers le sud. Je crois qu'il veut voir l'eau. Emmène-le chez toi ! T'as un étang, non ? »", done = "« Il a vu l'étang ? Il a fait quoi ? … « Bip » ? Juste « bip » ? C'est qu'il était ému. »" },
            new SideQuest { id = "rin3", giver = "rin", title = "Plafonnier est triste", kind = QuestKind.Capturer, target = "Meduvolt", coins = 170, extra = ItemId.EclatPortail, extraAmount = 2,
                ask = "« Ma Méduvolt clignote au ralenti. Diagnostic : solitude. Trouve-lui une amie, et ne discute pas mon diagnostic. »", done = "« Elles clignotent ensemble. En rythme. Le labo est devenu une discothèque. Je ne dormirai plus jamais. »" },

            // ------------------------------------------------ Les nouveaux venus de l'histoire
            new SideQuest { id = "shiori1", giver = "shiori", title = "Du papier, encore", kind = QuestKind.Apporter, item = ItemId.Papier, amount = 10, coins = 110, extra = ItemId.OfudaFeu, extraAmount = 3,
                ask = "« Dix feuilles. Oui, encore. Non, je ne les mange pas. C'était une seule fois, et j'étais très concentrée. »", done = "« Merci. Cette fois, je les ai comptées AVANT de m'asseoir dessus. »" },
            new SideQuest { id = "shiori2", giver = "shiori", title = "Les trois légendes", kind = QuestKind.Especes, amount = 14, coins = 280, armor = 2,
                ask = "« Une stèle cite quatorze créatures « nées du premier portail ». Si ton carnet en contient autant, je saurai si elle mentait. »", done = "« Elle ne mentait pas. Les pierres ne mentent jamais. Elles se trompent, parfois, mais c'est différent. »" },
            new SideQuest { id = "shiori3", giver = "shiori", title = "Une question pour Aiko", kind = QuestKind.Livrer, target = "aiko", coins = 170, extra = ItemId.Cristal, extraAmount = 2,
                ask = "« Demande à Aiko si, dans huit cents ans, on lit encore mes notes. Non. Ne demande pas. … Si. Demande. »", mid = "Aiko incline la tête. « Les Carnets de Shiori. Quarante et un volumes. C'est le premier livre que j'ai lu. C'est grâce à lui que j'ai voulu en lire un deuxième. »", done = "« Quarante et un… Elle l'a lu en PREMIER ? … Excuse-moi, j'ai une poussière dans les lunettes. »" },
            new SideQuest { id = "akari1", giver = "akari", title = "Cent coups d'épée", kind = QuestKind.Yokai, amount = 6, coins = 100, extra = ItemId.Dango, extraAmount = 4,
                ask = "« Je t'ai regardé te battre et j'ai pris des notes. J'ai écrit « woaw » onze fois. Recommence ! Six yokai, la nuit, et je note mieux ! »", done = "« Douze « woaw », et un dessin ! Regarde, là c'est toi, et là c'est la lune qui a peur. »" },
            new SideQuest { id = "akari2", giver = "akari", title = "Le cerisier d'Akari", kind = QuestKind.Construire, building = BuildingId.GrandArbre, amount = 2, coins = 150, extra = ItemId.GraineLune, extraAmount = 5,
                ask = "« Un gardien laisse quelque chose derrière lui. Moi je veux laisser un arbre. Deux, même, pour qu'il ait quelqu'un à qui parler. Tu m'aides ? »", done = "« Je leur ai donné des noms. Je ne te les dirai pas. Dans huit cents ans, quelqu'un les trouvera. »" },
            new SideQuest { id = "akari3", giver = "akari", title = "L'examen", kind = QuestKind.Donjon, amount = 2, coins = 260, armor = 1,
                ask = "« Kuro dit que pour être gardienne, il faut regarder un donjon en face. On en fait deux ! Enfin, toi tu les fais, et tu me racontes TOUT. »", done = "« J'ai tout retenu ! Même le moment où tu es tombé ! … Surtout ce moment-là. »" },
            new SideQuest { id = "botan1", giver = "botan", title = "Des radis pour les oiseaux", kind = QuestKind.Apporter, item = ItemId.Radis, amount = 12, coins = 110, extra = ItemId.GraineLune, extraAmount = 4,
                ask = "« Mes oiseaux ont faim. J'ai essayé de leur expliquer la patience. Ils ont mangé mon chapeau. Douze radis, s'il te plaît. »", done = "« Ils te disent merci. Celui-là dit aussi un gros mot, mais gentiment. »" },
            new SideQuest { id = "botan2", giver = "botan", title = "Une forêt de poche", kind = QuestKind.Construire, building = BuildingId.Bambous, amount = 6, coins = 170, extra = ItemId.ElixirLune, extraAmount = 2,
                ask = "« Le vent s'ennuie, au village. Il n'a rien à faire bouger. Six bambous, et il aura du travail. »", done = "« Écoute. Il joue. Le vent est un enfant, en fait. »" },
            new SideQuest { id = "mikan1", giver = "mikan", title = "Un goûter de TERRIBLE oni", kind = QuestKind.Apporter, item = ItemId.Dango, amount = 5, coins = 100, extra = ItemId.Onigiri, extraAmount = 2,
                ask = "« Les grands oni font des FESTINS. Moi j'ai jamais été invité. On fait le mien ? Il faut cinq dangos. C'est moi qui invite, mais c'est toi qui apportes. »", done = "« Il y en avait cinq. Un pour moi, un pour Kurama, un pour Akari, un pour Botan, un pour toi ! Me dis pas que j'ai bien compté, ça me gêne. »" },
            new SideQuest { id = "mikan2", giver = "mikan", title = "Les mots de Mikan", kind = QuestKind.Livrer, target = "yukime", coins = 130, extra = ItemId.Fourrure, extraAmount = 3,
                ask = "« J'ai écrit une lettre à Yukime. « CHÈR YUKIME. TU VEU ÊTRE MON AMI. OUI / NON. » Je lui ai mis deux cases. Tu lui portes ? »", mid = "Yukime lit, réfléchit très fort, dessine une troisième case, « DÉJÀ », et la coche.", done = "« DÉJÀ ! Elle a mis DÉJÀ ! Ça veut dire oui depuis AVANT ! »" },
            new SideQuest { id = "kuro1", giver = "kuro", title = "Une fille qui aimait les libellules", kind = QuestKind.Construire, building = BuildingId.Jizo, amount = 1, coins = 160, armor = 0,
                ask = "« Je voudrais… une petite statue. Un jizo, pour Hina. Quelque part où il y a du vent. Je ne sais pas demander ce genre de choses. »", done = "« Il y avait une libellule dessus, ce matin. En plein hiver, Kurama me dit que c'est impossible. Je lui ai dit de se taire. Merci. »" },
            new SideQuest { id = "kuro2", giver = "kuro", title = "Les ombres qui restent", kind = QuestKind.Vaincre, amount = 15, coins = 260, armor = 1,
                ask = "« J'ai ensorcelé des créatures, quand je servais le maître. Beaucoup. Aide-moi à les calmer toutes. Quinze. Je les ai comptées. Je les compte toutes les nuits. »", done = "« Quinze. … Je crois que je vais dormir, cette nuit. Tiens, c'était à moi. Je n'en ai plus besoin pour me cacher. »" },
            new SideQuest { id = "umi1", giver = "umi", title = "Un grand tambour", kind = QuestKind.Construire, building = BuildingId.Taiko, amount = 1, coins = 130, extra = ItemId.FeuArtifice, extraAmount = 3,
                ask = "« Il manque un cœur à ce village. Je veux dire, un vrai, qui fait boum. Construis un taiko, et je lui apprendrai la mesure. »", done = "« Boum. Boum. Voilà. Tu sens ? Tout le monde marche en rythme, maintenant. Sauf Genzo. »" },
            new SideQuest { id = "umi2", giver = "umi", title = "La chanson du futur", kind = QuestKind.Livrer, target = "renji", coins = 170, extra = ItemId.CelluleEnergie, extraAmount = 3,
                ask = "« J'ai écrit une chanson pour quelqu'un de pressé. Elle dure onze secondes. Porte-la à Renji. Cours, c'est dans l'esprit. »", mid = "Renji écoute. Onze secondes. Puis il s'assoit par terre, pour la première fois depuis des années. « … Encore. »", done = "« Il s'est ASSIS ? C'est la plus belle critique de ma carrière. »" },
            new SideQuest { id = "yukime1", giver = "yukime", title = "Un cadeau pour maman", kind = QuestKind.Apporter, item = ItemId.FleurDeLune, amount = 4, coins = 140, extra = ItemId.GlaceEternelle, extraAmount = 5,
                ask = "« Maman n'a jamais vu de fleur. Elles fondent à l'envers quand elle s'approche. Mais les fleurs de lune, elles aiment le froid, non ? »", done = "« Elle l'a mise dans ses cheveux ! Elle a souri ! T'aurais vu, il a neigé des PAILLETTES ! »" },
            new SideQuest { id = "renji1", giver = "renji", title = "Cinq étoiles", kind = QuestKind.Livrer, target = "yuna", coins = 190, extra = ItemId.Circuit, extraAmount = 5,
                ask = "« Colis pour une forgeronne, à la montagne. Huit cents ans dans le passé. « Livraison avant hier », dit le bon. Techniquement, je suis en AVANCE. »", mid = "Yuna ouvre le paquet : un marteau qui s'allume. Elle éclate de rire. « Je vais l'appeler Pierre Deux ! »", done = "« CINQ ÉTOILES ! J'appelle ma mère. Maman ? MAMAN ! CINQ ! »" },
            new SideQuest { id = "aiko1", giver = "aiko", title = "Ce que les machines ignorent", kind = QuestKind.Apporter, item = ItemId.Koi, amount = 1, coins = 220, extra = ItemId.EclatPortail, extraAmount = 3,
                ask = "« J'ai onze mille articles sur les carpes koï. Je n'en ai jamais vu une. Peux-tu m'en montrer une ? Je promets de la rendre à l'eau. »", done = "« Elle m'a regardée. Mes onze mille articles avaient oublié de dire qu'elle regardait. Je corrige. »" },
            new SideQuest { id = "tetsu1", giver = "tetsu", title = "Le marteau de l'ancêtre", kind = QuestKind.Apporter, item = ItemId.Lingot, amount = 5, coins = 220, armor = 2,
                ask = "« DU VRAI FER ! FORGÉ À LA MAIN ! Tu peux m'en trouver cinq lingots ? Je veux savoir ce que tenait mon ancêtre, dans ses grosses mains. »", done = "« … C'est lourd. C'est honnête. Je comprends mieux pourquoi je tape comme ça. »" },
            new SideQuest { id = "tetsu2", giver = "tetsu", title = "Retour à la rouille", kind = QuestKind.Vaincre, target = "ville", amount = 15, coins = 280, extra = ItemId.CelluleEnergie, extraAmount = 6,
                ask = "« Encore quinze machines qui déraillent. Elles m'appellent « papa », la nuit, dans la radio. Calme-les pour moi. »", done = "« Quinze sur quinze. Elles ont fait un mur en forme de cœur. Il est pas droit. Je le laisse. »" },
            new SideQuest { id = "sora1", giver = "sora", title = "Assez pour trois", kind = QuestKind.Apporter, item = ItemId.Soupe, amount = 3, coins = 300, extra = ItemId.Cristal, extraAmount = 5,
                ask = "« Je voudrais goûter TA soupe. Trois bols. Un pour moi, un pour petit feu, et un qu'on posera là-bas, près de la pierre. »", done = "« Il n'y a pas assez de sel. … Non, je plaisante. Elle est parfaite. Elle a toujours été parfaite, en fait. »" },
            new SideQuest { id = "sora2", giver = "sora", title = "Réparer ce qu'on a cassé", kind = QuestKind.Donjon, amount = 5, coins = 500, extra = ItemId.EclatPortail, extraAmount = 8,
                ask = "« J'ai rendu les donjons malades. Je les soigne, un par un, mais je suis lent. Tu en ferais cinq avec moi ? On dira que c'est une promenade. »", done = "« Yoru dit que l'accord est plus juste qu'avant. Plus juste qu'AVANT. Tu te rends compte ? »" },

            // La mer d'en bas
            new SideQuest { id = "yoru5", giver = "yoru", title = "Sous l'eau, sans se mouiller", kind = QuestKind.Visiter, amount = 5, coins = 70, extra = ItemId.Talisman, extraAmount = 4,
                ask = "« Un portail bleu-vert s'est rouvert au carrefour. Il sent le sel. Va voir la mer d'en bas, et dis-moi si les étoiles de mer brillent toujours. »", done = "« Tes chaussures font « flic ». Donc tu y es allé. Donc je suis content. »" },
            new SideQuest { id = "nami1", giver = "nami", title = "Un collier pour la mer", kind = QuestKind.Apporter, item = ItemId.Perle, amount = 5, coins = 100, extra = ItemId.Talisman, extraAmount = 4,
                ask = "« Je fabrique un collier pour la mer. Oui, toute la mer. Il me manque cinq perles. Les huîtres les donnent volontiers, si on frappe poliment. »", done = "« Elle est ravie. Tu as senti la vague ? C'était un merci. »" },
            new SideQuest { id = "nami2", giver = "nami", title = "Celui qui dort dans la fosse", kind = QuestKind.Boss, amount = 6, coins = 320, armor = 2, extra = ItemId.Cristal, extraAmount = 3,
                ask = "« Umibōzu fait des cauchemars. Quand il se retourne, la moitié de mes vitres se cassent. Réveille-le, calme-le, et recouche-le. Dans cet ordre. »", done = "« Il ronfle. Tu entends ? C'est le plus beau bruit du monde. Enfin, d'ici. »" },
            new SideQuest { id = "isao1", giver = "isao", title = "La soupe de corail", kind = QuestKind.Apporter, item = ItemId.Corail, amount = 6, coins = 90, extra = ItemId.Koi, extraAmount = 2,
                ask = "« Six branches de corail rouge, et je te fais ma soupe. Non, on ne mange pas le corail. C'est pour décorer. Le bol, ça compte. »", done = "« Regarde-moi ce bol. On dirait un coucher de soleil. Bon, la soupe est ratée. »" },
            new SideQuest { id = "isao2", giver = "isao", title = "Une carte postale mouillée", kind = QuestKind.Livrer, target = "sogen", coins = 150, extra = ItemId.Perle, extraAmount = 3,
                ask = "« J'avais un ami ermite, à la montagne. Sōgen. Dis-lui que je ne suis pas noyé. Il doit commencer à s'inquiéter. Ça ne fait que trente ans. »", mid = "Sōgen retourne la carte postale. Elle goutte. « Isao… J'avais gardé son tour aux échecs. C'est à lui de jouer. »", done = "« C'est à MOI de jouer ? Trente ans qu'il me fait attendre, et c'est à moi ! … Cavalier en c3. »" },
            new SideQuest { id = "nagi1", giver = "nagi", title = "Les copains de Nagi", kind = QuestKind.Capturer, target = "mer", amount = 3, coins = 110, extra = ItemId.Corail, extraAmount = 4,
                ask = "« Tu peux devenir ami avec des créatures ? Avec des TALISMANS ? Fais-le trois fois ! Ici ! Je regarde ! »", done = "« Trois ! J'ai tout vu ! Enfin, j'ai cligné des yeux pour la deuxième. »" },
            new SideQuest { id = "nagi2", giver = "nagi", title = "L'ami qui fait de la lumière", kind = QuestKind.Capturer, target = "Lanterneau", coins = 240, extra = ItemId.Perle, extraAmount = 5,
                ask = "« Mon ami s'appelle Lanterneau. Il a plein de dents, mais il est gentil. On le voit presque jamais. Tu me crois, toi ? Ramène-le, et les grands me croiront aussi. »", done = "« TU VOIS ! Il existe ! Il a même souri ! Je crois que c'était un sourire. »" },
            new SideQuest { id = "shiho1", giver = "shiho", title = "Du calme autour de l'épave", kind = QuestKind.Vaincre, target = "mer", amount = 8, coins = 130, armor = 0,
                ask = "« Des créatures ensorcelées tournent au nord de l'épave. Elles ont mordu mon carnet. MON CARNET. Calmes-en huit, s'il te plaît. »", done = "« Je peux enfin travailler. Il manque la page douze, mais la page douze était ennuyeuse. »" },
            new SideQuest { id = "shiho2", giver = "shiho", title = "Ce que le bateau cherchait", kind = QuestKind.Apporter, item = ItemId.EclatPortail, amount = 4, coins = 220, gear = ItemId.ArcGivre,
                ask = "« Ce bateau avait un éclat de portail en guise de boussole. Avec quatre éclats, je pourrais la réparer et savoir où il allait. »", done = "« L'aiguille bouge ! Elle montre… ton village. Il allait chez toi. Il avait juste un peu d'avance. »" },

            // La mine
            new SideQuest { id = "yoru6", giver = "yoru", title = "Le portail qui sent la poussière", kind = QuestKind.Visiter, amount = 6, coins = 60, extra = ItemId.Planche, extraAmount = 8,
                ask = "« Un sixième portail s'est ouvert au carrefour, tout à gauche. Il tousse. Va voir ce qu'il y a dessous, et n'oublie pas de remonter. »", done = "« Tu as de la poussière jusque dans les cils. Ça te va bien. »" },
            new SideQuest { id = "dosan1", giver = "dosan", title = "Nourrir le four", kind = QuestKind.Apporter, item = ItemId.Charbon, amount = 8, coins = 60, extra = ItemId.Planche, extraAmount = 6,
                ask = "« Mon four a faim. Huit charbons, et il arrête de bouder. C'est noir, c'est partout, tu ne peux pas le rater. »", done = "« Écoute-le ronfler ! On dirait ma femme. … Ne lui répète pas. »" },
            new SideQuest { id = "dosan2", giver = "dosan", title = "Du calme dans les galeries", kind = QuestKind.Vaincre, target = "mine", amount = 8, coins = 120, extra = ItemId.Lingot, extraAmount = 4,
                ask = "« Des bêtes ensorcelées se promènent dans mes galeries. Une taupe m'a volé mon casque. MON CASQUE. Calmes-en huit. »", done = "« Ah, on s'entend creuser ! Garde le casque, va. Enfin, dis-lui de le garder. »" },
            new SideQuest { id = "dosan3", giver = "dosan", title = "Une dent en or", kind = QuestKind.Apporter, item = ItemId.LingotOr, amount = 3, coins = 220, extra = ItemId.Diamant, extraAmount = 2,
                ask = "« J'ai promis à ma femme une belle dent en or pour nos noces. C'était il y a trente ans. Trois lingots, et je rentre la tête haute. »", done = "« Elle va rire. Avec la dent. Tiens, j'ai trouvé ça en attendant, ça brille trop pour moi. »" },
            new SideQuest { id = "dosan4", giver = "dosan", title = "Cent chaussures", kind = QuestKind.Boss, amount = 7, coins = 450, extra = ItemId.Diamant, extraAmount = 6,
                ask = "« Au cinquième étage, il y a un gong fendu. Si tu le frappes, il vient. Ōmukade. Moi, je ne l'ai jamais frappé. Mais je ne dors plus très bien. »", done = "« Je l'ai entendu tomber. Ça a duré longtemps, il y a beaucoup de pattes. Merci. Ce soir, je dors. »" },

            // Le volcan
            new SideQuest { id = "yoru7", giver = "yoru", title = "Le portail qui brûle", kind = QuestKind.Visiter, amount = 7, coins = 80, extra = ItemId.Soupe, extraAmount = 2,
                ask = "« Un portail rouge s'est ouvert au carrefour, à droite. J'ai voulu le toucher. Regarde mes sourcils. Voilà. Vas-y, toi. »", done = "« Tu as encore les tiens ! Je suis un peu jaloux. »" },
            new SideQuest { id = "homura1", giver = "homura", title = "De quoi nourrir la bête", kind = QuestKind.Apporter, item = ItemId.PierreFeu, amount = 6, coins = 120, extra = ItemId.LingotOr, extraAmount = 2,
                ask = "« La forge a un petit creux. Six pierres de feu, et elle arrête de grogner. Il y en a partout, elles brillent dans le noir. »", done = "« Tu l'entends ? Ça, c'est un rot de satisfaction. »" },
            new SideQuest { id = "homura2", giver = "homura", title = "Trop chaud pour être gentil", kind = QuestKind.Vaincre, target = "volcan", amount = 8, coins = 180, extra = ItemId.PierreFeu, extraAmount = 4,
                ask = "« Les bêtes d'en haut sont ensorcelées. Elles ont mangé mon enclume. Oui, l'enclume. Calmes-en huit. »", done = "« Ils ont rendu l'enclume. Elle est… mâchouillée. Merci quand même. »" },
            new SideQuest { id = "homura3", giver = "homura", title = "L'acier des anciens", kind = QuestKind.Apporter, item = ItemId.AcierLave, amount = 3, coins = 320, extra = ItemId.RuneForce, extraAmount = 1,
                ask = "« Montre-moi que tu as compris la forge : trois aciers de lave, fondus de ta main. Ma grand-mère en faisait un par jour. Avant le petit déjeuner. »", done = "« Pas une bulle, pas une fissure. Ma grand-mère aurait dit « mouais ». C'est le plus beau compliment du monde. »" },
            new SideQuest { id = "homura4", giver = "homura", title = "La roue qui tourne toute seule", kind = QuestKind.Boss, amount = 8, coins = 550, extra = ItemId.Diamant, extraAmount = 6,
                ask = "« Dans le cratère, il y a une roue plantée dans la pierre. La nuit, elle grince. Un jour, quelqu'un devra la faire tourner, et l'arrêter pour de bon. J'ai décidé que c'était toi. »", done = "« Plus un grincement. Je vais enfin entendre la forge ronfler tranquille. »" },

            // Les terres autour du village
            new SideQuest { id = "daichi1", giver = "daichi", title = "Les petits du lac", kind = QuestKind.Apporter, item = ItemId.Poisson, amount = 3, coins = 60, extra = ItemId.Onigiri, extraAmount = 3,
                ask = "« Trois poissons, et je te dirai si tu sais pêcher. Si tu n'en as pas, je te le dirai aussi. »", done = "« Trois ! Tu sais pêcher. Moi j'en suis à deux. Depuis mardi. »" },
            new SideQuest { id = "daichi2", giver = "daichi", title = "Poisson frais, jambes rapides", kind = QuestKind.Livrer, amount = 1, target = "ran", coins = 70, extra = ItemId.Sushi, extraAmount = 2,
                mid = "« Du poisson du lac ! Et encore frais ! Dis à Daichi qu'il peut venir manger. Dis-lui de se coiffer, aussi. »", ask = "« Ran m'a commandé du poisson, au camp tout au sud. Moi, mes jambes ont dit non. Tu lui apportes ? »", done = "« Elle a souri ? Vraiment ? … Je vais pêcher un peu plus, alors. »" },
            new SideQuest { id = "daichi3", giver = "daichi", title = "La carpe dorée", kind = QuestKind.Apporter, item = ItemId.Koi, amount = 1, coins = 150, extra = ItemId.Cristal, extraAmount = 2,
                ask = "« J'en ai rêvé : une carpe en or. Apporte-m'en une. Je la regarde, et je la relâche. Promis. »", done = "« Elle est magnifique. … Voilà, elle est repartie. On pleure pas. Moi non plus. »" },
            new SideQuest { id = "shizu1", giver = "shizu", title = "Serviettes propres", kind = QuestKind.Livrer, amount = 1, target = "kinu", coins = 70, extra = ItemId.Soupe, extraAmount = 2,
                mid = "« Ah, les serviettes de Shizu ! … Elle les a encore pliées à l'envers. Merci ! »", ask = "« Ces serviettes sont pour Kinu, à la source chaude, tout à l'ouest. Ne les plie pas. Elle les replie toujours. »", done = "« Elle les a repliées ? J'en étais sûre. »" },
            new SideQuest { id = "shizu2", giver = "shizu", title = "Un bouquet pour l'auberge", kind = QuestKind.Apporter, item = ItemId.FleurDeLune, amount = 2, coins = 90, extra = ItemId.ElixirLune, extraAmount = 1,
                ask = "« Deux fleurs de lune sur le comptoir, et les clients parlent moins fort. C'est magique. Enfin, c'est décoratif. »", done = "« Écoute… Rien. Quel bonheur. »" },
            new SideQuest { id = "takeo1", giver = "takeo", title = "Du bois qui n'est pas du bambou", kind = QuestKind.Apporter, item = ItemId.Bois, amount = 25, coins = 60, extra = ItemId.Papier, extraAmount = 8,
                ask = "« Vingt-cinq bûches. Du vrai bois. Ne le dis pas aux bambous. »", done = "« Parfait. Cache-les derrière la maison, ils regardent. »" },
            new SideQuest { id = "takeo2", giver = "takeo", title = "Une flûte pour les cerisiers", kind = QuestKind.Livrer, amount = 1, target = "haruko", coins = 80, extra = ItemId.Planche, extraAmount = 8,
                mid = "« Une flûte ! Oh, écoute… Tu as vu ? Celui du fond a bougé une branche ! »", ask = "« J'ai taillé une flûte pour Haruko, au verger du sud-est. Elle parle aux arbres. Autant qu'elle leur joue un air. »", done = "« Elle a joué ? Et les arbres ? … Ils ont dansé. Je le savais. »" },
            new SideQuest { id = "haruko1", giver = "haruko", title = "Le pique-nique des arbres", kind = QuestKind.Apporter, item = ItemId.Radis, amount = 8, coins = 60, extra = ItemId.GraineLune, extraAmount = 5,
                ask = "« Huit radis. Je les enterre au pied des arbres. Ils adorent. Enfin, les vers adorent, et les arbres adorent les vers. »", done = "« Régalez-vous, mes grands. … Merci, toi aussi tu es grand. »" },
            new SideQuest { id = "haruko2", giver = "haruko", title = "Les pétales séchés", kind = QuestKind.Livrer, amount = 1, target = "hanae", coins = 80, extra = ItemId.Dango, extraAmount = 4,
                mid = "« Les pétales du verger ! Ils sentent le printemps et un peu tes poches. C'est charmant. »", ask = "« Hanae, dans son champ tout au nord, fait du parfum avec mes pétales. Tu traverses toute la carte, je sais. Le parfum en vaut la peine. »", done = "« Elle m'en a gardé un flacon ? Sens-moi ça. … Ça sent chez moi. »" },
            new SideQuest { id = "seiran1", giver = "seiran", title = "Des lueurs pour les statues", kind = QuestKind.Apporter, item = ItemId.AmeYokai, amount = 5, coins = 110, extra = ItemId.Cristal, extraAmount = 2,
                ask = "« Cinq âmes de yokai. Les statues ont froid. Une petite lueur chacune, et les trois autres se serreront. »", done = "« Regarde. Elles sourient. Non, plus maintenant. Tu as cligné. »" },
            new SideQuest { id = "seiran2", giver = "seiran", title = "Le silence des chemins", kind = QuestKind.Yokai, amount = 8, coins = 150, extra = ItemId.RuneGarde, extraAmount = 1,
                ask = "« La nuit, des yokai tournent autour des terres. Ils font du bruit. J'ai choisi le silence, pas eux. Huit, ça suffira. »", done = "« J'ai dormi. Vingt ans que ça ne m'était pas arrivé. »" },
            new SideQuest { id = "kinu1", giver = "kinu", title = "Réparer le bassin", kind = QuestKind.Apporter, item = ItemId.Pierre, amount = 20, coins = 70, extra = ItemId.Soupe, extraAmount = 2,
                ask = "« Un client a sauté dans le bain. Règle numéro deux ! Il me faut vingt pierres pour le bord. »", done = "« Solide ! Le prochain qui saute rebondira. »" },
            new SideQuest { id = "kinu2", giver = "kinu", title = "Une invitation pour l'ermite", kind = QuestKind.Livrer, amount = 1, target = "seiran", coins = 90, extra = ItemId.Cristal, extraAmount = 1,
                mid = "« Un bain ? … Peut-être. Le jeudi. Si les statues n'ont besoin de rien. »", ask = "« Seiran vit au sud-ouest, avec des statues pour seuls amis. Dis-lui que le bain est gratuit. Et nécessaire. »", done = "« « Peut-être » ? C'est un cri de joie, chez Seiran. »" },
            new SideQuest { id = "hanae1", giver = "hanae", title = "Semer la nuit", kind = QuestKind.Apporter, item = ItemId.GraineLune, amount = 4, coins = 70, extra = ItemId.FleurDeLune, extraAmount = 2,
                ask = "« Quatre graines de fleur de lune, et au printemps, mon champ brillera même sans lampe. »", done = "« Je leur ai déjà raconté un secret. Le tien. Pardon. »" },
            new SideQuest { id = "hanae2", giver = "hanae", title = "Des fleurs pour Shizu", kind = QuestKind.Livrer, amount = 1, target = "shizu", coins = 70, extra = ItemId.GraineLune, extraAmount = 4,
                mid = "« Pour moi ? Oh… Non, je ne pleure pas, c'est la soupe. Elle pique. »", ask = "« Shizu dit que son auberge manque de couleur. Porte-lui ce bouquet, elle est au bord du lac, au nord-est. »", done = "« Elle l'a mis où ? Sur le comptoir ? Oh, la place d'honneur ! »" },
            new SideQuest { id = "bunta1", giver = "bunta", title = "Le carnet de route", kind = QuestKind.Explorer, amount = 4, coins = 120, extra = ItemId.Lingot, extraAmount = 2,
                ask = "« Je veux dessiner une carte des bonnes affaires. Découvre quatre lieux autour du village, et raconte-moi tout. Surtout les prix. »", done = "« Quatre lieux ! Je les note. « Beau », « beau », « mouillé », « beau ». Excellent travail. »" },
            new SideQuest { id = "bunta2", giver = "bunta", title = "Le tour complet", kind = QuestKind.Explorer, amount = 8, coins = 300, gear = ItemId.LanceDragon,
                ask = "« Huit lieux. Tous. Personne ne l'a jamais fait. Enfin, Momo, mais elle court trop vite pour regarder. »", done = "« Tous les huit ! Tiens. Un marchand n'offre jamais rien : disons que je l'ai perdue ici. »" },
            new SideQuest { id = "ran1", giver = "ran", title = "La marmite est vide", kind = QuestKind.Apporter, item = ItemId.Radis, amount = 6, coins = 60, extra = ItemId.Ragout, extraAmount = 2,
                ask = "« Six radis, et tout le camp mange ce soir. Cinq, et quelqu'un fait la vaisselle. »", done = "« Six ! Personne ne fera la vaisselle. … Attends, si. »" },
            new SideQuest { id = "ran2", giver = "ran", title = "Un repas pour le gardien", kind = QuestKind.Livrer, amount = 1, target = "itsuki", coins = 80, extra = ItemId.Onigiri, extraAmount = 4,
                mid = "« Un panier de Ran ! … Il y a des légumes. Tu vas rester me regarder, c'est ça ? »", ask = "« Itsuki garde ses portes, tout à l'est, et il oublie de manger. Porte-lui ce panier. Reste jusqu'à ce qu'il finisse ses légumes. »", done = "« Il a fini ses légumes ? Tous ? Quel talent. »" },
            new SideQuest { id = "itsuki1", giver = "itsuki", title = "La sixième porte", kind = QuestKind.Livrer, amount = 1, target = "fumio", coins = 100, extra = ItemId.EclatPortail, extraAmount = 2,
                mid = "« La sixième porte ? Elle est vieille, et elle s'ennuie. La nuit, elle vient regarder les autres. C'est tout. C'est beau, non ? »", ask = "« Fumio, le conteur, voyage d'un lieu à l'autre. Demande-lui pourquoi je vois six portes la nuit. Ta carte te dira où il est. »", done = "« Elle vient regarder les autres ? … Je vais lui apporter une chaise, alors. »" },
            new SideQuest { id = "itsuki2", giver = "itsuki", title = "Les clous des portes", kind = QuestKind.Apporter, item = ItemId.Lingot, amount = 2, coins = 120, extra = ItemId.RuneVent, extraAmount = 1,
                ask = "« Deux lingots, et je refais tous les clous. Une porte qui grince, ça ne fait pas sérieux. »", done = "« Écoute ce silence. Une porte digne, enfin. »" },
            new SideQuest { id = "momo1", giver = "momo", title = "Plus loin que le bout du chemin", kind = QuestKind.Explorer, amount = 2, coins = 60, extra = ItemId.Dango, extraAmount = 3,
                ask = "« T'es déjà allé loin ? Moi oui ! Va voir deux lieux, et on comparera nos ampoules ! »", done = "« Deux ! Pas mal ! Moi, à ton âge… Attends, c'est toi le grand. »" },
            new SideQuest { id = "momo2", giver = "momo", title = "Une lettre qui sent le poisson", kind = QuestKind.Livrer, amount = 1, target = "daichi", coins = 60, extra = ItemId.Onigiri, extraAmount = 2,
                mid = "« Une lettre ? Pour moi ? … « Cher grand-père, je cours vite. Momo. » Ah, cette petite. »", ask = "« J'ai une lettre pour Daichi, au grand lac. Je la porte depuis trois jours, et je passe toujours quand il dort ! »", done = "« Il a dit quoi ? « Cette petite » ? C'est une longue réponse, ça, pour lui ! »" },
            new SideQuest { id = "fumio1", giver = "fumio", title = "L'histoire sans fin", kind = QuestKind.Livrer, amount = 1, target = "takeo", coins = 90, extra = ItemId.Papier, extraAmount = 6,
                mid = "« Ma maison ? Elle était en bambou. Il y a eu une bougie. Et on a reconstruit en pierre. Voilà. C'est fini. »", ask = "« J'ai une histoire sans fin. Takeo, à la bambouseraie, en a une. Enfin, la sienne brûle à la fin. Va lui demander. »", done = "« « Et on a reconstruit en pierre. » Oh, c'est une très bonne fin. Je la prends. »" },
            new SideQuest { id = "ryota1", giver = "ryota", title = "De quoi forger en marchant", kind = QuestKind.Apporter, item = ItemId.Minerai, amount = 6, coins = 80, extra = ItemId.Lingot, extraAmount = 4,
                ask = "« Six minerais de fer. Je forge en marchant. C'est mauvais pour les pieds, excellent pour les lames. »", done = "« Du bon fer ! Tiens, j'ai déjà fini. Je t'avais dit : en marchant. »" },
            new SideQuest { id = "ryota2", giver = "ryota", title = "L'essai des lames", kind = QuestKind.Yokai, amount = 12, coins = 200, armor = 0,
                ask = "« Une lame, ça s'essaie dehors, la nuit. Douze yokai. Reviens me dire si ça coupe. S'il te manque un bras, je le saurai. »", done = "« Douze, et tes deux bras. C'est de la belle ouvrage. La tienne, pas la mienne. »" },

            // Les biomes
            new SideQuest { id = "minato1", giver = "minato", title = "Le corail de la tempête", kind = QuestKind.Apporter, item = ItemId.Corail, amount = 4, coins = 90, extra = ItemId.Sushi, extraAmount = 3,
                ask = "« Quatre coraux. C'est pour réparer la coque. Oui, avec du corail. Non, je ne suis pas charpentier. »", done = "« Magnifique ! Elle fuit toujours, mais maintenant elle fuit en rouge. »" },
            new SideQuest { id = "minato2", giver = "minato", title = "Du sel pour le désert", kind = QuestKind.Livrer, amount = 1, target = "sunao", coins = 130, extra = ItemId.Perle, extraAmount = 3,
                mid = "« Du sel de mer ! Enfin ! Le désert, c'est beau, mais c'est fade. »", ask = "« Sunao, à l'oasis, tout au sud, m'a demandé du sel de mer. Elle dit que le désert manque de goût. Tu lui portes ? »", done = "« Elle a salé quoi ? … Le thé. Oh là là. »" },
            new SideQuest { id = "kaede1", giver = "kaede", title = "Un manche tout neuf", kind = QuestKind.Apporter, item = ItemId.Planche, amount = 10, coins = 70, extra = ItemId.Papier, extraAmount = 8,
                ask = "« Mon balai a rendu l'âme. Dix planches, et j'en fais un pour chaque jour de la semaine. Et trois pour dimanche. »", done = "« Dix ! Les feuilles n'ont qu'à bien se tenir. Elles ne se tiennent jamais. »" },
            new SideQuest { id = "kaede2", giver = "kaede", title = "Une feuille pour l'hiver", kind = QuestKind.Livrer, amount = 1, target = "yukio", coins = 120, extra = ItemId.RuneVent, extraAmount = 1,
                mid = "« Du rouge ! Regarde, sur mon bonhomme de neige, ça lui fait un chapeau. Dis-lui qu'il pleure. De joie. Ou il fond. »", ask = "« Yukio, au refuge des neiges, n'a jamais vu l'automne. Apporte-lui cette feuille rouge. Choisis bien tes poches, elle est fragile. »", done = "« Il l'a mise où ? Sur le bonhomme de neige ? … C'est parfait. »" },
            new SideQuest { id = "yukio1", giver = "yukio", title = "La bouilloire du refuge", kind = QuestKind.Apporter, item = ItemId.GlaceEternelle, amount = 5, coins = 110, extra = ItemId.Fourrure, extraAmount = 3,
                ask = "« Cinq morceaux de glace éternelle. Pour le thé glacé. Non, je ne plaisante jamais avec le thé. »", done = "« Glacé pour toujours ! Il faut le boire en 400 ans. J'ai commencé. »" },
            new SideQuest { id = "yukio2", giver = "yukio", title = "Les pas dans la neige", kind = QuestKind.Yokai, amount = 10, coins = 180, extra = ItemId.RuneGlace, extraAmount = 1,
                ask = "« La nuit, quelque chose marche autour du chalet. Dix paires de pieds, je dirais. Va leur dire qu'on est complet. »", done = "« Plus un bruit. J'ai gardé une trace de pas en souvenir. Elle est mignonne. »" },
            new SideQuest { id = "kinoko1", giver = "kinoko", title = "Le bouillon du soir", kind = QuestKind.Apporter, item = ItemId.Soupe, amount = 3, coins = 90, extra = ItemId.ElixirLune, extraAmount = 2,
                ask = "« Trois soupes, et je te montre mon secret. C'est un champignon. Tous mes secrets sont des champignons. »", done = "« Voilà mon secret. … Oui, c'est un champignon. Tu t'attendais à quoi ? »" },
            new SideQuest { id = "kinoko2", giver = "kinoko", title = "Une spore voyageuse", kind = QuestKind.Livrer, amount = 1, target = "numa", coins = 130, extra = ItemId.Cristal, extraAmount = 2,
                mid = "« Oh, une petite spore ! Pose-la là. … Elle a poussé. Elle m'a pris ma place. Je l'adore. »", ask = "« Cette spore veut voir du pays. Porte-la à Numa, dans les marais. Elle adore l'humidité. Ne lui parle pas trop, elle pousse. »", done = "« Elle est déjà plus haute que lui ? Je suis si fière. »" },
            new SideQuest { id = "numa1", giver = "numa", title = "Le toit des grenouilles", kind = QuestKind.Apporter, item = ItemId.Bois, amount = 30, coins = 80, extra = ItemId.Minerai, extraAmount = 6,
                ask = "« Elles veulent un toit. Trente bûches. Je leur ai dit qu'elles étaient des grenouilles. Elles ont dit « coâ ». J'ai cédé. »", done = "« Elles ont voté. Tu es grenouille d'honneur. Ne ris pas, il y a une cérémonie. »" },
            new SideQuest { id = "numa2", giver = "numa", title = "Un mot pour l'exploratrice", kind = QuestKind.Livrer, amount = 1, target = "rei", coins = 120, extra = ItemId.RuneGarde, extraAmount = 1,
                mid = "« MON CARNET ! Deux ans de notes ! … Il y a une fleur page 40. Je la garde. »", ask = "« Rei campe dans la jungle, au sud. J'ai retrouvé son carnet dans la vase. Il est un peu mou. Les pages du milieu ont germé. »", done = "« Il était important, ce carnet ? Elle a pleuré ? De joie ? Ah. Bien. »" },
            new SideQuest { id = "rei1", giver = "rei", title = "Les offrandes du temple", kind = QuestKind.Apporter, item = ItemId.FleurDeLune, amount = 3, coins = 140, extra = ItemId.RuneForce, extraAmount = 1,
                ask = "« Le temple aime les fleurs de lune, c'est gravé partout. Trois. S'il ne s'ouvre pas, au moins, il sentira bon. »", done = "« Il a fait « clac » ! … C'était ma tente. Mais quand même, il a FAILLI. »" },
            new SideQuest { id = "rei2", giver = "rei", title = "La grande carte", kind = QuestKind.Explorer, amount = 16, coins = 350, gear = ItemId.SabreNeon,
                ask = "« Seize lieux. Voilà ce qu'il y a à voir, du village jusqu'au bout du monde. Moi, j'en ai fait un. Prouve-moi que c'est possible. »", done = "« SEIZE ?! Assieds-toi. Non, raconte debout. Non, assieds-toi. Oh, prends ça, je n'en suis plus digne. »" },
            new SideQuest { id = "sunao1", giver = "sunao", title = "Un peu d'or dans le sable", kind = QuestKind.Apporter, item = ItemId.MineraiOr, amount = 4, coins = 150, extra = ItemId.Diamant, extraAmount = 1,
                ask = "« Quatre minerais d'or. Les rochers dorés, là-bas, ils en sont pleins. Moi, je ne tape pas sur les cailloux, j'ai des bagues. »", done = "« Joli ! Ça me fera une bague de plus. Pour ne pas taper sur les cailloux. »" },
            new SideQuest { id = "sunao2", giver = "sunao", title = "Le thé qui traverse tout", kind = QuestKind.Livrer, amount = 1, target = "kaede", coins = 160, extra = ItemId.RuneFoudre, extraAmount = 1,
                mid = "« Du thé du désert ? Gloup. … OH. Oh là là. Recule, je vais balayer TOUTE la forêt. »", ask = "« Kaede, aux érables, tout au nord-est, n'a jamais goûté mon thé. C'est à l'autre bout du monde. C'est pour ça que c'est toi qui y vas. »", done = "« Elle l'a bu ? Elle a aimé ? Elle a… balayé plus vite. Oui, il est un peu fort. »" },
            new SideQuest { id = "enji1", giver = "enji", title = "Nourrir grand-mère", kind = QuestKind.Apporter, item = ItemId.Charbon, amount = 15, coins = 110, extra = ItemId.Lingot, extraAmount = 4,
                ask = "« Grand-mère, c'est la forge. Elle mange du charbon. Quinze morceaux. Et dis-lui bonjour en arrivant, sinon elle boude. »", done = "« Tu as entendu ce ronflement ? C'est un merci. C'est même un deuxième merci. »" },
            new SideQuest { id = "enji2", giver = "enji", title = "Le feu et la cendre", kind = QuestKind.Apporter, item = ItemId.PierreFeu, amount = 3, coins = 220, extra = ItemId.RuneFeu, extraAmount = 1,
                ask = "« Trois pierres de feu. Avec ça, elle brûlera encore cent ans. Après, ce sera le problème de quelqu'un d'autre. »", done = "« Cent ans de plus. Tiens, c'est une rune qu'elle a crachée en 1702. Elle est encore chaude. »" },
        };

        static QuestSave Save(string id) => P.S.sideQuests.Find(q => q.id == id);
        public static bool Taken(SideQuest q) { var s = Save(q.id); return s != null && !s.done; }
        public static bool Finished(SideQuest q) { var s = Save(q.id); return s != null && s.done; }
        static string Owner(string giver) => giver == "yoru2" ? "yoru" : giver;

        /// <summary>La quête en cours ou à proposer de ce personnage (null = il n'a plus rien à demander).</summary>
        static SideQuest Next(string giver)
        {
            giver = Owner(giver);
            foreach (var q in All)
            {
                if (q.giver != giver || Finished(q)) continue;
                if (q.kind == QuestKind.Livrer && !Taken(q) && !Arrived(Find(q.target))) continue; // on ne connaît pas encore le destinataire
                return q;
            }
            return null;
        }

        public static int Progress(SideQuest q)
        {
            var s = Save(q.id);
            switch (q.kind)
            {
                case QuestKind.Apporter: return P.Inv != null ? Mathf.Min(q.amount, P.Inv.Count(q.item)) : 0;
                case QuestKind.Especes: return Mathf.Min(q.amount, CreatureCollection.CapturedSpecies);
                case QuestKind.Construire:
                    int built = 0;
                    if (BuildMode.Instance != null) foreach (var b in BuildMode.Instance.Buildings) if (b != null && b.id == q.building) built++;
                    return Mathf.Min(q.amount, built);
                case QuestKind.Explorer: return Mathf.Min(q.amount, LandsFound);
                default: return s != null ? Mathf.Min(Target(q), s.count) : 0;
            }
        }
        public static int Target(SideQuest q) => q.kind == QuestKind.Boss || q.kind == QuestKind.Visiter ? 1 : q.amount;
        static bool Ready(SideQuest q) => Taken(q) && Progress(q) >= Target(q);

        static readonly string[] Worlds = { "le carrefour", "le monde sauvage", "la montagne", "Néo-Kaze, la ville", "un donjon", "la mer d'en bas", "la mine", "le volcan" };

        public static string Goal(SideQuest q)
        {
            string where = q.target == "montagne" ? " à la montagne" : q.target == "ville" ? " en ville" : q.target == "mer" ? " dans la mer d'en bas" : q.target == "mine" ? " dans la mine" : q.target == "volcan" ? " au volcan" : "";
            string who = q.target != null && where == "" ? CreatureDatabase.Get(q.target)?.name : null;
            switch (q.kind)
            {
                case QuestKind.Apporter: return $"Apporte {q.amount} {ItemDatabase.Name(q.item)}";
                case QuestKind.Vaincre: return who != null ? $"Calme {q.amount} {who} ensorcelé(s)" : $"Calme {q.amount} créatures ensorcelées{where}";
                case QuestKind.Capturer: return who != null ? $"Capture un {who}" : $"Capture {q.amount} créatures{where}";
                case QuestKind.Especes: return $"Aie {q.amount} espèces différentes dans ton carnet (C)";
                case QuestKind.Boss: return $"Bats {CreatureDatabase.Bosses[q.amount].name}";
                case QuestKind.Livrer: var to = Find(q.target); return $"Va voir {to.name} ({(to.world == "terres" ? LandName(to) : to.world == "ville" ? "Néo-Kaze" : to.world == "mer" ? "mer d'en bas" : to.world == "mine" ? "la mine" : to.world == "volcan" ? "le volcan" : to.world == "montagne" ? "montagne" : "village")}) de sa part";
                case QuestKind.Yokai: return $"Chasse {q.amount} yokai la nuit, hors du village";
                case QuestKind.Explorer: return $"Découvre {q.amount} lieux autour du village";
                case QuestKind.Construire: return $"Construis : {BuildingDatabase.Get(q.building).name}{(q.amount > 1 ? " x" + q.amount : "")}";
                case QuestKind.Donjon: return q.amount > 1 ? $"Termine {q.amount} donjons" : "Termine un donjon";
                default: return $"Visite {Worlds[q.amount]}";
            }
        }

        static string Prize(SideQuest q)
        {
            string s = $"{q.coins} pièces";
            if (q.extraAmount > 0) s += $", {q.extraAmount} {ItemDatabase.Name(q.extra)}";
            if (q.gear != ItemId.None) s += $", une arme : {ItemDatabase.Name(q.gear)}";
            if (q.armor >= 0) s += $", une pièce d'armure {Arsenal.SetNames[q.armor]}";
            return s;
        }

        // ------------------------------------------------------------------ Ce qui fait avancer les quêtes

        static void Count(QuestKind kind, System.Func<SideQuest, bool> match)
        {
            foreach (var q in All)
            {
                if (q.kind != kind || !Taken(q) || !match(q)) continue;
                var s = Save(q.id);
                if (s.count >= Target(q)) continue;
                s.count++;
                P.Toast(s.count >= Target(q) ? $"✔ {q.title} : retourne voir {Find(q.giver).name} !" : $"{q.title} : {s.count}/{Target(q)}", 3f);
                if (s.count >= Target(q)) AudioManager.Play(Sfx.Spirit);
            }
        }

        public static void Defeated(RealmCreature c, RealmManager.Place where)
        {
            string world = where == RealmManager.Place.Mountain ? "montagne" : where == RealmManager.Place.City ? "ville" : where == RealmManager.Place.Sea ? "mer" : where == RealmManager.Place.Mine ? "mine" : where == RealmManager.Place.Volcano ? "volcan" : "";
            Count(QuestKind.Vaincre, q => q.target == null || q.target == world || q.target == c.info.id);
        }
        public static void Visited(int world) => Count(QuestKind.Visiter, q => q.amount == world);
        public static void BossDown(int index) => Count(QuestKind.Boss, q => q.amount == index);
        public static void DungeonDone() => Count(QuestKind.Donjon, q => true);
        static void OnCaptured(RealmCreature c) => Count(QuestKind.Capturer, q => q.target == null || q.target == c.info.world || q.target == c.info.id);

        // ------------------------------------------------------------------ Parler

        static readonly HashSet<string> greeted = new HashSet<string>();
        static bool Known(string giver) { giver = Owner(giver); int since = Find(giver)?.since ?? 0; return (since > 0 && Village.Story.StoryManager.State.quest > since) || greeted.Contains(giver) || (giver == "yoru" ? P.S.ferrymanMet : P.S.sideQuests.Exists(s => s.id.StartsWith(giver))); }

        /// <summary>On a déjà fait connaissance (pour les lettres des habitants lointains).</summary>
        public static bool Met(string id) => Find(id) != null && Known(id);

        static void Talk(string id)
        {
            var g = Find(id);
            AudioManager.Play(Sfx.Click);
            if (Village.Story.StoryManager.SagaTalk(Owner(id))) { greeted.Add(Owner(id)); return; } // l'histoire d'abord
            if (!Known(id))
            {
                greeted.Add(Owner(id));
                if (Owner(id) == "yoru") { P.S.ferrymanMet = true; AudioManager.Play(Sfx.Spirit); }
                P.Say(g.name, g.hello, 10f);
                if (id == "dosan" && P.S.pickTier == 0)
                {
                    P.S.pickTier = 1;
                    AudioManager.Play(Sfx.Pickup);
                    P.Toast("Dosan te donne sa vieille pioche de bois ! Elle sert toute seule : avance contre la roche et creuse.", 6f);
                }
                return;
            }
            foreach (var d in All) // quelqu'un nous a envoyé ici
                if (Waiting(d, Owner(id))) { P.Say(g.name, d.mid, 9f); AudioManager.Play(Sfx.Spirit); Count(QuestKind.Livrer, x => x == d); return; }
            var q = Next(id);
            if (q != null && Ready(q)) { Finish(q, g); return; }

            var entries = new List<ShopUI.Entry>();
            if (Owner(id) == "yoru" && g.world == "village")
                entries.Add(new ShopUI.Entry { icon = RealmArt.Arch("3a1a7a", "8a4af0", "e0c0ff"), label = () => "<b>Emmène-moi ailleurs</b>\n<size=19>Vers le carrefour des portails</size>", onClick = () => { ShopUI.Instance.Close(); RealmManager.Instance?.GoToHub(); } });
            if (q != null)
                entries.Add(new ShopUI.Entry
                {
                    icon = MapArt.Icon("quete"),
                    label = () => Taken(q) ? $"<b>{q.title}</b>  ({Progress(q)}/{Target(q)})\n<size=19>{Goal(q)}</size>" : $"<b>{q.title}</b>  <color=#ffd870>(!)</color>\n<size=19>« J'aurais quelque chose à te demander… »</size>",
                    onClick = () => { if (Taken(q)) { ShopUI.Instance.Close(); P.Say(g.name, $"{q.ask}\n{Goal(q)} ({Progress(q)}/{Target(q)})", 7f); } else Offer(q, g); },
                });
            Shop(id, entries);
            entries.Add(new ShopUI.Entry { label = () => "Discuter", onClick = () => { ShopUI.Instance.Close(); P.Say(g.name, g.lines[Random.Range(0, g.lines.Length)], 6f); } });
            ShopUI.Instance?.Open($"{g.name}, {g.role}", entries);
        }

        /// <summary>Une livraison pour ce personnage, pas encore donnée.</summary>
        static bool Waiting(SideQuest q, string giver) => q.kind == QuestKind.Livrer && q.target == giver && Taken(q) && Progress(q) == 0;

        static void OnYokai(Yokai y, bool defeated) { if (defeated) Count(QuestKind.Yokai, q => true); }

        static void Offer(SideQuest q, Giver g)
        {
            ShopUI.Instance?.Open(q.title, new List<ShopUI.Entry>
            {
                new ShopUI.Entry { icon = Portrait(g), label = () => $"<size=20>{q.ask}</size>", onClick = () => Accept(q, g) },
                new ShopUI.Entry { icon = MapArt.Icon("quete"), label = () => $"<b>J'accepte !</b>\n<size=18>{Goal(q)}. Récompense : {Prize(q)}</size>", onClick = () => Accept(q, g) },
                new ShopUI.Entry { label = () => "Plus tard", onClick = () => ShopUI.Instance.Close() },
            });
        }

        static void Accept(SideQuest q, Giver g)
        {
            ShopUI.Instance?.Close();
            if (Save(q.id) != null) return;
            var s = new QuestSave { id = q.id };
            // Ce qui est déjà fait compte : un monde déjà visité, un grand ennemi déjà vaincu
            if (q.kind == QuestKind.Visiter && (P.S.worldsSeen & (1 << q.amount)) != 0) s.count = 1;
            if (q.kind == QuestKind.Boss && (P.S.bossesDown & (1 << q.amount)) != 0) s.count = 1;
            P.S.sideQuests.Add(s);
            AudioManager.Play(Sfx.Spirit);
            P.Toast(Ready(q) ? $"Nouvelle quête : {q.title}. Tu as déjà ce qu'il faut : reparle à {g.name} !" : $"Nouvelle quête : {q.title}. {Goal(q)}.", 4.5f);
        }

        static void Finish(SideQuest q, Giver g)
        {
            if (q.kind == QuestKind.Apporter && !P.Inv.Pay(new[] { new Cost(q.item, q.amount) })) return;
            Save(q.id).done = true;
            P.Inv.AddCoins(q.coins);
            Skills.AddXp(25);
            string got = $"+{q.coins} pièces";
            if (q.extraAmount > 0) { P.Give(q.extra, q.extraAmount); got += $", +{q.extraAmount} {ItemDatabase.Name(q.extra)}"; }
            if (q.armor >= 0)
            {
                int id = Arsenal.Missing(q.armor);
                if (id >= 0 && Arsenal.GiveArmor(id)) got += $", {Arsenal.Armors[id].name} ({Arsenal.StatsOf(Arsenal.Armors[id])})";
                else { P.Inv.AddCoins(80); got += ", +80 pièces (tu as déjà toute cette armure)"; }
            }
            if (q.gear != ItemId.None)
            {
                var gear = Arsenal.Of(q.gear);
                if (Arsenal.Owned(gear)) { P.Inv.AddCoins(100); got += ", +100 pièces (tu as déjà cette arme)"; }
                else { P.Give(q.gear, 1); got += $", une arme {Arsenal.RarityNames[gear.rarity]} : {ItemDatabase.Name(q.gear)}"; }
            }
            AudioManager.Play(Sfx.Spirit);
            if (P.Player != null) Sparkles.Burst((Vector2)P.Player.transform.position + new Vector2(0f, 1.2f), Sparkles.Party, 30, 5f, 1f, 3f);
            P.Say(g.name, $"{q.done}\n({got})", 9f);
            Plus.Fame.QuestDone(Owner(q.giver));
        }

        // ------------------------------------------------------------------ Les boutiques

        static void Shop(string id, List<ShopUI.Entry> e)
        {
            switch (id)
            {
                case "iwao":
                    e.Add(Buy(ItemId.Talisman, 3, 30));
                    e.Add(Buy(ItemId.Soupe, 1, 18));
                    break;
                case "yuna":
                    Arsenal.AddEntries(e);
                    e.Add(Buy(ItemId.Lingot, 1, 35));
                    break;
                case "kaito":
                    Arsenal.AddEntries(e);
                    e.Add(Buy(ItemId.Lingot, 1, 35));
                    break;
                case "mei":
                    e.Add(new ShopUI.Entry { icon = ItemDatabase.Icon(ItemId.Soupe), label = () => "Un grand bol de nouilles (15 pièces)\n<size=19>Tous tes cœurs reviennent</size>", onClick = () =>
                    {
                        if (!P.Inv.SpendCoins(15)) { P.Toast("Il te faut 15 pièces."); return; }
                        ShopUI.Instance.Close();
                        P.Player.GetComponent<PlayerHealth>()?.Heal(99);
                        P.Say("Mei", "« Et voilà ! Extra-piment, extra-néon ! » Sluuurp. (Tous tes cœurs sont revenus)", 4f);
                    } });
                    e.Add(Buy(ItemId.Onigiri, 2, 16));
                    e.Add(Buy(ItemId.Sushi, 1, 22));
                    break;
                case "nova":
                    e.Add(Buy(ItemId.Circuit, 1, 22));
                    e.Add(Buy(ItemId.CelluleEnergie, 1, 34));
                    e.Add(Sell(ItemId.Fourrure, 14));
                    e.Add(Sell(ItemId.GlaceEternelle, 12));
                    e.Add(Sell(ItemId.FerCeleste, 16));
                    break;
                case "nami":
                    e.Add(new ShopUI.Entry { icon = CreatureDatabase.Portrait("Perlune"), label = () => "Soigner toute mon équipe\n<size=19>C'est gratuit. Nami adore ça</size>", onClick = () =>
                    {
                        ShopUI.Instance.Close();
                        Team.HealAll();
                        P.Player.GetComponent<PlayerHealth>()?.Heal(99);
                        AudioManager.Play(Sfx.Spirit);
                        P.Say("Nami", "« Voilà. Tout le monde brille. Même toi, un peu. » (Ton équipe et tes cœurs sont soignés)", 4f);
                    } });
                    e.Add(Trade(ItemId.Perle, 4, ItemId.EclatPortail, 1));
                    e.Add(Trade(ItemId.Corail, 3, ItemId.Talisman, 3));
                    e.Add(Sell(ItemId.Perle, 18));
                    e.Add(Sell(ItemId.Corail, 10));
                    break;
                case "dosan":
                    e.Add(Tiers.Entry());
                    e.Add(Tiers.MeltEntry());
                    e.Add(Buy(ItemId.Charbon, 2, 14));
                    e.Add(Buy(ItemId.Planche, 2, 16));
                    e.Add(Sell(ItemId.Charbon, 3));
                    e.Add(Sell(ItemId.Minerai, 6));
                    e.Add(Sell(ItemId.MineraiOr, 12));
                    e.Add(Sell(ItemId.Diamant, 50));
                    break;
                case "homura":
                    e.Add(Tiers.Entry());
                    e.Add(Buy(ItemId.Soupe, 1, 18));
                    e.Add(Buy(ItemId.Charbon, 2, 14));
                    e.Add(Sell(ItemId.PierreFeu, 14));
                    e.Add(Sell(ItemId.AcierLave, 60));
                    break;
                case "daichi":
                    e.Add(Sell(ItemId.Poisson, 9));
                    e.Add(Sell(ItemId.Koi, 60));
                    e.Add(Buy(ItemId.Sushi, 1, 32));
                    break;
                case "shizu":
                    e.Add(Meal("Shizu", "« Voilà, bien chaude. Souffle d'abord. » (Tous tes cœurs sont revenus)"));
                    e.Add(Buy(ItemId.Soupe, 1, 18));
                    break;
                case "takeo":
                    e.Add(Buy(ItemId.Planche, 3, 24));
                    e.Add(Buy(ItemId.Papier, 2, 18));
                    break;
                case "haruko":
                    e.Add(Buy(ItemId.Dango, 2, 20));
                    e.Add(Buy(ItemId.GraineRadis, 5, 18));
                    e.Add(Buy(ItemId.GraineLune, 2, 20));
                    break;
                case "seiran":
                    e.Add(Trade(ItemId.AmeYokai, 5, ItemId.Cristal, 1));
                    e.Add(Buy(ItemId.Talisman, 3, 30));
                    e.Add(Buy(ItemId.Encens, 1, 45));
                    break;
                case "kinu":
                    e.Add(new ShopUI.Entry { icon = ItemDatabase.Icon(ItemId.ElixirLune), label = () => "Le grand bain pour toute l'équipe (10 pièces)\n<size=19>Soigne tes cœurs et tes créatures</size>", onClick = () =>
                    {
                        if (!P.Inv.SpendCoins(10)) { P.Toast("Il te faut 10 pièces."); return; }
                        ShopUI.Instance.Close();
                        Team.HealAll();
                        P.Player.GetComponent<PlayerHealth>()?.Heal(99);
                        AudioManager.Play(Sfx.Water);
                        P.Say("Kinu", "« Tout propres, tout neufs ! Non, on ne s'ébroue pas ici. » (Ton équipe et tes cœurs sont soignés)", 4f);
                    } });
                    e.Add(Buy(ItemId.ElixirLune, 1, 80));
                    break;
                case "hanae":
                    e.Add(Buy(ItemId.GraineLune, 3, 28));
                    e.Add(Buy(ItemId.FleurDeLune, 1, 45));
                    break;
                case "bunta":
                    for (int i = 0; i < 5; i++) // l'étalage change chaque jour
                    {
                        var (item, n, price) = CampStock[(LifeManager.Day * 5 + i) % CampStock.Length];
                        e.Add(Buy(item, n, price));
                    }
                    break;
                case "ran":
                    e.Add(Meal("Ran", "« Mange ! Encore ! Voilà, tu as des joues. » (Tous tes cœurs sont revenus)"));
                    e.Add(Buy(ItemId.Onigiri, 2, 16));
                    e.Add(Buy(ItemId.Ragout, 1, 30));
                    break;
                case "itsuki":
                    e.Add(Trade(ItemId.Cristal, 2, ItemId.EclatPortail, 1));
                    e.Add(Buy(ItemId.Fumigene, 1, 35));
                    break;
                case "minato":
                    e.Add(Buy(ItemId.Corail, 2, 34));
                    e.Add(Buy(ItemId.Sushi, 2, 56));
                    e.Add(Sell(ItemId.Perle, 20));
                    e.Add(Sell(ItemId.Corail, 11));
                    e.Add(Sell(ItemId.Poisson, 10));
                    break;
                case "kaede":
                    e.Add(Buy(ItemId.Papier, 5, 40));
                    e.Add(Buy(ItemId.Planche, 5, 38));
                    e.Add(Trade(ItemId.Papier, 8, ItemId.Cristal, 1));
                    break;
                case "yukio":
                    e.Add(Meal("Yukio", "« Du chocolat brûlant. Souffle. Non, plus fort. » (Tous tes cœurs sont revenus)"));
                    e.Add(Buy(ItemId.Fourrure, 1, 30));
                    e.Add(Sell(ItemId.GlaceEternelle, 13));
                    e.Add(Sell(ItemId.FerCeleste, 17));
                    break;
                case "kinoko":
                    e.Add(Buy(ItemId.Soupe, 2, 34));
                    e.Add(Buy(ItemId.Ragout, 1, 28));
                    e.Add(Buy(ItemId.ElixirLune, 1, 70));
                    break;
                case "numa":
                    e.Add(Buy(ItemId.Minerai, 3, 36));
                    e.Add(Buy(ItemId.GraineLune, 3, 26));
                    e.Add(Trade(ItemId.Minerai, 6, ItemId.Lingot, 2));
                    break;
                case "rei":
                    e.Add(Buy(ItemId.Talisman, 5, 45));
                    e.Add(Buy(ItemId.Fumigene, 1, 32));
                    e.Add(Trade(ItemId.EclatPortail, 3, ItemId.Cristal, 2));
                    break;
                case "sunao":
                    e.Add(Buy(ItemId.OfudaFeu, 3, 32));
                    e.Add(Buy(ItemId.Dango, 3, 28));
                    e.Add(Sell(ItemId.MineraiOr, 14));
                    e.Add(Sell(ItemId.Diamant, 55));
                    e.Add(Sell(ItemId.AmeYokai, 16));
                    break;
                case "enji":
                    Arsenal.AddEntries(e);
                    e.Add(Buy(ItemId.Charbon, 4, 26));
                    e.Add(Sell(ItemId.PierreFeu, 15));
                    break;
                case "ryota":
                    Arsenal.AddEntries(e);
                    e.Add(Buy(ItemId.Lingot, 1, 35));
                    break;
                case "tama":
                    e.Add(Buy(ItemId.Talisman, 3, 30));
                    break;
            }
        }

        static readonly (ItemId item, int n, int price)[] CampStock =
        {
            (ItemId.Talisman, 3, 28), (ItemId.OfudaFeu, 3, 35), (ItemId.FeuArtifice, 3, 25), (ItemId.Lingot, 1, 38), (ItemId.Cristal, 1, 70), (ItemId.Planche, 6, 42), (ItemId.Brique, 4, 36),
            (ItemId.PerleBraise, 1, 50), (ItemId.PerleMaree, 1, 50), (ItemId.PerleFoudre, 1, 50), (ItemId.Fourrure, 1, 35), (ItemId.Circuit, 1, 30), (ItemId.Corail, 1, 28), (ItemId.Charbon, 3, 24), (ItemId.GlaceEternelle, 1, 32), (ItemId.Encens, 1, 45),
        };

        static ShopUI.Entry Meal(string who, string text) => new ShopUI.Entry
        {
            icon = ItemDatabase.Icon(ItemId.Soupe),
            label = () => "Un repas chaud (15 pièces)\n<size=19>Tous tes cœurs reviennent</size>",
            onClick = () =>
            {
                if (!P.Inv.SpendCoins(15)) { P.Toast("Il te faut 15 pièces."); return; }
                ShopUI.Instance.Close();
                P.Player.GetComponent<PlayerHealth>()?.Heal(99);
                P.Say(who, text, 4f);
            },
        };

        static ShopUI.Entry Buy(ItemId item, int n, int price) => new ShopUI.Entry
        {
            icon = ItemDatabase.Icon(item),
            label = () => $"Acheter : {(n > 1 ? n + " " : "")}{ItemDatabase.Name(item)} ({price} pièces)   <size=18>(tu en as {P.Inv.Count(item)})</size>",
            onClick = () =>
            {
                if (!P.Inv.SpendCoins(price)) { P.Toast($"Il te faut {price} pièces."); return; }
                P.Give(item, n);
                AudioManager.Play(Sfx.Coin);
            },
        };

        static ShopUI.Entry Trade(ItemId give, int n, ItemId get, int many) => new ShopUI.Entry
        {
            icon = ItemDatabase.Icon(get),
            label = () => $"Échanger {n} {ItemDatabase.Name(give)} contre {many} {ItemDatabase.Name(get)}   <size=18>(tu en as {P.Inv.Count(give)})</size>",
            onClick = () =>
            {
                if (!P.Inv.Pay(new[] { new Cost(give, n) })) { P.Toast($"Il te faut {n} {ItemDatabase.Name(give)}."); return; }
                P.Give(get, many);
                AudioManager.Play(Sfx.Coin);
            },
        };

        static ShopUI.Entry Sell(ItemId item, int price) => new ShopUI.Entry
        {
            icon = ItemDatabase.Icon(item),
            label = () => $"Vendre : {ItemDatabase.Name(item)} (+{price} pièces)   <size=18>(tu en as {P.Inv.Count(item)})</size>",
            onClick = () =>
            {
                if (P.Inv.Count(item) <= 0) { P.Toast($"Tu n'as pas de {ItemDatabase.Name(item)}."); return; }
                P.Inv.Remove(item, 1);
                P.Inv.AddCoins(price);
                AudioManager.Play(Sfx.Coin);
            },
        };

        // ------------------------------------------------------------------ Les personnages

        public static Texture2D Sheet(string name)
        {
            // Un habitant appelé par son nom (un allié, un portrait) : sa vraie planche
            var who = System.Array.Find(Givers, g => g.name == name);
            if (who != null && who.sheet != name) name = who.sheet;
            int perso = PersoArt.IndexOf(name);
            if (perso >= 0) return PersoArt.Sheet(perso);
            int i = PackArt.VillagerIndexOf(name);
            return PackArt.VillagerTexture(i >= 0 ? i : P.Hash(name));
        }

        public static Sprite Portrait(Giver g)
        {
            var t = Sheet(g.sheet);
            var s = t != null && PackArt.Has ? PackArt.Instance.CharacterSheet(t) : null;
            return s != null && s.Length > 0 ? s[0] : null;
        }

        static RealmNpc Make(Giver g, Vector2 at, Transform parent)
        {
            var n = RealmNpc.Create(g.name, Sheet(g.sheet), g.tint, at, parent, 1.2f);
            n.hint = () => $"Parler à {g.name}, {g.role}";
            n.unknown = () => !Known(g.id);
            n.talk = () => Talk(g.id);
            n.alert = () => { if (Village.Story.StoryManager.SagaWants(Owner(g.id)) || !Known(g.id) || System.Array.Exists(All, d => Waiting(d, Owner(g.id)))) return true; var q = Next(g.id); return q != null && (!Taken(q) || Ready(q)); };
            return n;
        }

        /// <summary>Les habitants d'un monde qui ont quelque chose à dire.</summary>
        public static void Populate(string world, Transform root, Vector2 origin)
        {
            if (!PackArt.Has) return;
            foreach (var g in Givers)
            {
                if (g.world != world || !Arrived(g) || (there.TryGetValue(g.id, out var n) && n != null)) continue;
                there[g.id] = Make(g, origin + g.spot, root);
            }
        }

        static readonly Dictionary<string, RealmNpc> there = new Dictionary<string, RealmNpc>();
        static bool Arrived(Giver g) => g.since == 0 || Village.Story.StoryManager.State.quest >= g.since;

        /// <summary>Ce personnage est déjà arrivé dans l'histoire (sinon, sa maison est vide).</summary>
        public static bool IsHere(string id) { var g = Find(id); return g == null || Arrived(g); }

        // Pour la grande histoire : qui est où
        public static string NameOf(string id) => Find(id)?.name;
        public static RealmManager.Place? PlaceOf(string id)
        {
            if (id == "genzo") return RealmManager.Place.Village;
            if (id == "yoru" && RealmManager.Instance != null && RealmManager.Instance.Where == RealmManager.Place.Hub) return RealmManager.Place.Hub;
            string world = Find(id)?.world;
            if (world == "terres") return RealmManager.Place.Village;
            return world == "montagne" ? RealmManager.Place.Mountain : world == "ville" ? RealmManager.Place.City : world == "mer" ? RealmManager.Place.Sea : world == "mine" ? RealmManager.Place.Mine : world == "volcan" ? RealmManager.Place.Volcano : world == "village" ? RealmManager.Place.Village : (RealmManager.Place?)null;
        }
        public static Vector2? SpotOf(string id)
        {
            if (!RealmManager.InRealm)
            {
                if (instance != null && instance.here.TryGetValue(id, out var v) && v != null) return v.transform.position;
                var far = Find(id); // un habitant des terres, encore trop loin pour être là : sa maison
                return far != null && far.world == "terres" ? SpotIn(far) : (Vector2?)null;
            }
            if (id == "yoru") id = "yoru2";
            return there.TryGetValue(id, out var n) && n != null ? (Vector2?)n.transform.position : null;
        }

        /// <summary>Pendant un combat de l'histoire, celui qui se bat à côté de toi n'est pas aussi en train de se promener.</summary>
        public static void Hide(string name, bool hidden)
        {
            var g = System.Array.Find(Givers, x => x.name == name);
            if (g == null) return;
            if (instance != null && instance.here.TryGetValue(g.id, out var a) && a != null) a.gameObject.SetActive(!hidden);
            if (there.TryGetValue(g.id, out var b) && b != null) b.gameObject.SetActive(!hidden);
        }

        /// <summary>Le portrait de quelqu'un, par son nom (pour les scènes).</summary>
        public static Sprite Face(string name)
        {
            var g = System.Array.Find(Givers, x => x.name == name);
            if (g != null) return Portrait(g);
            if (name == "Genzo") return Portrait(new Giver { sheet = "Master" });
            if (name == "Kurama") return KuramaArt.Portrait(KitsuPowers.Look, KitsuPowers.Tails);
            if (name == "Le visage") name = "Sora";
            if (Story.StoryManager.IsGuest(name) && PackArt.Has) { var t = Sheet(Story.StoryManager.Guest(name)); var s = t != null ? PackArt.Instance.CharacterSheet(t) : null; if (s != null && s.Length > 0) return s[0]; }
            int perso = PersoArt.IndexOf(name);
            return perso >= 0 && PackArt.Has ? PackArt.Instance.CharacterSheet(PersoArt.Sheet(perso))[0] : null;
        }

        static readonly string[] Crowd = { "Villager", "Villager2", "Villager3", "Villager4", "Villager5", "Villager6", "Woman", "Boy", "OldMan", "Monk", "Village6", "Hunter" };
        static readonly string[] Chatter =
        {
            "« Pas le temps, mon drone m'attend ! »", "« Il paraît qu'il existe un endroit avec un vrai soleil. Tu imagines ? »", "« Joli renard. C'est quel modèle ? »", "« La pluie bleue ? C'est du recyclage de rêves. Enfin, c'est ce que dit la pub. »",
            "« Ne va pas au chantier nord. Le Titan-9 dort d'un seul œil. »", "« Les nouilles de Mei, c'est la vie. »", "« J'ai rendez-vous avec quelqu'un du 41e étage. Les immeubles en ont six. Je suis inquiet. »", "« Tu viens d'un village ? Avec des… arbres ? Pour de vrai ? »",
            "« Mon robot balayeur s'est enfui. Si tu vois un Boulon, dis-lui que je m'excuse. »", "« Attention à la voiture ! … Non, ça va, elle flotte. »", "« Kaito-9 m'a vendu un grille-pain. Il tire des lasers. »", "« Chut. Écoute. La ville ronronne. »",
        };
        static readonly Color[] CrowdTints = { Color.white, new Color(0.8f, 1f, 1f), new Color(1f, 0.85f, 0.97f), new Color(0.9f, 0.88f, 1f), new Color(1f, 0.96f, 0.82f) };

        /// <summary>Un passant de la ville : il va et vient sur son trottoir.</summary>
        public static void Citizen(int i, Transform root, Vector2 from, Vector2 to)
        {
            if (!PackArt.Has) return;
            var n = RealmNpc.Create("Passant", Sheet(Crowd[i % Crowd.Length]), CrowdTints[i % CrowdTints.Length], Vector2.Lerp(from, to, Random.value), root, 0f);
            n.from = from;
            n.to = to;
            n.hint = () => "Discuter";
            n.talk = () => P.Say("Un passant", Chatter[(i + Random.Range(0, 3) * 4) % Chatter.Length], 5f);
        }

        // ------------------------------------------------------------------ Les voyageurs au village

        int landDay = -1;
        readonly Dictionary<string, RealmNpc> here = new Dictionary<string, RealmNpc>();
        float next;

        void Awake() { instance = this; RealmCreature.Captured += OnCaptured; Yokai.Vanishing += OnYokai; }
        void OnDestroy() { RealmCreature.Captured -= OnCaptured; Yokai.Vanishing -= OnYokai; }

        /// <summary>Après un chargement ou une nouvelle partie.</summary>
        public static void Refresh()
        {
            greeted.Clear();
            RealmNode.Reset();
            MineCrew.Reset();
            if (instance == null) return;
            foreach (var n in instance.here.Values) if (n != null) Destroy(n.gameObject);
            instance.here.Clear();
        }

        static bool Present(Giver g, int rank)
        {
            if (LifeManager.Day < 2) return false;
            if (!Arrived(g)) return false;
            if (g.id == "yoru" || Village.Story.StoryManager.SagaWants(g.id)) return true;
            // On a quelque chose à lui donner ou à lui raconter : il est là
            var q = Next(g.id);
            if ((q != null && Ready(q)) || System.Array.Exists(All, d => Waiting(d, g.id))) return true;
            if (g.since > 0) return (LifeManager.Day + rank) % 3 == 0; // ceux de l'histoire passent à tour de rôle, deux ou trois par jour
            if (LifeManager.Hour < 7f || LifeManager.Hour >= 21f) return false;
            return (LifeManager.Day + rank) % 6 == 0; // un seul voyageur par jour
        }

        void Update()
        {
            if (Time.time < next) return;
            next = Time.time + 1f;
            if (P.Started && RealmManager.InRealm && RealmManager.Root != null) Populate(RealmManager.WorldName, RealmManager.Root, RealmManager.AreaOrigin); // un nouveau venu
            if (!P.Started || P.Player == null || !PackArt.Has || Network.NetSession.IsClientOnly || !Village.Story.StoryManager.State.introDone || RealmManager.InRealm) return;
            // Les terres : chacun est chez lui (on ne les crée que quand on approche)
            if (landDay != LifeManager.Day)
            {
                landDay = LifeManager.Day;
                foreach (var g in Givers)
                    if (Roamer(g) >= 0 && here.TryGetValue(g.id, out var gone) && gone != null) { Destroy(gone.gameObject); here.Remove(g.id); }
            }
            foreach (var g in Givers)
            {
                if (g.world != "terres") continue;
                Vector2 at = SpotIn(g);
                bool near = P.Outside && Arrived(g) && Vector2.Distance(P.Player.transform.position, at) < 28f; // ceux des villages de l'histoire : seulement quand on y arrive
                here.TryGetValue(g.id, out var npc);
                if (near && npc == null) here[g.id] = Make(g, at, transform);
                else if (!near && npc != null) { Destroy(npc.gameObject); here.Remove(g.id); }
            }

            int rank = 0;
            foreach (var g in Givers)
            {
                if (g.world != "village") continue;
                bool want = Present(g, rank++);
                here.TryGetValue(g.id, out var npc);
                if (want && npc == null)
                {
                    // Chaque jour, un autre coin du village
                    float a = P.Hash(g.id + LifeManager.Day) % 360 * Mathf.Deg2Rad, far = 8f + P.Hash(LifeManager.Day + g.id) % 6;
                    Vector2 around = LifeManager.StoryPlaza + (g.id == "yoru" ? g.spot : new Vector2(Mathf.Cos(a), Mathf.Sin(a) * 0.8f) * far);
                    here[g.id] = Make(g, Surprises.FreeSpot(around, 0.9f), transform);
                }
                else if (!want && npc != null)
                {
                    Sparkles.Burst((Vector2)npc.transform.position + new Vector2(0f, 0.6f), new[] { Color.white, new Color(0.8f, 0.75f, 1f) }, 12, 2.5f, 0.8f, -1f);
                    Destroy(npc.gameObject);
                    here.Remove(g.id);
                }
            }
        }

        /// <summary>Les personnages présents au village, pour la carte.</summary>
        public static IEnumerable<(Vector2 pos, Sprite face, string name, Color tint)> OnMap()
        {
            if (instance == null) yield break;
            foreach (var g in Givers)
                if (g.world == "terres")
                {
                    if (!Arrived(g)) continue;
                    // Visible dès qu'on connaît le lieu, ou quand on a quelque chose à lui porter
                    if (g.since > 0 || (P.S.landsSeen & (1 << LandOf(g))) != 0 || System.Array.Exists(All, d => Waiting(d, g.id)))
                        yield return (SpotIn(g), Portrait(g), Known(g.id) ? g.name : "", new Color(0.75f, 0.92f, 0.6f));
                }
                else if (instance.here.TryGetValue(g.id, out var n) && n != null)
                    yield return (n.transform.position, Portrait(g), Known(g.id) ? g.name : "Un voyageur", g.id == "yoru" ? new Color(0.72f, 0.55f, 1f) : new Color(0.55f, 0.85f, 0.9f));
        }

        /// <summary>Pour le journal : les quêtes en cours, puis les quêtes finies.</summary>
        public static IEnumerable<(SideQuest quest, Giver giver)> Active()
        {
            foreach (var q in All) if (Taken(q)) yield return (q, Find(q.giver));
        }
        public static int DoneCount { get { int n = 0; foreach (var q in All) if (Finished(q)) n++; return n; } }
        public static string RewardText(SideQuest q) => Prize(q);
    }

    /// <summary>Un personnage des autres mondes, un voyageur ou un passant : il se promène un peu, et répond quand on lui parle.</summary>
    public class RealmNpc : MonoBehaviour, IInteractable, Villagers.IWelcome
    {
        /// <summary>On ne le connaît pas encore : la première fois, on l'accueille avec la touche H.</summary>
        public System.Func<bool> unknown;
        bool New => unknown != null && unknown();
        public string WelcomeHint => New ? (RealmManager.InRealm || !VillageZone.Contains(transform.position) ? "Faire connaissance" : "Accueillir ce visiteur") : null;
        public void Welcome(PlayerInteractor p) => Speak();

        public System.Func<string> hint;
        public System.Action talk;
        public System.Func<bool> alert;
        public Vector2 from, to;   // un passant va de l'un à l'autre
        Vector2 home, target;
        float radius, timer;
        bool walking, side;
        PlayerMotor motor;
        SpriteRenderer mark;

        public static RealmNpc Create(string name, Texture2D sheet, Color tint, Vector2 at, Transform parent, float radius)
        {
            var go = new GameObject(name);
            go.transform.SetParent(parent, false);
            go.transform.position = at;
            var body = P.Game.CreateSprite("Corps", null, at, go.transform);
            body.color = tint;
            var rb = go.AddComponent<Rigidbody2D>();
            rb.gravityScale = 0f;
            rb.freezeRotation = true;
            rb.mass = 3f;
            var c = go.AddComponent<CapsuleCollider2D>();
            c.direction = CapsuleDirection2D.Horizontal;
            c.size = new Vector2(0.6f, 0.3f);
            c.offset = new Vector2(0f, 0.15f);
            foreach (var pc in P.Player.GetComponentsInChildren<Collider2D>()) Physics2D.IgnoreCollision(c, pc); // ne bloque pas le passage
            var motor = go.AddComponent<PlayerMotor>();
            motor.moveSpeed = 2f;
            var visual = go.AddComponent<CharacterVisual>();
            visual.target = body;
            visual.motor = motor;
            visual.ApplySheet(sheet);
            var n = go.AddComponent<RealmNpc>();
            n.motor = motor;
            n.home = at;
            n.radius = radius;
            n.timer = Random.Range(0.5f, 4f);
            n.side = Random.value < 0.5f;
            n.mark = P.Game.CreateSprite("Alerte", CombatFx.Mark(), at + new Vector2(0f, 1.35f), go.transform, 455, lit: false);
            n.mark.enabled = false;
            return n;
        }

        public string Hint(PlayerInteractor p) => New ? null : hint?.Invoke();

        public bool Interact(PlayerInteractor p)
        {
            if (New) P.Toast(HUD.Instance != null && HUD.Instance.Touch ? "Touche le bouton « Accueillir » pour faire connaissance." : "Appuie sur H pour faire connaissance.");
            else Speak();
            return true;
        }

        void Speak()
        {
            walking = false;
            timer = 6f;
            motor.SetMoveInput(Vector2.zero);
            talk?.Invoke();
        }

        float nextAlert;

        void Update()
        {
            if (alert != null && Time.time > nextAlert) { nextAlert = Time.time + 0.5f; mark.enabled = alert(); }
            if (mark.enabled) mark.transform.localPosition = new Vector3(0f, 1.35f + 0.08f * Mathf.Abs(Mathf.Sin(Time.time * 4f)), 0f);

            timer -= Time.deltaTime;
            bool street = from != to;
            if (walking)
            {
                Vector2 d = target - (Vector2)transform.position;
                if (d.magnitude < 0.25f || timer <= 0f) { walking = false; timer = street ? Random.Range(0.3f, 3f) : Random.Range(3f, 8f); motor.SetMoveInput(Vector2.zero); }
                else motor.SetMoveInput(d.normalized * (street ? 0.8f : 0.5f));
                return;
            }
            motor.SetMoveInput(Vector2.zero);
            if (timer > 0f) return;
            if (street) { side = !side; target = side ? to : from; timer = 16f; }
            else { target = home + Random.insideUnitCircle * radius; timer = 4f; }
            walking = true;
        }
    }
}
