using UnityEngine;
using Village.Plus;
using Village.Realms;
using Place = Village.Realms.RealmManager.Place;

namespace Village.Story
{
    /// <summary>
    /// Acte XII — « Les tambours de fer » (voir Notes/La guerre des cités.md).
    /// La guerre n'arrive pas d'un coup : dès Kazeno, on entend des rumeurs (War.Stage 1), dès Takemura les soldats de fer
    /// attaquent les hameaux (2), dès Sakurazaka Hoshizuna est assiégée (3). Cet acte (4) mène l'alliance des cités jusqu'à Tetsugane,
    /// et finit par la paix (5). Le seigneur Gōtetsu brûle les lanternes noires de Kagerō pour forger un « fer d'oubli » qui coupe les esprits ;
    /// parmi elles, sans le savoir, il brûle le nom de sa propre fille.
    /// Toujours ajouter les quêtes à la fin (la sauvegarde retient le numéro de la quête en cours).
    /// </summary>
    public partial class StoryManager
    {
        // Les cités (Decor/Cities.Centers) : Tetsugane (216, -180), Hoshizuna (84, -216), Midoriya (-78, -216), Shirotaki (-222, 222)

        /// <summary>Les ennemis « Guerre… » : des machines de Tetsugane, faites sur le modèle d'une créature (elles ne comptent pas comme elle).</summary>
        static CreatureInfo WarFoe(string id)
        {
            if (shadows.TryGetValue(id, out var known)) return known;
            var real = CreatureDatabase.Get(id.Substring(6));
            if (real == null) return null;
            string name = real.id == "Titan9" ? "Le Colosse de Tetsugane" : real.id == "Kabutron" ? "Garde mécanique de Tetsugane" : real.id == "Boulon" ? "Soldat-automate" : real.name + " de fer";
            var c = new CreatureInfo
            {
                id = real.id, // le même dessin
                name = name,
                hp = real.hp, damage = real.damage, speed = real.speed, size = real.size, world = "guerre",
                moves = real.moves, flies = real.flies, rarity = real.rarity,
                color = Color.Lerp(real.color, new Color(0.62f, 0.5f, 0.5f), 0.55f),
                description = "Une machine des forges de Tetsugane. Dans sa poitrine brûle un nom volé.",
            };
            shadows[id] = c;
            return c;
        }

        static QuestDef[] WarAct()
        {
            return new[]
            {
                Q("Les tambours de l'est", "Sora", "« Tu les entends ? La nuit, vers l'est. Des tambours. Ça fait des semaines que les gens en parlent, sur la grande route. Je crois qu'il est temps d'aller voir. »", 280,
                    new[]
                    {
                        new SagaStep { kind = SagaKind.Parler, text = "Parle à Sora, sur la place du village", who = "Sora", temp = true, place = Place.Village, at = V(3f, -6f),
                            cine = Film(
                                Sh("forteresse", "|Loin à l'est, dans les terres de cendres, une forteresse noire ne dormait plus. Ses fourneaux brûlaient jour et nuit.", zoomFrom: 1.05f, zoomTo: 1.2f),
                                Sh("armee", "|Et sur les routes, pour la première fois depuis mille ans, une armée marchait.", panX: 0.04f)),
                            lines = new[]
                            {
                                "Sora|« Tetsugane. La cité du fer. Son seigneur s'appelle Gōtetsu. Il a fermé ses portes, et il ramasse les lanternes noires de Kagerō. »",
                                "Kurama|« Les lanternes noires ? Mais elles sont pleines de noms ! Qu'est-ce qu'il veut en faire ? »",
                                "Sora|« Des armes, je crois. Et maintenant, ses soldats encerclent Hoshizuna, la cité des astronomes. »",
                                "Toi|« Alors on va à Hoshizuna. Au sud-est, dans le désert. »",
                            } },
                        new SagaStep { kind = SagaKind.Parler, text = "Va à Hoshizuna et trouve le grand astronome Hoshino", who = "Hoshino", temp = true, place = Place.Village, at = V(84f, -213f),
                            lines = new[]
                            {
                                "Hoshino|« Un renard, un garçon sans ombre, et toi. Les étoiles m'avaient dit qu'il viendrait de l'aide. Elles n'avaient pas précisé qu'elle serait si petite. »",
                                "Hoshino|« Les soldats de fer sont devant nos murs. Ils attaquent à chaque lune. Leurs lames coupent les esprits : nos lanternes s'éteignent quand elles les touchent. »",
                                "Hoshino|« La prochaine attaque viendra par la porte du sud. Aide-nous à tenir. Ensuite, on parlera. »",
                            } },
                    }, "Hoshizuna tient encore. Mais les tambours se rapprochent.", "Acte XII — Les tambours de fer"),

                Q("Le siège de Hoshizuna", "Hoshino", "« Les voilà. Je les vois dans ma lunette : trois colonnes de soldats de fer, et un oni en armure qui porte un bélier. Va à la porte du sud. Vite ! »", 320,
                    new[]
                    {
                        Do("Défends la porte sud de Hoshizuna (trois vagues de soldats de fer)", 1, () => War.Won(1) ? 1 : 0, Place.Village, 84f, -242f),
                        new SagaStep { kind = SagaKind.Parler, text = "Retourne voir Hoshino, devant l'observatoire", who = "Hoshino", temp = true, place = Place.Village, at = V(84f, -213f),
                            lines = new[]
                            {
                                "Hoshino|« Ils reculent ! Pour la première fois, ils reculent ! Toute la ville chante ton nom. Faux, mais avec cœur. »",
                                "Hoshino|« On a fait un prisonnier. Il dit que les lames de fer sont forgées avec les lanternes noires. On brûle un nom dans le fourneau, et l'acier oublie qu'il ne doit pas toucher les esprits. »",
                                "Sora|« Du fer d'oubli… Chaque lame, c'est quelqu'un que plus personne ne pourra se rappeler. »",
                                "Hoshino|« Les forges de Tetsugane ont faim de bois. Elles coupent la forêt de Midoriya. Si l'arbre-sanctuaire tombe, c'est mille ans de mémoire qui partent en fumée. »",
                            } },
                    }, "Hoshizuna est libre. Mais à l'ouest, au-dessus de la jungle, une fumée noire monte."),

                Q("Les feux de Midoriya", "Kodama", "« Ils sont venus couper le bois, et ce qu'ils ne pouvaient pas emporter, ils l'ont brûlé. L'arbre pleure de la sève. Aide-moi à éteindre les feux, s'il te plaît. »", 320,
                    new[]
                    {
                        new SagaStep { kind = SagaKind.Chercher, text = "Éteins les feux près des maisons brûlées de Midoriya", place = Place.Village, hint = "Éteindre le feu", icon = () => FestArt.Bonfire(true),
                            spots = new[] { V(-94f, -205.5f), V(-62f, -205.5f), V(-94f, -214.5f) },
                            found = new[]
                            {
                                "Le feu s'éteint en sifflant. Sous la cendre, une petite pousse verte. L'arbre n'a pas dit son dernier mot.",
                                "Un pot de fleurs a survécu sur le seuil. Quelqu'un a écrit dessus : « on reviendra ».",
                                "Le dernier feu meurt. Au loin, les tambours repartent. Ils reviennent.",
                            } },
                        Do("Défends Midoriya devant la porte du sud (trois vagues)", 1, () => War.Won(2) ? 1 : 0, Place.Village, -78f, -242f),
                        new SagaStep { kind = SagaKind.Parler, text = "Parle à la gardienne Kodama, au pied de l'arbre-sanctuaire", who = "Kodama", temp = true, place = Place.Village, at = V(-78f, -213f),
                            lines = new[]
                            {
                                "Kodama|« L'arbre a tout vu. Il m'a raconté. Le seigneur Gōtetsu est venu lui-même, la première nuit. Il a posé la main sur l'écorce, et il a pleuré. »",
                                "Kodama|« Un homme qui pleure en touchant un arbre, et qui le fait brûler le lendemain. L'arbre dit qu'il a perdu quelqu'un. Qu'il cherche un nom qu'il ne retrouve pas. »",
                                "Kurama|« Comme tout le monde, depuis que le brouillard s'est levé… »",
                                "Kodama|« Va à Shirotaki, au nord-ouest. La dame Shirayuki rassemble ceux qui veulent se défendre. Seule, aucune cité ne tiendra. »",
                            } },
                    }, "Midoriya respire. L'arbre a fait une nouvelle feuille, juste au-dessus de la maison brûlée."),

                Q("L'étendard bleu", "Shirayuki", "« Quatre cités. Une seule qui fait la guerre, et trois qui ont peur. Il est temps que la peur change de camp. Viens à Shirotaki. »", 340,
                    new[]
                    {
                        new SagaStep { kind = SagaKind.Parler, text = "Va à Shirotaki, la citadelle des neiges, et parle à la dame Shirayuki", who = "Shirayuki", temp = true, place = Place.Village, at = V(-222f, 225f),
                            lines = new[]
                            {
                                "Shirayuki|« Alors c'est toi, celui qui a tenu Hoshizuna et sauvé l'arbre. On m'avait dit plus grand. »",
                                "Toi|« On me le dit souvent. »",
                                "Shirayuki|« Les cités du pays vont marcher ensemble sur Tetsugane. Pas pour la brûler : pour éteindre ses fourneaux. Mais une armée a besoin de manger, et de lames qui ne cassent pas. »",
                            } },
                        new SagaStep { kind = SagaKind.Apporter, text = $"Apporte des provisions et du fer à Shirayuki ({StoryWorld.CostText(C((ItemId.Lingot, 6), (ItemId.Onigiri, 8)))})", who = "Shirayuki", temp = true, place = Place.Village, at = V(-222f, 225f),
                            cost = C((ItemId.Lingot, 6), (ItemId.Onigiri, 8)),
                            lines = new[]
                            {
                                "Shirayuki|« Six lingots, huit onigiri. Les forgerons et les cuisiniers te bénissent. Les cuisiniers un peu plus fort. »",
                                "Shirayuki|« Une dernière chose, avant de lever l'étendard bleu. Pourquoi tu te bats, toi ? »",
                            },
                            choices = new[] { "« Pour que personne n'oublie personne. »", "« Pour les villages. Et pour les gâteaux. »" },
                            replies = new[] { "Shirayuki|« … C'est la meilleure raison que j'aie entendue. Même Gōtetsu ne pourrait pas dire le contraire. »", "Shirayuki|(elle éclate de rire) « Honnête ! J'aime ça. Les gâteaux, c'est aussi une raison de vivre. »" } },
                    }, "L'étendard bleu flotte sur Shirotaki. Les quatre cités marchent ensemble. Enfin, trois cités, et un renard qui ouvre la marche."),

                Q("Ce que brûlent les fourneaux", "Sora", "« Ce soir, on campe devant Tetsugane. Il y a quelqu'un qui rôde autour des tentes. Quelqu'un avec une ombrelle. Viens. »", 300,
                    new[]
                    {
                        new SagaStep { kind = SagaKind.Parler, text = "La nuit, rejoins Sora devant le camp de Tetsugane", who = "Sora", temp = true, night = true, place = Place.Village, at = V(194f, -204f),
                            cine = Film(
                                Sh("forteresse", "|La nuit, Tetsugane ne s'éteignait jamais. Chaque cheminée crachait une lueur orange. Et dans chaque lueur, une voix qui s'effaçait.", zoomFrom: 1.15f, zoomTo: 1.3f),
                                Sh("larme", "Kagerō|« Ils me les ont prises. Mes lanternes. Tous mes noms. Ils les jettent dans le feu, un par un… »", zoomFrom: 1f, zoomTo: 1.15f)),
                            lines = new[]
                            {
                                "Sora|« Kagerō. Elle est assise là depuis le coucher du soleil. Elle ne se bat pas. Elle regarde les cheminées. »",
                                "Kurama|« Elle pleure… Les lanternes noires, c'étaient les siennes. Ses « amis ». Gōtetsu les lui a volées. »",
                            } },
                        new SagaStep { kind = SagaKind.Parler, text = "Approche-toi de Kagerō", who = "Kagerō", temp = true, night = true, place = Place.Village, at = V(190f, -207f),
                            lines = new[]
                            {
                                "Kagerō|« Je les gardais au chaud. Je ne leur faisais pas de mal. Lui, il les brûle pour faire des couteaux. »",
                                "Kagerō|« Le fer d'oubli me fait mal. Je ne peux pas entrer. Je ne peux pas les sauver. »",
                                "Toi|« Nous, on peut. »",
                                "Kagerō|« … Il y en a une que je garde encore. La plus vieille. Je ne la donnerai à personne. Sauf à lui, peut-être. Un jour. »",
                                "|Elle serre contre elle une toute petite lanterne noire. Puis l'ombrelle se referme, et il n'y a plus que la brume.",
                                "Sora|« Pour une fois, on se bat pour la même chose qu'elle. C'est bizarre. »",
                            } },
                    }, "Demain, l'alliance attaque. Cette nuit, personne ne dort. Même pas le renard. Surtout pas le renard."),

                Q("L'assaut de Tetsugane", "Shirayuki", "« À l'aube, on frappe à la porte du sud. On n'est pas là pour détruire : on est là pour éteindre. Mais devant la porte, il y a le Colosse. Une machine grande comme une maison, avec un fourneau à la place du cœur. »", 420,
                    new[]
                    {
                        new SagaStep { kind = SagaKind.Combat, text = "Attaque la porte sud de Tetsugane avec l'alliance", place = Place.Village, at = V(216f, -203.5f), hint = "Lancer l'assaut",
                            allies = new[] { "Sora", "Haru" }, waves = new[] { "GuerreBoulon GuerreBoulon GuerreKabutron", "GuerreKabutron GuerreBoulon GuerreBoulon", "!GuerreTitan9" }, power = 1.5f,
                            cine = Film(
                                Sh("armee", "|Les soldats de fer sortirent de la forteresse. Mais en face d'eux, cette fois, il y avait trois étendards. Et un renard.", panX: -0.04f),
                                Sh("forteresse", "|Alors la grande porte s'ouvrit, et le Colosse de Tetsugane avança, en faisant trembler toute la plaine.", zoomFrom: 1.1f, zoomTo: 1.3f, shake: true)),
                            lines = new[]
                            {
                                "Haru|« Tu m'as appelée ! Le vent est avec nous. Et il n'aime pas du tout la fumée ! »",
                                "Sora|« Le cœur du Colosse, c'est un fourneau. Dedans, des centaines de noms. Si on le casse, ils seront libres. »",
                                "Kurama|« Alors on frappe fort. Mais avec respect. »",
                            },
                            after = new[]
                            {
                                "|Le Colosse tombe à genoux. Son fourneau s'ouvre, et une nuée de petites lumières s'en échappe vers le ciel.",
                                "Haru|« Regarde… Chaque lumière, c'est un nom. Ils rentrent chez eux. »",
                                "|Derrière la grande porte, au sommet du donjon, un homme en armure noire regarde les lumières monter. Il ne bouge pas.",
                            } },
                    }, "La porte de Tetsugane est ouverte. Le seigneur de fer attend dans son donjon. Seul."),

                Q("Le seigneur de fer", "Kurama", "« Il ne s'enfuit pas. Il nous attend. Allons lui parler. Juste parler. Enfin, je te laisse parler : moi, il ne m'aime pas trop. »", 400,
                    new[]
                    {
                        new SagaStep { kind = SagaKind.Parler, text = "Entre dans Tetsugane et parle au seigneur Gōtetsu, devant son donjon", who = "Gōtetsu", temp = true, place = Place.Village, at = V(216f, -177f),
                            lines = new[]
                            {
                                "Gōtetsu|« Il y a mille ans, le serpent a avalé le pays. J'avais une fille. Il me l'a prise. Quand le brouillard s'est levé, tout le monde est revenu. Pas elle. »",
                                "Gōtetsu|« Les yokai ont mangé ce pays. Alors j'ai juré qu'aucun yokai ne prendrait plus jamais personne. Avec le fer d'oubli, je pouvais enfin les toucher. »",
                                "Kurama|« Ce n'étaient pas des yokai, dans tes fourneaux. C'étaient des noms. Des gens que quelqu'un, quelque part, attend encore. »",
                                "Gōtetsu|« … Je le sais. Je le sais depuis la première nuit. Mais je n'arrive plus à me rappeler le nom de ma fille. Alors je brûle, je brûle, et j'espère qu'un jour le feu me le rendra. »",
                                "|À ce moment-là, une petite ombrelle s'ouvre à la porte du donjon. Kagerō n'entre pas. Elle pose quelque chose sur la marche : une toute petite lanterne noire.",
                                "Kagerō|« La plus vieille. Je l'ai gardée mille ans. Elle disait toujours la même chose : « Papa a promis de revenir. » »",
                                "|La lanterne s'ouvre. Une lumière douce s'en échappe, et un nom flotte dans l'air, simple comme une fleur : Tsubaki.",
                                "Gōtetsu|« Tsubaki… Tsubaki. »",
                            },
                            choices = new[] { "« Éteignez les fourneaux. Personne ne mérite d'être oublié. Même pas les yokai. »", "« Tsubaki ne voudrait pas de cette guerre. »" },
                            replies = new[] { "Gōtetsu|« … Personne. Tu as raison. Qu'on éteigne tout. »", "Gōtetsu|« Non. Elle aurait détesté ça. Elle pleurait quand on cassait une branche. Qu'on éteigne tout. »" } },
                        new SagaStep { kind = SagaKind.Chercher, text = "Ouvre les fourneaux de Tetsugane et libère les noms", place = Place.Village, hint = "Ouvrir le fourneau", icon = () => FestArt.PaperLantern(7, true),
                            spots = new[] { V(210f, -190f), V(222f, -190f), V(216f, -175f) },
                            found = new[]
                            {
                                "La porte du fourneau grince. Des dizaines de petites lumières en sortent et montent vers le ciel en riant.",
                                "Un forgeron enlève son casque et regarde les lumières passer. « Je crois que… c'était ma voisine, celle-là. »",
                                "Le dernier fourneau s'éteint. Pour la première fois, la fumée de Tetsugane est dorée.",
                            },
                            cineAfter = Film(Sh("envol", "|Mille petites flammes montèrent des cheminées de Tetsugane. Ce soir-là, dans tout le pays, des gens levèrent la tête sans savoir pourquoi, et sourirent.", zoomFrom: 1f, zoomTo: 1.15f)) },
                    }, "Les fourneaux de Tetsugane sont froids. Gōtetsu a posé son armure. Et Kagerō, sur la marche, a souri pour la première fois.", null, new Cost(ItemId.LingotOr, 2)),

                Q("Quatre étendards", "Tomo", "« Les quatre cités font la fête ensemble ! Même Tetsugane ! Leurs tambours jouent pour danser, maintenant. Viens, il me faut une photo de tout le monde ! »", 500,
                    new[]
                    {
                        new SagaStep { kind = SagaKind.Parler, text = "Retrouve Tomo sur la place du village", who = "Tomo", temp = true, place = Place.Village, at = V(1f, -4f),
                            lines = new[]
                            {
                                "Tomo|« À Néo-Kaze, il y a une grande place avec quatre drapeaux : rouge, bleu, vert, blanc. Je n'avais jamais su pourquoi. Maintenant, je sais. »",
                                "Sora|« Gōtetsu a rouvert les portes. Ses forgerons font des casseroles, maintenant. Incassables. Hoshino dit que c'est presque une arme. »",
                                "Kurama|« Et Kagerō ? »",
                                "Tomo|« Elle est passée à la fête. De loin. Gōtetsu lui a fait un signe de la main. Elle a répondu. Un tout petit signe. »",
                                "Tomo|« Allez, tout le monde ! Les quatre seigneurs au milieu ! Sora, souris ! Kurama, arrête de manger le décor ! Voilà ! »",
                            },
                            cineAfter = Film(Photo("paix", "« Quatre étendards côte à côte. Il fallait une guerre pour qu'on se parle. On ne recommencera pas. » — Tomo", "Gōtetsu", "Hoshino", "Kodama", "Shirayuki", "Kurama", "Toi")) },
                    }, "La guerre est finie. Quatre cités, une seule fête. À suivre : Hirogaru, la caravane sans fin, dans la savane.", null, new Cost(ItemId.Diamant, 3)),
            };
        }
    }
}
