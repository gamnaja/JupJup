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

        public static void Messages_Korean_Polite() {
            Lang.With(true, () => {
                var s = Samples();
                Check.Equal("저장 폴더를 열 수 없어요. 폴더의 전체 경로를 골라 주세요.", s[0], "folder");
                Check.Equal("필요한 도구(no-such-tool-xyz)가 없어요. ‘도구 설치’를 눌러 주세요.", s[1], "tool");
                Check.Equal("저장하지 못했어요.\n종료 코드 3", s[3], "exit code");
            });
        }

        public static void Messages_Blocked_Exact() {
            var private1 = new List<string> { "ERROR: [youtube] X: Private video. Sign in if you've been granted access to this video" };
            Lang.With(true, () => {
                Check.Equal("유튜브가 이 영상을 내주지 않았어요. 비공개·연령 제한·멤버십 영상은 받을 수 없어요. 아니라면 잠시 뒤에 다시 해 주세요.", Strings.Blocked, "ko text");
                Check.Equal(Strings.Blocked, Downloader.FailureMessage(private1, 1), "ko from save");
            });
            Lang.With(false, () => {
                Check.Equal("YouTube wouldn't provide this video. Private, age-restricted and members-only videos can't be saved. Otherwise, try again in a little while.", Strings.Blocked, "en text");
                Check.Equal(Strings.Blocked, Downloader.FailureMessage(private1, 1), "en from save");
            });
        }

        public static void Strings_KoreanCopy_HasNoBanmal() {
            // Polite 해요체 throughout: no sentence ends in the old casual forms.
            var casual = new Regex(@"(없어|해줘|눌러줘|골라줘|받았어|했어|있어|못했어|않았어|야|아)[.!]");
            var hits = new List<string>();
            foreach (Match m in Regex.Matches(File.ReadAllText(Path.Combine("src", "Strings.cs"), Encoding.UTF8), "T\\(\"((?:[^\"\\\\]|\\\\.)*)\""))
                if (casual.IsMatch(m.Groups[1].Value)) hits.Add(m.Groups[1].Value);
            Check.True(hits.Count == 0, "casual Korean copy:\n" + string.Join("\n", hits));
        }

        public static void Source_NoRemovedFeatures() {
            var hits = new List<string>();
            foreach (var f in Directory.GetFiles("src", "*.cs").Concat(Directory.GetFiles("ui")))
                foreach (var word in new[] { "gallery", "CookieOptions", "CookieDialog", "Installer.", "class Installer", "BackupIndex", "jupjup-index" })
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
