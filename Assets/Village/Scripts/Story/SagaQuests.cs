using UnityEngine;
using Village.Plus;
using Village.Realms;
using Village.Spirits;
using Place = Village.Realms.RealmManager.Place;

namespace Village.Story
{
    /// <summary>
    /// La grande histoire, actes IV à VII : trente-neuf quêtes qui relient le village aux autres mondes.
    /// IV, les portails malades ; V, la montagne et le passé ; VI, Néo-Kaze et l'avenir ; VII, le sans-visage.
    /// Ajouter une quête : à la fin seulement (la sauvegarde retient le numéro de la quête en cours).
    /// </summary>
    public partial class StoryManager
    {
        /// <summary>La quête de la faille (dernière bataille).</summary>
        const int QRift = 57;

        // ------------------------------------------------------------------ Raccourcis

        static SagaStep Talk(string text, string who, params string[] lines) => new SagaStep { kind = SagaKind.Parler, text = text, who = who, lines = lines };
        static SagaStep Meet(string text, string who, Place place, float x, float y, params string[] lines) => new SagaStep { kind = SagaKind.Parler, text = text, who = who, temp = true, place = place, at = new Vector2(x, y), lines = lines };
        static SagaStep Bring(string text, string who, Cost[] cost, params string[] lines) => new SagaStep { kind = SagaKind.Apporter, text = $"{text} ({StoryWorld.CostText(cost)})", who = who, cost = cost, lines = lines };
        static SagaStep Do(string text, int amount, System.Func<int> count, Place? place = null, float x = 0f, float y = 0f) => new SagaStep { kind = SagaKind.Compter, text = text, amount = amount, count = count, place = place, at = new Vector2(x, y) };
        static SagaStep Calm(string text, int amount, string target, Place place) => new SagaStep { kind = SagaKind.Vaincre, text = text, amount = amount, target = target, place = place };
        static Cost[] C(params (ItemId item, int n)[] list) => System.Array.ConvertAll(list, c => new Cost(c.item, c.n));
        static Vector2 V(float x, float y) => new Vector2(x, y);

        static SagaStep Seen(string text, int world, Place place) => Do(text, 1, () => (P.S.worldsSeen >> world) & 1, place);
        static SagaStep Cleared(int d) => Do($"Termine le donjon : {RealmManager.DungeonNames[d]}", 1, () => P.S.dungeonBest[d] > 0 ? 1 : 0, Place.Dungeon);
        static SagaStep Beaten(string text, int boss, Place place, float x, float y) => Do(text, 1, () => (P.S.bossesDown >> boss) & 1, place, x, y);

        static QuestDef[] Saga() => new[]
        {
            // ============================================================ Acte IV — Les portails malades

            Q("De l'autre côté", "Kurama", "« Tu sens ça ? Depuis que l'arche brille, il y a une odeur de violet dans l'air. Oui, de violet. Yoru le passeur saura. Il attend à l'est de la place. »", 80,
                new[]
                {
                    Talk("Parle à Yoru le passeur, près de la place", "yoru",
                        "Yoru|« Alors c'est toi qui as rallumé l'arche. Je l'ai entendue chanter de très loin. Ça faisait cent ans. »",
                        "Toi|« Tu la connais ? »",
                        "Yoru|« Je les connais toutes. Il y a neuf portails. Ils se tiennent les uns les autres, comme les pierres d'une voûte. »",
                        "Yoru|« Et depuis la grande tempête, quelque chose les ronge. Une lumière violette. Ce n'est pas une maladie, {nom}. C'est une faim. »",
                        "Kurama|« … Je connais cette odeur. Je ne sais plus d'où. J'ai un trou dans la mémoire, juste là où ça fait mal. »",
                        "Yoru|« Viens au carrefour des portails. Par l'arche, par moi, ou avec ce sifflet. Regarde-les bien, et dis-moi lequel te fait peur. »"),
                    Seen("Va au carrefour des portails (arche, Yoru, ou touche G)", 0, Place.Hub),
                }, "Une île de pierre au milieu des étoiles. L'un des portails saigne de la lumière violette.", "Acte IV — Les portails malades"),

            Q("La lectrice des stèles", "Yoru", "« Quelqu'un fouille dans mon carrefour. Une savante. Elle parle aux cailloux, et le pire, c'est qu'ils répondent. »", 80,
                new[]
                {
                    Meet("Parle à l'inconnue du carrefour", "Shiori", Place.Hub, 8.6f, 6.8f,
                        "Shiori|« Ne marche pas là ! … Trop tard. Tu as marché sur le onzième siècle. »",
                        "Toi|« Pardon. Tu es… ? »",
                        "Shiori|« Shiori. Je lis les stèles. Les gens écrivent sur le papier ce qu'ils croient, et sur la pierre ce qu'ils savent. »",
                        "Shiori|« Celle-ci racontait l'histoire des neuf portails. Quelqu'un l'a brisée. Pas le temps : quelqu'un. Les morceaux sont éparpillés sur l'île. »"),
                    new SagaStep { kind = SagaKind.Chercher, text = "Retrouve les morceaux de la stèle", place = Place.Hub, hint = "Ramasser le morceau de stèle", icon = () => RealmArt.Stone(1, false), spots = new[] { V(6.4f, 8.6f), V(19.6f, 8f), V(16.8f, 4.4f) },
                        found = new[] { "Le premier morceau dit : « … et le gardien avait un disciple… »", "Le deuxième dit : « … neuf têtes, pour neuf portails… »", "Le dernier est gratté. On a voulu effacer un nom." } },
                    Meet("Rapporte les morceaux à Shiori", "Shiori", Place.Hub, 8.6f, 6.8f,
                        "Shiori|« Regarde. « Neuf têtes, pour neuf portails. » Ce n'est pas un nombre, c'est une bête. Les anciens l'appelaient Orochi, le dévoreur de mondes. »",
                        "Kurama|« … Orochi. »",
                        "Shiori|« Ton renard tremble. »",
                        "Kurama|« Je ne tremble pas. J'ai froid. Au printemps. C'est tout. »",
                        "Shiori|« Le dernier gardien l'avait enfermé. Et ici, on parle d'un disciple, mais son nom a été gratté. Je veux savoir lequel. Ton village a une auberge ? »"),
                }, "Shiori s'installe au village. Elle a déjà annoté trois murs.", null, new Cost(ItemId.Papier, 5)),

            Q("Une apprentie bien décidée", "Une voix au portail du village", "« Ohééé ! C'est ici, le gardien ? J'ai marché onze jours ! J'ai une épée en bois, un onigiri, et beaucoup de motivation ! »", 90,
                new[]
                {
                    Talk("Parle à la jeune fille arrivée au village", "akari",
                        "Akari|« C'est toi ?! Tu es plus petit que dans l'histoire. Moi c'est Akari ! Je veux devenir gardienne ! »",
                        "Toi|« Qui t'a parlé de moi ? »",
                        "Akari|« Une vieille dame, qui le tenait d'un marchand, qui le tenait d'un canard. Enfin, il imitait bien le canard. »",
                        "Akari|« Dans mon village, les gens disparaissent. Un matin leur maison est là, et le lendemain, il y a juste… de l'herbe. Personne ne se souvient d'eux. Sauf moi. »",
                        "Kurama|« … Elle dit vrai. Quand un portail meurt, il avale ce qu'il y a autour. Même les souvenirs. »",
                        "Akari|« Alors apprends-moi à me battre. S'il te plaît. »"),
                    new SagaStep { kind = SagaKind.Combat, text = "Entraîne-toi avec Akari, au sud de la place", place = Place.Village, at = V(1f, -13f), hint = "Commencer l'entraînement avec Akari", allies = new[] { "Akari" }, waves = new[] { "Kogumo Kogumo", "Kogumo Kogumo Kogumo" },
                        lines = new[] { "Akari|« Bon ! Comment on fait venir un adver… AAAH ! Des araignées ! Des araignées avec des YEUX ! »" },
                        after = new[] { "Akari|« On a gagné ! J'ai fermé les yeux, mais j'ai touché ! »", "Kurama|« Des kogumo, ici ? Ces araignées ne sortent jamais de leur nid. Sauf si leur mère a trop faim pour les garder. »" } },
                }, "Akari dort désormais dans la remise. Elle dit que c'est « très gardien »."),

            Q("La crypte des racines", "Shiori", "« Les petites araignées viennent du troisième portail, celui des donjons. Tsuchigumo, l'araignée de terre, y a fait sa toile. Elle ne garde pas le portail : elle est coincée dedans. »", 120,
                new[]
                {
                    Cleared(0),
                    Talk("Raconte ton combat à Shiori", "shiori",
                        "Shiori|« Tu as de la soie plein les cheveux. Ne bouge pas, c'est une donnée. »",
                        "Toi|« Avant de tomber, elle a parlé. Elle a dit : « Il m'a promis que je n'aurais plus faim. » »",
                        "Shiori|« Il ? Donc quelqu'un passe de portail en portail, et réveille les vieux yokai. Il leur promet ce qui leur manque. »",
                        "Shiori|« C'est malin. C'est ce que je ferais, si j'étais méchante. Je note. »"),
                }, "Un premier portail respire à nouveau."),

            Q("Des fils sous le village", "Akari", "« Viens voir ! Il y a des cocons autour du village ! Des gros ! Et y en a un qui ronfle ! »", 100,
                new[]
                {
                    new SagaStep { kind = SagaKind.Chercher, text = "Ouvre les cocons autour du village", place = Place.Village, hint = "Trancher le cocon", icon = () => CreatureDatabase.Portrait("Kogumo"), spots = new[] { V(-16f, 5f), V(14f, 6f), V(-13f, -15f), V(15f, -15f) },
                        found = new[] { "Un cocon vide. À l'intérieur : une chaussette, et de la soie très douce.", "Dedans, une charrette entière. Tsuchigumo avait de l'appétit.", "Celui-ci bouge… Une poule en sort, vexée.", "Le dernier ronfle. Très fort. Et il fait deux mètres de haut." } },
                    new SagaStep { kind = SagaKind.Combat, text = "Protège le dernier cocon", place = Place.Village, at = V(12f, -13f), hint = "Défendre le cocon qui ronfle", allies = new[] { "Akari" }, waves = new[] { "Kogumo Kogumo Kogumo", "Kogumo Kogumo Hitodama", "Kogumo Kogumo Kogumo Pinceroc" }, power = 1.1f,
                        lines = new[] { "Kurama|« Elles reviennent chercher leurs provisions ! »" },
                        after = new[] { "Botan|« Hmmm… Déjà l'heure d'arroser ? »", "Akari|« Il est ÉNORME. »", "Botan|« Bonjour, petite fleur. Je suis Botan. Je faisais une sieste dans mon jardin. Il est où, mon jardin ? »" } },
                }, "Botan le géant s'assoit près de la place. Les oiseaux se posent déjà sur lui.", null, new Cost(ItemId.GraineRadis, 6)),

            Q("Le jardinier géant", "Botan", "« Mon jardin flottait entre deux portails. Il n'est plus là. C'est embêtant. Quelqu'un devait s'occuper des graines. »", 100,
                new[]
                {
                    Talk("Parle à Botan", "botan",
                        "Botan|« J'avais des arbres qui chantaient. Pas fort. Juste pour eux. »",
                        "Toi|« Que s'est-il passé ? »",
                        "Botan|« Un homme est venu. Il n'avait pas de visage. Juste du blanc, lisse comme un œuf. Il était poli. Il a demandé pardon. Puis il a ouvert le ciel. »",
                        "Kurama|« Sans visage… »",
                        "Botan|« Il pleurait, je crois. C'est difficile à dire, sans les yeux. »",
                        "Botan|« Je voudrais planter quelque chose ici. Quand je suis triste, je plante. Quand je suis content aussi. »"),
                    Do("Aie des parcelles plantées", 6, PlotsPlanted),
                    Bring("Apporte de quoi faire son jardin", "botan", C((ItemId.Bois, 12), (ItemId.FleurDeLune, 2)),
                        "Botan|« Des fleurs de lune ! Tu savais qu'elles s'ouvrent quand on leur dit un secret ? »",
                        "Botan|« Je leur ai dit le mien. Je te le dis aussi : j'ai eu très peur, dans le cocon. Et puis j'ai entendu quelqu'un venir. C'était toi. »"),
                }, "Un petit arbre pousse déjà derrière Botan. Il chante. Pas fort.", null, new Cost(ItemId.GraineLune, 5)),

            Q("Le masque noir", "Shiori", "« On m'a volé un morceau de la stèle, cette nuit ! Celui du nom gratté ! J'ai vu un masque de renard noir filer vers le monde sauvage. »", 130,
                new[]
                {
                    new SagaStep { kind = SagaKind.Combat, text = "Retrouve le voleur dans le monde sauvage", place = Place.Wild, at = V(22f, 17f), hint = "Arrêter le voleur masqué", waves = new[] { "!Kuro" },
                        lines = new[] { "Kuro|« Tu marches comme un éléphant. Ton renard aussi. »", "Kurama|« Pardon ?! »", "Toi|« Rends-moi ce morceau de stèle. »", "Kuro|« Non. Mais tu peux essayer de le prendre. Montre-moi ce que vaut le nouveau gardien. »" },
                        after = new[] { "Kuro|« … Pas mal. Je m'attendais à pire. Je suis Kuro. Retiens ce nom : tu vas l'entendre souvent, et de près. »", "Toi|« Pour qui travailles-tu ? »", "Kuro|« Pour quelqu'un qui tient ses promesses. Garde ton caillou. J'ai déjà lu ce qu'il y avait dessus. »", "Kurama|« … Il a dit « éléphant ». À MOI. »" } },
                    Talk("Rapporte le morceau à Shiori", "shiori",
                        "Shiori|« Mon morceau ! Il sent la fumée. Le voleur a essayé de faire apparaître le nom gratté en le chauffant. »",
                        "Shiori|« Donc lui non plus ne sait pas comment s'appelle son maître. C'est presque triste. »"),
                }, "Un rival, donc. Kurama fait les griffes sur un poteau en marmonnant « éléphant »."),

            Q("La carte des neuf portails", "Shiori", "« J'ai presque tout ! Avec des éclats de portail, je peux dessiner une carte qui bouge. Les éclats se trouvent dans les donjons. Et il me faut du papier. Beaucoup. J'ai déjà fini le tien. »", 120,
                new[]
                {
                    Bring("Apporte de quoi faire la carte", "shiori", C((ItemId.EclatPortail, 3), (ItemId.Papier, 4)),
                        "Shiori|« Les éclats se souviennent d'où ils viennent. Je les pose sur le papier, et… voilà. »",
                        "Shiori|« Neuf points. Trois sont éteints : avalés. Et regarde : les six autres penchent tous vers le même endroit. »",
                        "Toi|« Lequel ? »",
                        "Shiori|« La vieille tombe, au sud-est. Celle du dernier gardien. Ce n'est pas une tombe, {nom}. C'est une serrure. »"),
                    new SagaStep { kind = SagaKind.Parler, text = "Va à la tombe du gardien, la nuit", who = "Hoshin", temp = true, place = Place.Village, at = StoryWorld.TombPos + V(0f, -1.6f), night = true, lines = new[]
                    {
                        "Hoshin|« Enfin. J'ai cru que je devrais attendre cent ans de plus. Je n'avais plus rien à lire. »",
                        "Kurama|« … Hoshin ? »",
                        "Hoshin|« Bonjour, petit feu. Tu as maigri. Ou c'est moi qui suis transparent. »",
                        "Toi|« Vous êtes le dernier gardien. »",
                        "Hoshin|« L'avant-dernier, on dirait. Écoute-moi, la nuit est courte. J'ai enfermé Orochi avec ma propre vie. Le sceau tient tant qu'on se souvient pourquoi il est là. »",
                        "Hoshin|« Or quelqu'un l'oublie exprès. Quelqu'un qui sait exactement où appuyer, parce que c'est moi qui le lui ai appris. »",
                        "Hoshin|« Va à la montagne. Le dragon garde ce que je n'ai pas eu le courage de jeter. »",
                    } },
                }, "Kurama reste longtemps devant la tombe. « Il m'appelait petit feu. J'avais oublié. »"),

            // ============================================================ Acte V — Ce que la montagne a gardé

            Q("Le sentier blanc", "Kurama", "« La montagne… J'y suis né, je crois. Ou alors j'y ai eu très froid. Iwao, au refuge, nous dira si la route est ouverte. »", 100,
                new[]
                {
                    Seen("Rejoins la montagne (portail bleu du carrefour)", 2, Place.Mountain),
                    Talk("Parle à Iwao, au refuge", "iwao",
                        "Iwao|« Tu veux monter voir Ryūzan ? Hm. La dernière fois que quelqu'un est monté là-haut, il en est redescendu sans son visage. »",
                        "Toi|« Vous l'avez vu ?! »",
                        "Iwao|« J'étais enfant. Un grand jeune homme, gentil. Il m'a donné son écharpe en montant. Au retour, il n'y avait plus que du blanc sous sa capuche. Il a quand même dit bonsoir. »",
                        "Iwao|« Le sentier est plein de bêtes ensorcelées. Calme-les un peu, et je te dirai la suite. »"),
                    Calm("Calme des créatures ensorcelées à la montagne", 5, "montagne", Place.Mountain),
                    Talk("Retourne voir Iwao", "iwao",
                        "Iwao|« Le sentier respire mieux. Tiens, j'ai gardé ça soixante ans. »",
                        "Kurama|« Cette écharpe… Elle sent la soupe de radis. Et lui. Je connais cette odeur. »",
                        "Iwao|« En bas du lac, il y a des traces de pas. Des petites. Une enfant seule dans la neige. Si tu pouvais… »"),
                }, "L'écharpe est rouge, reprisée deux fois. Kurama dort dessus.", "Acte V — Ce que la montagne a gardé", new Cost(ItemId.Soupe, 2)),

            Q("L'enfant des neiges", "Iwao", "« Des petits pas, près du lac gelé. Et entre chaque pas, une fleur de givre. Ce n'est pas une enfant ordinaire. »", 100,
                new[]
                {
                    new SagaStep { kind = SagaKind.Chercher, text = "Suis les traces près du lac gelé", place = Place.Mountain, hint = "Examiner la trace", icon = () => RealmArt.Flake(false), spots = new[] { V(33f, 13f), V(36.5f, 10.5f), V(42f, 10.5f) },
                        found = new[] { "Des pas minuscules. Elle courait.", "Ici, elle s'est arrêtée. Elle a dessiné un bonhomme dans la neige, avec une dame à côté.", "Le dessin de la dame a été effacé par une larme. Une larme gelée." } },
                    Meet("Parle à la petite fille", "Yukime", Place.Mountain, 47f, 10.6f,
                        "Yukime|« N'approche pas ! Je gèle les gens ! »",
                        "Kurama|« Moi, je brûle les gens. On se neutralise. »",
                        "Yukime|« … T'es tout doux. »",
                        "Kurama|« Je suis TERRIBLE. »",
                        "Yukime|« Je m'appelle Yukime. Ma maman, c'est la dame des neiges. Avant, elle chantait. Puis le monsieur sans visage lui a dit qu'il pouvait faire que je ne fonde jamais. »",
                        "Yukime|« Maintenant elle est dans un palais, et elle ne chante plus. Et elle ne me reconnaît pas. »"),
                }, "Yukime tient la patte de Kurama tout le long du chemin. Il prétend que ça ne lui plaît pas."),

            Q("Un manteau pour Yukime", "Yuna", "« Une enfant de la neige, dans MA forge ? Elle va fondre, la pauvre ! Il lui faut un manteau qui garde le froid DEDANS. C'est faisable. C'est même très drôle à faire. »", 110,
                new[]
                {
                    Bring("Apporte à Yuna de quoi coudre le manteau", "yuna", C((ItemId.Fourrure, 4), (ItemId.GlaceEternelle, 3)),
                        "Yuna|« La fourrure à l'extérieur, la glace dans la doublure. Trois points de croix, un coup de marteau. »",
                        "Toi|« Un coup de marteau ? Sur un manteau ? »",
                        "Yuna|« Je suis forgeronne. Je mets un coup de marteau partout. »"),
                    Talk("Donne le manteau à Yukime", "yukime",
                        "Yukime|« Il est froid ! Il est tout froid ! C'est le plus beau manteau du MONDE ! »",
                        "Yukime|« Dis… si tu vois maman, tu peux lui donner ça ? C'est un flocon que je n'ai pas fait fondre. Elle saura que c'est le mien. »"),
                }, "Yukime reste au bord du lac, au chaud dans son froid."),

            Q("La dame des neiges", "Yukime", "« Le palais est derrière le portail violet. Ne lui fais pas trop mal. Elle n'est pas méchante. Elle a peur, c'est tout. »", 160,
                new[]
                {
                    Cleared(1),
                    Talk("Va retrouver Yukime", "yukime",
                        "Yukime|« Maman a chanté cette nuit ! Très loin, mais je l'ai entendue ! »",
                        "Toi|« Elle a gardé ton flocon. Elle a dit : « Dis-lui que j'ai fini d'avoir peur. J'arrive. » »",
                        "Yukime|« … Je pleure, mais c'est des pleurs de content. Regarde, ils font des étoiles en tombant. »",
                        "Kurama|« J'ai un flocon dans l'œil. Un vrai. Ne me regardez pas. »"),
                }, "Deuxième portail sauvé. Cette nuit, sur la montagne, deux voix chantent.", null, new Cost(ItemId.Cristal, 2)),

            Q("Ce que cherche Kuro", "Iwao", "« Le garçon au masque noir est revenu. Il s'entraîne sur le sentier, tout seul, dans le blizzard. Il ne mange pas. Ça m'inquiète plus que ça ne me fait peur. »", 150,
                new[]
                {
                    new SagaStep { kind = SagaKind.Combat, text = "Affronte Kuro sur le sentier", place = Place.Mountain, at = V(22f, 22f), hint = "Défier Kuro", waves = new[] { "!Kuro" }, power = 1.7f,
                        lines = new[] { "Kuro|« Tu as guéri la dame des neiges. Tu ne comprends donc rien ? Il nous faut son portail OUVERT. »", "Toi|« Pour quoi faire ? »", "Kuro|« Pour reprendre ce qu'on nous a pris. En garde. »" },
                        after = new[]
                        {
                            "Kuro|« Pourquoi… tu ne portes pas le dernier coup ? »",
                            "Toi|« Parce que tu as faim. Tiens. C'est un onigiri. »",
                            "Kuro|« … »",
                            "Kuro|« Mon village s'appelait Kazamori. La tempête l'a pris en une nuit. Ma sœur avait six ans. Personne au monde ne se souvient d'elle, sauf moi. »",
                            "Kuro|« Le maître dit qu'Orochi garde tout ce qu'il avale. Si on l'ouvre, ils reviendront. »",
                            "Kurama|« Orochi ne garde rien, petit. Il mâche. »",
                            "Kuro|« Tais-toi. … Il est bon, cet onigiri. »",
                        } },
                }, "Kuro disparaît dans la neige. Il a emporté le deuxième onigiri aussi."),

            Q("Le souvenir de Sōgen", "Iwao", "« Tu veux savoir ce qui s'est passé, il y a cent ans ? Demande à Sōgen, au bord du lac. Il y était. Il y est toujours, d'ailleurs. »", 120,
                new[]
                {
                    Talk("Parle à Sōgen, au bord du lac", "sogen",
                        "Sōgen|« Il y a cent ans… J'ai rangé ce souvenir quelque part. Le froid conserve bien, vois-tu. Je l'ai mis dans la glace. »",
                        "Sōgen|« En quatre morceaux. J'étais prudent. Et un peu sot : je ne sais plus où. »"),
                    new SagaStep { kind = SagaKind.Chercher, text = "Retrouve les souvenirs de Sōgen dans la neige", place = Place.Mountain, hint = "Écouter le souvenir gelé", icon = () => ItemDatabase.Icon(ItemId.GlaceEternelle), spots = new[] { V(13f, 24f), V(48f, 25f), V(41f, 32f), V(24f, 30f) },
                        found = new[]
                        {
                            "Une voix rit : « Maître Hoshin ! Petit feu a encore mangé le déjeuner ! » Une autre : « Il y a toujours assez pour trois. »",
                            "« Neuf queues ! Kurama, tu as neuf queues ! Tu es le gardien des neuf portails, maintenant ! » Le jeune homme applaudit plus fort que tout le monde.",
                            "La tempête hurle. « Maître, n'y allez pas seul ! » — « Je ne suis pas seul. Je te laisse ici pour que quelqu'un se souvienne. »",
                            "Un silence, puis la voix du jeune homme, brisée : « Je donnerai n'importe quoi. Mon nom. Mon visage. Rendez-le-moi. » Et quelque chose, très vieux, répond : « OUI. »",
                        } },
                    Talk("Rapporte les souvenirs à Sōgen", "sogen",
                        "Sōgen|« Ah. Oui. Je préférais quand c'était rangé. »",
                        "Kurama|« Ils étaient deux. Hoshin, et… l'autre. Celui qui me grattait derrière l'oreille gauche. On était trois. Comment ai-je pu oublier qu'on était TROIS ? »",
                        "Sōgen|« Parce qu'il a vendu son nom, petit renard. Quand un nom s'en va, tout ce qui tenait dessus tombe. »",
                        "Sōgen|« Ce que vous cherchez, c'est Ryūzan qui le garde. Au sommet. Il ne le donnera pas. Il l'a promis à un mort. »"),
                }, "Trois, et non deux. Kurama répète le chiffre toute la nuit."),

            Q("Le feu du dragon", "Yuna", "« Le sommet ? Alors écoute bien. Ryūzan souffle de gauche à droite, et il fonce quand il est vexé. Il est vexé tout le temps. »", 220,
                new[]
                {
                    Bring("Fais renforcer ton équipement par Yuna", "yuna", C((ItemId.FerCeleste, 4), (ItemId.Lingot, 2)),
                        "Yuna|« Voilà. Du fer tombé du ciel, pour aller te battre avec quelqu'un qui y habite. »",
                        "Yuna|« Et une chose : les dragons ne gardent pas des trésors. Ils gardent des promesses. C'est plus lourd. »"),
                    Beaten("Bats Ryūzan, le dragon yokai, au sommet", 3, Place.Mountain, 29f, 44.6f),
                }, "Ryūzan s'incline. « CENT ANS QUE J'ATTENDS QUELQU'UN D'ASSEZ TÊTU. LE MIROIR EST À TOI. »", null, new Cost(ItemId.Talisman, 4)),

            Q("Le miroir du sommet", "Ryūzan", "« IL EST ENCORE LÀ-HAUT, SOUS LA PIERRE NOIRE. NE LE REGARDE PAS TROP LONGTEMPS. IL REGARDE AUSSI. »", 150,
                new[]
                {
                    new SagaStep { kind = SagaKind.Chercher, text = "Trouve le miroir, au sommet de la montagne", place = Place.Mountain, hint = "Regarder dans le miroir", icon = () => ItemDatabase.Icon(ItemId.Cristal), spots = new[] { V(29f, 41.5f) },
                        after = new[]
                        {
                            "|Dans le miroir, il n'y a pas ton reflet. Il y a un jeune homme à l'écharpe rouge, qui sourit un peu trop fort.",
                            "Kurama|« C'est lui. C'est son visage. Il l'a laissé ICI. »",
                            "Le visage|« Petit feu ? Tu as grandi… Non. Tu as rétréci. Qu'est-ce que je t'ai fait ? »",
                            "Kurama|« Tu as ouvert le sceau. Pour le ramener. Et Orochi est passé. J'ai mis mes neuf queues devant le village, et elles ont brûlé. Toutes. »",
                            "Le visage|« Je voulais juste qu'on soit trois. »",
                            "Toi|« Quel est ton nom ? »",
                            "Le visage|« Je ne l'ai plus. Il m'appelle Mumei. Ça veut dire : sans nom. Trouvez-le. S'il vous plaît. Trouvez mon nom avant qu'il n'ouvre le dernier portail. »",
                        } },
                    Talk("Raconte tout à Shiori", "shiori",
                        "Shiori|« Donc l'homme sans visage, c'est le disciple effacé. Il n'a jamais voulu détruire les mondes. Il veut seulement retrouver son maître. »",
                        "Akari|« Alors… c'est pas un méchant ? »",
                        "Shiori|« C'est quelqu'un de triste avec une très grosse clé. C'est parfois pire. »",
                        "Shiori|« Et le troisième portail penche vers la ville du futur. Va voir ce qu'il a fait là-bas. »"),
                }, "Kurama porte maintenant l'écharpe rouge. Elle traîne par terre. Personne ne fait de remarque."),

            Q("Le voleur de radis", "Akari", "« ALERTE ! Quelqu'un croque nos radis ! Et il laisse des mots d'excuse ! Avec des fautes ! »", 90,
                new[]
                {
                    new SagaStep { kind = SagaKind.Chercher, text = "Suis les radis croqués dans le village", place = Place.Village, hint = "Lire le petit mot", icon = () => ItemDatabase.Icon(ItemId.Radis), spots = new[] { V(6f, -9f), V(-8f, 3f), V(-15f, -3f) },
                        found = new[] { "« PARDON POUR LE RADI. IL ÉTÉ TRÉ BON. »", "« PARDON ENCOR. CELUI LA AUSSI. »", "« PROMIS CÉ LE DERNIÉ. (non) »" } },
                    Meet("Attrape le voleur", "Mikan", Place.Village, -18f, -6f,
                        "Mikan|« Me mange pas ! »",
                        "Toi|« Je ne mange pas les… qu'est-ce que tu es ? »",
                        "Mikan|« Un oni ! Un TERRIBLE oni ! Je m'appelle Mikan. J'ai sept ans. Enfin, sept cents. »",
                        "Mikan|« Les grands oni sont partis travailler pour le monsieur sans visage. Moi il a dit que j'étais trop petit. Alors j'ai marché. Et j'avais faim. »"),
                    new SagaStep { kind = SagaKind.Apporter, text = "Prépare un vrai repas à Mikan (3 Radis, 2 Onigiri)", who = "Mikan", temp = true, place = Place.Village, at = V(-18f, -6f), cost = C((ItemId.Radis, 3), (ItemId.Onigiri, 2)), lines = new[]
                    {
                        "Mikan|« C'est pour MOI ? Pour moi tout seul ? »",
                        "Mikan|« … Je peux rester ? Je sais porter des trucs lourds. Et faire peur aux corbeaux. Et dire pardon. Avec des fautes. »",
                        "Akari|« Dis oui, dis oui, dis OUI ! »",
                    }, choices = new[] { "« Bienvenue chez toi. »", "« D'accord, mais tu dis quand tu as faim. »" }, replies = new[] { "Mikan|« Chez moi… J'ai un CHEZ MOI ! »", "Mikan|« J'ai faim. … C'était pour essayer. »" } },
                }, "Le village compte un petit oni. Les corbeaux ont déménagé.", null, new Cost(ItemId.GraineRadis, 8)),

            // ============================================================ Acte VI — La ville qui rêve du village

            Q("Le coursier de Néo-Kaze", "Yoru", "« La ville du futur. N'y cherche pas le passé… Enfin, si. Justement. Cherche un garçon très pressé, avec des lunettes. Il connaît toutes les portes. »", 110,
                new[]
                {
                    Seen("Va à Néo-Kaze (portail rose du carrefour)", 3, Place.City),
                    Talk("Trouve Renji, le coursier", "renji",
                        "Renji|« Pas le temps, pas le temps, pas le… oh, une épée. En métal. Faite à la MAIN ? »",
                        "Toi|« Je cherche un homme sans visage. »",
                        "Renji|« Ici, la moitié des gens n'en ont pas, ils portent un écran. Mais ouais, je vois. Longue cape, très poli, fait clignoter les lampes. »",
                        "Renji|« Il est passé aux archives, puis au grand chantier. Depuis, les robots déraillent. Écoute, je t'emmène aux archives, mais d'abord, j'ai trois colis en retard. Tu cours vite ? »"),
                }, "Renji te confie un sac plus grand que lui.", "Acte VI — La ville qui rêve du village"),

            Q("Livraison express", "Renji", "« Trois colis. Trois clients. Si un seul refroidit, je perds une étoile. Je n'en ai qu'une. »", 130,
                new[]
                {
                    Talk("Livre le colis de Mei", "mei", "Mei|« Mes piments ! Ils sont arrivés VIVANTS ! … Non, vraiment, ils bougent encore. C'est l'espèce qui veut ça. »"),
                    Talk("Livre le colis de Kaito-9", "kaito", "Kaito-9|« Ah. Mon bras de rechange. Merci. Non, je n'ai pas perdu l'autre. Je suis prévoyant. »", "Kaito-9|« Méfie-toi du chantier nord. J'ai fourni la massue du Titan. Je m'en excuse par avance. »"),
                    Talk("Livre le colis de Nova", "nova", "Nova|« Une boîte vide ? PARFAIT. Tu sais combien de gens cherchent une boîte vide ? Moi non plus, mais ils vont payer. »"),
                    Talk("Retourne voir Renji", "renji",
                        "Renji|« Trois livraisons en moins de… t'as couru ? Avec tes PIEDS ? Respect. Deux étoiles ! J'ai DEUX étoiles ! »",
                        "Renji|« Promesse tenue. Les archives sont au nord, à côté de la place. Demande Aiko. Elle est un peu bizarre. Elle se souvient de tout. »"),
                }, "Tu as gagné une étoile de coursier. C'est un autocollant, mais elle brille.", null, new Cost(ItemId.Circuit, 3)),

            Q("Les archives du ciel", "Renji", "« Aiko garde l'histoire de la ville. Toute l'histoire. Elle aurait pu être guide touristique, mais elle répond vraiment aux questions, alors ça durait trois jours. »", 140,
                new[]
                {
                    Talk("Parle à Aiko, l'archiviste", "aiko",
                        "Aiko|« Bonjour, {nom}. Je t'attendais depuis huit cent douze ans. Tu es en retard de onze minutes. »",
                        "Toi|« Tu… connais mon nom ? »",
                        "Aiko|« Il est écrit sous la ville. Mais le visiteur sans visage a abîmé ma mémoire en partant. Il me faut des circuits pour l'ouvrir. »"),
                    Bring("Répare la mémoire d'Aiko", "aiko", C((ItemId.Circuit, 6)),
                        "Aiko|« Merci. Projection. Regarde bien. »",
                        "|Une image bleue se lève du sol : une place, un puits, un torii. Des maisons de bois. Ta maison.",
                        "Toi|« C'est… mon village. »",
                        "Aiko|« C'est ici. C'est le même endroit, huit cents ans plus tard. Les gens sont restés, parce que quelqu'un avait réparé les maisons. Puis ils ont bâti autour, et au-dessus, et encore au-dessus. »",
                        "Aiko|« La première pierre de Néo-Kaze est gravée : « Ici, quelqu'un a tout reconstruit. » »",
                        "Kurama|« Et moi ? J'existe encore ? »",
                        "Aiko|« Il y a une statue de toi. Les enfants frottent ton museau pour avoir de la chance. Il est tout usé. »",
                        "Kurama|« … Je veux la voir. Tout de suite. »"),
                }, "Néo-Kaze, c'est ton village, dans huit cents ans. S'il survit."),

            Q("Le chef de chantier", "Aiko", "« Le visiteur est ensuite allé voir les robots. Tetsu, le chef de chantier, est à l'est de la ville. Attention : il parle fort. Il a toujours un casque, alors il croit que tout le monde est sourd. »", 130,
                new[]
                {
                    Talk("Parle à Tetsu, à l'entrée des chantiers", "tetsu",
                        "Tetsu|« LE PORT DU CASQUE EST OBLIGATOIRE ! »",
                        "Toi|« Je n'ai pas de… »",
                        "Tetsu|« QUOI ?! »",
                        "Kurama|« IL DIT QU'IL N'A PAS DE CASQUE ! »",
                        "Tetsu|« AH ! Un renard qui articule ! Bien ! Mes robots sont devenus fous. Ils démontent la ville au lieu de la monter. Et le Titan, mon beau Titan, a des cornes, maintenant. DES CORNES ! »",
                        "Tetsu|« Calme-moi les machines de l'est, gamin. Doucement. Elles n'y sont pour rien. »"),
                    Calm("Calme des machines ensorcelées à Néo-Kaze", 8, "ville", Place.City),
                    Talk("Fais ton rapport à Tetsu", "tetsu",
                        "Tetsu|« Beau boulot. Regarde, celui-là fait déjà des petits murs. C'est comme ça qu'on sait qu'ils vont mieux. »",
                        "Tetsu|« Mais il en arrive d'autres du fond du chantier. Quelque chose les appelle. »"),
                }, "Tetsu t'offre un casque. Il est trois fois trop grand.", null, new Cost(ItemId.CelluleEnergie, 2)),

            Q("Quand les robots ont peur", "Tetsu", "« Ça recommence ! Au chantier nord ! Ils courent tous dans le même sens, et c'est PAS vers la sortie ! »", 150,
                new[]
                {
                    new SagaStep { kind = SagaKind.Combat, text = "Tiens le chantier nord avec Tetsu et Renji", place = Place.City, at = V(42f, 33.5f), hint = "Tenir la ligne", allies = new[] { "Tetsu", "Renji" }, power = 1.3f,
                        waves = new[] { "Boulon Boulon Rongecable", "Boulon Boulon Meduvolt Rongecable", "Neochat Neochat Meduvolt", "Kabutron Boulon Boulon" },
                        lines = new[] { "Renji|« Je suis COURSIER, moi ! Je COURS ! En général dans l'AUTRE sens ! »", "Tetsu|« Reste derrière moi et vise les boulons ! »" },
                        after = new[] { "Tetsu|« Ils ne nous attaquaient pas. Ils FUYAIENT. »", "Renji|« Fuyaient quoi ? »", "|Au fond du chantier, une énorme silhouette rouge tourne lentement la tête. Deux cornes. Un œil.", "Renji|« … Ah. »" } },
                }, "Trois boulons te suivent désormais jusqu'au portail. Ils t'aiment bien."),

            Q("La lumière violette", "Docteur Rin", "« J'ai analysé tes robots. Ce n'est pas un virus : c'est une chanson. Quatre antennes la diffusent dans toute la ville. Une chanson très triste. J'ai pleuré dans mon café. »", 150,
                new[]
                {
                    Bring("Apporte à Rin de quoi faire un brouilleur", "rin", C((ItemId.CelluleEnergie, 4), (ItemId.EclatPortail, 2)),
                        "Docteur Rin|« Voilà. Tu poses ça sur l'antenne, ça fait « bzzt », et la chanson s'arrête. Si ça fait « boum », c'est que tu l'as mis à l'envers. »"),
                    new SagaStep { kind = SagaKind.Chercher, text = "Coupe les antennes violettes", place = Place.City, hint = "Couper l'antenne", icon = () => RealmArt.Stone(2, true), spots = new[] { V(9f, 24.5f), V(30f, 34f), V(46f, 12f), V(56.5f, 28f) },
                        found = new[]
                        {
                            "Bzzt. La chanson parle d'une maison où l'on mettait trois bols sur la table.",
                            "Bzzt. « Il y a toujours assez pour trois », dit le refrain.",
                            "Bzzt. Un couplet manque. C'est là qu'il devrait y avoir un nom.",
                            "Bzzt. Silence. Dans le chantier, quelque chose d'énorme vient de se réveiller en colère.",
                        } },
                    Talk("Reviens voir Rin", "rin",
                        "Docteur Rin|« Les petits robots vont mieux. Mais le Titan, lui, n'écoutait pas la chanson. Il la CHANTAIT. »",
                        "Docteur Rin|« Je l'ai construit pour faire des ponts. Il voulait tellement bien faire. Quelqu'un lui a dit qu'il pouvait relier les mondes. Il faut l'arrêter, {nom}. S'il te plaît. »"),
                }, "La ville est étrangement calme. Même la pluie fait moins de bruit."),

            Q("L'oni de fer", "Tetsu", "« La console est au fond du chantier nord. Tu appuies, il se réveille, tu le couches. Simple ! … J'ai les mains qui tremblent, fais pas attention. »", 250,
                new[]
                {
                    Beaten("Bats Titan-9, l'oni de fer", 4, Place.City, 42.5f, 41.4f),
                    Talk("Va voir Tetsu", "tetsu",
                        "Tetsu|« Il a dit quoi, à la fin ? »",
                        "Toi|« « PONT… TERMINÉ ? » »",
                        "Tetsu|« … Excuse-moi. J'ai de la limaille dans l'œil. »",
                        "Tetsu|« On va le réparer. Et je lui dirai que oui. Que son pont est terminé, et qu'il est magnifique. »"),
                }, "Troisième portail sauvé. Aiko a quelque chose à te montrer.", null, new Cost(ItemId.Circuit, 5)),

            Q("Le dernier jour", "Aiko", "« Il me manque trois mémoires. Le visiteur les a jetées dans la ville. Il n'a pas réussi à les détruire. Je crois qu'il n'a pas vraiment essayé. »", 150,
                new[]
                {
                    new SagaStep { kind = SagaKind.Chercher, text = "Retrouve les mémoires d'Aiko", place = Place.City, hint = "Ramasser la mémoire", icon = () => ItemDatabase.Icon(ItemId.Circuit), spots = new[] { V(4f, 7.4f), V(50f, 24f), V(26f, 40f) },
                        found = new[] { "Mémoire 1 : des enfants frottent le museau d'une statue de renard.", "Mémoire 2 : une fillette plante un cerisier. Elle porte une épée en bois.", "Mémoire 3 : illisible. Une date, seulement. Elle est toute proche." } },
                    Talk("Rends les mémoires à Aiko", "aiko",
                        "Aiko|« Merci. Il y a un problème. Ces souvenirs changent. Hier, la ville avait neuf cents tours. Ce matin, huit cent soixante. »",
                        "Toi|« Il en manque ? »",
                        "Aiko|« Elles n'ont jamais existé. Si le village tombe dans ton temps, Néo-Kaze n'aura pas eu lieu. J'ai calculé la date. »",
                        "Aiko|« C'est bientôt. Une nuit où neuf lumières s'allument au-dessus de la place. »",
                        "Aiko|« Je ne suis pas programmée pour avoir peur. C'est donc autre chose. Ça ressemble beaucoup, pourtant. »"),
                }, "Le futur s'efface, une fenêtre après l'autre."),

            Q("Un pont entre deux temps", "Tetsu", "« Une attaque ? Sur ton village ? Alors il te faut des balises, pour qu'on puisse venir. Genzo, il s'appelle, ton forgeron ? Montre-lui ce plan. Et dis-lui que Tetsu le salue, d'un marteau à l'autre. »", 160,
                new[]
                {
                    Bring("Montre le plan de Tetsu à Genzo", "genzo", C((ItemId.Lingot, 4), (ItemId.Circuit, 4)),
                        "Genzo|« Des fils ? Dans du fer ? Qui a dessiné ça ? Un fou ! »",
                        "Genzo|« … Un très bon fou. Regarde-moi cette soudure. »",
                        "Genzo|« Dans huit cents ans, on forge encore. Tu ne peux pas savoir ce que ça me fait. »"),
                    new SagaStep { kind = SagaKind.Chercher, text = "Pose les balises autour du village", place = Place.Village, hint = "Poser une balise", icon = () => RealmArt.Stone(0, true), spots = new[] { V(-11f, 4f), V(11f, 3f), V(0f, -14f) },
                        found = new[] { "La balise bourdonne. Un drone perdu de Néo-Kaze répond : « Bip ? »", "Une voix très loin : « ICI TETSU ! ÇA CAPTE ! VOUS M'ENTENDEZ ?! » On l'entend jusqu'au lac.", "Les trois balises s'allument. Le village et la ville se touchent du bout des doigts." } },
                }, "Les balises sont prêtes. Quand il le faudra, ils viendront."),

            Q("Le masque tombe", "Renji", "« Ton copain au masque est là. Sur la place. Il regarde la statue du renard depuis une heure. Il n'a pas l'air d'aller fort. »", 170,
                new[]
                {
                    Meet("Parle à Kuro, sur la place de la ville", "Kuro", Place.City, 24f, 35f,
                        "Kuro|« Il y a un livre, aux archives. Tous les villages avalés par Orochi. J'ai cherché Kazamori. »",
                        "Kuro|« Aiko m'a montré la page. Elle est blanche. Il ne garde rien. Ton renard avait raison. Il mâche. »",
                        "Toi|« Je suis désolé. »",
                        "Kuro|« Le maître le sait. Il l'a toujours su. Il m'a laissé espérer, parce qu'il n'arrive pas à arrêter, lui non plus. »"),
                    new SagaStep { kind = SagaKind.Combat, text = "Repousse les ombres avec Kuro", place = Place.City, at = V(22f, 35f), hint = "Dos à dos avec Kuro", allies = new[] { "Kuro" }, power = 1.5f, waves = new[] { "Hitodama Hitodama Hitodama", "Hitodama Hitodama Neochat Neochat", "Umbrave Hitodama Hitodama" },
                        lines = new[] { "Kuro|« Il a senti que je doutais. Ses ombres arrivent. Va-t'en. C'est après moi qu'elles en ont. »", "Toi|« Non. »", "Kuro|« … Tu es vraiment agaçant. À ta gauche ! »" },
                        after = new[]
                        {
                            "|Le masque de renard noir est fendu. Kuro le retire. Il a l'air d'avoir quinze ans. Il a l'air fatigué.",
                            "Kuro|« Elle s'appelait Hina. Ma sœur. Elle aimait les libellules. Maintenant tu le sais. On est deux à le savoir. »",
                            "Kurama|« Trois. »",
                            "Kuro|« … Il y a de la place, dans ton village ? »",
                            "Kurama|« Pour toi ? Il y a une niche. »",
                        } },
                }, "Kuro s'installe au village. Le soir, il apprend à Akari à tomber sans se faire mal.", null, new Cost(ItemId.CelluleEnergie, 4)),

            // ============================================================ Acte VII — Le sans-visage

            Q("La musicienne", "Akari", "« Il y a une dame sur la place avec un instrument. Elle joue, et tous les chats du village sont assis devant. On n'a même pas de chats ! »", 140,
                new[]
                {
                    Talk("Écoute la musicienne de passage", "umi",
                        "Umi|« Je suis Umi. Je ramasse les chansons que les gens laissent tomber. Celle-ci, je l'ai trouvée au bord d'un portail. »",
                        "Kurama|« C'est la chanson des antennes. Non. C'est LA chanson. Hoshin la chantait en faisant la soupe. »",
                        "Umi|« Elle a un trou au milieu. Trois notes. Un prénom, je pense. C'est très gênant, pour une chanson. »",
                        "Umi|« Mais le vent de ce village en connaît des bouts. Tu m'aides à les attraper ? »"),
                    new SagaStep { kind = SagaKind.Chercher, text = "Attrape les notes perdues dans le village", place = Place.Village, hint = "Attraper la note", icon = MusicNote, spots = new[] { V(9f, -5f), V(-9f, -10f), V(-12f, 7f), V(8f, 8f), V(1f, 11f) },
                        found = new[] { "♪ Un bol pour le maître…", "♪ Un bol pour le feu…", "♪ Un bol pour celui qui rentre tard…", "♪ Ferme la porte, la neige est dehors…", "♪ Et dedans, on est…" } },
                    Talk("Rapporte les notes à Umi", "umi",
                        "Umi|« « Et dedans, on est trois. » Voilà comment elle finit. Ce n'est pas une berceuse. C'est la clé du sceau. »",
                        "Shiori|« Une CHANSON ? Le plus grand sceau de l'histoire est une chanson sur la soupe ?! »",
                        "Umi|« Les choses vraiment importantes sont toujours des chansons sur la soupe. »",
                        "Shiori|« Alors, sans le nom, on ne peut ni le fermer… ni l'ouvrir tout à fait. C'est pour ça que Mumei n'a pas encore réussi ! »"),
                }, "Umi joue sur la place tous les soirs. Le village dort mieux.", "Acte VII — Le sans-visage"),

            Q("Le sanctuaire des ombres", "Kuro", "« Le maître garde un dernier portail pour lui. Le sanctuaire des ombres. Gashadokuro y dort : tous les soldats oubliés d'une guerre oubliée, en un seul squelette. Je viendrais, mais il me connaît. Il m'a bercé. »", 220,
                new[]
                {
                    Cleared(2),
                    Talk("Raconte à Kuro", "kuro",
                        "Kuro|« Il a dit quelque chose ? »",
                        "Toi|« « Merci. On peut rentrer. » »",
                        "Kuro|« … Il avait une jolie voix, pour un tas d'os. »",
                        "Kuro|« Le maître n'a plus personne, maintenant. Il va venir lui-même. »"),
                }, "Quatrième portail sauvé. Il ne reste que lui.", null, new Cost(ItemId.EclatPortail, 3)),

            Q("Le visage derrière le blanc", "Yoru", "« Il est là. Au carrefour. Il ne casse rien, il ne dit rien. Il a demandé si tu voulais bien venir. Il a dit « s'il te plaît ». »", 150,
                new[]
                {
                    new SagaStep { kind = SagaKind.Parler, text = "Rencontre l'homme sans visage au carrefour", who = "Mumei", temp = true, place = Place.Hub, at = V(13f, 8f), lines = new[]
                    {
                        "Mumei|« Merci d'être venu. Je n'étais pas sûr. Je ne sais plus très bien à quoi je ressemble, pour les autres. »",
                        "Kurama|« À quelqu'un qui me doit neuf queues. »",
                        "Mumei|« Petit feu… Tu portes mon écharpe. »",
                        "Toi|« Arrête tout ça. Hoshin est mort. Orochi ne te le rendra pas. »",
                        "Mumei|« Je sais. Je crois que je le sais depuis longtemps. Mais si j'arrête, alors j'ai donné mon visage, et mon nom, et cent ans, pour rien. »",
                        "Mumei|« Dans trois nuits, les neuf lumières s'allumeront. Prends les tiens, et pars. C'est tout ce que je peux encore t'offrir. »",
                    }, choices = new[] { "« Viens manger avec nous. »", "« Je ne partirai pas. »" }, replies = new[] { "Mumei|« … Il y aurait… assez pour trois ? » Il recule, comme si la question l'avait brûlé. Puis il n'y a plus personne.", "Mumei|« Non. Bien sûr. Lui non plus n'était pas parti. » Et il n'y a plus personne." } },
                    Talk("Préviens Yoru", "yoru",
                        "Yoru|« Trois nuits. Alors il faut te dire ce que je suis. Je ne suis pas un passeur, {nom}. Je suis un portail. Le neuvième. »",
                        "Toi|« Tu es… un portail ? »",
                        "Yoru|« J'en avais assez d'être une porte. J'ai voulu voir les gens de plus près. Si je tombe, tout tombe. Alors je vais rester derrière toi, si ça ne te dérange pas. »"),
                }, "Trois nuits. Le village retient son souffle."),

            Q("Préparer le village", "Genzo", "« Trois nuits ? J'ai déjà reconstruit une forge avec un marteau et un gamin. Donne-moi du fer, et qu'ils viennent. »", 180,
                new[]
                {
                    Bring("Apporte à Genzo de quoi armer le village", "genzo", C((ItemId.Lingot, 6), (ItemId.Bois, 20)),
                        "Genzo|« Des piques, des boucliers, et une toute petite massue pour le petit oni. »",
                        "Mikan|« Elle est PAS petite, elle est CONCENTRÉE ! »"),
                    Do("Construis des tours de garde (Construire → Village)", 2, () => Built(BuildingId.TourGarde)),
                    Do("Construis des lanternes ou des braseros", 6, () => Built(BuildingId.Lanterne, BuildingId.Brasero, BuildingId.LanternePierre, BuildingId.LanternePapier)),
                    Talk("Fais le point avec Akari", "akari",
                        "Akari|« J'ai compté : on est onze. Douze avec la poule. »",
                        "Akari|« J'ai peur. Les vrais gardiens ont peur aussi ? »"),
                }, "Akari dort avec son épée en bois. Kuro lui en a discrètement taillé une meilleure.", null, new Cost(ItemId.Talisman, 5)),

            Q("Ceux qui viendront", "Kurama", "« On a aidé beaucoup de monde, toi et moi. Il est temps d'aller demander. C'est plus difficile que d'aider, je trouve. »", 200,
                new[]
                {
                    Talk("Demande à Yuna (montagne)", "yuna", "Yuna|« Me battre ? Avec mon marteau ? Sur autre chose qu'une enclume ? … Donne-moi cinq minutes. J'en rêve depuis trente ans. »"),
                    Talk("Demande à Yukime (montagne)", "yukime", "Yukime|« Maman vient aussi ! Elle a dit : « Qu'il essaie, pour voir. » Elle fait très peur quand elle dit ça. »"),
                    Talk("Demande à Tetsu (Néo-Kaze)", "tetsu", "Tetsu|« UNE ATTAQUE SUR LA PREMIÈRE PIERRE DE MA VILLE ?! J'arrive. Et je mets DEUX casques. »"),
                    Talk("Demande à Renji (Néo-Kaze)", "renji", "Renji|« Livrer une raclée, à travers huit siècles, en une nuit ? Trop facile. Cinq étoiles, hein ? Promis ? »"),
                    Talk("Reviens voir Shiori", "shiori",
                        "Shiori|« Personne n'a dit non ? PERSONNE ? »",
                        "Shiori|« J'ai lu quatre mille stèles. Il y a des rois, des batailles, des empires. Il n'y en a pas une seule où tout le monde dit oui. »",
                        "Shiori|« Je vais la graver moi-même, celle-là. »"),
                }, "Cette nuit, neuf étoiles brillent un peu trop fort au-dessus de la place."),

            Q("La nuit des neuf portails", "Yoru", "« Elles s'allument. Cette nuit. Mange, repose-toi, et rejoins-nous au sud de la place quand la lune sera levée. »", 350,
                new[]
                {
                    new SagaStep { kind = SagaKind.Combat, text = "Défends le village, la nuit (au sud de la place)", place = Place.Village, at = V(0f, -8f), night = true, hint = "Sonner l'alarme", power = 1.6f,
                        allies = new[] { "Akari", "Kuro", "Botan", "Mikan", "Yukime", "Tetsu", "Renji" },
                        waves = new[] { "Kogumo Kogumo Kogumo Kogumo Kogumo", "Hitodama Hitodama Hitodama Kogumo Kogumo", "Pinceroc Boulon Boulon Boulon Meduvolt", "Glaciaire Givrelune Givrelune Hitodama", "Umbrave Umbrave Hitodama Hitodama", "Kabutron Glaciaire Hitodama Hitodama Kogumo Kogumo" },
                        lines = new[]
                        {
                            "|Neuf lumières violettes s'ouvrent dans le ciel, une à une. Le puits se met à trembler.",
                            "Akari|« Il y en a… il y en a BEAUCOUP. »",
                            "|Trois balises s'allument. Un éclair bleu tombe sur la place, et quelqu'un crie : « LE PORT DU CASQUE EST OBLIGATOIRE ! »",
                            "Yukime|« On est là ! On est venus ! »",
                            "Kuro|« Derrière toi, {nom}. Tous. »",
                        },
                        after = new[]
                        {
                            "Mikan|« On a… GAGNÉ ? »",
                            "Botan|« Les fleurs sont debout. C'est ce qui compte. »",
                            "|Mais une seule lumière reste allumée, tout en haut. Et une voix calme en descend.",
                            "Mumei|« Vous êtes venus à douze. Personne n'est venu pour nous, cette nuit-là. C'est… beau. C'est vraiment beau. »",
                            "Mumei|« Pardon. »",
                            "|Le ciel se déchire. Au carrefour, quelque chose a ouvert un œil. Puis dix.",
                        } },
                }, "Le village est debout. Tous ses habitants aussi.", null, new Cost(ItemId.Cristal, 4)),

            Q("Après la bataille", "Akari", "« Le toit de la remise a un trou en forme de robot. Mais tout le monde va bien ! J'ai recompté trois fois ! »", 150,
                new[]
                {
                    Talk("Fais le tour avec Akari", "akari",
                        "Akari|« Tu sais ce que j'ai fait, cette nuit ? J'ai pas fermé les yeux. Pas une seule fois. »",
                        "Kuro|« Elle a même paré un coup. Avec la poêle. »",
                        "Akari|« C'était une parade OFFICIELLE. »"),
                    Bring("Aide Botan à réparer", "botan", C((ItemId.Bois, 15), (ItemId.Pierre, 10)),
                        "Botan|« Mon arbre a perdu une branche. Il chante un peu plus grave. C'est joli aussi. »",
                        "Botan|« L'homme sans visage est passé, hier, avant la bataille. Il a arrosé les fleurs. Il croyait que je dormais. »"),
                }, "On répare. On est devenu bon, pour ça.", null, new Cost(ItemId.Ragout, 2)),

            Q("La dernière nuit d'Hoshin", "Kurama", "« Viens. Cette nuit. Il faut que je lui demande quelque chose, et je n'ai pas envie d'y aller seul. »", 160,
                new[]
                {
                    new SagaStep { kind = SagaKind.Parler, text = "Retourne à la tombe du gardien, la nuit", who = "Hoshin", temp = true, place = Place.Village, at = StoryWorld.TombPos + V(0f, -1.6f), night = true, lines = new[]
                    {
                        "Kurama|« Tu savais. Que c'était lui. Pourquoi tu ne nous l'as pas dit ? »",
                        "Hoshin|« Parce que c'est ma faute, petit feu. Je lui ai dit : « Reste ici, quelqu'un doit se souvenir. » On ne dit pas ça à un enfant qui n'a que vous. »",
                        "Hoshin|« Je croyais le protéger. Je l'ai laissé tout seul avec le pire souvenir du monde. »",
                        "Toi|« Comment s'appelait-il ? »",
                        "Hoshin|« Il a vendu son nom, et le mien s'efface avec lui. Je l'ai sur le bout de la langue depuis cent ans. »",
                        "Hoshin|« Mais un nom laisse des traces. Sur un bol. Sur un arbre. Sous une pierre. Il gravait le sien partout, ce garnement. Cherchez aux endroits où il a été heureux. »",
                        "Hoshin|« Et quand vous l'aurez… dites-lui que la soupe est chaude. Il comprendra. »",
                    } },
                }, "L'esprit du gardien pâlit. Il ne lui reste qu'une nuit ou deux."),

            Q("Le nom effacé", "Shiori", "« Un nom gravé partout ! Les lettres sont grattées, mais pas les mêmes à chaque fois ! Si on les met ensemble… Cherchons où il a été heureux : ici, au carrefour, à la montagne. »", 200,
                new[]
                {
                    new SagaStep { kind = SagaKind.Chercher, text = "Cherche les traces dans le village", place = Place.Village, hint = "Lire la gravure", icon = () => MapArt.Icon("rumeur"), spots = new[] { SpiritShrine(), V(-13f, -13f) },
                        found = new[] { "Au pied du torii, trois museaux gravés : un renard, un vieil homme, un garçon. Et une lettre : « S ».", "Sur une vieille souche : « Ici j'ai battu petit feu à la course. (il a triché) ». Et une lettre : « O »." } },
                    new SagaStep { kind = SagaKind.Chercher, text = "Cherche au carrefour des portails", place = Place.Hub, hint = "Lire la gravure", icon = () => MapArt.Icon("rumeur"), spots = new[] { V(20.5f, 6.5f) },
                        found = new[] { "« Premier voyage ! J'ai eu le vertige, maître a ri. » Et une lettre : « R »." } },
                    new SagaStep { kind = SagaKind.Chercher, text = "Cherche près du refuge de la montagne", place = Place.Mountain, hint = "Lire la gravure", icon = () => MapArt.Icon("rumeur"), spots = new[] { V(12f, 11f) },
                        found = new[] { "Sur le rebord de la source chaude : « Le plus bel endroit du monde. On est trois. » Et une lettre : « A »." } },
                    Talk("Rassemble les lettres avec Shiori", "shiori",
                        "Shiori|« S. O. R. A. »",
                        "Kurama|« … Sora. »",
                        "Kurama|« Sora ! Il s'appelle SORA ! Il a peur des grenouilles, il met trop de sel dans tout, et il me grattait derrière l'oreille GAUCHE ! »",
                        "Umi|« Trois notes. So, ra… et un silence. C'est exactement ça. La chanson est entière. »",
                        "Shiori|« Alors va lui rendre. »"),
                }, "Sora. Kurama le répète pour être sûr de ne plus jamais le perdre."),

            Q("Celui qui rentre tard", "Yoru", "« Il est au carrefour, devant la déchirure. Elle l'avale, petit à petit. Il se bat encore. Je ne sais pas si c'est contre elle, ou contre toi. »", 300,
                new[]
                {
                    new SagaStep { kind = SagaKind.Combat, text = "Affronte Mumei au carrefour", place = Place.Hub, at = V(13f, 8.6f), hint = "Faire face à Mumei", allies = new[] { "Kuro" }, waves = new[] { "Hitodama Hitodama Hitodama", "!Mumei" }, power = 1.9f,
                        lines = new[]
                        {
                            "Mumei|« N'approche pas. Il est dans ma tête. Il dit que si je te donne à lui, il me rendra mon maître. »",
                            "Kuro|« Maître. C'est moi. C'est fini. Rentrons. »",
                            "Mumei|« Je ne peux pas rentrer, Kuro. Je n'ai plus de nom à donner à la porte. »",
                        },
                        after = new[]
                        {
                            "|Mumei tombe à genoux. La lumière violette lui mange déjà les mains.",
                            "Kurama|« Hé. Toi. Tu mets trop de sel dans la soupe. »",
                            "Mumei|« … Quoi ? »",
                            "Kurama|« Tu as peur des grenouilles. Tu triches à la course. Tu t'appelles Sora. Et Hoshin dit que la soupe est chaude. »",
                            "|Le blanc se fend. Dessous, il y a un visage. Il a pleuré pendant cent ans, et personne ne pouvait le voir.",
                            "Sora|« Petit feu… Je suis en retard. »",
                            "Kurama|« Très. Cent ans. On t'a gardé un bol. »",
                            "|Derrière lui, la déchirure rugit. Il n'a plus rien à offrir à la bête. Alors elle vient se servir.",
                        } },
                }, "Sora est revenu. Orochi aussi.", null, new Cost(ItemId.Talisman, 5)),

            Q("La faille", "Sora", "« C'est moi qui l'ai ouverte. C'est à moi de t'y conduire. Il a cinq têtes ici : les quatre autres mordent déjà dans les portails. Bats celles-ci, et les autres lâcheront. »", 600,
                new[]
                {
                    Bring("Apporte à Shiori de quoi tenir la faille ouverte", "shiori", C((ItemId.EclatPortail, 5), (ItemId.Cristal, 2)),
                        "Shiori|« Avec ça, le passage tiendra. Umi chantera d'ici. Tant que tu entends la chanson, tu peux revenir. »",
                        "Umi|« Je connais vingt-trois couplets. Ne sois pas trop long quand même. »",
                        "Akari|« On vient avec toi. Ne discute pas, j'ai déjà mis mes chaussures. »"),
                    Beaten("Entre dans la faille (carrefour) et bats Orochi", 5, Place.Rift, 18f, 15.5f),
                }, "« On est trois », dit la chanson. Ce soir, on est beaucoup plus. Le sceau se referme, et cette fois, il est plein.", null, new Cost(ItemId.Cristal, 5)),

            Q("Le lendemain", "Kurama", "« Écoute… Il n'y a plus de bruit. Plus d'odeur de violet. Juste de la soupe. Viens, on nous attend. »", 400,
                new[]
                {
                    Meet("Rejoins Sora sur la tombe du gardien", "Sora", Place.Village, StoryWorld.TombPos.x, StoryWorld.TombPos.y - 1.8f,
                        "Sora|« J'ai apporté un bol. Je ne savais pas quoi apporter d'autre. »",
                        "Hoshin|« Il y a trop de sel. »",
                        "Sora|« … Maître ? »",
                        "Hoshin|« Je ne reste pas. Je voulais juste te voir rentrer. Voilà. Tu es rentré. »",
                        "Hoshin|« Petit feu, veille sur lui. {nom}, veille sur eux deux. Et toi, Sora… tu n'as plus besoin de te souvenir tout seul. »",
                        "|Une petite lumière bleue monte au-dessus des toits. Elle fait le tour du village, comme quelqu'un qui vérifie les portes. Puis elle s'en va.",
                        "Kurama|« Il a dit « petit feu ». Tu as entendu ? Il a dit « petit feu ». »"),
                    Talk("Va voir Kuro", "kuro",
                        "Kuro|« Aiko m'a fait passer un message par les balises. La page de Kazamori n'est plus blanche. »",
                        "Kuro|« Il y a une ligne. « Hina, six ans, aimait les libellules. » C'est tout. Mais c'est là. Pour toujours. »",
                        "Kuro|« Akari veut que je lui apprenne la parade à la poêle. Je crois que je vais rester un moment. »"),
                    Talk("Retrouve Yoru près de la place", "yoru",
                        "Yoru|« Neuf portails. Neuf qui chantent. Je n'avais jamais entendu l'accord complet. »",
                        "Toi|« Tu vas partir ? »",
                        "Yoru|« Une porte ne part pas. Elle attend qu'on ait envie de voyager. »",
                        "Yoru|« Viens. Ils ont mis une table sur la place. Il y a… attends que je compte. Beaucoup de bols. »"),
                }, "Ce soir, tout le monde mange dehors."),
        };

        static Vector2 SpiritShrine() => SpiritCompanion.Shrine != null ? (Vector2)SpiritCompanion.Shrine.transform.position + V(1.4f, -0.6f) : V(4.5f, 3.4f);

        static QuestDef Q(string title, string speaker, string intro, int coins, SagaStep[] steps, string after, string act = null, params Cost[] items) =>
            new QuestDef { title = title, speaker = speaker, intro = intro, coins = coins, afterText = after, act = act, items = items ?? new Cost[0], steps = steps };

        static readonly string[] EndLines =
        {
            "Ce soir-là, on mit toutes les tables du village bout à bout.",
            "Botan fit chanter ses arbres. Umi leur apprit la fin de la chanson.",
            "Mikan mangea onze radis, et laissa onze mots d'excuse. Il n'y avait presque plus de fautes.",
            "Tetsu et Genzo parlèrent de marteaux jusqu'au matin. Personne d'autre ne put placer un mot.",
            "Yukime fit neiger, juste un peu, juste pour que ce soit joli.",
            "Shiori grava une stèle. Elle dit : « Ici, tout le monde est venu. »",
            "Akari devint gardienne. Dans une ville très lointaine, il y a un cerisier qui porte son nom.",
            "Sora mit trop de sel dans la soupe. On la mangea quand même.",
            "Et Kurama s'endormit au milieu, une oreille levée. La gauche.",
            "On raconte qu'un jour, {nom} arriva dans un village en ruine, sous la tempête, et dit :",
            "« Je vais le reconstruire. Pierre après pierre. »",
            "FIN DU PREMIER LIVRE",
            "… Mais le lendemain matin, au bord du monde, le brouillard se mit à reculer.",
        };
    }
}
