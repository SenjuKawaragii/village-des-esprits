using System;
using System.IO;
using System.IO.Compression;
using System.Linq;
using UnityEditor;
using UnityEditor.Build;
using UnityEditor.Build.Reporting;
using UnityEngine;

namespace Village.EditorTools
{
    /// <summary>
    /// Fabrique les téléchargements du jeu, dans le dossier « Telechargements » du projet :
    /// - PC : un .zip à décompresser, avec « Le Village des Esprits.exe » dedans ;
    /// - Android : un .apk (il faut le module « Android Build Support » dans Unity Hub).
    /// Menu Village → Télécharger. Un fichier « demande_pc.txt » posé dans ce dossier lance aussi la version PC, une seule fois.
    /// </summary>
    [InitializeOnLoad]
    public static class BuildDownloads
    {
        const string GameName = "Le Village des Esprits";
        static string Folder => Path.Combine(Directory.GetParent(Application.dataPath).FullName, "Telechargements");
        static string Request => Path.Combine(Folder, "demande_pc.txt");
        static string RequestAndroid => Path.Combine(Folder, "demande_android.txt");

        static BuildDownloads()
        {
            EditorApplication.update += Watch;
        }

        static double next;

        static void Watch()
        {
            if (EditorApplication.timeSinceStartup < next) return;
            next = EditorApplication.timeSinceStartup + 3.0;
            if (Application.isBatchMode || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling || EditorApplication.isUpdating || BuildPipeline.isBuildingPlayer) return;
            if (File.Exists(Request)) { File.Delete(Request); Pc(); }
            else if (File.Exists(RequestAndroid)) { File.Delete(RequestAndroid); Android(); }
        }

        /// <summary>Les deux d'un coup : le PC tout de suite, puis Android dès qu'Unity a fini (par le petit fichier de demande).</summary>
        [MenuItem("Village/Télécharger/Préparer les deux : PC + Android", false, 0)]
        public static void Both()
        {
            Directory.CreateDirectory(Folder);
            File.WriteAllText(RequestAndroid, "android");
            Pc();
        }
        [MenuItem("Village/Télécharger/Préparer la version PC (.zip)", false, 20)]
        public static void Pc()
        {
            string dir = Path.Combine(Folder, "PC", GameName);
            if (!Build(BuildTarget.StandaloneWindows64, NamedBuildTarget.Standalone, Path.Combine(dir, GameName + ".exe"))) return;

            // Les dossiers que Unity marque « à ne pas livrer »
            foreach (var d in Directory.GetDirectories(dir)) if (d.EndsWith("DoNotShip") || d.EndsWith("DontShipIt")) Directory.Delete(d, true);
            File.WriteAllText(Path.Combine(dir, "LISEZ-MOI.txt"),
                "LE VILLAGE DES ESPRITS\r\n\r\n1. Décompresse tout le dossier (clic droit sur le .zip, « Extraire tout »).\r\n2. Ouvre « " + GameName + ".exe ».\r\n3. Si Windows affiche « Windows a protégé votre ordinateur », c'est parce que le jeu n'est pas signé.\r\n\r\nBouger : ZQSD ou les flèches. Agir : E. Accueillir quelqu'un : H. Équipe : K. Créature suivante : Tab. Journal : J. Plein écran : F11.\r\n", new System.Text.UTF8Encoding(true));
            string zip = Path.Combine(Folder, "Village-des-Esprits-PC.zip");
            if (File.Exists(zip)) File.Delete(zip);
            ZipFile.CreateFromDirectory(Path.GetDirectoryName(dir), zip);
            CopySave();
            Done(zip);
        }

        [MenuItem("Village/Télécharger/Préparer la version Android (.apk)", false, 21)]
        public static void Android()
        {
            if (!BuildPipeline.IsBuildTargetSupported(BuildTargetGroup.Android, BuildTarget.Android))
            {
                Debug.LogWarning("Village : le module Android n'est pas installé. Unity Hub → Installs → roue dentée → Add modules → Android Build Support (avec OpenJDK et SDK & NDK Tools), puis relance Unity.");
                if (!Application.isBatchMode) EditorUtility.DisplayDialog("Il manque le module Android", "Dans Unity Hub : Installs → la roue dentée à côté de 6000.7.0f1 → Add modules → coche « Android Build Support », avec « OpenJDK » et « Android SDK & NDK Tools ».\n\nPuis relance Unity et recommence.", "D'accord");
                return;
            }
            // Toujours en paysage (des deux côtés), jamais en portrait
            PlayerSettings.defaultInterfaceOrientation = UIOrientation.AutoRotation;
            PlayerSettings.allowedAutorotateToPortrait = false;
            PlayerSettings.allowedAutorotateToPortraitUpsideDown = false;
            PlayerSettings.allowedAutorotateToLandscapeLeft = true;
            PlayerSettings.allowedAutorotateToLandscapeRight = true;
            EditorUserBuildSettings.buildAppBundle = false; // un .apk, pas un .aab
            string apk = Path.Combine(Folder, "Village-des-Esprits.apk");
            if (Build(BuildTarget.Android, NamedBuildTarget.Android, apk)) Done(apk);
        }

        /// <summary>Le jeu prend son vrai nom le temps de la fabrication. (Dans l'éditeur, on le laisse : la sauvegarde en dépend.)</summary>
        static bool Build(BuildTarget target, NamedBuildTarget named, string path)
        {
            string product = PlayerSettings.productName, company = PlayerSettings.companyName, id = PlayerSettings.GetApplicationIdentifier(named);
            try
            {
                Directory.CreateDirectory(Path.GetDirectoryName(path));
                PlayerSettings.productName = GameName;
                PlayerSettings.companyName = "Village";
                if (target == BuildTarget.Android) PlayerSettings.SetApplicationIdentifier(named, "com.village.esprits");
                var options = new BuildPlayerOptions
                {
                    scenes = EditorBuildSettings.scenes.Where(s => s.enabled).Select(s => s.path).ToArray(),
                    locationPathName = path,
                    target = target,
                    targetGroup = BuildPipeline.GetBuildTargetGroup(target),
                    options = BuildOptions.None,
                };
                var report = BuildPipeline.BuildPlayer(options);
                // Netcode échoue parfois au premier essai (deux compilations en même temps) : on recommence une fois
                if (report.summary.result == BuildResult.Failed) report = BuildPipeline.BuildPlayer(options);
                bool ok = report.summary.result == BuildResult.Succeeded && File.Exists(path);
                File.WriteAllText(Path.Combine(Folder, "resultat.txt"), $"{target} : {report.summary.result}, {report.summary.totalErrors} erreur(s), {DateTime.Now:dd/MM HH:mm}");
                if (!ok) Debug.LogError($"Village : la version {target} n'a pas pu être fabriquée ({report.summary.totalErrors} erreur(s)).");
                return ok;
            }
            finally
            {
                PlayerSettings.productName = product;
                PlayerSettings.companyName = company;
                if (target == BuildTarget.Android) PlayerSettings.SetApplicationIdentifier(named, id);
                AssetDatabase.SaveAssets();
            }
        }

        /// <summary>Sur ce PC, la version téléchargée reprend la partie jouée dans l'éditeur (si elle n'a pas encore la sienne).</summary>
        static void CopySave()
        {
            const string file = "village_sauvegarde.json";
            string from = Path.Combine(Application.persistentDataPath, file);
            var low = Directory.GetParent(Application.persistentDataPath)?.Parent;
            if (low == null || !File.Exists(from)) return;
            string dir = Path.Combine(low.FullName, "Village", GameName), to = Path.Combine(dir, file);
            if (File.Exists(to)) return;
            Directory.CreateDirectory(dir);
            File.Copy(from, to);
        }

        static void Done(string file)
        {
            Debug.Log($"Village : prêt ! {file} ({new FileInfo(file).Length / 1048576} Mo)");
            if (!Application.isBatchMode) EditorUtility.RevealInFinder(file);
        }
    }
}
