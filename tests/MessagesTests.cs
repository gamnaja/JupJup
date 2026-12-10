using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using System.Text.RegularExpressions;

namespace JupJup.Tests {
    public static class MessagesTests {
        private static bool HasHangul(string s) { return s.Any(c => c >= '가' && c <= '힣'); }

        private static string Thrown(Action a) {
            try { a(); } catch (Exception ex) { return ex.Message; }
            throw new CheckFailed("did not throw");
        }

        private static List<string> Samples() {
            return new List<string> {
                Thrown(() => Downloader.PrepareFolder("relative")),
                Thrown(() => Downloader.Require("no-such-tool-xyz")),
                Downloader.FailureMessage(new List<string> { "ERROR: This video is private" }, 1),
                Downloader.FailureMessage(new List<string>(), 3)
            };
        }

        public static void Messages_English_HaveNoHangul() {
            Lang.With(false, () => {
                foreach (var m in Samples()) Check.True(!HasHangul(m), "hangul in English message: " + m);
            });
        }

        public static void Messages_Korean_Unchanged() {
            Lang.With(true, () => {
                var s = Samples();
                Check.Equal("저장 폴더를 열 수 없어. 폴더의 전체 경로를 골라줘.", s[0], "folder");
                Check.Equal("필요한 도구(no-such-tool-xyz)가 없어. ‘도구 설치’를 눌러줘.", s[1], "tool");
                Check.Equal("로그인 연결이 필요해. ⚙에서 연결해줘.", s[2], "login");
                Check.Equal("저장에 실패했어.\n종료 코드 3", s[3], "exit code");
            });
        }

        public static void Source_NoRemovedFeatures() {
            var hits = new List<string>();
            foreach (var f in Directory.GetFiles("src", "*.cs").Concat(Directory.GetFiles("ui")))
                foreach (var word in new[] { "gallery", "CookieOptions", "CookieDialog", "Installer", "BackupIndex", "jupjup-index" })
                    if (File.ReadAllText(f, Encoding.UTF8).IndexOf(word, StringComparison.Ordinal) >= 0) hits.Add(Path.GetFileName(f) + ": " + word);
            Check.True(hits.Count == 0, "removed features still referenced:\n" + string.Join("\n", hits));
        }

        public static void Source_NoHangulOutsideStrings() {
            var hits = new List<string>();
            foreach (var f in Directory.GetFiles("src", "*.cs").Where(f => Path.GetFileName(f) != "Strings.cs")) {
                var lines = File.ReadAllLines(f, Encoding.UTF8);
                for (int i = 0; i < lines.Length; i++) {
                    string code = Regex.Replace(lines[i], @"//.*$", "");           // drop line comments
                    foreach (Match m in Regex.Matches(code, "\"(?:[^\"\\\\]|\\\\.)*\""))
                        if (HasHangul(m.Value)) hits.Add(Path.GetFileName(f) + ":" + (i + 1) + ": " + m.Value);
                }
            }
            Check.True(hits.Count == 0, "hangul literals outside Strings.cs:\n" + string.Join("\n", hits));
        }
    }
}
