using System;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Xml;
using UnityEditor;
using UnityEditor.Android;
using UnityEditor.Build;
using UnityEngine;

namespace Maeda.EditorTools
{
    /// <summary>
    /// What the progress backup needs in the built Android app (the game's side is Game/GoogleSave.cs):
    /// Android's own daily backup is switched on for the save file and for nothing else, and the game's number in Google Play
    /// Games goes from Game/GoogleIds.cs into the app. While that number is empty, Google Play Games is kept from starting.
    /// The save file's name holds the app id, so it is written here and never by hand.
    /// </summary>
    public sealed class AndroidBackup : IPostGenerateGradleAndroidProject
    {
        const string A = "http://schemas.android.com/apk/res/android", Tools = "http://schemas.android.com/tools";
        const string Rules = "maeda_backup", OldRules = "maeda_backup_old", Number = "maeda_games_project";

        public int callbackOrder => 110;

        static string Games()
        {
            var m = Type.GetType("Maeda.GoogleIds, Assembly-CSharp")?.GetMethod("Games");
            if (m == null) throw new BuildFailedException("[Maeda] no GoogleIds.Games in the game: see AndroidBackup.");
            string number = ((string)m.Invoke(null, null)).Trim();
            if (number.Length > 0 && !Regex.IsMatch(number, "^[0-9]{6,20}$")) throw new BuildFailedException("[Maeda] GoogleIds: the project number is digits only, not «" + number + "».");
            return number;
        }

        /// <summary>path is the unityLibrary module; the launcher module next to it has the last word.</summary>
        public void OnPostGenerateGradleAndroidProject(string path)
        {
            string main = Path.GetFullPath(Path.Combine(path, "..", "launcher", "src", "main")), file = Path.Combine(main, "AndroidManifest.xml");
            if (!File.Exists(file)) throw new BuildFailedException("[Maeda] no launcher manifest at " + file + ": the backup would be missing.");
            string save = PlayerSettings.GetApplicationIdentifier(NamedBuildTarget.Android) + ".v2.playerprefs.xml", games = Games();

            string xml = Path.Combine(main, "res", "xml"), values = Path.Combine(main, "res", "values");
            Directory.CreateDirectory(xml); Directory.CreateDirectory(values);
            string include = "<include domain=\"sharedpref\" path=\"" + save + "\"/>";
            Put(Path.Combine(xml, Rules + ".xml"), "<data-extraction-rules>\n  <cloud-backup>" + include + "</cloud-backup>\n  <device-transfer>" + include + "</device-transfer>\n</data-extraction-rules>");
            Put(Path.Combine(xml, OldRules + ".xml"), "<full-backup-content>" + include + "</full-backup-content>");
            Put(Path.Combine(values, Number + ".xml"), "<resources><string name=\"" + Number + "\" translatable=\"false\">" + games + "</string></resources>");

            var doc = new XmlDocument();
            doc.Load(file);
            Change(doc, games.Length > 0);
            using (var writer = XmlWriter.Create(file, new XmlWriterSettings { Indent = true, Encoding = new UTF8Encoding(false) })) doc.Save(writer);
            Debug.Log("[Maeda] backup: " + save + (games.Length > 0 ? ", Google Play Games " + games : ", no Google Play Games number yet"));
        }

        static void Put(string file, string xml) => File.WriteAllText(file, "<?xml version=\"1.0\" encoding=\"utf-8\"?>\n" + xml + "\n", new UTF8Encoding(false));

        static void Change(XmlDocument doc, bool games)
        {
            var root = doc.DocumentElement;
            root.SetAttribute("xmlns:tools", Tools);
            var app = (XmlElement)root.SelectSingleNode("application") ?? throw new BuildFailedException("[Maeda] the launcher manifest has no application.");
            app.SetAttribute("allowBackup", A, "true");
            app.SetAttribute("dataExtractionRules", A, "@xml/" + Rules);         // Android 12 and later
            app.SetAttribute("fullBackupContent", A, "@xml/" + OldRules);        // before that
            string replace = app.GetAttribute("replace", Tools);
            foreach (string name in new[] { "android:allowBackup", "android:dataExtractionRules", "android:fullBackupContent" })
                if (!replace.Contains(name)) replace += (replace.Length > 0 ? "," : "") + name;
            app.SetAttribute("replace", Tools, replace);
            if (games)
            {
                var id = doc.CreateElement("meta-data");
                id.SetAttribute("name", A, "com.google.android.gms.games.APP_ID");
                id.SetAttribute("value", A, "@string/" + Number);
                app.AppendChild(id);
                return;
            }
            // Google's library starts itself through this, and looks for the number
            var start = doc.CreateElement("provider");
            start.SetAttribute("name", A, "com.google.android.gms.games.provider.PlayGamesInitProvider");
            start.SetAttribute("authorities", A, "${applicationId}.playgamesinitprovider");
            start.SetAttribute("node", Tools, "remove");
            app.AppendChild(start);
        }
    }
}
