using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using System.Web.Script.Serialization;

namespace JupJup {
    /// <summary>User preferences in %APPDATA%\JupJup\settings.json. Nothing is written next to the exe or into the save folder.</summary>
    internal sealed class Settings {
        public static string DefaultPath {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "JupJup", "settings.json"); }
        }

        public string Folder;              // null until the user picks one
        public string Mode = "video";      // video | audio
        public string QualityKey = "best";
        public string AudioFormat = "mp3"; // mp3 | wav | original
        public string Language = "auto";   // auto | ko | en

        public static Settings Load(string path) {
            var s = new Settings();
            Dictionary<string, object> d = null;
            try {
                if (File.Exists(path)) d = new JavaScriptSerializer().DeserializeObject(File.ReadAllText(path, Encoding.UTF8)) as Dictionary<string, object>;
            } catch (Exception) { d = null; }   // unreadable or broken file: start fresh
            if (d == null) return s;
            string folder = Str(d, "Folder");
            s.Folder = string.IsNullOrWhiteSpace(folder) ? null : folder;
            s.Mode = Str(d, "Mode") == "audio" ? "audio" : "video";
            s.QualityKey = Str(d, "QualityKey") ?? "best";
            string audio = Str(d, "AudioFormat");
            s.AudioFormat = audio == "wav" || audio == "original" ? audio : "mp3";
            string lang = Str(d, "Language");
            s.Language = lang == "ko" || lang == "en" ? lang : "auto";
            return s;
        }

        public void Save(string path) {
            Directory.CreateDirectory(Path.GetDirectoryName(path));
            var d = new Dictionary<string, object> {
                { "Folder", Folder ?? "" }, { "Mode", Mode ?? "video" }, { "QualityKey", QualityKey ?? "best" },
                { "AudioFormat", AudioFormat ?? "mp3" }, { "Language", Language ?? "auto" } };
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, new JavaScriptSerializer().Serialize(d), new UTF8Encoding(false));
            if (File.Exists(path)) File.Replace(tmp, path, null); else File.Move(tmp, path);
        }

        private static string Str(Dictionary<string, object> d, string key) {
            object v;
            return d.TryGetValue(key, out v) ? v as string : null;
        }
    }
}
