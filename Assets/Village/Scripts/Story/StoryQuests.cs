using UnityEngine;
using Village.Spirits;

namespace Village.Story
{
    /// <summary>
    /// Toutes les quêtes de l'histoire, dans l'ordre.
    /// Ajouter une quête : l'ajouter à la fin (la sauvegarde retient le numéro de la quête en cours).
    /// Les numéros QPlace, QChemins… de BuildingDatabase débloquent les constructions : les garder en accord.
    /// </summary>
    public partial class StoryManager
    {
        // Numéros des quêtes dont le code a besoin
        const int QYokai = 5, QGardien = 13, QTemple = 14, QCave = 15, QAwaken = 19;

        void BuildQuests()
        {
            quests = new[]
            {
                // ============================================================ Acte I — Le village en ruine

                new QuestDef // 0
                {
                    title = "Un abri contre la tempête",
                    intro = "La tempête fait rage. La vieille maison, juste à l'ouest, peut encore être réparée : il faut du bois et de la pierre.",
                    objectives = new[]
                    {
                        new Objective { text = "Coupe des arbres (bois)", progress = () => Repaired(StoryWorld.SiteOldHouse) > 0 ? 6 : Count(ItemId.Bois), target = 6 },
                        new Objective { text = "Casse des rochers (pierre)", progress = () => Repaired(StoryWorld.SiteOldHouse) > 0 ? 2 : Count(ItemId.Pierre), target = 2 },
                        new Objective { text = "Répare la vieille maison", progress = () => Repaired(StoryWorld.SiteOldHouse), where = () => SiteSpot(StoryWorld.SiteOldHouse) },
                    },
                    coins = 15, items = new[] { new Cost(ItemId.GraineRadis, 4) },
                    afterText = "La tempête se calme enfin… On frappe à la porte : un jeune homme aux cheveux bleus, trempé jusqu'aux os. C'est Rimuru !",
                    onComplete = () => { if (rain != null) rain.intensity = 0f; Life.RimuruNpc.Arrive(true); },
                },
                new QuestDef // 1
                {
                    title = "Dégager le village",
                    intro = "Des décombres bloquent les chemins. Déblaie-les : tu récupéreras du bois et de la pierre.",
                    objectives = new[] { new Objective { text = "Déblaie les décombres", progress = () => state.debrisCleared.Count, target = StoryWorld.DebrisSpots.Length, where = NearestDebris } },
                    coins = 20,
                },
                new QuestDef // 2
                {
                    speaker = "Rimuru",
                    title = "Le premier potager",
                    intro = "« Il faut de quoi manger ! Construis des parcelles (Construire → Ferme → Parcelle), plantes-y tes graines de radis et arrose-les. Moi, j'ai déjà quelques radis de mon ancien jardin… »",
                    objectives = new[]
                    {
                        new Objective { text = "Construis des parcelles", progress = () => Built(BuildingId.Parcelle), target = 3 },
                        new Objective { text = "Plante des graines", progress = PlotsPlanted, target = 3 },
                        new Objective { text = "Arrose tes plantations", progress = PlotsWatered, target = 3 },
                    },
                    coins = 15, items = new[] { new Cost(ItemId.Radis, 3), new Cost(ItemId.GraineLune, 2) },
                    afterText = "Rimuru te donne 3 radis : « En attendant que les tiens poussent ! Le renard du vieux sanctuaire en raffole, paraît-il. »",
                },
                new QuestDef // 3
                {
                    title = "Le sanctuaire brisé",
                    intro = "Le vieux torii, au nord-est, est brisé. On raconte qu'un esprit renard y vivait…",
                    objectives = new[]
                    {
                        new Objective { text = $"Répare le torii ({StoryWorld.CostText(StoryWorld.ToriiCost)})", progress = () => state.toriiRepaired ? 1 : 0,
                            where = () => SpiritCompanion.Shrine != null ? (Vector2?)SpiritCompanion.Shrine.transform.position : null },
                        new Objective { text = "Offre un radis à l'esprit renard", progress = () => SpiritCompanion.Instance != null && SpiritCompanion.Instance.Befriended ? 1 : 0,
                            where = () => SpiritCompanion.Instance != null ? (Vector2?)SpiritCompanion.Instance.transform.position : null },
                    },
                    coins = 30,
                },
                new QuestDef // 4
                {
                    speaker = "Kurama",
                    title = "Rallumer les lanternes",
                    intro = "« La nuit, les yokai rôdent. Les lanternes les tiennent à distance : construis-en près des maisons ! » (Construire → Village)",
                    objectives = new[] { new Objective { text = "Construis des lanternes", progress = () => Built(BuildingId.Lanterne), target = 2 } },
                    coins = 25,
                },
                new QuestDef // 5
                {
                    speaker = "Kurama",
                    title = "La nuit des yokai",
                    intro = "« Les yokai reviennent chaque nuit. Enchaîne trois coups de sabre, et écarte-toi (Maj ou Esquive) quand tu vois un « ! » et du rouge au sol. »",
                    objectives = new[] { new Objective { text = "Chasse des yokai la nuit, hors du village", progress = () => state.yokaiHunted, target = 3 } },
                    coins = 40, items = new[] { new Cost(ItemId.AmeYokai, 1) },
                },
                new QuestDef // 6
                {
                    title = "Un village qui revit",
                    intro = "Le village a besoin d'habitants. Répare la maison près du chemin, au sud de la place, et accueille de nouveaux villageois.",
                    objectives = new[]
                    {
                        new Objective { text = $"Répare la maison près du chemin ({StoryWorld.CostText(StoryWorld.Sites[StoryWorld.SiteRoadHouse].cost)})",
                            progress = () => Repaired(StoryWorld.SiteRoadHouse), where = () => SiteSpot(StoryWorld.SiteRoadHouse) },
                        new Objective { text = "Accueille des villageois (touche H)", progress = () => Population, target = 2 },
                    },
                    coins = 60,
                    afterText = "Le village renaît peu à peu… Mais il lui manque encore son cœur.",
                },

                // ============================================================ Acte II — Le cœur du village

                new QuestDef // 7 (BuildingDatabase.QPlace)
                {
                    act = "Acte II — Le cœur du village",
                    speaker = "Kurama",
                    title = "La place du village",
                    intro = "« Autrefois, tout le monde se retrouvait autour du puits de la place. Réparé, il arrosera les potagers voisins ! Et regarde le tableau du village : on y affichait les nouvelles. »",
                    objectives = new[]
                    {
                        new Objective { text = $"Répare le puits de la place ({StoryWorld.CostText(StoryWorld.Sites[StoryWorld.SiteWell].cost)})",
                            progress = () => Repaired(StoryWorld.SiteWell), where = () => SiteSpot(StoryWorld.SiteWell) },
                        new Objective { text = "Lis le tableau du village", progress = () => state.boardRead ? 1 : 0, where = () => StoryWorld.BoardSpot },
                    },
                    coins = 30,
                    afterText = "Tu peux maintenant construire d'autres puits (Construire → Ferme).",
                },
                new QuestDef // 8 (QChemins)
                {
                    speaker = "Kurama",
                    title = "Tracer les chemins",
                    intro = "« Un vrai village a des chemins ! Relie les maisons avec des chemins de terre ou des dalles de pierre, et plante des fleurs. » (Construire → Village et Déco)",
                    objectives = new[]
                    {
                        new Objective { text = "Pose des chemins ou des dalles", progress = () => Built(BuildingId.Chemin, BuildingId.Dalles), target = 10 },
                        new Objective { text = "Plante des massifs de fleurs", progress = () => Built(BuildingId.Fleurs), target = 3 },
                    },
                    coins = 25, items = new[] { new Cost(ItemId.GraineRadis, 4) },
                },
                new QuestDef // 9 (QMarche)
                {
                    speaker = "Une marchande de passage",
                    title = "Le marché",
                    intro = "« Avec un étal et quelques habitants, ce village pourrait avoir un vrai marché ! » Le vieil étal est au sud de la place, le long de la rue.",
                    objectives = new[]
                    {
                        new Objective { text = $"Répare l'étal du marché ({StoryWorld.CostText(StoryWorld.Sites[StoryWorld.SiteStall].cost)})",
                            progress = () => Repaired(StoryWorld.SiteStall), where = () => SiteSpot(StoryWorld.SiteStall) },
                        new Objective { text = "Accueille des villageois (touche H)", progress = () => Population, target = 3 },
                    },
                    coins = 40,
                    afterText = "Chaque matin, l'étal te rapportera des pièces. Nouveau : l'échoppe de ramen (Construire → Village) !",
                },
                new QuestDef // 10 (QVoisins)
                {
                    title = "De nouveaux voisins",
                    intro = "Des voyageurs cherchent un toit. Deux maisons en ruine attendent encore, au nord-ouest et au nord-est. Tu peux aussi bâtir de nouvelles maisons (Construire → Maisons).",
                    objectives = new[]
                    {
                        new Objective { text = $"Répare la maison effondrée, au nord-ouest ({StoryWorld.CostText(StoryWorld.Sites[StoryWorld.SiteHouseNW].cost)})",
                            progress = () => Repaired(StoryWorld.SiteHouseNW), where = () => SiteSpot(StoryWorld.SiteHouseNW) },
                        new Objective { text = $"Répare la maison au toit percé, au nord-est ({StoryWorld.CostText(StoryWorld.Sites[StoryWorld.SiteHouseNE].cost)})",
                            progress = () => Repaired(StoryWorld.SiteHouseNE), where = () => SiteSpot(StoryWorld.SiteHouseNE) },
                        new Objective { text = "Accueille des villageois (touche H)", progress = () => Population, target = 5 },
                    },
                    coins = 50,
                },
                new QuestDef // 11 (QFleuri)
                {
                    speaker = "Kurama",
                    title = "Un village fleuri",
                    intro = "« Le village revit ! Rendons-le beau : bancs, charrettes, statues, lanternes de papier… Chaque décoration ajoute de la beauté. » (la beauté s'affiche dans le menu Construire)",
                    objectives = new[]
                    {
                        new Objective { text = "Atteins une belle beauté du village", progress = () => Beauty, target = 50 },
                        new Objective { text = "Installe une statue", progress = () => Built(BuildingId.StatueGrenouille, BuildingId.StatueBouddha, BuildingId.StatueCristal, BuildingId.StatueGardien) },
                    },
                    coins = 40, items = new[] { new Cost(ItemId.GraineLune, 3) },
                },
                new QuestDef // 12 (QForge)
                {
                    speaker = "Genzo, le vieux forgeron",
                    title = "La forge de Genzo",
                    intro = "Un vieil homme au marteau arrive au village : « Ma forge, au sud-ouest de la place… elle n'est plus que ruines. Aide-moi à la rebâtir ! »",
                    objectives = new[]
                    {
                        new Objective { text = $"Répare la forge ({StoryWorld.CostText(StoryWorld.Sites[StoryWorld.SiteForge].cost)})",
                            progress = () => Repaired(StoryWorld.SiteForge), where = () => SiteSpot(StoryWorld.SiteForge) },
                        new Objective { text = "Parle à Genzo", progress = () => state.genzoMet ? 1 : 0, where = () => StoryWorld.GenzoSpot },
                    },
                    coins = 30,
                },

                // ============================================================ Acte III — Le secret du gardien

                new QuestDef // 13 (QGardien)
                {
                    act = "Acte III — Le secret du gardien",
                    speaker = "Kurama",
                    title = "Le secret du gardien",
                    intro = "« La nuit, une lueur bleue danse sur la vieille tombe, au sud-est du village. C'est la tombe du dernier gardien… Allons voir, une nuit ! » (Nouveau : l'auberge, pour dormir jusqu'au matin)",
                    objectives = new[] { new Objective { text = "Examine la tombe du gardien, la nuit", progress = () => state.journalFound ? 1 : 0, where = () => StoryWorld.TombPos } },
                    coins = 20,
                    afterText = "Kurama : « Un Transporteur… une porte vers mon monde ! Il faut trouver ces plans. »",
                },
                new QuestDef // 14 (QTemple)
                {
                    speaker = "Kurama",
                    title = "Le temple de la forêt",
                    intro = "« Le temple de la forêt se cache tout au sud-ouest, au bout de la carte. Son escalier s'est effondré : apporte du bois pour étayer la voûte. »",
                    objectives = new[]
                    {
                        new Objective { text = "Rejoins le temple de la forêt (sud-ouest)", where = () => StoryWorld.ForestTemple,
                            progress = () => Player != null && Vector2.Distance(Player.transform.position, StoryWorld.ForestTemple) < 6f ? 1 : 0 },
                        new Objective { text = $"Dégage l'escalier effondré ({StoryWorld.CostText(StoryWorld.StairsCost)})", progress = () => state.stairsCleared ? 1 : 0, where = () => StoryWorld.ForestStairs },
                    },
                    coins = 20,
                },
                new QuestDef // 15 (QCave)
                {
                    title = "Sous le temple",
                    intro = "Un escalier s'enfonce dans le noir. Genzo t'a parlé du fer qui dort sous la roche… Prends ta lanterne et descends !",
                    objectives = new[]
                    {
                        new Objective { text = "Descends dans la grotte", progress = () => state.caveVisited ? 1 : 0, where = () => StoryWorld.ForestStairs },
                        new Objective { text = "Mine du minerai de fer", progress = () => Count(ItemId.Minerai), target = 6, where = () => CaveDungeon.InCave ? null : (Vector2?)StoryWorld.ForestStairs },
                        new Objective { text = "Ouvre le sceau de pierre (lis la stèle)", progress = () => state.sealOpen ? 1 : 0, where = () => CaveDungeon.NextBrazierPos },
                    },
                    coins = 30,
                },
                new QuestDef // 16
                {
                    title = "Le cœur de la grotte",
                    intro = "Derrière le sceau, un vieux coffre… gardé par des samouraïs possédés. Bats-les pour récupérer les plans du Transporteur !",
                    objectives = new[]
                    {
                        new Objective { text = "Vaincs les gardiens de la grotte", progress = () => state.caveGuardiansKilled, target = 3, where = () => CaveDungeon.ChestPos },
                        new Objective { text = "Trouve les plans du Transporteur", progress = () => state.plansFound ? 1 : 0, where = () => CaveDungeon.ChestPos },
                        new Objective { text = "Récolte des cristaux d'esprit", progress = () => Count(ItemId.Cristal), target = 3, where = () => CaveDungeon.InCave ? null : (Vector2?)StoryWorld.ForestStairs },
                    },
                    coins = 50,
                    afterText = "Avec les plans, du fer et des cristaux, le Transporteur pourra renaître.",
                },
                new QuestDef // 17 (QForgeRallumee)
                {
                    speaker = "Genzo",
                    title = "La forge rallumée",
                    intro = "« Du minerai ! Enfin ! Apporte-le-moi : 2 minerais et 1 bois font un lingot. Avec le fer, je peux aussi renforcer tes outils. »",
                    objectives = new[]
                    {
                        new Objective { text = "Forge des lingots de fer chez Genzo", progress = () => state.lingotsForged, target = 5, where = () => StoryWorld.GenzoSpot },
                        new Objective { text = "Fais forger une hache ou une pioche de fer", progress = () => state.axeUpgrade || state.pickUpgrade ? 1 : 0, where = () => StoryWorld.GenzoSpot },
                    },
                    coins = 40,
                    afterText = "Nouveau : la grande maison, la statue du gardien et la statue au cristal !",
                },
                new QuestDef // 18
                {
                    speaker = "Kurama",
                    title = "Le Transporteur",
                    intro = "« Les plans montrent une grande arche, devant le vieux temple, au nord du village. Il faut de la pierre, du fer et des cristaux d'esprit. »",
                    objectives = new[]
                    {
                        new Objective { text = $"Reconstruis le Transporteur ({StoryWorld.CostText(StoryWorld.Sites[StoryWorld.SiteTransporter].cost)})",
                            progress = () => Repaired(StoryWorld.SiteTransporter), where = () => SiteSpot(StoryWorld.SiteTransporter) },
                    },
                    coins = 60,
                },
                new QuestDef // 19 (QAwaken)
                {
                    speaker = "Kurama",
                    title = "Réveiller le Transporteur",
                    intro = "« L'arche est là, mais elle dort. Il lui faut l'énergie des esprits : offre-lui des âmes de yokai, puis réveille-la à la nuit tombée. »",
                    objectives = new[]
                    {
                        new Objective { text = "Offre des âmes de yokai au Transporteur", progress = () => state.soulsGiven, target = SoulsNeeded, where = () => SiteSpot(StoryWorld.SiteTransporter) },
                        new Objective { text = "Réveille le Transporteur, la nuit", progress = () => state.transporterAwake ? 1 : 0, where = () => SiteSpot(StoryWorld.SiteTransporter) },
                    },
                    coins = 100,
                    afterText = "Le Transporteur s'illumine ! Le passage est ouvert. Et de l'autre côté, quelque chose a tourné la tête.",
                },
            };

            // La grande histoire : actes IV à VII (SagaQuests.cs)
            var saga = Saga();
            foreach (var q in saga) q.objectives = Steps(q.steps);
            saga[saga.Length - 1].onComplete = () => StartCoroutine(Epilogue());
            // La suite : « Les Mille Lanternes » (SagaLanterns.cs)
            var lanterns = Lanterns();
            foreach (var q in lanterns) q.objectives = Steps(q.steps);
            // Puis les villages : Kazeno, Takemura, Sakurazaka (SagaVillages.cs)
            var villages = VillageActs();
            foreach (var q in villages) q.objectives = Steps(q.steps);
            // Puis la guerre des cités : « Les tambours de fer » (SagaWar.cs)
            var war = WarAct();
            foreach (var q in war) q.objectives = Steps(q.steps);
            int first = quests.Length;
            System.Array.Resize(ref quests, first + saga.Length + lanterns.Length + villages.Length + war.Length);
            saga.CopyTo(quests, first);
            lanterns.CopyTo(quests, first + saga.Length);
            villages.CopyTo(quests, first + saga.Length + lanterns.Length);
            int warFirst = first + saga.Length + lanterns.Length + villages.Length;
            war.CopyTo(quests, warFirst);
            Plus.War.First = warFirst;
            Plus.War.End = warFirst + war.Length;
            CheckVillageNumbers();
        }
    }
}
