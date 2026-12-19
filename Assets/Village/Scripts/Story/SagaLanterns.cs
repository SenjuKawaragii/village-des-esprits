using System.Collections.Generic;
using UnityEngine;
using Village.Plus;
using Village.Realms;
using Place = Village.Realms.RealmManager.Place;

namespace Village.Story
{
    /// <summary>
    /// La suite de la grande histoire : « Les Mille Lanternes » (voir Notes/Les Mille Lanternes.md).
    /// Après Orochi, le brouillard se lève et rend tout ce qu'il avait avalé : le Pays des Mille Lanternes, ses villages… et Kagerō.
    /// Acte VIII, « Le brouillard se lève » : onze quêtes, de la frontière du sud jusqu'à Kazeno.
    /// Toujours ajouter les quêtes à la fin (la sauvegarde retient le numéro de la quête en cours).
    /// </summary>
    public partial class StoryManager
    {
        /// <summary>La première quête de la suite : avant elle, c'est le premier livre (jusqu'à Orochi).</summary>
        const int FirstBook = 59;

        /// <summary>Le premier livre est fini (Orochi est vaincu, le village a mangé dehors).</summary>
        public static bool FirstBookDone => state.quest >= FirstBook;

        // ------------------------------------------------------------------ Les invités de l'histoire (sans dessin à eux)

        /// <summary>Les personnages qui n'apparaissent que dans l'histoire : on leur donne un visage d'habitant, toujours le même.</summary>
        static readonly Dictionary<string, string> Guests = new Dictionary<string, string>
        {
            { "Rokuro", "Rokuro" }, { "Le facteur", "Rokuro" }, { "Tomo", "Tomo" }, { "Kagerō", "Kagerō" }, { "Fuku", "Fuku" },
        };

        /// <summary>Le nom de la planche d'un invité de l'histoire (« Le facteur » → « Rokuro »), ou null.</summary>
        public static string Guest(string name) => name != null && Guests.TryGetValue(name, out var sheet) ? sheet : null;
        public static bool IsGuest(string name) => Guest(name) != null;

        static Color GuestTint(string who)
        {
            switch (who)
            {
                case "Hoshin": return new Color(0.75f, 0.92f, 1f, 0.82f);
                case "Tomo": return new Color(0.82f, 0.96f, 1f);
                case "Rokuro": return new Color(1f, 0.92f, 0.8f);
                case "Fuku": return new Color(1f, 0.95f, 0.9f);
                case "Kagerō": return new Color(0.7f, 0.6f, 0.9f, 0.85f);
                default: return Color.white;
            }
        }

        // ------------------------------------------------------------------ Raccourcis des cinématiques

        static Shot Sh(string art, string text, CineLook look = CineLook.Film, CineFx fx = CineFx.Rien, float zoomFrom = 1f, float zoomTo = 1.12f, float panX = 0f, float panY = 0f, bool shake = false, bool flash = false) =>
            new Shot { art = art, text = text, look = look, fx = fx, zoomFrom = zoomFrom, zoomTo = zoomTo, panTo = new Vector2(panX, panY), shake = shake, flash = flash };

        static Shot Photo(string art, string caption, params string[] faces) => new Shot { art = art, text = caption, look = CineLook.Photo, faces = faces };

        static Shot[] Film(params Shot[] shots) => shots;

        /// <summary>Aller jusqu'à un endroit du grand monde.</summary>
        static SagaStep Reach(string text, float x, float y, float radius)
        {
            var at = V(x, y);
            return Do(text, 1, () => Here == Place.Village && Player != null && Vector2.Distance(Player.transform.position, at) < radius ? 1 : 0, Place.Village, x, y);
        }

        // ------------------------------------------------------------------ Acte VIII — Le brouillard se lève

        static QuestDef[] Lanterns()
        {
            var arch = StoryWorld.Sites[StoryWorld.SiteTransporter].Center;
            var steles = Decor.BiomeMap.Steles;
            return new[]
            {
                Q("Le matin d'après", "Kurama", "« Réveille-toi ! Vite ! Viens voir le bord du monde… Le bord du monde n'est plus là ! » Sora est sur la place.", 120,
                    new[]
                    {
                        new SagaStep { kind = SagaKind.Parler, text = "Parle à Sora", who = "sora",
                            cine = Film(
                                Sh("aube", "|Le lendemain de la fête, personne n'avait encore rangé les bols quand Kurama se mit à japper.", panX: 0.03f),
                                Sh("brume", "|Le brouillard qui entourait le monde depuis toujours… reculait. Comme une marée qui ne reviendrait pas.", zoomFrom: 1.25f, zoomTo: 1f),
                                Sh("lumieres", "|Et cette nuit-là, au loin, là où il n'y avait jamais rien eu, des lumières s'allumèrent. Des centaines.", CineLook.Film, CineFx.Lucioles, panY: 0.03f)),
                            lines = new[]
                            {
                                "Sora|« Je connais ce brouillard. J'ai marché cent ans dedans, sans visage. »",
                                "Sora|« Ce n'était pas du brouillard. C'était le ventre d'Orochi. Tout ce qu'il a avalé en mille ans… il le rend. »",
                                "Kurama|« Il rend QUOI ? Des montagnes ? Des forêts ? Des radis géants ? »",
                                "Sora|« Des pays entiers, petit feu. Et peut-être les gens qui vivaient dedans. »",
                            } },
                        Talk("Parle à Shiori", "shiori",
                            "Shiori|« Tu as vu ?! Tu as VU ?! Les stèles parlaient d'un Pays des Mille Lanternes. Je croyais que c'était un conte pour endormir les enfants. »",
                            "Shiori|« Ce n'est pas un conte. C'est une carte. Et on est debout dessus. »",
                            "Akari|« On part quand ? J'ai déjà fait mon sac. Deux fois. Le premier était trop lourd, j'avais mis la poêle. »"),
                        Talk("Demande conseil à Yoru", "yoru",
                            "Yoru|« Une porte ne part pas. Elle attend qu'on ait envie de voyager. »",
                            "Yoru|« Mais ce matin, c'est le monde lui-même qui s'est ouvert. Une porte cinq fois plus grande que toutes les miennes. »",
                            "Yoru|« Va. Et reviens raconter. Les portes aiment les histoires. »"),
                    }, "Le monde est cinq fois plus grand ce matin. Kurama remue la queue si fort qu'il en tombe.", "Acte VIII — Le brouillard se lève"),

                Q("Ce que disent les stèles", "Shiori", "« Les stèles des biomes ! Je les ai lues cent fois, mais jamais avec le monde entier autour. Grattes-en trois pour moi : je suis sûre qu'il y a des mots cachés sous la mousse. »", 120,
                    new[]
                    {
                        new SagaStep { kind = SagaKind.Chercher, text = "Gratte la mousse de trois stèles", place = Place.Village, hint = "Gratter la mousse", icon = () => MapArt.Icon("rumeur"),
                            spots = new[] { steles[6] + V(1.6f, -0.6f), steles[4] + V(1.6f, -0.6f), steles[0] + V(1.6f, -0.6f) },
                            found = new[]
                            {
                                "Sous la mousse : « Chaque nom est une lanterne. Tant qu'on s'en souvient, elle brille. »",
                                "Sous la mousse : « Huit gardiens pour huit grandes lanternes. La neuvième n'a pas de gardien : elle est vivante. »",
                                "Sous la mousse : « Si le serpent revient, suivez la petite flamme. Elle connaît le chemin. »",
                            } },
                        Talk("Rapporte les phrases à Shiori", "shiori",
                            "Shiori|« « La neuvième lanterne est vivante. » « Suivez la petite flamme. » »",
                            "Shiori|« Kurama. Tu ne trouves pas qu'on t'appelle souvent « petit feu » ? »",
                            "Kurama|« C'est un surnom ! C'est mignon ! Ça ne veut rien dire ! »",
                            "Kurama|« … Pourquoi tout le monde me regarde ? »"),
                    }, "Shiori recopie les trois phrases sur sa manche. Elle n'avait plus de papier.", null, new Cost(ItemId.Cristal, 1)),

                Q("La neuvième lanterne", "Kurama", "« Cette nuit, j'ai rêvé que j'étais une lanterne. Ce n'était pas agréable : on me tenait par la queue. Viens au vieux torii, à la nuit. Quelque chose m'appelle. »", 150,
                    new[]
                    {
                        new SagaStep { kind = SagaKind.Chercher, text = "Touche le vieux torii, la nuit", place = Place.Village, night = true, hint = "Toucher le torii", icon = () => MapArt.Icon("direction"),
                            spots = new[] { SpiritShrine() },
                            cineAfter = Film(
                                Sh("mille", "|Il y a mille ans, il existait un pays où chaque nom était une lanterne.", CineLook.Passe, CineFx.Lucioles, panY: 0.04f),
                                Sh("gardiens", "|Huit gardiens veillaient sur huit grandes lanternes. Et au milieu, une toute petite flamme. Elle avait des oreilles.", CineLook.Passe, zoomFrom: 1.2f, zoomTo: 1f),
                                Sh("serpent", "|Puis vint le serpent qui mange les mondes. Il n'avalait pas les maisons : il avalait les souvenirs. Et ce qu'on oublie disparaît.", CineLook.Passe, CineFx.Cendres, shake: true),
                                Sh("renard", "|La petite flamme prit la dernière lanterne dans sa gueule, et courut. Si loin, si longtemps, qu'elle en oublia son propre nom.", CineLook.Passe, CineFx.Braises, panX: -0.04f),
                                Sh("aube", "Kurama|« … C'était moi. Je crois que c'était moi. »", zoomFrom: 1.15f, zoomTo: 1.15f)) },
                        Talk("Parle à Sora", "sora",
                            "Sora|« Hoshin disait : « Petit feu est plus vieux que moi. » Je croyais qu'il plaisantait. Il plaisantait tout le temps. »",
                            "Sora|« Il disait aussi : « Un jour, il faudra qu'il se souvienne. Ce jour-là, ne le laisse pas seul. » »",
                            "Toi|« On ne le laissera pas seul. »",
                            "Kurama|« Je ne suis pas seul. J'ai une écharpe, un bol, et des amis bizarres. »"),
                        Bring("Fais faire une lanterne de voyage à Genzo", "genzo", C((ItemId.Lingot, 2), (ItemId.Papier, 3), (ItemId.Cristal, 1)),
                            "Genzo|« Une lanterne qui ne s'éteint ni dans le vent, ni dans le brouillard ? »",
                            "Genzo|« J'ai fait des marteaux, des sabres, une arche entre les mondes. Une lanterne, ça me reposera. »",
                            "Genzo|« Voilà. Le papier, le fer… et la lumière, c'est lui. Kurama, souffle dedans. »",
                            "|Kurama souffle. La lanterne s'allume d'une flamme orange, qui ne tremble pas."),
                    }, "La lanterne de voyage brille dans ton sac. Kurama la regarde comme on regarde un cousin."),

                Q("Le bord de l'ancien monde", "Akari", "« On va voir où s'arrêtait le monde ! Au sud, au bout de la route du désert. Si on tombe dans le vide, je passe devant. J'ai l'habitude de tomber. »", 130,
                    new[]
                    {
                        Reach("Suis la route du sud jusqu'au bout du désert", 3f, -156f, 9f),
                        new SagaStep { kind = SagaKind.Parler, text = "Parle à l'homme près de la borne", who = "Rokuro", temp = true, place = Place.Village, at = V(6f, -160f),
                            cine = Film(Sh("frontiere", "|Là où finissait le désert, une vieille borne de pierre. Et à côté, un homme qui avait l'air d'attendre le facteur. C'était le facteur.", panX: 0.03f)),
                            lines = new[]
                            {
                                "Rokuro|« Ah ! Enfin quelqu'un ! Pardon, je suis un peu en retard. Il y avait du brouillard. »",
                                "Toi|« Un peu de brouillard ? »",
                                "Rokuro|« Une heure, peut-être deux. J'ai la tournée de Kazamori à finir avant midi. Vous savez par où c'est ? »",
                                "Kurama|« Euh… Monsieur ? On est en quelle année, pour vous ? »",
                                "Rokuro|« L'an 412 du Pays des Mille Lanternes, bien sûr ! Pourquoi ? »",
                                "Sora|(tout bas) « Il a marché une heure… pendant mille ans. »",
                            } },
                        Talk("Parle de Kazamori à Kuro", "kuro",
                            "Kuro|« Kazamori ? Il a dit Kazamori ? »",
                            "Kuro|« Aiko m'avait montré la page des archives. Toute blanche. Une seule ligne : « Hina, six ans, aimait les libellules. » »",
                            "Kuro|« Un village entier, effacé. Et lui, il a encore son courrier. »"),
                    }, "Rokuro s'assoit sur la borne et trie ses lettres. Il n'en manque que trois, dit-il, avec beaucoup d'espoir."),

                Q("Le facteur d'il y a mille ans", "Rokuro", "« Trois lettres ! Le vent me les a prises quand je suis sorti du brouillard. Elles sont dans la prairie, j'en suis sûr. Un facteur ne perd jamais une lettre. Il la cherche longtemps, c'est tout. »", 130,
                    new[]
                    {
                        new SagaStep { kind = SagaKind.Chercher, text = "Retrouve les trois lettres dans la prairie", place = Place.Village, hint = "Ramasser la lettre", icon = () => MapArt.Icon("nom"),
                            spots = new[] { V(-14f, -168f), V(10f, -173f), V(-4f, -183f) },
                            found = new[]
                            {
                                "Une lettre pour « Maître Tessai, forgeron, Takane ». Cachet de cire rouge. Elle sent le charbon.",
                                "Une lettre pour « Dame Sakuya, Sakurazaka ». Le papier est rose, avec un pétale séché dedans.",
                                "Une lettre pour « ma petite Hina, à Kazamori. De la part de Maman. » L'encre a un peu coulé, comme sous une larme.",
                            } },
                        new SagaStep { kind = SagaKind.Parler, text = "Rapporte les lettres à Rokuro", who = "Rokuro", temp = true, place = Place.Village, at = V(6f, -160f),
                            cine = Film(Sh("lettres", "|Trois lettres. Mille ans de retard. Et plus une seule adresse qui existe.", CineLook.Film, CineFx.Petales, zoomFrom: 1.2f, zoomTo: 1.05f)),
                            lines = new[]
                            {
                                "Rokuro|« Tessai, Sakuya… et Hina. C'est celle-là que je devais livrer en premier. »",
                                "Rokuro|« Je connais leurs noms par cœur. Mais quand j'essaie de revoir leurs visages… il n'y a rien. Juste du gris. »",
                                "Rokuro|« Et Kazamori… Je connais chaque pierre du chemin. Mais je ne sais plus dans quelle direction il est. »",
                                "Kurama|« Elles sentent les libellules. Et la pluie. Et quelque chose de froid… qui a très faim. »",
                            } },
                    }, "Rokuro garde la lettre d'Hina contre lui. « Je la livrerai. Même s'il faut encore mille ans. »", null, new Cost(ItemId.Onigiri, 3)),

                Q("La brume qui marche", "Rokuro", "« Cette nuit, dans la prairie, des lanternes noires flottent. Ça me rappelle quelque chose… quelque chose que j'aimerais bien oublier. »", 200,
                    new[]
                    {
                        new SagaStep { kind = SagaKind.Combat, text = "Va voir les lanternes noires, la nuit, dans la prairie", place = Place.Village, night = true, at = V(-12f, -178f), hint = "Approcher des lanternes noires",
                            allies = new[] { "Sora" }, waves = new[] { "Hitodama Hitodama Kogumo", "Hitodama Hitodama Hitodama Kogumo" }, power = 1.4f,
                            cine = Film(
                                Sh("kagero", "|Au milieu de la prairie, sous la lune, une enfant à l'ombrelle. Autour d'elle, des lanternes noires qui ne brillaient pas.", zoomFrom: 1.3f, zoomTo: 1.05f),
                                Sh("masque", "Kagerō|« Tu as tué le serpent. Merci. Il faisait si noir, dedans. Si froid. »", zoomFrom: 1f, zoomTo: 1.15f),
                                Sh("masque", "Kagerō|« Maintenant, je cherche ma famille. Ceux qu'on a oubliés, je les ramasse. Dans mes lanternes, ils n'ont plus jamais froid. »", zoomFrom: 1.15f, zoomTo: 1.3f)),
                            lines = new[]
                            {
                                "Rokuro|« Toi… je te connais. Tu étais déjà là, le jour du brouillard. »",
                                "Kagerō|« Facteur. Tu as une lettre pour moi ? Non ? Alors donne-moi ton nom. »",
                                "Kurama|« Recule ! Elle sent le serpent ! »",
                            },
                            after = new[]
                            {
                                "|Les esprits se dispersent. Mais une lanterne noire s'est refermée.",
                                "Kagerō|« Merci, facteur. Ton nom est très joli. Je vais bien m'en occuper. »",
                                "|Elle disparaît comme une buée sur une vitre.",
                                "Le facteur|« … Pardon. On se connaît ? Qui… qui suis-je ? »",
                            } },
                    }, "Le facteur a oublié son nom. Il serre toujours ses lettres. Il ne sait plus pourquoi."),

                Q("Un nom pour le facteur", "Shiori", "« Une lanterne garde un nom tant qu'on s'en souvient. Alors on va lui rallumer la sienne. Il me faut des souvenirs de lui, et quelqu'un qui se souvient de lui. Ça, c'est toi. »", 180,
                    new[]
                    {
                        Talk("Demande à Akari ce qu'elle se rappelle du facteur", "akari",
                            "Akari|« Le facteur ? Il m'a dit que j'avais une tête à recevoir beaucoup de lettres. C'est le plus beau compliment qu'on m'ait jamais fait. »",
                            "Akari|« Et il sifflait. Toujours la même chanson. Trois notes. »",
                            "Umi|« … Trois notes ? Siffle-les-moi. »",
                            "|Akari siffle, faux. Umi pâlit.",
                            "Umi|« C'est la chanson de Sora. La chanson d'Hoshin. Elle a mille ans de plus que je ne croyais. »"),
                        Bring("Apporte à Shiori de quoi faire la lanterne", "shiori", C((ItemId.Papier, 4), (ItemId.Bois, 6)),
                            "Shiori|« Le papier pour la lanterne, le bois pour le cadre. Et le reste… c'est toi. Écris son nom dessus. »",
                            "Toi|« « Rokuro, facteur. Toujours en retard, jamais perdu. » »"),
                        new SagaStep { kind = SagaKind.Parler, text = "Allume la lanterne avec le facteur, la nuit, sur la place", who = "Rokuro", temp = true, place = Place.Village, night = true, at = V(3f, -3f),
                            cine = Film(
                                Sh("envol", "|Ce soir-là, tout le village sortit. On alluma la lanterne avec la flamme de Kurama.", CineLook.Film, CineFx.Lucioles),
                                Sh("envol", "|Elle monta tout droit, sans trembler, et resta là-haut. Une étoile de plus. Une étoile qui avait un nom.", zoomFrom: 1.1f, zoomTo: 1.35f, panY: -0.12f)),
                            lines = new[]
                            {
                                "Rokuro|« … Rokuro. Je m'appelle Rokuro. Je suis facteur. Je suis TRÈS en retard. »",
                                "Rokuro|« Je me souviens de tout. Même de ce que j'aurais préféré oublier. Cette petite fille… Elle était à Kazamori. Le jour où tout a commencé. »",
                                "Kurama|« Alors on peut les rendre. Les noms. On peut les rallumer. »",
                                "Sora|« Un par un, s'il le faut. »",
                            } },
                    }, "Une lanterne brille au-dessus du village. Rokuro la salue chaque matin.", null, new Cost(ItemId.Cristal, 2)),

                Q("Une lettre du futur", "Renji (par balise)", "« Livraison spéciale ! Une lettre pour toi. L'expéditeur, c'est… toi. Datée de dans trois cents ans. Je ne pose pas de questions, je livre. Viens à Néo-Kaze. »", 200,
                    new[]
                    {
                        new SagaStep { kind = SagaKind.Parler, text = "Retrouve Renji à Néo-Kaze", who = "renji",
                            cine = Film(Sh("neokaze", "|Néo-Kaze, trois cents ans plus tard. Ce soir-là, des fenêtres s'éteignaient. Pas par panne : par oubli.", CineLook.Futur, panX: 0.04f)),
                            lines = new[]
                            {
                                "Renji|« Tiens. Le papier a trois siècles et il sent encore le radis. C'est bien toi. »",
                                "|La lettre dit : « Si tu lis ceci, les noms ont commencé à s'effacer. Va voir Aiko. Fais vite. Et dis à Kurama qu'il a le droit d'avoir peur. »",
                                "Kurama|« Je n'ai PAS peur. … Qui a écrit ça ? Il me connaît beaucoup trop bien. »",
                            } },
                        Talk("Va voir Aiko aux archives", "aiko",
                            "Aiko|« Regarde. Ce matin, quarante pages sont devenues blanches. Comme celle de Kazamori. »",
                            "Aiko|« Quand quelqu'un est oublié dans le passé, il disparaît du futur. Toutes ses lignes. Tous ses enfants. »",
                            "Aiko|« Et sur la place, la statue de la gardienne… son nom s'efface de la plaque. »"),
                        new SagaStep { kind = SagaKind.Chercher, text = "Lis les plaques de la ville", place = Place.City, hint = "Lire la plaque", icon = () => MapArt.Icon("nom"),
                            spots = new[] { V(24f, 30f), V(31f, 10f), V(50f, 18f) },
                            found = new[]
                            {
                                "« Ici vécut… » Le reste est blanc. Le marbre est tout neuf, pourtant.",
                                "« Rue des Lanternes, autrefois rue… » L'ancien nom n'est plus là.",
                                "Au pied de la statue : « À la gardienne A… ». La lettre suivante tremble, comme une flamme.",
                            },
                            cineAfter = Film(Sh("statue", "|La statue de la gardienne : une jeune femme, l'épée levée, et un cerisier à côté. Sur la plaque, il ne restait qu'une lettre. « A ».", CineLook.Futur, CineFx.Petales, zoomFrom: 1.25f, zoomTo: 1.05f)) },
                    }, "« A », comme Akari. Personne n'ose le dire à voix haute."),

                Q("La fille qui s'efface", "Aiko", "« Une enfant est venue aux archives ce matin. Elle cherchait son nom, et ne le trouvait pas. Elle est au bout de la rue. Elle… scintille. »", 220,
                    new[]
                    {
                        Meet("Trouve l'enfant qui scintille, à Néo-Kaze", "Tomo", Place.City, 22f, 22f,
                            "Tomo|« Toi ! Tu es celui de la lettre ! Celui des radis ! »",
                            "Tomo|« Je m'appelle Tomo. Enfin, je crois. Ce matin, mon nom de famille est parti. Ma main gauche, elle, part un peu, puis elle revient. Regarde. »",
                            "|Sa main devient transparente une seconde, puis revient.",
                            "Tomo|« Mon arrière-arrière-grand-mère était gardienne. Il y a une statue d'elle sur la place. Si on l'oublie, moi, je n'aurai jamais existé. »",
                            "Tomo|« Emmène-moi dans ton époque. Je veux voir où ça commence. »"),
                        Talk("Demande à Tetsu si elle peut passer par la balise", "tetsu",
                            "Tetsu|« L'emmener ? Par la balise ? Une personne, à travers trois cents ans ? »",
                            "Tetsu|« … OUI ! ÉVIDEMMENT QUE ÇA MARCHE ! Enfin, ça devrait. J'ai un bon pressentiment. Mon casque aussi. »",
                            "Tetsu|« Et prends ça, petite. Un appareil photo. Une photo, c'est un souvenir qu'on ne peut pas voler. Ça te tiendra en place. »"),
                        new SagaStep { kind = SagaKind.Parler, text = "Retrouve Tomo au village, près du Transporteur", who = "Tomo", temp = true, place = Place.Village, at = arch + V(2.5f, -2f),
                            lines = new[]
                            {
                                "Tomo|« C'est ÇA, le village ? Il est tout petit ! Il sent le radis ! Il y a un renard qui parle ! »",
                                "Kurama|« Il y a une humaine qui crie. »",
                                "Akari|« Bonjour ! Je suis Akari, apprentie gardienne ! Tu as de jolies chaussures ! »",
                                "Tomo|(tout bas) « C'est elle. Exactement comme sur la statue. En plus… petite. »",
                                "Tomo|« Ne bougez pas. Tout le monde. Souriez. »",
                            },
                            cineAfter = Film(Photo("place", "« Le premier jour. On est tous là. » — Tomo", "Kurama", "Akari", "Toi", "Sora", "Shiori", "Kuro")) },
                    }, "La photo sèche dans la main de Tomo. Elle ne scintille plus, pour l'instant."),

                Q("La route du sud", "Sora", "« Kazeno. Rokuro dit que c'est le premier village après la frontière, dans la prairie. Je suis passé par là, sans visage, il y a cent ans. Je leur dois quelque chose. Préparons-nous bien. »", 150,
                    new[]
                    {
                        Bring("Demande des provisions à Ran, au camp des voyageurs", "ran", C((ItemId.Onigiri, 5), (ItemId.Soupe, 2)),
                            "Ran|« Une expédition ? Cinq onigiri, deux soupes. Et un conseil : ne jamais partir le ventre vide, ni revenir sans histoire. »"),
                        Talk("Dis au revoir à Kuro", "kuro",
                            "Kuro|« Je reste. Quelqu'un doit garder le village, et Akari doit apprendre la parade. »",
                            "Kuro|« Maître… Sora. Si quelqu'un là-bas te reconnaît, ne baisse pas la tête. Tu es revenu. C'est ça qui compte. »",
                            "Sora|« Tu es devenu sage, Kuro. Ça me fait peur. »"),
                        new SagaStep { kind = SagaKind.Parler, text = "Parle à Sora avant de partir", who = "sora",
                            lines = new[]
                            {
                                "Sora|« Pendant cent ans, j'ai marché dans ces terres sans voir les gens. Juste des ombres. Je leur ai pris des choses. Des souvenirs, pour nourrir le serpent. »",
                                "Sora|« Maintenant, ils vont voir mon visage. J'ai peur. Je viens quand même. »",
                            },
                            choices = new[] { "« On y va ensemble. »", "« Tu peux rester, si tu veux. »" },
                            replies = new[] { "Sora|« Ensemble. Comme avant. Sauf que cette fois, je ne laisse personne en arrière. »", "Sora|« Non. J'ai assez fui. Je viens. »" } },
                    }, "Le sac est prêt. La lanterne brille. Tomo a déjà pris quarante photos du sac."),

                Q("Les lumières de Kazeno", "Rokuro", "« Kazeno ! Je me souviens de Kazeno ! Des moulins, et une vieille dame qui m'offrait toujours du thé trop chaud. C'est dans la prairie, au sud. »", 250,
                    new[]
                    {
                        Reach("Va jusqu'à Kazeno, dans la prairie du sud", -10f, -176f, 10f),
                        new SagaStep { kind = SagaKind.Parler, text = "Parle à la vieille dame de Kazeno", who = "Fuku", temp = true, place = Place.Village, at = V(-8f, -174f),
                            cine = Film(
                                Sh("kazeno", "|Kazeno, le village du vent. Les moulins tournaient. Les lanternes tremblaient. Et les gens… ne bougeaient pas.", CineLook.Film, CineFx.Petales, panX: 0.03f),
                                Sh("kazeno", "|Ils étaient là depuis mille ans, figés au milieu d'un geste, comme une photo que tout le monde aurait oubliée.", zoomFrom: 1.12f, zoomTo: 1.3f)),
                            lines = new[]
                            {
                                "Fuku|« Oh ! Des visiteurs ! Entrez, entrez, j'ai du thé. Il est… attendez. Il est froid. Pourquoi est-il froid ? »",
                                "Rokuro|« Mamie Fuku ! C'est moi, Rokuro ! Le facteur ! »",
                                "Fuku|« Rokuro… ? Ce nom me dit quelque chose. Et le mien aussi, je crois. Comment m'avez-vous appelée ? »",
                                "Fuku|« Tout le monde ici a oublié quelque chose. Le meunier ne sait plus pourquoi il moud. Les enfants ne savent plus à quoi ils jouaient. Et cette nuit, une petite fille à l'ombrelle est passée. »",
                                "Sora|« … Elle a déjà commencé. »",
                            },
                            cineAfter = Film(Sh("masque", "Kagerō|« Neuf villages. Neuf grandes lanternes. Et un renard qui ne sait pas ce qu'il est. Je t'attends, petit feu. »", zoomFrom: 1.3f, zoomTo: 1f, shake: true)) },
                    }, "À suivre : neuf villages, neuf lanternes… et une petite fille qui a très froid.", null, new Cost(ItemId.Cristal, 3)),
            };
        }
    }
}
