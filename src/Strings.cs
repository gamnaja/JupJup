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

        public static string AppName { get { return T("줍줍", "JupJup"); } }

        // ---- state copy ----
        public static string Save { get { return T("줍기", "Save"); } }
        public static string Saved { get { return T("주웠어!", "Saved!"); } }
        public static string FellBack(int edge) {
            return T("기억한 화질이 없어서 " + edge + "p로 받았어.", "The quality you picked last time wasn't available, so I saved " + edge + "p.");
        }

        // ---- quality list ----
        public static string BestQuality { get { return T("최고 화질", "Best quality"); } }
        public static string Compat(int edge) { return T("호환용 " + edge + "p", "Compatible " + edge + "p"); }
        public static string Auto { get { return T("자동", "Auto"); } }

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
        public static string NoAudioInFile { get { return T("받은 파일에서 소리를 확인할 수 없어.", "The downloaded file has no audio I can read."); } }
        public static string NoVideoAudioInFile { get { return T("받은 파일에서 영상과 소리를 확인할 수 없어.", "The downloaded file has no video and audio I can read."); } }
        public static string WrongQuality(int edge, int w, int h) {
            return T("고른 화질은 " + edge + "p인데 받은 영상은 " + w + "x" + h + "야. 저장하지 않았어.",
                     "You picked " + edge + "p but the video came in at " + w + "x" + h + ". I didn't save it.");
        }
        public static string FolderBusy { get { return T("다른 줍줍 창이 이 폴더에 저장하고 있어. 끝난 뒤에 다시 눌러줘.", "Another JupJup window is saving to this folder. Try again when it's done."); } }
        public static string NoVideoFound { get { return T("이 링크에서 영상을 찾지 못했어.", "Couldn't find a video at this link."); } }
        public static string NothingFound { get { return T("이 링크에서 받을 수 있는 걸 찾지 못했어.", "Couldn't find anything to save at this link."); } }

        // ---- names ----
        public static string DefaultFolderName { get { return T("영상 백업", "JupJup"); } }

        // ---- main window ----
        public static string Close { get { return T("닫기", "Close"); } }
        public static string Settings { get { return T("설정", "Settings"); } }
        public static string Paste { get { return T("붙여넣기", "Paste"); } }
        public static string LinkPlaceholder { get { return T("영상·이미지 링크를 붙여넣어 주세요", "Paste a video or image link"); } }
        public static string Link { get { return T("링크", "Link"); } }
        public static string ClickToChangeLink { get { return T("눌러서 링크 바꾸기", "Click to change the link"); } }
        public static string ModeVideo { get { return T("영상", "Video"); } }
        public static string ModeAudio { get { return T("소리", "Audio"); } }
        public static string Quality { get { return T("화질", "Quality"); } }
        public static string AudioFormat { get { return T("소리 형식", "Audio format"); } }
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
        public static string CheckInstallWindow { get { return T("설치 창의 메시지를 확인해줘. 설치 후에도 안 되면 앱을 다시 열어줘.", "Check the installer window. If it still doesn't work, reopen the app."); } }
        public static string ToolsMissingList(string list) { return T("필요한 도구가 없어: ", "Missing tools: ") + list; }
    }
}
