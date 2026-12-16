using System;
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.PackageManager;
using UnityEngine;

namespace Village.EditorTools
{
    /// <summary>
    /// Le multijoueur a besoin du paquet "Netcode for GameObjects".
    /// - S'il manque : on demande à Unity de l'installer (une fois par ouverture de Unity).
    /// - Quand il est là : on ajoute le symbole VILLAGE_NETCODE, qui active le vrai code réseau.
    /// Sans le paquet, le jeu compile quand même et marche en solo.
    /// </summary>
    [InitializeOnLoad]
    static class NetcodeSetup
    {
        const string Define = "VILLAGE_NETCODE";
        const string Package = "com.unity.netcode.gameobjects@3.3.0";
        const string AskedKey = "village_netcode_install_asked";

        static readonly NamedBuildTarget[] Targets = { NamedBuildTarget.Standalone, NamedBuildTarget.Android, NamedBuildTarget.iOS };

        static NetcodeSetup() => EditorApplication.delayCall += Check;

        static bool PackageLoaded() =>
            AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "Unity.Netcode.Runtime");

        // Unity Relay (jouer en ligne avec un code) : paquet "Multiplayer Services", listé dans Packages/manifest.json
        const string RelayDefine = "VILLAGE_RELAY";

        static bool RelayLoaded() =>
            AppDomain.CurrentDomain.GetAssemblies().Any(a => a.GetName().Name == "Unity.Services.Multiplayer");

        static void Check()
        {
            bool loaded = PackageLoaded();
            SetDefine(Define, loaded);
            SetDefine(RelayDefine, loaded && RelayLoaded());

            if (!loaded && !SessionState.GetBool(AskedKey, false))
            {
                SessionState.SetBool(AskedKey, true);
                Debug.Log("[Village] Installation du paquet réseau pour le multijoueur (Netcode for GameObjects)… Patiente quelques minutes.");
                Client.Add(Package);
            }
        }

        [MenuItem("Village/Réinstaller le paquet multijoueur", priority = 20)]
        static void Reinstall()
        {
            SessionState.SetBool(AskedKey, true);
            Debug.Log("[Village] Installation du paquet réseau…");
            Client.Add(Package);
        }

        static void SetDefine(string Define, bool on)
        {
            foreach (var target in Targets)
            {
                string current;
                try { current = PlayerSettings.GetScriptingDefineSymbols(target); }
                catch (Exception) { continue; } // plateforme non installée

                var list = new List<string>(current.Split(new[] { ';' }, StringSplitOptions.RemoveEmptyEntries));
                bool has = list.Contains(Define);
                if (on == has) continue;

                if (on) list.Add(Define);
                else list.Remove(Define);
                PlayerSettings.SetScriptingDefineSymbols(target, string.Join(";", list));
                string what = Define == RelayDefine ? "Jeu en ligne (Relay)" : "Multijoueur";
                Debug.Log($"[Village] {what} {(on ? "activé" : "désactivé (paquet absent)")} pour {target.TargetName}.");
            }
        }
    }
}
