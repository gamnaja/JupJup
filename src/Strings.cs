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
        /// <summary>Every "tool is missing" message ends with this, so the window can offer the install button.</summary>
        public static string ClickInstallTools { get { return T("‘도구 설치’를 눌러줘.", "Click 'Install tools'."); } }
        public static string ToolMissing(string tool) { return T("필요한 도구(" + tool + ")가 없어. ", tool + " is missing. ") + ClickInstallTools; }
        public static string ToolsMissing { get { return T("필요한 도구가 없어. ", "Some tools are missing. ") + ClickInstallTools; } }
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
        public static readonly string[] AllShortcutFiles = { "줍줍.lnk", "JupJup.lnk" };
        public static string ShortcutDescription {
            get { return T("링크를 붙여넣으면 영상·소리·이미지를 원본 화질로 저장", "Paste a link to save video, audio or images at original quality"); }
        }
        public static string DefaultFolderName { get { return T("영상 백업", "JupJup"); } }

        // ---- main window ----
        public static string Close { get { return T("닫기", "Close"); } }
        public static string LoginConnect { get { return T("로그인 연결", "Sign-in"); } }
        public static string Paste { get { return T("붙여넣기", "Paste"); } }
        public static string LinkPlaceholder { get { return T("영상·이미지 링크를 붙여넣어 주세요", "Paste a video or image link"); } }
        public static string Link { get { return T("링크", "Link"); } }
        public static string ClickToChangeLink { get { return T("눌러서 링크 바꾸기", "Click to change the link"); } }
        public static string ModeVideo { get { return T("영상", "Video"); } }
        public static string ModeAudio { get { return T("소리", "Audio"); } }
        public static string Quality { get { return T("화질", "Quality"); } }
        public static string AudioFormat { get { return T("소리 형식", "Audio format"); } }
        public static string SelectAll { get { return T("전체 선택", "Select all"); } }
        public static string Cancel { get { return T("취소", "Cancel"); } }
        public static string PressCancelToStop { get { return T("작업을 끝내려면 ‘취소’를 눌러줘.", "To stop, click 'Cancel'."); } }
        public static string SaveTo(string name) { return T("📁 저장 위치: ", "📁 Save to: ") + name + " ▾"; }
        public static string NoLinkCopied { get { return T("복사한 링크가 없어. http 또는 https 링크를 복사해줘.", "No link copied. Copy an http or https link."); } }
        public static string ClipboardBusy { get { return T("클립보드를 열 수 없어. 다시 눌러줘.", "Couldn't open the clipboard. Try again."); } }
        public static string CheckingLink { get { return T("링크를 확인하고 있어…", "Checking the link…"); } }
        public static string InstallTools { get { return T("도구 설치", "Install tools"); } }
        public static string NeedsAttention { get { return T("확인이 필요해.", "Something needs a look."); } }
        public static string Mp3Detail { get { return T("어디서나 재생", "Plays anywhere"); } }
        public static string WavDetail { get { return T("무손실 · 용량 큼", "Lossless · large"); } }
        public static string Original { get { return T("원본 그대로", "Original"); } }
        public static string NoConversion { get { return T("변환 없음", "No conversion"); } }
        public static string PostKinds(int videos, int images) {
            if (Korean) return videos > 0 && images > 0 ? "영상 " + videos + " · 이미지 " + images : videos > 0 ? "영상 " + videos + "개" : "이미지 " + images + "장";
            return videos > 0 && images > 0 ? Count(videos, "video", "videos") + " · " + Count(images, "image", "images")
                 : videos > 0 ? Count(videos, "video", "videos") : Count(images, "image", "images");
        }
        public static string PostHeader(string site, string kinds) { return (site ?? Post) + T(" · 게시물 (", " · post (") + kinds + ")"; }
        public static string ItemTip(bool video, int index) { return (video ? T("영상 ", "Video ") : T("이미지 ", "Image ")) + index; }
        public static string Preparing { get { return T("준비하고 있어…", "Getting ready…"); } }
        public static string OpenFileLocation { get { return T("파일 위치 열기", "Show file"); } }
        public static string NewLink { get { return T("새 링크", "New link"); } }
        public static string SaveCancelled { get { return T("저장을 취소했어. 다시 누르면 이어서 받아.", "Save cancelled. Click again to resume."); } }
        public static string TimeLeft(string eta) { return T(" · 남은 시간 ", " · ") + eta + T("", " left"); }
        public static string Tidying { get { return T("파일을 정리하고 있어…", "Tidying up the file…"); } }
        public static string Verifying { get { return T("받은 파일을 확인하고 있어…", "Checking the downloaded file…"); } }
        public static string Downloading { get { return T("받고 있어…", "Downloading…"); } }
        public static string PickFolder { get { return T("저장할 폴더를 골라줘.", "Pick a folder to save to."); } }
        public static string InstallingTools { get { return T("도구를 설치하고 있어. 열린 설치 창에서 진행해줘.", "Installing tools. Follow the installer window that opened."); } }
        public static string ToolInstallFailed(string detail) { return T("도구 설치를 시작하지 못했어.\n", "Couldn't start installing tools.\n") + detail; }
        public static string Retry { get { return T("다시 설치", "Try again"); } }
        public static string ToolsInstalled { get { return T("도구 설치 완료!", "Tools installed!"); } }
        public static string CheckInstaller { get { return T("설치 창의 메시지를 확인해줘. 설치 후에도 안 되면 앱을 다시 열어줘.", "Check the installer window. If it still doesn't work, reopen the app."); } }
        public static string ToolsMissingList(string list) { return T("필요한 도구가 없어: ", "Missing tools: ") + list; }
        public static string InstallOffer { get { return T("줍줍을 설치할게. C:\\Program Files\\JupJup에 들어가고 바탕화면에 바로가기가 생겨.", "Install JupJup? It goes into C:\\Program Files\\JupJup and adds a desktop shortcut."); } }
        public static string JustRun { get { return T("그냥 실행", "Just run"); } }
        public static string Install { get { return T("설치하기", "Install"); } }
        public static string Installing { get { return T("설치하고 있어. 권한 확인 창이 뜨면 ‘예’를 눌러줘.", "Installing. When Windows asks for permission, click 'Yes'."); } }
        public static string InstallFailed(string detail) { return T("설치에 실패했어.\n", "Install failed.\n") + detail; }
        public static string InstallDeclined { get { return T("설치하지 않았어. 권한 확인 창에서 ‘예’를 눌러야 해.", "Not installed. You need to click 'Yes' when Windows asks for permission."); } }

        // ---- sign-in dialog ----
        public static string CookieIntro {
            get { return T("인스타그램처럼 로그인해야 받을 수 있는 곳을 위한 설정이야. 쿠키 내용은 앱이 복사하거나 다른 곳으로 보내지 않아.",
                           "For sites like Instagram that need you to sign in. The app never copies your cookies or sends them anywhere."); }
        }
        public static string NoConnection { get { return T("연결 안 함", "Don't connect"); } }
        public static string FromFirefox(bool installed) {
            return installed ? T("파이어폭스에서 가져오기", "Use Firefox cookies") : T("파이어폭스에서 가져오기 (파이어폭스가 없어)", "Use Firefox cookies (Firefox not found)");
        }
        public static string CookiesFile { get { return T("cookies.txt 파일 지정", "Use a cookies.txt file"); } }
        public static string Browse { get { return T("찾기", "Browse"); } }
        public static string AllFiles { get { return T("모든 파일", "All files"); } }
        public static string SaveSettings { get { return T("저장", "Save"); } }
        public static string CookiesFileMissing { get { return T("cookies.txt 파일을 찾을 수 없어.", "Can't find that cookies.txt file."); } }
    }
}
