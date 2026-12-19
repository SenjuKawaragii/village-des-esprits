using System.Collections.Generic;
using UnityEngine;
using Village.Audio;
using Village.Building;
using Village.Realms;

namespace Village.Plus
{
    /// <summary>
    /// Un souvenir du passé du village (voir Memories.cs) : une petite clairière couleur sépia, des gens d'autrefois
    /// à qui parler, et quelques gestes à faire. Quand tout est fait, la fin du souvenir s'affiche
    /// et la pierre ramène au présent. Solo, comme les autres zones.
    /// </summary>
    public partial class Zones
    {
        const int MW = 26, MH = 14;

        int memory;
        readonly HashSet<int> memoryDone = new HashSet<int>();
        int memoryTasks;

        public static void EnterMemory(int i)
        {
            if (Instance == null) return;
            if (Network.NetSession.Active) { P.Toast("Les souvenirs se revivent en solo pour l'instant.", 4f); return; }
            if (Story.CaveDungeon.InCave || RealmManager.InRealm || InZone) return;
            Instance.memory = Mathf.Clamp(i, 0, Memories.Count - 1);
            Instance.DoEnter(ZoneKind.Souvenir);
        }

        void BuildMemory()
        {
            var m = Memories.All[memory];
            memoryDone.Clear();
            memoryTasks = m.people.Length + m.things.Length;
            area = new RealmArea(m.title, origin, MW, MH, "Foret", new Color(0.55f, 0.5f, 0.35f));

            var back = Put("Pierre des souvenirs", MemoryArt.Stone(), At(1.6f, 2f), 0.8f);
            P.Prop(back.gameObject, p => "Revenir au présent", p => { ExitToVillage(); return true; });
            Glow(back.transform, new Vector3(0f, 0.6f, 0f), new Color(1f, 0.85f, 0.6f), 2.5f, 0.8f);

            foreach (var (look, at) in m.decor)
                Put(look.ToString(), GameArt.Building(look), At(at.x, at.y), 1f);

            int task = 0;
            foreach (var (name, sheet, tint, at, line) in m.people)
            {
                int k = task++;
                var n = RealmNpc.Create(name, Realms.SideQuests.Sheet(sheet), PixelCanvas.Hex(tint), At(at.x, at.y), Root, 0.6f);
                n.hint = () => $"Parler à {name}";
                n.talk = () => { P.Say(name, line, 7f); Did(k); };
                n.alert = () => !memoryDone.Contains(k);
                area.Reserve(At(at.x, at.y));
            }
            foreach (var (look, name, hint, at, line) in m.things)
            {
                int k = task++;
                var sr = Put(name, GameArt.Building(look), At(at.x, at.y), 0.8f);
                if (look == BuildingId.LanternePapier) sr.color = new Color(0.6f, 0.55f, 0.5f); // éteinte
                P.Prop(sr.gameObject, p => memoryDone.Contains(k) ? null : hint, p =>
                {
                    if (memoryDone.Contains(k)) return false;
                    if (look == BuildingId.LanternePapier) { sr.color = Color.white; Glow(sr.transform, new Vector3(0f, 0.8f, 0f), new Color(1f, 0.7f, 0.4f), 3f, 1f); }
                    else if (look == BuildingId.Caisses || look == BuildingId.Jarre || look == BuildingId.Tonneau) sr.color = new Color(1f, 1f, 1f, 0.35f); // chargé
                    P.Say(m.title, line, 5f);
                    Did(k);
                    return true;
                });
            }
            Glow(Root, At(MW / 2f, MH / 2f), new Color(1f, 0.85f, 0.6f), 12f, 0.5f);
            area.Reserve(At(3f, 7f));
            area.Scatter(GameArt.Building(BuildingId.Fleurs), 8, false, 0.6f, 1500 + memory);
            P.Say("Un souvenir…", m.intro, 7f);
        }

        void Did(int k)
        {
            if (!memoryDone.Add(k)) return;
            AudioManager.Play(Sfx.Pickup);
            if (memoryDone.Count < memoryTasks) return;
            StartCoroutine(EndMemory());
        }

        System.Collections.IEnumerator EndMemory()
        {
            yield return new WaitForSeconds(5f);
            if (!inside || kind != ZoneKind.Souvenir) yield break;
            var m = Memories.All[memory];
            bool first = !Memories.Seen(memory);
            S.memoriesSeen |= 1 << memory;
            AudioManager.Play(Sfx.Spirit);
            string got = "";
            if (first)
            {
                P.Inv.AddCoins(80);
                P.Give(ItemId.Cristal, 1);
                Skills.AddXp(20);
                got = "\n(+80 pièces, +1 cristal d'esprit)";
            }
            if (P.Player != null) Sparkles.Burst((Vector2)P.Player.transform.position + new Vector2(0f, 1.2f), new[] { new Color(1f, 0.85f, 0.6f), Color.white }, 30, 4f, 1.2f);
            P.Say($"{m.title} : fin du souvenir", m.ending + got + "\nTouche la pierre pour revenir au présent.", 10f);
        }
    }
}
