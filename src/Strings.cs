using System.Globalization;

namespace JupJup {
    /// <summary>
    /// Every piece of text the user sees, in Korean and English. Korean Windows gets Korean, every other
    /// Windows language gets English. The choice is made once at start-up.
    /// </summary>
    internal static class Strings {
        public static bool Korean = IsKorean(CultureInfo.CurrentUICulture);

        public static bool IsKorean(CultureInfo c) { return c != null && c.TwoLetterISOLanguageName == "ko"; }

        public static string T(string ko, string en) { return Korean ? ko : en; }

        private static string Count(int n, string one, string many) { return n + " " + (n == 1 ? one : many); }

        public static string AppName { get { return T("줍줍", "JupJup"); } }

        // ---- state copy (UiText, Downloader.ItemsSummary) ----
        public static string Save { get { return T("줍기", "Save"); } }
        public static string SaveItems(int n, bool mixed) {
            return Korean ? n + (mixed ? "개 줍기" : "장 줍기") : "Save " + (mixed ? Count(n, "item", "items") : Count(n, "image", "images"));
        }
        public static string Saved { get { return T("주웠어!", "Saved!"); } }
        public static string FellBack(int edge) {
            return T("기억한 화질이 없어서 " + edge + "p로 받았어.", "The quality you picked last time wasn't available, so I saved " + edge + "p.");
        }
        public static string IndexFailed { get { return T("기록 파일(.jupjup-index.json)은 남기지 못했어.", "Couldn't write the log file (.jupjup-index.json)."); } }
        public static string Images(int n) { return Korean ? "이미지 " + n + "장" : Count(n, "image", "images"); }
        public static string Videos(int n) { return Korean ? "영상 " + n + "개" : Count(n, "video", "videos"); }
        public static string Mixed(int total, int videos, int images) {
            return Korean ? total + "개 · 영상 " + videos + " · 이미지 " + images
                          : Count(total, "item", "items") + " · " + Count(videos, "video", "videos") + " · " + Count(images, "image", "images");
        }

        // ---- quality list ----
        public static string BestQuality { get { return T("최고 화질", "Best quality"); } }
        public static string Compat(int edge) { return T("호환용 " + edge + "p", "Compatible " + edge + "p"); }
        public static string Auto { get { return T("자동", "Auto"); } }
        public static string Post { get { return T("게시물", "Post"); } }

        // ---- errors and notices ----
        public static string FolderBadPath { get { return T("저장 폴더를 열 수 없어. 폴더의 전체 경로를 골라줘.", "Can't open the save folder. Pick a full folder path."); } }
        public static string DriveMissing(string root) { return T(root + " 드라이브가 연결돼 있지 않아.", "Drive " + root + " isn't connected."); }
        public static string FolderCantOpen(string detail) { return T("저장 폴더를 열 수 없어. " + detail, "Can't open the save folder. " + detail); }
        public static string FolderNoWrite { get { return T("저장 폴더를 열 수 없어. 쓰기 권한이 없어.", "Can't open the save folder. You don't have permission to write there."); } }
        public static string ToolMissing(string tool) { return T("필요한 도구(" + tool + ")가 없어. ‘도구 설치’를 눌러줘.", tool + " is missing. Click 'Install tools'."); }
        public static string ToolsMissing { get { return T("필요한 도구가 없어. ‘도구 설치’를 눌러줘.", "Some tools are missing. Click 'Install tools'."); } }
        public static string NeedsLogin { get { return T("로그인 연결이 필요해. ⚙에서 연결해줘.", "This site needs you to sign in. Connect it in ⚙."); } }
        public static string SaveFailed(string detail) { return T("저장에 실패했어.\n", "Couldn't save.\n") + detail; }
        public static string ExitCode(int code) { return T("종료 코드 ", "Exit code ") + code; }
        public static string NoFinishedFile { get { return T("완료된 파일을 확인할 수 없어.", "Couldn't find the finished file."); } }
        public static string NoReceivedFile { get { return T("받은 파일을 찾지 못했어.", "Couldn't find the downloaded files."); } }
        public static string NoAudioInFile { get { return T("받은 파일에서 소리를 확인할 수 없어.", "The downloaded file has no audio I can read."); } }
        public static string NoVideoAudioInFile { get { return T("받은 파일에서 영상과 소리를 확인할 수 없어.", "The downloaded file has no video and audio I can read."); } }
        public static string WrongQuality(int edge, int w, int h) {
            return T("고른 화질은 " + edge + "p인데 받은 영상은 " + w + "x" + h + "야. 저장하지 않았어.",
                     "You picked " + edge + "p but the video came in at " + w + "x" + h + ". I didn't save it.");
        }
        public static string NothingSelected { get { return T("고른 항목이 없어.", "Nothing is selected."); } }
        public static string FolderBusy { get { return T("다른 줍줍 창이 이 폴더에 저장하고 있어. 끝난 뒤에 다시 눌러줘.", "Another JupJup window is saving to this folder. Try again when it's done."); } }
        public static string NoVideoFound { get { return T("이 링크에서 영상을 찾지 못했어.", "Couldn't find a video at this link."); } }
        public static string NothingToSave { get { return T("이 링크에서 받을 수 있는 게 없어.", "There's nothing to save at this link."); } }
        public static string NothingFound { get { return T("이 링크에서 받을 수 있는 걸 찾지 못했어.", "Couldn't find anything to save at this link."); } }

        // ---- install and names ----
        public static string ShortcutFile { get { return AppName + ".lnk"; } }
        public static string ShortcutDescription {
            get { return T("링크를 붙여넣으면 영상·소리·이미지를 원본 화질로 저장", "Paste a link to save video, audio or images at original quality"); }
        }
        public static string DefaultFolderName { get { return T("영상 백업", "JupJup"); } }
    }
}
