using System;
using System.IO;
using System.Text;

namespace JupJup {
    /// <summary>Keeps the full details of an unexpected error, so a short message box is enough for the user.</summary>
    internal static class ErrorLog {
        public static string Dir {
            get { return Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "JupJup"); }
        }

        public static string Write(Exception ex) { return Write(Dir, ex); }

        /// <summary>Appends the whole exception to error.log in dir and returns its path, or null if it can't be written.</summary>
        internal static string Write(string dir, Exception ex) {
            try {
                Directory.CreateDirectory(dir);
                string path = Path.Combine(dir, "error.log");
                File.AppendAllText(path, "[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + "] " + ex + Environment.NewLine + Environment.NewLine, new UTF8Encoding(false));
                return path;
            } catch (Exception) { return null; }
        }

        /// <summary>The first line of the stack trace ("at Class.Method(...)"), or "" when there is none.</summary>
        public static string Where(Exception ex) {
            string st = ex == null ? null : ex.StackTrace;
            if (string.IsNullOrEmpty(st)) return "";
            string first = st.Split(new[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries)[0].Trim();
            return first;
        }
    }
}
