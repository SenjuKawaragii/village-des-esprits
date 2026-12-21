using UnityEngine;
using Village.Plus;
using Village.Realms;
using Place = Village.Realms.RealmManager.Place;

namespace Village.Story
{
    /// <summary>
    /// Les numéros des actes des villages (voir SagaVillages) : les maisons, les habitants et les grandes lanternes en dépendent.
    /// Si on ajoute une quête avant, il faut les décaler (StoryManager le vérifie au lancement).
    /// </summary>
    public static class StoryVillages
    {
        /// <summary>La première quête de chaque acte : Kazeno (IX), Takemura (X), Sakurazaka (XI).</summary>
        public const int Kazeno = 70, Takemura = 82, Sakurazaka = 93;
        /// <summary>À partir de ces quêtes, la grande lanterne du village brille.</summary>
        public const int LitKazeno = 79, LitTakemura = 91, LitSakurazaka = 102;

        static readonly int[] From = { Kazeno, Takemura, Sakurazaka };

        /// <summary>On connaît ce village (son nom s'affiche sur la carte) : dès la quête qui y mène.</summary>
        public static bool Known(int i) => StoryManager.State != null && i >= 0 && i < From.Length && StoryManager.State.quest >= From[i] - 1;
    }

    /// <summary>
    /// « Les Mille Lanternes », actes IX à XI (voir Notes/Les Mille Lanternes.md) :
    /// Kazeno, le village du vent ; Takemura, les bambous qui écrivent ; Sakurazaka, la ville qui danse.
    /// Dans chaque village : les gens ont oublié quelque chose, on retrouve le souvenir du gardien (en sépia),
    /// on répare la grande lanterne, on chasse l'ombre d'un grand yokai la nuit, on rallume la lanterne, et Tomo prend une photo.
    /// Toujours ajouter les quêtes à la fin (la sauvegarde retient le numéro de la quête en cours).
    /// </summary>
    public partial class StoryManager
    {
        // ------------------------------------------------------------------ Les ombres des grands yokai

        /// <summary>
        /// Les ennemis d'un combat de l'histoire. « OmbreKoyo » : l'ombre d'un grand yokai des biomes (Plus/ZonesBiome),
        /// prise par une lanterne noire de Kagerō. Elle n'est pas dans CreatureDatabase : sa mort ne compte pas comme celle du vrai.
        /// </summary>
        static CreatureInfo SagaFoe(string id)
        {
            if (id != null && id.StartsWith("Guerre")) return WarFoe(id); // les machines de Tetsugane (SagaWar)
            if (id == null || !id.StartsWith("Ombre")) return CreatureDatabase.Get(id);
            if (shadows.TryGetValue(id, out var known)) return known;
            var real = System.Array.Find(Zones.BiomeBosses, b => b.id == id.Substring(5));
            if (real == null) return null;
            var c = new CreatureInfo
            {
                id = real.id, // le même dessin
                name = $"L'ombre de {real.name.Split(',')[0]}",
                hp = real.hp, damage = real.damage, speed = real.speed, size = real.size, world = "biome",
                moves = real.moves, flies = real.flies, rarity = real.rarity,
                color = Color.Lerp(real.color, new Color(0.55f, 0.35f, 0.9f), 0.6f),
                description = "Un grand yokai pris dans une lanterne noire de Kagerō. Il ne se souvient plus de rien, même pas de sa colère.",
            };
            shadows[id] = c;
            return c;
        }

        static readonly System.Collections.Generic.Dictionary<string, CreatureInfo> shadows = new System.Collections.Generic.Dictionary<string, CreatureInfo>();

        /// <summary>Les numéros de StoryVillages doivent tomber sur les bonnes quêtes.</summary>
        void CheckVillageNumbers()
        {
            bool ok = quests.Length > StoryVillages.Sakurazaka && quests[StoryVillages.Kazeno].title == "Le thé froid" && quests[StoryVillages.Takemura].title == "La forêt qui chuchote"
                && quests[StoryVillages.Sakurazaka].title == "La veille éternelle" && quests[StoryVillages.LitKazeno - 1].title == "Le nom du vent"
                && quests[StoryVillages.LitTakemura - 1].title == "Le premier mot" && quests[StoryVillages.LitSakurazaka - 1].title == "La danse de Sakuya";
            if (!ok) Debug.LogError("Histoire : les numéros de StoryVillages ne tombent plus sur les bonnes quêtes. Il faut les décaler.");
        }

        static QuestDef[] VillageActs()
        {
            var all = new System.Collections.Generic.List<QuestDef>();
            all.AddRange(Kazeno());
            all.AddRange(Takemura());
            all.AddRange(Sakurazaka());
            return all.ToArray();
        }

        // ------------------------------------------------------------------ Acte IX — Kazeno, le village du vent

        static QuestDef[] Kazeno()
        {
            return new[]
            {
                Q("Le thé froid", "Fuku", "« Puisque vous êtes là… Vous voulez bien faire le tour du village avec moi ? Chacun ici a perdu quelque chose. Moi, c'est la chaleur de mon thé. Les autres, je ne sais pas. Ils ne savent pas non plus. »", 150,
                    new[]
                    {
                        new SagaStep { kind = SagaKind.Parler, text = "Parle à Fuku, devant sa maison", who = "fuku",
                            cine = Film(
                                Sh("moulins", "|Le lendemain matin, Kazeno avait l'air d'un village tout à fait normal. Des maisons, des moulins, un cerf-volant dans l'herbe.", panX: 0.03f),
                                Sh("moulins", "|Sauf que les moulins ne tournaient pas. Et que, depuis mille ans, pas une feuille n'avait bougé.", zoomFrom: 1.12f, zoomTo: 1.28f)),
                            lines = new[]
                            {
                                "Fuku|« J'ai refait du thé. Je l'ai fait bouillir trois fois. Il est froid. Il est toujours froid. »",
                                "Kurama|« C'est parce qu'il n'y a pas de vent. Rien ne bouge ici. Même pas la vapeur. »",
                                "Fuku|« Le vent… Oui. Il y avait du vent, avant. Beaucoup. On en était fiers. C'est même pour ça qu'on s'appelle Kazeno. »",
                                "Fuku|« Va voir Goemon, au moulin. S'il y a quelqu'un qui devrait se souvenir du vent, c'est bien lui. »",
                            } },
                        Talk("Parle à Goemon, le meunier", "goemon",
                            "Goemon|« Tu vois ce moulin ? Je le pousse à la main. Tous les matins. Un tour, deux tours. »",
                            "Toi|« Pourquoi ? »",
                            "Goemon|« … C'est une très bonne question. Je crois qu'avant, il tournait tout seul. Mais je ne sais plus ce qui le faisait tourner. »",
                            "Goemon|« Ma farine est triste, petit. Une farine sans vent, ça fait des gâteaux qui ne rient pas. »"),
                        Talk("Parle à Sui, la petite fille", "sui",
                            "Sui|« Je joue. Regarde. … Je joue. »",
                            "|Elle tient une ficelle. Au bout, il n'y a rien.",
                            "Sui|« Je ne sais plus à quoi. Mais mes mains, elles, s'en souviennent. Elles tiennent le fil toutes seules. »",
                            "Tomo|(tout bas) « Je ne prends pas de photo. Ça me fait trop de peine. »"),
                        Talk("Parle à Yasuke, le berger", "yasuke",
                            "Yasuke|« Des étrangers. Avec un renard. Et… »",
                            "|Il regarde Sora. Longtemps. Ses mains se serrent sur son bâton.",
                            "Yasuke|« Toi, je ne t'ai jamais vu. Alors pourquoi est-ce que j'ai envie de te frapper ? »",
                            "Sora|(tout bas) « … Parce que tu m'as déjà vu. Simplement, je n'avais pas de visage. »"),
                    }, "Kazeno a oublié quelque chose de très grand. Et Yasuke a oublié pourquoi il en veut à Sora, mais pas qu'il lui en veut.", "Acte IX — Kazeno, le village du vent"),

                Q("Le vent volé", "Goemon", "« Il y a des girouettes partout dans le village. Elles montrent d'où vient le vent. Si quelqu'un l'a volé, elles savent peut-être par où il est parti. »", 140,
                    new[]
                    {
                        new SagaStep { kind = SagaKind.Chercher, text = "Regarde les trois girouettes de Kazeno", place = Place.Village, hint = "Regarder la girouette", icon = () => MapArt.Icon("direction"),
                            spots = new[] { V(-20f, -171f), V(2f, -176f), V(-12f, -185f) },
                            found = new[]
                            {
                                "La girouette est figée. Sa flèche montre le sud, vers la grande lanterne éteinte.",
                                "Une autre girouette, rouillée. Elle aussi montre la grande lanterne. Elle tremble un peu, comme si elle avait froid.",
                                "La troisième montre la lanterne, droit devant. Sous la flèche, quelqu'un a gravé : « Le vent revient toujours à celle qui l'appelle. »",
                            } },
                        Talk("Raconte tout à Goemon", "goemon",
                            "Goemon|« La grande lanterne ? Elle est éteinte depuis… Depuis… Elle a toujours été éteinte, non ? »",
                            "Fuku|« Non, Goemon. Avant, elle brillait. Et le vent tournait autour d'elle, comme un chat autour d'un bol de lait. »",
                            "Goemon|« « Celle qui l'appelle »… Qui appelait le vent, ici ? Qui ? J'ai le nom sur le bout de la langue. Et la langue est vide. »",
                            "Kurama|« Quand une lanterne s'éteint, on oublie le nom qui était dessus. Et sans le nom, plus de vent. »"),
                    }, "Toutes les girouettes regardent la grande lanterne. Quelqu'un appelait le vent, à Kazeno. Personne ne sait plus qui.", null, new Cost(ItemId.Bois, 10)),

                Q("Les enfants qui ne jouent plus", "Sui", "« Mes mains tiennent un fil. Mais il n'y a rien au bout. Tu veux bien m'aider à trouver ce qu'il y avait au bout ? »", 140,
                    new[]
                    {
                        Talk("Demande à Goemon ce que tenait Sui", "goemon",
                            "Goemon|« Un fil, du papier, deux baguettes… Un cerf-volant ! Évidemment ! Il y en avait plein le ciel, avant ! »",
                            "Goemon|« Ça m'est revenu d'un coup. C'est drôle, hein ? On oublie une chose, et quand on la retrouve, elle est encore plus belle. »"),
                        Bring("Apporte à Sui de quoi faire un cerf-volant", "sui", C((ItemId.Papier, 3), (ItemId.Bois, 4)),
                            "Sui|« Du papier ! Des baguettes ! Attends, attends, mes mains savent faire… Là. Et là. Et un nœud. »",
                            "|En deux minutes, Sui a fabriqué un cerf-volant rouge et jaune. Elle ne savait pas qu'elle savait.",
                            "Sui|« Maintenant, il faut du vent. … Il n'y a pas de vent. »",
                            "Kurama|« Laisse-moi faire. Je cours très vite. Accroche le fil à ma queue ! »",
                            "|Kurama court. Le cerf-volant monte un peu, retombe, remonte. Sui rit. C'est la première fois depuis mille ans.",
                            "Tomo|« Ne bougez plus ! Là ! Celle-là, je la prends ! »"),
                        new SagaStep { kind = SagaKind.Parler, text = "Parle encore à Sui", who = "sui",
                            lines = new[]
                            {
                                "Sui|« Avant, il y avait une grande sœur. Pas ma sœur. La grande sœur de tout le monde. Elle faisait monter les cerfs-volants sans courir. »",
                                "Sui|« Elle avait juste à siffler. Et le vent venait. »",
                            },
                            cineAfter = Film(Photo("moulins", "« Le premier cerf-volant de Kazeno depuis mille ans. Kurama est très essoufflé. » — Tomo", "Sui", "Kurama", "Toi", "Tomo")) },
                    }, "Un cerf-volant rouge et jaune pend au mur de Sui. Il attend le vent, comme tout le monde."),

                Q("Pardon", "Sora", "« Yasuke… Je me souviens de lui, maintenant. Il y a cent ans, sans visage, je suis passé ici une nuit. J'ai pris quelque chose. Je dois le lui rendre. Ou au moins le lui dire. »", 180,
                    new[]
                    {
                        Talk("Va voir Yasuke avec Sora", "yasuke",
                            "Yasuke|« Mes moutons sont partis. Tous. Le jour où le brouillard s'est levé, ils ont couru dans la prairie, et ils ne reviennent pas quand je chante. »",
                            "Yasuke|« Avant, j'avais une chanson pour eux. Je ne m'en souviens plus. Elle est partie une nuit… une nuit où un homme sans visage est passé. »",
                            "Sora|« C'était moi. J'ai pris ta chanson pour le serpent. Je ne savais même pas ce que c'était. Juste… quelque chose de chaud. »",
                            "|Yasuke serre son bâton. Puis il le baisse.",
                            "Yasuke|« Ramène mes moutons. Après, on verra. »"),
                        new SagaStep { kind = SagaKind.Chercher, text = "Retrouve les quatre moutons de Yasuke dans la prairie", place = Place.Village, hint = "Ramener le mouton", icon = () => MapArt.Icon("habitant"),
                            spots = new[] { V(-20f, -162f), V(7f, -161f), V(10f, -181f), V(-22f, -178f) },
                            found = new[]
                            {
                                "Un mouton mâchonne une fleur. Il te suit sans discuter. Il a l'air de penser à autre chose.",
                                "Un mouton dort debout. Tu le pousses doucement. Il se réveille, vexé, et rentre tout seul.",
                                "Un mouton coincé dans une haie. Kurama le tire par la laine. Le mouton éternue. Kurama aussi.",
                                "Le dernier mouton regarde le ciel, l'air triste. Il n'a pas de chanson, lui non plus.",
                            } },
                        new SagaStep { kind = SagaKind.Parler, text = "Parle à Sora, près de la bergerie", who = "Sora", temp = true, place = Place.Village, at = V(8f, -173f),
                            lines = new[]
                            {
                                "Sora|« Les quatre sont rentrés. Mais il n'a pas souri. Il ne sourira pas pour des moutons. »",
                                "Sora|« Hoshin chantait une chanson de trois notes. Je pourrais la lui donner. Ce n'est pas la sienne… mais c'est tout ce que j'ai. »",
                            },
                            choices = new[] { "« Donne-lui la chanson d'Hoshin. »", "« Laisse-le venir à toi. »" },
                            replies = new[] { "Sora|« Tu as raison. On ne rend pas ce qu'on a volé. On offre quelque chose de neuf. »", "Sora|« Attendre… Je n'ai fait que ça pendant cent ans. Mais d'accord. Je vais attendre près de lui. Pas loin. »" } },
                        Talk("Retourne voir Yasuke", "yasuke",
                            "|Sora siffle trois notes. Les moutons lèvent la tête. Tous les quatre. Ils s'approchent.",
                            "Yasuke|« … Ce n'est pas ma chanson. »",
                            "Yasuke|« Mais elle est jolie. Et ils l'aiment bien. »",
                            "Yasuke|« Je ne te pardonne pas. Pas encore. Mais au printemps, tu viendras m'aider à les tondre. Et on verra si tu sais tenir une paire de ciseaux. »",
                            "Sora|« … Je viendrai. »"),
                    }, "Les moutons de Yasuke ont une nouvelle chanson. Sora a promis de revenir au printemps. Il a l'air d'avoir peur des ciseaux.", null, new Cost(ItemId.Onigiri, 3)),

                Q("La colline du soir", "Haru", "« Excuse-moi. Je ne sais pas pourquoi je te demande ça. Chaque soir, je monte sur la colline derrière ma maison, et j'attends. Je ne sais pas quoi. Tu viendrais voir ? »", 160,
                    new[]
                    {
                        Talk("Parle à Haru, devant sa maison", "haruka",
                            "Haru|« Je m'appelle Haru. Enfin… c'est ce qui est écrit sur ma porte. Tout le monde m'appelle comme ça. Je crois que c'est moi. »",
                            "Haru|« Il y a des pierres sur la colline. Gravées. Je les ai vues mille fois. Je n'arrive jamais à les lire. Les lettres glissent. »",
                            "Kurama|« Elle sent le vent. Elle sent EXACTEMENT le vent. C'est bizarre, je n'avais jamais senti le vent avant. »"),
                        new SagaStep { kind = SagaKind.Chercher, text = "Lis les trois pierres gravées de la colline", place = Place.Village, hint = "Lire la pierre", icon = () => MapArt.Icon("nom"),
                            spots = new[] { V(-8f, -157f), V(0f, -158f), V(-14f, -159f) },
                            found = new[]
                            {
                                "« Ici, la gardienne apprit à siffler. Elle avait sept ans. Le vent lui répondit, et ne la quitta plus. »",
                                "« Le vent ne t'appartient pas, disait le vieux maître. C'est toi qui lui appartiens. »",
                                "« Gardienne du vent de Kazeno : H… » Le nom a été gratté, jusqu'à la pierre nue. On voit encore des traces d'ongles.",
                            },
                            cineAfter = Film(
                                Sh("vent", "|Il y a mille ans, sur cette colline, une jeune fille tenait un cerf-volant. Et autour d'elle, le vent tournait en riant.", CineLook.Passe, CineFx.Petales, panY: 0.03f),
                                Sh("vent", "|On l'appelait la grande sœur de tout le monde. Elle sifflait, et tous les moulins se mettaient à tourner.", CineLook.Passe, zoomFrom: 1.1f, zoomTo: 1.3f),
                                Sh("moulins", "Kurama|« C'était elle. Haru. C'était elle, la gardienne. »", zoomFrom: 1.2f, zoomTo: 1.2f)) },
                        Talk("Retourne voir Haru", "haruka",
                            "Haru|« Tu me regardes bizarrement. J'ai quelque chose sur le nez ? »",
                            "Toi|« Haru… Tu sais siffler ? »",
                            "Haru|« Siffler ? Non. Enfin… je ne crois pas. »",
                            "|Elle essaie. Rien ne sort. Elle a l'air de quelqu'un qui cherche une marche dans le noir.",
                            "Haru|« C'est bête. J'ai l'impression d'avoir perdu ma voix. Alors que je parle. »"),
                    }, "Haru était la gardienne du vent. Elle ne le sait pas. Son nom a été gratté sur la pierre, et dans sa tête aussi."),

                Q("Une lettre pour Haru", "Rokuro", "« Attendez ! Attendez ! Dans le fond de ma sacoche… une quatrième lettre ! Je l'avais rangée dans la poche secrète, et j'avais oublié la poche secrète ! Elle est pour Kazeno ! »", 160,
                    new[]
                    {
                        new SagaStep { kind = SagaKind.Parler, text = "Retrouve Rokuro au milieu de Kazeno", who = "Rokuro", temp = true, place = Place.Village, at = V(-5f, -173f),
                            lines = new[]
                            {
                                "Rokuro|« « Pour la gardienne du vent, Kazeno. De la part de Seijun, Takemura. » Ah, Seijun ! Le vieux maître calligraphe ! Il écrit si bien que les lettres ont l'air de danser. »",
                                "Rokuro|« Mais regarde… L'encre est toute pâle. Mille ans dans une poche, ça fatigue un mot. »",
                                "Kurama|« On ne peut pas la lire ? »",
                                "Rokuro|« Il faut la chauffer doucement. Avec de l'encens, et du thé. C'est un vieux truc de facteur. »",
                            } },
                        Bring("Apporte à Fuku de quoi réchauffer la lettre", "fuku", C((ItemId.Encens, 1), (ItemId.Soupe, 1)),
                            "Fuku|« De l'encens, et de quoi faire chauffer l'eau. Mon thé sera froid, mais la vapeur de la soupe fera l'affaire. »",
                            "|Fuku passe la lettre au-dessus de la fumée. L'encre se réveille, mot après mot."),
                        Talk("Lis la lettre à Haru", "haruka",
                            "|« Haru. Si un jour tu oublies qui tu es, monte sur la colline. Ferme les yeux. Et souviens-toi de ce que tu m'as dit le jour où tu avais sept ans. »",
                            "|« Tu m'as dit : « Le vent, ce n'est pas de l'air qui bouge. C'est le monde qui respire. Moi, je l'aide juste à ne pas oublier. » Ton vieux maître, Seijun. »",
                            "Haru|« … Seijun. Je connais ce nom. Il a une barbe. Il sent l'encre. Il me tapait sur la tête avec son pinceau quand je sifflais pendant la leçon. »",
                            "Haru|« Je me souviens de lui. Mais toujours pas de moi. C'est injuste, non ? »",
                            "Sora|« Ton nom n'est pas perdu, Haru. Il est quelque part. Quelqu'un le garde. »"),
                    }, "Haru relit la lettre de Seijun chaque soir. Elle connaît la phrase par cœur : « C'est le monde qui respire. »"),

                Q("La grande lanterne de Kazeno", "Goemon", "« La grande lanterne, au sud du village. Je l'ai regardée ce matin. Elle est fendue, rouillée, et quelqu'un a gratté le nom dessus. Si on la répare, peut-être que… Enfin, ça ne coûte rien d'essayer. Si, ça coûte du métal. »", 200,
                    new[]
                    {
                        new SagaStep { kind = SagaKind.Chercher, text = "Examine la grande lanterne éteinte", place = Place.Village, hint = "Examiner la lanterne", icon = () => MapArt.Icon("repere"),
                            spots = new[] { V(-0.4f, -185.2f) },
                            found = new[] { "La pierre est fendue, la cage de métal rouillée. À l'endroit du nom, la pierre est griffée. Et tout autour, il fait plus froid qu'ailleurs." } },
                        Bring("Apporte à Goemon de quoi réparer la grande lanterne", "goemon", C((ItemId.Lingot, 2), (ItemId.Pierre, 12), (ItemId.Cristal, 2)),
                            "Goemon|« Du fer pour la cage, de la pierre pour la fente, et du cristal pour que la flamme tienne. »",
                            "Goemon|« Je ne suis pas forgeron, je suis meunier. Mais un meunier, ça sait réparer tout ce qui tourne. Et ce qui ne tourne pas, ça s'apprend. »",
                            "|Toute la journée, Goemon tape, colle et polit. Le soir, la lanterne est comme neuve. Mais elle ne s'allume pas.",
                            "Goemon|« Il manque le nom. Une grande lanterne sans nom, c'est un bol sans soupe. »"),
                        Talk("Parle à Fuku", "fuku",
                            "Fuku|« Cette nuit, je n'ai pas dormi. J'ai vu des lanternes noires tourner autour de la grande lanterne. Comme des corbeaux autour d'un épouvantail. »",
                            "Fuku|« Et une petite fille, avec une ombrelle. Elle chantait. Une chanson triste. Avec le vent. »",
                            "Kurama|« Kagerō. Elle garde le nom de Haru. Il faut aller le reprendre. »"),
                    }, "La grande lanterne est réparée. Elle attend son nom. Et cette nuit, quelqu'un d'autre l'attend aussi."),

                Q("Les lanternes noires de Kazeno", "Fuku", "« Les lanternes noires reviennent chaque nuit autour de la grande lanterne. Va les voir. Mais fais attention : la nuit dernière, il y avait quelque chose de plus grand avec elles. Quelque chose avec des bois. »", 300,
                    new[]
                    {
                        new SagaStep { kind = SagaKind.Combat, text = "Va à la grande lanterne, la nuit, et chasse les lanternes noires", place = Place.Village, night = true, at = V(-3f, -180f), hint = "Approcher des lanternes noires",
                            allies = new[] { "Sora" }, waves = new[] { "Hitodama Hitodama Kogumo", "Hitodama Kogumo Kogumo", "!OmbreKoyo" }, power = 1.3f,
                            cine = Film(
                                Sh("kagero", "|Autour de la grande lanterne, des lanternes noires flottaient. Et au milieu, sur la lanterne elle-même, une enfant à l'ombrelle.", zoomFrom: 1.25f, zoomTo: 1.05f),
                                Sh("masque", "Kagerō|« Elle chantait avec le vent, ta gardienne. Moi, j'ai toujours eu froid. Alors j'ai pris sa chanson. Et son nom. »", zoomFrom: 1f, zoomTo: 1.15f),
                                Sh("masque", "Kagerō|« Tu veux le reprendre ? Alors bats-toi contre mon cerf. Il ne se souvient de rien, lui non plus. Il est très gentil, maintenant. »", zoomFrom: 1.15f, zoomTo: 1.3f, shake: true)),
                            lines = new[]
                            {
                                "Sora|« Le cerf d'érable… Kōyō. Ce n'est pas lui. C'est son ombre. Elle l'a mis dans une lanterne. »",
                                "Kurama|« Ses yeux sont tout vides. Il ne sait même pas pourquoi il se bat. »",
                                "Toi|« Alors on va le lui rappeler. Doucement. Enfin, pas trop doucement. »",
                            },
                            after = new[]
                            {
                                "|L'ombre du cerf s'effondre en mille feuilles noires. Une lanterne noire se fend. Une lumière s'en échappe.",
                                "|Elle hésite, tourne une fois au-dessus du village, puis file droit vers la maison de Haru.",
                                "Kagerō|« Tu me l'as reprise. Ce n'est pas grave. J'en ai beaucoup d'autres. Elles sont toutes bien au chaud. »",
                                "Kagerō|« … Elle chantait avec le vent. C'était joli. »",
                                "|Kagerō disparaît. Elle n'a pas eu l'air méchant. Elle a eu l'air triste.",
                            } },
                    }, "Une lumière est rentrée chez Haru. Toute la nuit, sa fenêtre est restée allumée.", null, new Cost(ItemId.Cristal, 2)),

                Q("Le nom du vent", "Haru", "« Cette nuit, une lumière est entrée par ma fenêtre. Elle s'est posée sur mon oreiller. Et j'ai rêvé que je volais. Ce soir, rejoins-moi. Je crois que je sais ce qu'il faut faire. »", 300,
                    new[]
                    {
                        Bring("Apporte à Fuku du papier pour les noms du village", "fuku", C((ItemId.Papier, 5)),
                            "Fuku|« Chacun va écrire un nom sur un papier. Pas le sien : celui de quelqu'un qu'il aime. Et on les accrochera tous autour de la grande lanterne. »",
                            "Fuku|« Goemon a écrit « Fuku ». Le vieux bougre. Je vais lui faire du thé. Froid, mais avec beaucoup d'amour. »",
                            "Sui|« Moi j'ai écrit « Grande sœur ». Je ne sais pas comment ça s'écrit, alors j'ai fait un cerf-volant à la place. »"),
                        new SagaStep { kind = SagaKind.Parler, text = "Rejoins Haru, la nuit", who = "haruka", night = true,
                            lines = new[]
                            {
                                "Haru|« Tout le village est là. Avec des papiers. Ils ont écrit des noms… Il y en a un avec un cerf-volant. »",
                                "Haru|« Je crois que c'est moi, le cerf-volant. »",
                                "Toi|« Haru. Gardienne du vent de Kazeno. »",
                                "|Haru ferme les yeux. Elle met deux doigts dans sa bouche. Et elle siffle.",
                            },
                            cineAfter = Film(
                                Sh("vent", "|Elle siffla, comme à sept ans. Et quelque part, très loin, le vent l'entendit.", CineLook.Passe, CineFx.Petales, zoomFrom: 1.2f, zoomTo: 1.05f),
                                Sh("grande", "|Il arriva d'un coup. Il fit voler les papiers, les chapeaux, la queue de Kurama. Et la grande lanterne s'alluma toute seule.", CineLook.Film, CineFx.Lucioles, zoomFrom: 1.15f, zoomTo: 1f, flash: true),
                                Sh("grande", "|Puis, un par un, avec un grand soupir de bois, tous les moulins de Kazeno se remirent à tourner.", CineLook.Film, CineFx.Petales, zoomFrom: 1f, zoomTo: 1.2f, panY: 0.04f),
                                Sh("moulins", "Haru|« Je m'appelle Haru. Je suis la gardienne du vent. Et je suis TRÈS en retard. Bonjour, vent. Pardon. »", zoomFrom: 1.1f, zoomTo: 1.1f)) },
                    }, "Les moulins tournent. Le thé de Fuku est chaud. Il est même trop chaud. Elle a l'air ravie de se brûler la langue."),

                Q("Le marché du vent", "Goemon", "« Les moulins tournent ! La farine rit ! Il faut fêter ça ! Demain, marché sur la place, comme avant ! Il me faut des radis, et toi, et ton renard pour faire peur aux corbeaux. »", 200,
                    new[]
                    {
                        Bring("Apporte des radis à Goemon pour le marché", "goemon", C((ItemId.Radis, 6)),
                            "Goemon|« Des radis ! Avec ma farine, je fais des galettes aux radis. C'est la spécialité de Kazeno. Enfin, ça l'est depuis cinq minutes. »",
                            "Goemon|« Tiens, prends un sac de farine. Le vent te le portera. Non, je plaisante, il est lourd. »"),
                        Talk("Va voir Yasuke au marché", "yasuke",
                            "Yasuke|« De la laine. De la vraie. Mes moutons ont grossi de bonheur. »",
                            "Yasuke|« Ton ami sans visage… Sora. Il a dormi dans la bergerie, cette nuit. Il disait que c'était pour veiller sur les moutons. »",
                            "Yasuke|« Moi, je crois qu'il avait juste besoin d'un endroit où on ne le regarde pas. Je l'ai laissé. Ils l'aiment bien. »"),
                        Talk("Va voir Sui", "sui",
                            "Sui|« Regarde ! Regarde ! Il monte tout seul ! Je ne cours même pas ! »",
                            "|Dans le ciel de Kazeno, il y a maintenant douze cerfs-volants. Haru les fait danser en sifflant.",
                            "Sui|« Grande sœur m'a appris le nœud qui ne casse jamais. Je te l'apprends aussi ? C'est un secret. Tout le monde le connaît. »"),
                    }, "Kazeno sent la galette aux radis et la laine propre. Kurama a mangé trois galettes. Il a le hoquet.", null, new Cost(ItemId.Onigiri, 4)),

                Q("Kagerō pleure", "Kurama", "« Cette nuit, j'ai entendu quelqu'un pleurer près du vieux moulin. Ce n'était pas le vent. Le vent, il chante, maintenant. Viens avec moi. Je n'ai pas peur. J'aimerais juste que tu sois là. »", 220,
                    new[]
                    {
                        new SagaStep { kind = SagaKind.Chercher, text = "Va au vieux moulin, la nuit", place = Place.Village, night = true, hint = "Ramasser le ruban", icon = () => MapArt.Icon("rumeur"),
                            spots = new[] { V(-21f, -184f) },
                            found = new[] { "Dans l'herbe mouillée, un vieux ruban bleu. Une petite libellule y est brodée. Il est encore un peu chaud." },
                            cineAfter = Film(
                                Sh("larme", "|Elle était là, sous la pluie, sans ses lanternes. Juste une petite fille avec une ombrelle trop grande.", CineLook.Film, CineFx.Pluie, zoomFrom: 1.25f, zoomTo: 1.05f),
                                Sh("larme", "Kagerō|« C'est à moi. Rends-le. … Non. Garde-le. Il ne me tient plus chaud. »", CineLook.Film, CineFx.Pluie, zoomFrom: 1.05f, zoomTo: 1.15f),
                                Sh("larme", "Kagerō|« Maman chantait avec le vent. Comme ta gardienne. Je ne me souviens plus de sa voix. Juste du vent. »", CineLook.Film, CineFx.Pluie, zoomFrom: 1.15f, zoomTo: 1.3f)) },
                        new SagaStep { kind = SagaKind.Parler, text = "Montre le ruban à Rokuro", who = "Rokuro", temp = true, place = Place.Village, at = V(-5f, -173f),
                            lines = new[]
                            {
                                "Rokuro|« Ce ruban… J'ai déjà vu ce ruban. Sur une petite tête qui courait après les libellules. »",
                                "Rokuro|« Où ? Je ne sais plus. Il y a un trou dans ma tournée. Un village entier. Celui que je n'arrive pas à retrouver. »",
                                "Kurama|« Elle a une maman. Elle avait une maman. Elle chantait avec le vent. »",
                                "Kurama|« Alors elle n'est pas un monstre. C'est quelqu'un. C'est quelqu'un qui a froid. »",
                                "Sora|« … Garde le ruban, petit feu. Un jour, tu sauras à qui le rendre. »",
                            } },
                    }, "Kurama dort avec le ruban bleu sous la patte. Il ne dit rien. Il a les oreilles tristes."),

                Q("Vers les bambous", "Haru", "« Seijun. Mon vieux maître. Si Kagerō a pris mon nom, elle a pu prendre le sien. Takemura est loin, à l'ouest, au fond des bambous. Je ne peux pas quitter le vent maintenant qu'il est revenu… mais je viendrai si tu m'appelles. »", 250,
                    new[]
                    {
                        Talk("Dis au revoir à Haru", "haruka",
                            "Haru|« Tiens. Une plume de cerf-volant. Le jour où tu auras besoin de vent, siffle dedans. Je viendrai. Le vent aussi. »",
                            "Haru|« Et dis à Seijun… Non. Ne lui dis rien. S'il a oublié, je veux voir sa tête quand il se souviendra de moi. »"),
                        Talk("Dis au revoir à Yasuke", "yasuke",
                            "Yasuke|« Tu pars ? Prends Sora avec toi. Mais ramène-le au printemps. Les moutons ne se tondent pas tout seuls. »",
                            "Sora|« Au printemps. Promis. »",
                            "Yasuke|« Je ne te pardonne pas. … Bon. Un peu. Le quart d'un mouton. »"),
                        new SagaStep { kind = SagaKind.Parler, text = "Retrouve Tomo près des moulins", who = "Tomo", temp = true, place = Place.Village, at = V(-14f, -168f),
                            lines = new[]
                            {
                                "Tomo|« Ma main gauche ne scintille plus. Depuis que les moulins tournent. »",
                                "Tomo|« Ça veut dire que dans le futur, quelqu'un se souvient de Kazeno. Peut-être qu'il y a une rue Haru, à Néo-Kaze. Ou un moulin dans un musée. »",
                                "Tomo|« Tout le monde ! Devant les moulins ! Haru, au milieu ! Sora, ne te cache pas derrière le mouton ! »",
                            },
                            cineAfter = Film(Photo("moulins", "« Kazeno, le jour où le vent est revenu. » — Tomo", "Haru", "Sui", "Fuku", "Yasuke", "Sora", "Kurama")) },
                    }, "Kazeno respire. Une grande lanterne de plus brille dans la nuit. Plus que six… et loin à l'ouest, dans les bambous, des mots qui s'envolent.", null, new Cost(ItemId.Cristal, 3)),
            };
        }

        // ------------------------------------------------------------------ Acte X — Takemura, les bambous qui écrivent

        static QuestDef[] Takemura()
        {
            return new[]
            {
                Q("La forêt qui chuchote", "Rokuro", "« Takemura ! Le village des calligraphes, au fond des grands bambous de l'ouest. Les bambous y chuchotent, et les gens y écrivent tout ce qu'ils entendent. Enfin, avant. »", 220,
                    new[]
                    {
                        Reach("Va jusqu'à Takemura, au fond des bambous de l'ouest", -231f, 32f, 10f),
                        new SagaStep { kind = SagaKind.Parler, text = "Parle à Kaya, la calligraphe", who = "kaya",
                            cine = Film(
                                Sh("bambous", "|Takemura. Des bambous si hauts qu'on ne voyait plus le ciel. Partout, sur les murs et les portes, des mots peints à l'encre.", CineLook.Film, CineFx.Rien, panX: 0.03f),
                                Sh("bambous", "|Mais en s'approchant, on voyait que les mots… bougeaient. Ils tremblaient, glissaient, et parfois tombaient, comme des feuilles.", zoomFrom: 1.1f, zoomTo: 1.3f)),
                            lines = new[]
                            {
                                "Kaya|« Bonjour ! Bienvenue à Takemura ! Lisez notre panneau, il dit… il dit… »",
                                "|Elle regarde le panneau. Les lettres s'emmêlent comme des spaghettis.",
                                "Kaya|« Il dit quelque chose de très accueillant, j'en suis sûre. C'est moi qui l'ai peint. Je ne sais plus le lire. »",
                                "Kaya|« Personne ne sait plus lire, ici. On écrit quand même. Tous les jours. Nos mains n'ont pas oublié. Nos yeux, si. »",
                            } },
                    }, "À Takemura, on écrit sans savoir lire. Les mots ont l'air de vouloir partir.", "Acte X — Takemura, les bambous qui écrivent"),

                Q("Les panneaux illisibles", "Kaya", "« Il y a trois grands panneaux dans le village. Si tu arrives à en lire un seul, je te fais une calligraphie de ton nom. En grand. Avec des fioritures. »", 180,
                    new[]
                    {
                        new SagaStep { kind = SagaKind.Chercher, text = "Essaie de lire les trois panneaux de Takemura", place = Place.Village, hint = "Lire le panneau", icon = () => MapArt.Icon("nom"),
                            spots = new[] { V(-228f, 44f), V(-238f, 24f), V(-218f, 40f) },
                            found = new[]
                            {
                                "Le panneau dit : « Bienv… Bnvue… Bvnieu… » Les lettres changent de place quand on les regarde.",
                                "Celui-ci dit : « École de cal… » et la suite a coulé jusqu'en bas du bois, comme une larme noire.",
                                "Le dernier est presque lisible : « Le maître est… ». Le reste s'est envolé. Il n'y a plus que la trace des mots, en pâle.",
                            } },
                        Talk("Parle à Tsuru, le petit apprenti", "tsuru",
                            "Tsuru|« Moi j'apprends à écrire ! Regarde ma page ! »",
                            "|Sur la page, une lettre. Elle frissonne, puis saute de la page et s'enfuit dans l'herbe.",
                            "Tsuru|« … Elles font toutes ça. Depuis que le maître ne parle plus. Les lettres n'ont plus personne pour leur dire de rester. »",
                            "Kurama|« Le maître ? Quel maître ? »",
                            "Tsuru|« Le vieux maître ! Celui qui… Celui qui… Il est dans la grande maison. Il peint le même trait depuis toujours. »"),
                    }, "Les mots de Takemura ont peur de quelque chose. Ou alors, ils cherchent quelqu'un."),

                Q("L'encre qui s'enfuit", "Tsuru", "« La nuit, c'est pire. Les mots sortent des rouleaux et s'envolent dans les bambous, comme des oiseaux. Si on n'en rattrape pas, demain il n'y aura plus un seul mot à Takemura. »", 200,
                    new[]
                    {
                        new SagaStep { kind = SagaKind.Chercher, text = "Rattrape les mots qui s'envolent, la nuit", place = Place.Village, night = true, hint = "Attraper le mot", icon = () => MapArt.Icon("rumeur"),
                            spots = new[] { V(-226f, 30f), V(-240f, 46f), V(-248f, 38f), V(-220f, 28f) },
                            found = new[]
                            {
                                "Un mot d'encre se débat dans ta main, comme un petit oiseau. Il dit « maison ». Il se calme.",
                                "Celui-ci dit « soupe ». Il est tout chaud. Kurama veut le manger. Non, Kurama.",
                                "Un tout petit mot : « toi ». Il se cache dans ta manche et ne veut plus en sortir.",
                                "Le dernier est grand et lourd. Il dit « souvenir ». Il pleure de l'encre.",
                            },
                            cine = Film(Sh("encre", "|Cette nuit-là, des rouleaux de Takemura s'envolèrent des milliers de mots. Ils filaient dans les bambous, noirs sous la lune.", CineLook.Film, CineFx.Rien, zoomFrom: 1.2f, zoomTo: 1.02f, panY: 0.04f)) },
                        Talk("Rapporte les mots à Bunzō, le papetier", "bunzo",
                            "Bunzō|« Tu les as attrapés ! Pose-les là, sur mon papier neuf. Doucement. Un mot, ça se froisse. »",
                            "Bunzō|« Mon papier est bon. Le meilleur des bambous. Mais un mot ne reste que si quelqu'un le lit. Et ici, plus personne ne lit. »",
                            "Bunzō|« Il faudrait que le maître parle. Lui, quand il lisait un mot à voix haute, le mot restait pour cent ans. »"),
                    }, "Quatre mots dorment sur le papier de Bunzō. « Maison », « soupe », « toi », « souvenir ». C'est un début de lettre."),

                Q("Le vieux maître", "Bunzō", "« Le maître Seijun est dans la grande maison. Va le voir. Ne t'attends pas à ce qu'il te réponde. Il peint, c'est tout. Le même trait. Depuis mille ans, apparemment. »", 200,
                    new[]
                    {
                        Talk("Va voir Seijun dans l'école", "seijun",
                            "|Un vieil homme à longue barbe est assis devant une grande feuille. Il trempe son pinceau, trace un trait. Toujours le même.",
                            "Toi|« Maître Seijun ? »",
                            "|Il ne répond pas. Il trace le trait. Il le regarde. Il secoue la tête, et recommence sur une feuille neuve.",
                            "Kurama|« Il essaie d'écrire un mot. Un seul. Mais il ne se souvient que du premier trait. »",
                            "Sora|« Un mot qui commence comme ça… C'est un nom. Il essaie d'écrire son propre nom. »"),
                        new SagaStep { kind = SagaKind.Chercher, text = "Regarde les feuilles entassées autour de Seijun", place = Place.Village, hint = "Regarder les feuilles", icon = () => MapArt.Icon("nom"),
                            spots = new[] { V(-242.6f, 34.6f) },
                            found = new[] { "Des milliers de feuilles. Le même trait, encore et encore. Sur la plus vieille, tout en bas, il y a un mot entier, d'une main d'enfant : « HARU »." },
                            cineAfter = Film(
                                Sh("calligraphe", "|Il y a mille ans, dans cette même pièce, un vieux maître peignit un seul grand mot. Et le mot se mit à briller.", CineLook.Passe, CineFx.Rien, zoomFrom: 1.15f, zoomTo: 1f),
                                Sh("calligraphe", "|Il disait que chaque mot est une maison, et qu'un nom est la maison de quelqu'un. Il apprenait aux enfants à construire des maisons pour ceux qu'ils aimaient.", CineLook.Passe, zoomFrom: 1f, zoomTo: 1.2f, panX: -0.03f),
                                Sh("bambous", "Kurama|« Le gardien des mots. Seijun était le gardien des mots. Et Kagerō lui a pris le sien. »", zoomFrom: 1.2f, zoomTo: 1.2f)) },
                    }, "Seijun a gardé une feuille écrite par une petite Haru de sept ans. Sous la pile. Bien au chaud."),

                Q("Une réponse de Kazeno", "Rokuro", "« J'ai une lettre ! Une NOUVELLE lettre ! La première depuis mille ans ! Haru l'a écrite hier soir, pour Seijun. Le vent me l'a apportée jusqu'ici. Il est rapide, le vent. Plus que moi. Ça me vexe un peu. »", 220,
                    new[]
                    {
                        Meet("Retrouve Rokuro à Takemura", "Rokuro", Place.Village, -230f, 31f,
                            "Rokuro|« Voilà. « Pour mon vieux maître, Seijun, de la part de son élève qui sifflait pendant la leçon. » »",
                            "Rokuro|« Mais il ne sait plus lire. Personne ici ne sait plus lire. Une lettre qu'on ne lit pas, c'est un oiseau sans ciel. »",
                            "Rokuro|« Il faut que quelqu'un la lui lise. Et toi, tu sais lire. Mais il faut que ce soit avec ses mots à lui. »"),
                        Bring("Apporte à Kaya de quoi préparer l'encre de Seijun", "kaya", C((ItemId.Charbon, 3), (ItemId.Papier, 3)),
                            "Kaya|« De l'encre du charbon, comme le maître la faisait. Et du papier de Bunzō. »",
                            "Kaya|« Je vais recopier la lettre de Haru avec l'encre du maître. Peut-être que ses yeux reconnaîtront son encre, même s'ils ne reconnaissent plus les mots. »",
                            "|Kaya recopie. Sa main tremble, puis se calme. Elle ne sait pas lire ce qu'elle écrit. Mais c'est très beau."),
                        Talk("Lis la lettre à Seijun", "seijun",
                            "|« Maître. Vous m'avez dit qu'un nom est une maison. Moi, j'ai perdu la mienne pendant mille ans. Quelqu'un me l'a reconstruite. »",
                            "|« Alors si un jour vous perdez la vôtre, je viendrai la reconstruire. Brique par brique. Trait par trait. Haru. »",
                            "|Seijun s'arrête. Le pinceau reste en l'air. Une goutte d'encre tombe sur la feuille.",
                            "Seijun|« … Ha… ru. »",
                            "|C'est le premier mot qu'il dit depuis mille ans. Dans tout le village, les lettres arrêtent de trembler. Une seconde. Puis elles recommencent."),
                    }, "Seijun a dit un mot : « Haru ». Puis il a repris son pinceau. Mais il a souri, en traçant le trait."),

                Q("Le singe aux pinceaux", "Tsuru", "« Les pinceaux de l'école ont disparu ! Tous ! Cette nuit, j'ai vu une ombre rouge qui sautait de bambou en bambou, avec plein de pinceaux dans la bouche. Elle riait. Pas un rire gentil. »", 200,
                    new[]
                    {
                        new SagaStep { kind = SagaKind.Chercher, text = "Retrouve les trois grands pinceaux dans les bambous", place = Place.Village, hint = "Ramasser le pinceau", icon = () => MapArt.Icon("repere"),
                            spots = new[] { V(-216f, 46f), V(-242f, 24f), V(-232f, 52f) },
                            found = new[]
                            {
                                "Un grand pinceau coincé tout en haut d'un bambou. Il y a des traces de dents dessus. Grosses dents.",
                                "Un pinceau planté dans la terre, comme un drapeau. Autour, des empreintes de mains. Rouges. Elles brillent un peu.",
                                "Le pinceau du maître, le plus vieux. Il est intact. Quelqu'un l'a posé soigneusement sur une pierre plate, comme pour le rendre.",
                            } },
                        Talk("Rapporte les pinceaux à Tsuru", "tsuru",
                            "Tsuru|« Le pinceau du maître ! Tu l'as trouvé ! … Pourquoi il est tout propre ? »",
                            "Sora|« Celui qui l'a pris l'a lavé. Ce n'était pas le singe. C'était quelqu'un qui voulait… apprendre à écrire. »",
                            "Kurama|« Kagerō. Elle voulait écrire quelque chose. Elle a pris le pinceau du maître pour ça. »",
                            "Tsuru|« Écrire quoi ? »",
                            "Kurama|« … Son nom, peut-être. Si elle s'en souvenait. »"),
                    }, "Les pinceaux sont rentrés. Celui du maître sent un peu le brouillard. Et la libellule."),

                Q("La grande lanterne de Takemura", "Bunzō", "« La grande lanterne est au sud du village. Son abat-jour est déchiré, et le nom dessus a coulé sous la pluie. Je peux faire un papier neuf, le meilleur de ma vie. Mais il me faut de quoi le faire. »", 220,
                    new[]
                    {
                        new SagaStep { kind = SagaKind.Chercher, text = "Examine la grande lanterne de Takemura", place = Place.Village, hint = "Examiner la lanterne", icon = () => MapArt.Icon("repere"),
                            spots = new[] { V(-230.4f, 22.8f) },
                            found = new[] { "L'abat-jour pend en lambeaux. Le nom a coulé en longues traînées noires. Au pied de la lanterne, une petite empreinte de pied d'enfant, dans l'encre séchée." } },
                        Bring("Apporte à Bunzō de quoi faire l'abat-jour", "bunzo", C((ItemId.Papier, 6), (ItemId.Bois, 10), (ItemId.Cristal, 2)),
                            "Bunzō|« Six feuilles, collées en croix. Du bambou pour le cadre. Et le cristal, au fond, pour que la flamme ne tremble pas. »",
                            "Bunzō|« Voilà. Le plus beau papier de Takemura. Il manque juste le nom. Et pour écrire un nom, il faut quelqu'un qui le connaisse. »",
                            "Kaya|« Le maître le connaît. Quelque part, tout au fond. »"),
                        Talk("Parle à Kaya", "kaya",
                            "Kaya|« Les lanternes noires sont revenues, hier soir. Autour de la grande lanterne. Et avec elles, une bête rouge, énorme, qui riait. »",
                            "Kaya|« Elle a peint quelque chose sur le mur du temple, avec ses doigts. Je ne sais pas le lire. Mais ça avait l'air de dire : « Viens. » »"),
                    }, "Un abat-jour neuf attend son nom. Et la bête rouge attend, elle aussi."),

                Q("Les lanternes noires de Takemura", "Kaya", "« Cette nuit, on va tous rester à l'intérieur. Toi, va à la grande lanterne. Et si la bête rouge rit, ris plus fort qu'elle. Le maître disait que ça marche sur les singes. »", 320,
                    new[]
                    {
                        new SagaStep { kind = SagaKind.Combat, text = "Va à la grande lanterne de Takemura, la nuit", place = Place.Village, night = true, at = V(-231f, 28f), hint = "Approcher des lanternes noires",
                            allies = new[] { "Sora", "Haru" }, waves = new[] { "Hitodama Hitodama Kogumo Kogumo", "Hitodama Hitodama Hitodama", "!OmbreShojo" }, power = 1.45f,
                            cine = Film(
                                Sh("encre", "|Sous la lune, les lanternes noires tournaient autour de la grande lanterne. Et sur le toit du temple, une silhouette rouge se grattait la tête.", zoomFrom: 1.2f, zoomTo: 1.05f),
                                Sh("masque", "Kagerō|« Je voulais écrire mon nom. Avec le pinceau du vieux. Mais je ne sais pas comment il commence. »", zoomFrom: 1f, zoomTo: 1.15f),
                                Sh("masque", "Kagerō|« Alors j'ai pris le sien. Lui, il le connaissait par cœur. Maintenant il est à moi. Mon singe va le garder. »", zoomFrom: 1.15f, zoomTo: 1.3f, shake: true)),
                            lines = new[]
                            {
                                "Haru|« Tu m'as appelée ! Le vent et moi, on arrive ! Où est mon vieux maître ? Qui a pris son nom ? C'est TOI, le singe ? »",
                                "Sora|« Shōjō, le singe rouge. Ou plutôt son ombre. Il ne rit pas parce qu'il est content. Il rit parce qu'il a oublié comment pleurer. »",
                                "Kurama|« Rions plus fort que lui ! HA ! HA ! … Ça ne marche pas du tout. »",
                            },
                            after = new[]
                            {
                                "|L'ombre du singe éclate en mille gouttes d'encre. Une lanterne noire se fend. Une lumière s'en échappe et file vers l'école.",
                                "Kagerō|« Encore ? Tu me prends toujours tout. Tu es comme le serpent. »",
                                "Kurama|« Non ! Le serpent prenait. Nous, on rend ! »",
                                "Kagerō|« … Rendre à qui ? À moi, personne ne rend rien. Je n'ai personne. »",
                                "|Elle disparaît. Sur le mur du temple, la trace de ses doigts dit, en lettres maladroites : « J'AI FROI ».",
                            } },
                    }, "Une lumière est entrée dans l'école. Toute la nuit, on a entendu un pinceau courir sur le papier.", null, new Cost(ItemId.Cristal, 2)),

                Q("Le premier mot", "Seijun", "« … Viens. Viens ce soir. J'ai quelque chose à écrire. Il me faut un témoin. Et un renard, pour tenir le papier. »", 320,
                    new[]
                    {
                        Talk("Va voir Tsuru", "tsuru",
                            "Tsuru|« Le maître parle ! Il a parlé ce matin ! Il m'a dit : « Tsuru, ton trait est trop timide. » Il se souvient de mon nom ! »",
                            "Tsuru|« Il veut que tout le village vienne ce soir. Il va écrire sur la grande lanterne. Moi je tiens l'encrier. C'est le rôle le plus important. Après le pinceau. »"),
                        new SagaStep { kind = SagaKind.Parler, text = "Rejoins Seijun, la nuit", who = "seijun", night = true,
                            lines = new[]
                            {
                                "Seijun|« Mille ans à écrire le premier trait. Tu sais pourquoi ? Parce que c'était le seul qui me restait. »",
                                "Seijun|« Et puis une lettre est arrivée, de Haru. Et puis une lumière est entrée par ma fenêtre. Et j'ai retrouvé le deuxième trait. Puis le troisième. »",
                                "Seijun|« Un nom, c'est une maison. Le mien était en ruines. Vous l'avez reconstruit. Alors maintenant, je l'écris. Regardez bien, les enfants. »",
                            },
                            cineAfter = Film(
                                Sh("calligraphe", "|Le vieux maître trempa son pinceau. Et d'un seul geste, sans trembler, il écrivit son nom sur la grande lanterne.", CineLook.Passe, CineFx.Rien, zoomFrom: 1.2f, zoomTo: 1f),
                                Sh("envol", "|La lanterne s'alluma. Et partout dans Takemura, les mots arrêtèrent de trembler. Ils rentrèrent dans les rouleaux, un par un, comme des oiseaux au nid.", CineLook.Film, CineFx.Lucioles, zoomFrom: 1.1f, zoomTo: 1.25f, flash: true),
                                Sh("bambous", "Seijun|« Seijun. Gardien des mots de Takemura. Haru, tu sifflais pendant la leçon. Je m'en souviens, maintenant. Tu siffles toujours aussi faux. »", zoomFrom: 1.1f, zoomTo: 1.1f)) },
                    }, "À Takemura, tout le monde sait lire à nouveau. Kaya a lu son panneau : il disait « Bienvenue, et essuyez-vous les pieds »."),

                Q("Ce que Kagerō a écrit", "Kurama", "« Sur le mur du temple, elle a écrit « J'ai froi ». Il manque une lettre. Je n'arrête pas d'y penser. Viens voir le mur avec moi. Peut-être qu'elle a écrit autre chose. »", 240,
                    new[]
                    {
                        new SagaStep { kind = SagaKind.Chercher, text = "Regarde le mur du temple des mots", place = Place.Village, hint = "Lire le mur", icon = () => MapArt.Icon("nom"),
                            spots = new[] { V(-222f, 33f) },
                            found = new[] { "Sous « J'AI FROI », tout petit, d'une main d'enfant : « Je m'apel… » Puis un trou. Puis : « J'ai 6 ans. J'aime les libelul. » La suite a été effacée avec la manche." } },
                        Talk("Montre le mur à Seijun", "seijun",
                            "Seijun|« C'est l'écriture d'un enfant qui n'a jamais fini d'apprendre. On l'a arrêté au milieu. »",
                            "Seijun|« Six ans. Elle aime les libellules. Et elle ne se souvient plus de son nom. »",
                            "Seijun|« Petit renard. Ce n'est pas un monstre que vous poursuivez. C'est une élève. Et une élève, on ne la bat pas. On lui apprend. »",
                            "Kurama|« Lui apprendre quoi ? »",
                            "Seijun|« Son nom. Mais pour ça, il faut le connaître. Cherchez-le. Quelqu'un, quelque part, s'en souvient. »"),
                    }, "Kurama a recopié les mots du mur sur un bout de papier. Il le garde avec le ruban bleu.", null, new Cost(ItemId.Encens, 2)),

                Q("Vers les cerisiers", "Seijun", "« Ton facteur m'a parlé d'une lettre pour Sakurazaka, la ville qui danse, au nord-est. Sakuya. Je l'ai connue. Elle dansait si bien que les cerisiers fleurissaient pour la regarder. Si elle a perdu son nom, la ville a perdu sa fête. »", 260,
                    new[]
                    {
                        Talk("Dis au revoir à Seijun", "seijun",
                            "Seijun|« Prends ce pinceau. Le mien. Celui qu'elle a lavé. Le jour où tu sauras son nom, écris-le avec. »",
                            "Seijun|« Et appelle-moi, si tu as besoin de mots. Les mots, ça se bat très bien. Ça a des angles. »"),
                        Talk("Dis au revoir à Kaya", "kaya",
                            "Kaya|« Ta calligraphie ! Je te l'avais promise. Ton nom, en grand, avec des fioritures. Tiens. »",
                            "|C'est magnifique. Il y a même un petit renard dans la dernière lettre.",
                            "Kaya|« Et un conseil : à Sakurazaka, ne goûte pas tous les mochi. Il y en a un par maison. Il y a beaucoup de maisons. »"),
                        new SagaStep { kind = SagaKind.Parler, text = "Retrouve Tomo devant l'école", who = "Tomo", temp = true, place = Place.Village, at = V(-236f, 33f),
                            lines = new[]
                            {
                                "Tomo|« J'ai lu un livre de l'école, ce matin. Un vrai livre ! Il y avait une page sur une gardienne qui allait naître, plus tard. Une certaine A… »",
                                "Tomo|« Ce n'était qu'une lettre. Mais avant, il n'y avait rien du tout. »",
                                "Tomo|« Allez ! Photo ! Maître Seijun, faites votre tête de maître ! Tsuru, arrête de faire des grimaces ! … Non, continue, c'est bien. »",
                            },
                            cineAfter = Film(Photo("bambous", "« Takemura, le jour où les mots sont rentrés à la maison. » — Tomo", "Seijun", "Kaya", "Tsuru", "Bunzō", "Haru", "Kurama")) },
                    }, "Deux grandes lanternes brillent. Au nord-est, sous les cerisiers, une ville attend sa fête depuis mille ans.", null, new Cost(ItemId.Cristal, 3)),
            };
        }

        // ------------------------------------------------------------------ Acte XI — Sakurazaka, la ville qui danse

        static QuestDef[] Sakurazaka()
        {
            return new[]
            {
                Q("La veille éternelle", "Rokuro", "« Sakurazaka ! La ville aux cerisiers, au nord-est ! Il y a toujours une fête là-bas. Toujours. J'ai la lettre de Dame Sakuya, depuis mille ans. Allons-y avant qu'elle ne fane. »", 240,
                    new[]
                    {
                        Reach("Va jusqu'à Sakurazaka, sous les cerisiers du nord-est", 142f, 138f, 10f),
                        new SagaStep { kind = SagaKind.Parler, text = "Parle à Mochi, le pâtissier", who = "mochi",
                            cine = Film(
                                Sh("sakurazaka", "|Sakurazaka. Des guirlandes de lanternes d'une maison à l'autre, des cerisiers en fleurs, et un grand théâtre au milieu.", CineLook.Film, CineFx.Petales, panX: 0.03f),
                                Sh("sakurazaka", "|Tout était prêt pour la fête. Depuis mille ans, tout était prêt. Et la fête n'arrivait jamais.", CineLook.Film, CineFx.Petales, zoomFrom: 1.1f, zoomTo: 1.3f)),
                            lines = new[]
                            {
                                "Mochi|« Bienvenue, bienvenue ! Vous arrivez juste à temps ! La fête, c'est DEMAIN ! »",
                                "Toi|« Demain ? »",
                                "Mochi|« Demain ! J'ai fait des mochi pour toute la ville. Je les ai faits hier. Et avant-hier. Et… attendez. »",
                                "Mochi|« Combien de fois j'ai dit « demain » ? Parce que j'ai l'impression de l'avoir dit… beaucoup. »",
                            } },
                    }, "À Sakurazaka, c'est toujours la veille de la fête. Le lendemain ne vient jamais.", "Acte XI — Sakurazaka, la ville qui danse"),

                Q("Mille fois demain", "Mochi", "« Si la fête n'arrive pas, c'est peut-être qu'il manque quelque chose ! Des mochi ? Non, j'en ai plein. Des dango ? Ah. Oui. Il n'y a pas de dango. Ça doit être ça. »", 200,
                    new[]
                    {
                        Bring("Apporte des dango à Mochi", "mochi", C((ItemId.Dango, 4)),
                            "Mochi|« Des dango ! Parfait ! Maintenant, tout est prêt ! La fête peut commencer… demain. »",
                            "Mochi|« … Ce n'était pas les dango. Zut. Ils sont bons, cela dit. »"),
                        Talk("Parle à Koume, la petite spectatrice", "koume",
                            "Koume|« J'ai un billet pour le spectacle de demain ! Premier rang ! Regarde ! »",
                            "|Le billet est jauni, usé, presque transparent. Il a été plié et déplié des milliers de fois.",
                            "Koume|« Le spectacle de Dame Sakuya. Elle danse avec deux éventails, et les cerisiers fleurissent pour la regarder. Tout le monde le dit. »",
                            "Koume|« Je ne l'ai jamais vu. Personne ne l'a jamais vu. Ça fait longtemps que tout le monde le dit. »"),
                    }, "Koume serre son billet jauni. La fête attend la danse. La danse attend… quelqu'un."),

                Q("Le théâtre sans danseuse", "Koume", "« Va voir maître Ennosuke, au théâtre ! C'est lui qui organise le spectacle. Il sait tout. Enfin, il savait tout. Maintenant, il crie beaucoup. »", 200,
                    new[]
                    {
                        new SagaStep { kind = SagaKind.Parler, text = "Parle à Ennosuke, le maître du théâtre", who = "ennosuke",
                            cine = Film(Sh("scene", "|Le théâtre des pétales. Le rideau, les lanternes, les sièges, tout était prêt. Au milieu de la scène, il n'y avait personne.", CineLook.Film, CineFx.Petales, zoomFrom: 1.25f, zoomTo: 1.05f)),
                            lines = new[]
                            {
                                "Ennosuke|« Répétition générale ! Musique ! Lumières ! Danseuse ! … Danseuse ? DANSEUSE ! »",
                                "Ennosuke|« Elle vient tous les jours. Elle monte sur scène. Elle regarde le public. Et elle redescend. Sans danser. Sans un mot. »",
                                "Ennosuke|« Elle dit qu'elle ne sait pas danser. ELLE ! Sakuya ! La meilleure danseuse des Mille Lanternes ! Elle dit qu'elle est couturière ! »",
                                "Kurama|« Encore un nom volé. Encore une lanterne éteinte. »",
                            } },
                        Talk("Parle encore à Mochi", "mochi",
                            "Mochi|« Sakuya ? Elle est très gentille. Elle me raccommode mes tabliers. Elle coud très bien. »",
                            "Mochi|« Mais parfois, en cousant, ses pieds bougent tout seuls sous la table. Tap, tap, tap. Comme si quelqu'un, en bas, jouait de la musique. »"),
                    }, "La danseuse de Sakurazaka coud des tabliers. Ses pieds, eux, dansent encore sous la table."),

                Q("Sakuya", "Ennosuke", "« Va lui parler, toi. Moi, elle me fuit : j'ai trop crié. Elle habite la maison rouge, à l'est. Et si tu peux, regarde ses pieds. »", 200,
                    new[]
                    {
                        Talk("Parle à Sakuya", "sakuya",
                            "Sakuya|« Bonjour ! Vous avez un ourlet à faire ? Une manche à reprendre ? Je couds très bien. Je crois que je n'ai jamais fait que ça. »",
                            "Toi|« On dit que vous dansiez. »",
                            "Sakuya|« Moi ? Oh, non. Je n'ai pas le sens du rythme. Regardez. »",
                            "|Elle essaie un pas. Ses pieds partent dans un tourbillon parfait, puis s'arrêtent net. Elle a l'air effrayée.",
                            "Sakuya|« … Qu'est-ce que c'était ? Ce n'était pas moi. Mes pieds font ça, parfois. Quand je ne fais pas attention. »"),
                        Talk("Parle à Koume", "koume",
                            "Koume|« Tu as vu ses pieds ?! Je le savais ! Je le savais ! »",
                            "Koume|« Ma grand-mère disait : « Une danse, ça ne s'oublie pas. Ça s'endort. Il faut juste trouver la bonne musique pour la réveiller. » »"),
                    }, "Les pieds de Sakuya se souviennent. Sa tête, non. Il manque la bonne musique. Ou la bonne lettre."),

                Q("La lettre au pétale", "Rokuro", "« Enfin ! ENFIN ! Mille ans que je la porte ! « Pour Dame Sakuya, Sakurazaka. » Le papier est rose, avec un pétale dedans. Accompagne-moi. Je veux voir son visage. »", 240,
                    new[]
                    {
                        Meet("Retrouve Rokuro devant la maison de Sakuya", "Rokuro", Place.Village, 154f, 142f,
                            "Rokuro|« Je suis tout ému. C'est ma première vraie livraison depuis mille ans. Enfin, la deuxième, après Haru. Mais celle-là, je la porte depuis le début. »",
                            "Rokuro|« Elle est de Tessai. Le forgeron de Takane, le monastère des nuages, au loin. Il fabriquait ses éventails. »"),
                        Talk("Donne la lettre à Sakuya", "sakuya",
                            "|Sakuya ouvre la lettre. Un pétale séché tombe dans sa main. Il est vieux de mille ans, et toujours rose.",
                            "|« Dame Sakuya. Vos deux éventails sont prêts. Acier fin, papier de soie, et un cerisier peint sur chacun. Je les apporte le jour de la fête. Gardez-moi une place au premier rang. Tessai. »",
                            "Sakuya|« Tessai… Un grand homme, avec de la suie sur le nez. Il riait comme une enclume. »",
                            "Sakuya|« Les éventails. Il les a apportés. Je les ai eus dans les mains. Le jour de la fête. Le jour où le brouillard est venu… »",
                            "Sakuya|« Où sont-ils ? Je les ai perdus. Je les ai lâchés quand… quand quelqu'un m'a demandé mon nom. »"),
                    }, "Rokuro a livré sa lettre. Il a pleuré un peu. Sakuya aussi. Puis elle a cherché ses éventails partout dans sa maison.", null, new Cost(ItemId.Onigiri, 3)),

                Q("Les éventails perdus", "Sakuya", "« Deux éventails, avec un cerisier peint dessus. Et peut-être… Non, rien. Je ne sais plus. Je les ai lâchés en courant, le jour du brouillard. Ils sont quelque part dans la ville. »", 220,
                    new[]
                    {
                        new SagaStep { kind = SagaKind.Chercher, text = "Retrouve les éventails de Sakuya dans la ville", place = Place.Village, hint = "Ramasser l'éventail", icon = () => MapArt.Icon("repere"),
                            spots = new[] { V(134f, 150f), V(152f, 130f), V(130f, 138f) },
                            found = new[]
                            {
                                "Un éventail, coincé dans les branches d'un cerisier. Il s'ouvre tout seul quand tu le touches. Le cerisier peint dessus est en fleurs.",
                                "Le deuxième éventail, sous les marches de l'auberge. Un chat dort dessus. Le chat n'est pas d'accord.",
                                "Ce n'est pas un éventail. C'est une petite lanterne noire, éteinte, oubliée par terre. Dedans, une lueur pâle. Elle a l'air d'attendre quelque chose.",
                            } },
                        Talk("Rapporte les éventails à Sakuya", "sakuya",
                            "Sakuya|« Les voilà ! … Ils sont si légers. Mes mains savent exactement comment les tenir. »",
                            "|Elle ouvre les deux éventails. Pendant une seconde, elle se tient comme une danseuse. Puis elle les referme, vite.",
                            "Sakuya|« Non. Pas encore. Quand je les ouvre, j'entends une petite voix qui me demande mon nom. J'ai peur. »",
                            "Kurama|« Et la lanterne noire, on en fait quoi ? »",
                            "Sora|« On la garde. Elle n'est pas méchante. Elle est perdue. Comme celle qui l'a laissée. »"),
                    }, "Sakuya dort avec ses éventails. Kurama dort avec le ruban bleu, et maintenant avec une petite lanterne noire. Il commence à manquer de place."),

                Q("La grande lanterne de Sakurazaka", "Ennosuke", "« La grande lanterne de la ville, à l'est, derrière la maison de Koume. Elle est couverte de pétales collés, comme si quelqu'un avait voulu cacher le nom. Si on la répare, on pourra faire la fête. Le vrai lendemain ! »", 240,
                    new[]
                    {
                        new SagaStep { kind = SagaKind.Chercher, text = "Examine la grande lanterne de Sakurazaka", place = Place.Village, hint = "Examiner la lanterne", icon = () => MapArt.Icon("repere"),
                            spots = new[] { V(158.4f, 146.8f) },
                            found = new[] { "Des centaines de pétales collés, du haut en bas, comme des pansements. Sous les pétales, le nom a été effacé. Il fait froid autour, et ça sent la fumée de feu d'artifice." } },
                        Bring("Apporte à Ennosuke de quoi réparer la grande lanterne", "ennosuke", C((ItemId.Lingot, 2), (ItemId.Papier, 4), (ItemId.FeuArtifice, 2)),
                            "Ennosuke|« Du métal, du papier, et des feux d'artifice ! Le jour où elle se rallumera, je veux que tout le ciel le sache ! »",
                            "Ennosuke|« Voilà. Propre, droite, magnifique. Sans nom. Une scène sans danseuse. Ça me rend malade. »"),
                        Talk("Parle à Koume", "koume",
                            "Koume|« Hier soir, j'ai vu une énorme bête de feu sur les toits ! Un rat ! Avec une queue qui crachait des étincelles ! »",
                            "Koume|« Il volait les feux d'artifice de maître Ennosuke. Et une petite fille à l'ombrelle le regardait faire. Elle disait : « Une fête, je n'ai jamais été invitée. » »"),
                    }, "La grande lanterne est prête. La fête aussi. Il ne manque qu'un nom, et une danse."),

                Q("Les lanternes noires de Sakurazaka", "Koume", "« Ce soir, la bête de feu va revenir. Je le sens. Mon billet tremble dans ma poche. Va à la grande lanterne. Et prends tes amis. Tous tes amis. »", 340,
                    new[]
                    {
                        new SagaStep { kind = SagaKind.Combat, text = "Va à la grande lanterne de Sakurazaka, la nuit", place = Place.Village, night = true, at = V(152f, 150f), hint = "Approcher des lanternes noires",
                            allies = new[] { "Sora", "Haru", "Seijun" }, waves = new[] { "Hitodama Hitodama Kogumo Kogumo", "Hitodama Hitodama Hitodama Kogumo", "!OmbreHinezumi" }, power = 1.6f,
                            cine = Film(
                                Sh("sakurazaka", "|Cette nuit-là, les guirlandes de Sakurazaka s'éteignirent une par une. Les lanternes noires venaient pour la fête.", CineLook.Film, CineFx.Cendres, zoomFrom: 1.1f, zoomTo: 1.3f),
                                Sh("masque", "Kagerō|« Tout le monde ici attend une fête. Moi aussi, j'attendais une fête. Le jour où le serpent est venu. »", zoomFrom: 1f, zoomTo: 1.15f),
                                Sh("masque", "Kagerō|« Personne n'est venu me chercher. Alors je garde la danseuse. Comme ça, si la fête n'a jamais lieu, personne ne sera triste de ne pas y être. »", zoomFrom: 1.15f, zoomTo: 1.3f, shake: true)),
                            lines = new[]
                            {
                                "Seijun|« Le rat de feu. Hinezumi. Son ombre, plutôt. Il a l'air d'avoir très froid, pour un rat de feu. »",
                                "Haru|« Vent, on souffle ! Pas sur le feu, hein ! À côté ! »",
                                "Sora|« Pour la fête. Pour Koume, et son billet. »",
                            },
                            after = new[]
                            {
                                "|L'ombre du rat explose en une gerbe d'étincelles noires, puis dorées. Pendant une seconde, on dirait un feu d'artifice.",
                                "|Une lanterne noire se fend. La lumière qui en sort tourne au-dessus du théâtre, puis file vers la maison rouge.",
                                "Kagerō|« … C'était joli. Les étincelles. On aurait dit une fête. »",
                                "Kurama|« Viens, alors ! Viens à la fête ! Tout le monde est invité ! »",
                                "|Kagerō le regarde longtemps. Elle ouvre la bouche. Puis elle disparaît, sans rien dire.",
                            } },
                    }, "La lumière est entrée chez Sakuya. Toute la nuit, on a entendu des pas légers sur le plancher. Tap, tap, tap.", null, new Cost(ItemId.Cristal, 2)),

                Q("La danse de Sakuya", "Sakuya", "« Ce matin, j'ai ouvert les éventails. La petite voix ne m'a rien demandé. Elle a dit : « Danse. » Alors ce soir, je monte sur scène. Viens. Assieds-toi au premier rang. À côté de Koume. »", 340,
                    new[]
                    {
                        Talk("Va voir Ennosuke au théâtre", "ennosuke",
                            "Ennosuke|« Elle va danser ? Ce soir ? Pour de vrai ? »",
                            "Ennosuke|« Musique ! Lumières ! Pétales ! Tout le monde à sa place ! Ce n'est PAS une répétition ! »",
                            "|Ennosuke court partout. Il pleure un peu. Il dit que c'est la poussière."),
                        new SagaStep { kind = SagaKind.Parler, text = "Rejoins Sakuya au théâtre, la nuit", who = "sakuya", night = true,
                            lines = new[]
                            {
                                "Sakuya|« J'ai le trac. Mille ans que je n'ai pas eu le trac. C'est merveilleux. »",
                                "Sakuya|« Tu sais ce qui m'a rendu mon nom ? Ce n'est pas la lumière. C'est le pétale, dans la lettre de Tessai. Il l'avait cueilli devant ce théâtre, le jour de ma première danse. »",
                                "Sakuya|« Quelqu'un, très loin, se souvenait de moi. Depuis mille ans. Alors je n'avais plus le droit d'oublier. »",
                            },
                            cineAfter = Film(
                                Sh("danse", "|Il y a mille ans, une jeune fille dansait devant ce théâtre. Les cerisiers s'ouvraient un par un pour la regarder.", CineLook.Passe, CineFx.Petales, zoomFrom: 1.15f, zoomTo: 1f),
                                Sh("scene", "|Ce soir-là, le rideau s'ouvrit. Et Sakuya dansa. Toute la ville retint son souffle. Koume oublia même de respirer.", CineLook.Film, CineFx.Petales, zoomFrom: 1.2f, zoomTo: 1.05f),
                                Sh("sakurazaka", "|À la dernière note, la grande lanterne s'alluma toute seule. Puis toutes les guirlandes. Puis tout le ciel, avec les feux d'artifice d'Ennosuke.", CineLook.Film, CineFx.Braises, zoomFrom: 1f, zoomTo: 1.2f, flash: true),
                                Sh("scene", "Sakuya|« Je m'appelle Sakuya. Gardienne des fêtes de Sakurazaka. Et ce soir… ce soir, c'est enfin demain. »", CineLook.Film, CineFx.Petales, zoomFrom: 1.1f, zoomTo: 1.1f)) },
                    }, "Le lendemain est arrivé à Sakurazaka. Pour la première fois depuis mille ans, Mochi a dit « aujourd'hui »."),

                Q("Le lendemain, enfin", "Mochi", "« C'est AUJOURD'HUI ! La fête est AUJOURD'HUI ! Je n'ai jamais dit ça ! Ça fait bizarre dans la bouche ! Viens, viens, il faut tout goûter ! »", 260,
                    new[]
                    {
                        Talk("Fais la fête avec Mochi", "mochi",
                            "Mochi|« Goûte celui-là ! Et celui-là ! Celui-là, c'est un mochi au radis de Kazeno. Ça vient d'arriver par le vent. Haru a des contacts. »",
                            "|Tu goûtes. Beaucoup. Kurama goûte encore plus. Il roule plus qu'il ne marche."),
                        Talk("Va voir Koume", "koume",
                            "Koume|« J'ai vu le spectacle ! J'ai vu le spectacle ! Premier rang ! »",
                            "Koume|« Mon billet s'est déchiré en deux, à l'entrée. Le vieux monsieur l'a coupé. Pour la première fois. Je vais le garder toute ma vie. Les deux moitiés. »"),
                        Bring("Apporte des feux d'artifice à Ennosuke pour le bouquet final", "ennosuke", C((ItemId.FeuArtifice, 3)),
                            "Ennosuke|« Le bouquet final ! Pour Sakuya ! Pour Tessai, qui n'est pas venu ! Pour le facteur, qui est enfin arrivé ! »",
                            "|Les feux d'artifice éclatent au-dessus des cerisiers. Tout le monde lève la tête.",
                            "|Tout le monde, sauf Kurama. Lui, il regarde le bord de la fête. Là-bas, sous un cerisier, une petite ombrelle regarde le ciel, elle aussi."),
                    }, "La fête a duré toute la nuit. Sous un cerisier, au bord, quelqu'un a regardé les feux d'artifice jusqu'au bout."),

                Q("Trois lanternes", "Sora", "« Trois villages. Trois grandes lanternes. Trois gardiens qui se souviennent. Et une petite fille qui regarde les fêtes de loin. Je crois qu'il est temps de faire le point, toi et moi. »", 300,
                    new[]
                    {
                        Talk("Parle à Sakuya", "sakuya",
                            "Sakuya|« Tu as vu ? Elle était là, à la fin. Sous le cerisier. Elle ne s'est pas approchée. Elle a juste regardé. »",
                            "Sakuya|« Quand j'étais dans sa lanterne, j'ai entendu sa voix. Elle comptait les jours. En mille ans, elle n'a jamais perdu le compte. Elle attend quelqu'un. »",
                            "Sakuya|« Prends ce ruban de danse. Le jour où tu iras la chercher, appelle-moi. Je danserai pour elle. Il n'est jamais trop tard pour une fête. »"),
                        new SagaStep { kind = SagaKind.Parler, text = "Parle à Sora sous les cerisiers", who = "Sora", temp = true, place = Place.Village, at = V(140f, 144f),
                            lines = new[]
                            {
                                "Sora|« Hoshin m'a dit, un jour : « On ne gagne pas contre la faim. On la nourrit. » Je ne comprenais pas. »",
                                "Sora|« Kagerō n'a pas faim de noms. Elle a faim de quelqu'un qui se souvienne d'elle. »",
                                "Kurama|« Alors il faut trouver son nom. Avant qu'elle ne prenne tous les autres. »",
                                "Sora|« Il reste cinq grandes lanternes. Cinq villages. Et quelque part, au milieu, un village que personne ne retrouve : Kazamori. »",
                            },
                            choices = new[] { "« On continue. Jusqu'au bout. »", "« On rentre d'abord au village. Ils doivent tout savoir. »" },
                            replies = new[] { "Sora|« Jusqu'au bout. Mais on dort d'abord. Même les héros dorment. Surtout les renards. »", "Sora|« Oui. Kuro voudra savoir. Et Akari voudra des mochi. Rapportons des mochi. »" } },
                        new SagaStep { kind = SagaKind.Parler, text = "Retrouve Tomo devant le théâtre", who = "Tomo", temp = true, place = Place.Village, at = V(146f, 136f),
                            lines = new[]
                            {
                                "Tomo|« Cette nuit, j'ai rêvé de Néo-Kaze. La statue, sur la place. Sous le A, il y avait un K. « AK… » »",
                                "Tomo|« Ça avance. Elle revient. Lettre par lettre, comme les mots de Takemura. »",
                                "Tomo|« Et Kagerō… Elle me fait de la peine. Moi aussi, j'ai failli être oubliée. Je sais ce que ça fait. »",
                                "Tomo|« Allez, une dernière ! Les trois gardiens ensemble ! Haru, Seijun, Sakuya, au milieu ! Sora, souris ! Non, un vrai sourire ! Voilà ! »",
                            },
                            cineAfter = Film(Photo("sakurazaka", "« Trois lanternes rallumées. Et une ombrelle sous le cerisier, qu'on voit à peine. » — Tomo", "Haru", "Seijun", "Sakuya", "Sora", "Kurama", "Toi")) },
                    }, "Trois grandes lanternes brillent. Il en reste cinq. Mais à l'est, depuis quelques nuits, des tambours se sont mis à battre.", null, new Cost(ItemId.Cristal, 4)),
            };
        }
    }
}
