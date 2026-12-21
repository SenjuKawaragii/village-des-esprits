using UnityEngine;
using Village.Story;

namespace Village.Plus
{
    /// <summary>
    /// La guerre de Tetsugane (voir Notes/La guerre des cités.md). Elle ne commence pas d'un coup : elle suit l'histoire.
    /// 0 : rien encore. 1 (dès Kazeno) : des rumeurs, Tetsugane ferme ses portes. 2 (dès Takemura) : des escarmouches, les invasions commencent.
    /// 3 (dès Sakurazaka) : la guerre ouverte, Hoshizuna est assiégée. 4 : l'acte XII, « Les tambours de fer ». 5 : la paix.
    /// Rien n'est enregistré ici à part les cités défendues pour l'histoire (warWon) et les invasions repoussées (invasionsWon).
    /// </summary>
    public static class War
    {
        /// <summary>La première quête de l'acte XII et celle d'après la dernière (posées par StoryManager en montant la liste).</summary>
        public static int First = -1, End = -1;

        static int Quest => StoryManager.State != null ? StoryManager.State.quest : 0;

        public static int Stage
        {
            get
            {
                int q = Quest;
                if (First >= 0 && q >= End) return 5;
                if (First >= 0 && q >= First) return 4;
                if (q >= StoryVillages.Sakurazaka) return 3;
                if (q >= StoryVillages.Takemura) return 2;
                if (q >= StoryVillages.Kazeno) return 1;
                return 0;
            }
        }

        public static bool Peace => Stage >= 5;
        /// <summary>On se bat : les invasions peuvent arriver.</summary>
        public static bool Fighting => Stage >= 2 && Stage < 5;
        /// <summary>Les portes de Tetsugane sont fermées (avant que l'alliance n'entre).</summary>
        public static bool GatesShut => Stage >= 1 && Stage <= 3;

        public static bool Won(int city) => P.S != null && (P.S.warWon & (1 << city)) != 0;

        /// <summary>L'histoire attend qu'on défende cette cité (-1 = aucune) : l'invasion s'y déclenche quand on arrive.</summary>
        public static int WantedCity
        {
            get
            {
                if (First < 0 || Stage != 4) return -1;
                int q = Quest - First;
                if (q == 1 && !Won(1)) return 1; // Hoshizuna
                if (q == 2 && !Won(2)) return 2; // Midoriya
                return -1;
            }
        }

        /// <summary>Ce que disent les gens, selon où en est la guerre.</summary>
        public static string Rumor(int seed)
        {
            string[] lines;
            switch (Stage)
            {
                case 0:
                    lines = new[]
                    {
                        "« Tetsugane, à l'est, fabrique le meilleur acier du pays. Et les pires sourires. »",
                        "« Le seigneur Gōtetsu ne sort jamais de son donjon. On dit qu'il compte ses canons pour s'endormir. »",
                        "« Quatre grandes cités, et chacune croit être la plus grande. »",
                    };
                    break;
                case 1:
                    lines = new[]
                    {
                        "« Tetsugane a fermé ses portes. Plus un marchand n'entre, plus un marchand ne sort. »",
                        "« La nuit, on entend des tambours, vers l'est. Ma grand-mère dit que c'est l'orage. Ma grand-mère ment très mal. »",
                        "« Des soldats de fer ont acheté tout le charbon du marché. Tout ! Même le mien, qui était tout petit. »",
                        "« Paraît que le seigneur de fer cherche des lanternes noires. Quelle drôle d'idée. Qui voudrait de ça ? »",
                    };
                    break;
                case 2:
                    lines = new[]
                    {
                        "« Des soldats ont attaqué un hameau sur la grande route. Ils ont pris les lanternes. Seulement les lanternes. »",
                        "« Les familles de Midoriya arrivent avec leurs affaires sur le dos. Les forges de fer ont faim de bois. »",
                        "« On a doublé la garde aux portes. Si tu vois des étendards rouges, cours. Ou alors bats-toi, mais cours après. »",
                        "« Gōtetsu dit que les yokai ont mangé le pays il y a mille ans. Il veut les chasser tous. Même les gentils. »",
                    };
                    break;
                case 3:
                case 4:
                    lines = new[]
                    {
                        "« Hoshizuna est encerclée. Les astronomes regardent les étoiles… et les canons, maintenant. »",
                        "« C'est la guerre. Personne ne dit le mot, mais tout le monde le pense. »",
                        "« Shirotaki rassemble ceux qui veulent se défendre. La dame des neiges a levé l'étendard bleu. »",
                        "« Les soldats de fer brûlent les lanternes noires dans leurs fourneaux. Avec ce feu-là, leur acier coupe les esprits. »",
                    };
                    break;
                default:
                    lines = new[]
                    {
                        "« La guerre est finie ! Les tambours de Tetsugane jouent pour danser, maintenant. Ils ne savent pas encore très bien. »",
                        "« Le seigneur de fer a éteint ses fourneaux. Les noms qu'il brûlait sont remontés au ciel. On les a vus, ce soir-là. »",
                        "« Les marchands de Tetsugane sont revenus au marché. Leurs casseroles sont incassables. Je ne sais pas si c'est bien. »",
                        "« Quatre cités, une seule fête. Il fallait une guerre pour qu'on se parle. Quelle bêtise. »",
                    };
                    break;
            }
            return lines[Mathf.Abs(seed) % lines.Length];
        }

        /// <summary>Le nom de la guerre, pour les fenêtres.</summary>
        public static string Status
        {
            get
            {
                switch (Stage)
                {
                    case 0: return "Le pays est calme. Pour l'instant.";
                    case 1: return "Des rumeurs : Tetsugane a fermé ses portes et achète tout le fer du pays.";
                    case 2: return "Des escarmouches : les soldats de fer attaquent les hameaux et prennent les lanternes.";
                    case 3: return "La guerre ouverte : Hoshizuna est assiégée, Shirotaki rassemble les défenseurs.";
                    case 4: return "Les tambours de fer : l'alliance des cités marche sur Tetsugane.";
                    default: return "La paix : les quatre cités font la fête ensemble.";
                }
            }
        }
    }
}
