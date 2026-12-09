using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Threading;

namespace JupJup.Tests {
    public static class ProcTests {
        public static void Quote_TrailingBackslashAndQuotes() {
            Check.Equal("\"C:\\a b\\\\\"", Proc.Quote(@"C:\a b\"), "trailing backslash");
            Check.Equal("\"say \\\"hi\\\"\"", Proc.Quote("say \"hi\""), "quotes");
        }

        public static void Run_EchoesUtf8Lines() {
            var lines = new List<string>();
            string cmd = Path.Combine(Environment.SystemDirectory, "cmd.exe");
            // 'type' copies the file's raw UTF-8 bytes to the pipe, like yt-dlp with PYTHONIOENCODING=utf-8.
            string file = Path.Combine(Path.GetTempPath(), "jupjup-utf8-" + Guid.NewGuid().ToString("N") + ".txt");
            File.WriteAllText(file, "줍줍\r\n", new System.Text.UTF8Encoding(false));
            int code;
            try { code = Proc.Run(cmd, new[] { "/c", "type", file }, null, null, l => { lock (lines) lines.Add(l); }, CancellationToken.None); }
            finally { File.Delete(file); }
            Check.Equal(0, code, "exit");
            Check.True(lines.Any(l => l.Trim() == "줍줍"), "saw 줍줍 in: " + string.Join("|", lines));
        }

        public static void Run_Cancel_KillsProcessTree() {
            var before = new HashSet<int>(Process.GetProcessesByName("PING").Select(p => p.Id));
            var cts = new CancellationTokenSource();
            string cmd = Path.Combine(Environment.SystemDirectory, "cmd.exe");
            var timer = new Timer(_ => cts.Cancel(), null, 800, Timeout.Infinite);
            var seen = new HashSet<int>();
            var watcher = new Thread(() => {
                while (!cts.IsCancellationRequested) {
                    foreach (var p in Process.GetProcessesByName("PING")) if (!before.Contains(p.Id)) lock (seen) seen.Add(p.Id);
                    Thread.Sleep(50);
                }
            });
            watcher.Start();
            Check.Throws<OperationCanceledException>(() =>
                Proc.Run(cmd, new[] { "/c", "ping -n 30 127.0.0.1" }, null, null, l => { }, cts.Token), "cancel throws");
            watcher.Join();
            timer.Dispose();
            Check.True(seen.Count > 0, "ping child was observed");
            Thread.Sleep(300);
            var alive = Process.GetProcessesByName("PING").Where(p => seen.Contains(p.Id)).ToList();
            Check.Equal(0, alive.Count, "ping children left");
        }
    }
}
