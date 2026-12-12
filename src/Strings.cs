using System.Globalization;

namespace JupJup {
    /// <summary>
    /// Every piece of text the user sees, in Korean and English. The language follows the setting:
    /// auto (Korean Windows gets Korean, every other Windows language gets English), ko or en.
    /// </summary>
    internal static class Strings {
        public static bool Korean = IsKorean(CultureInfo.CurrentUICulture);

        public static bool IsKorean(CultureInfo c) { return c != null && c.TwoLetterISOLanguageName == "ko"; }

        /// <summary>language: "ko", "en", or anything else for auto.</summary>
        public static void Apply(string language) {
            Korean = language == "ko" || (language != "en" && IsKorean(CultureInfo.CurrentUICulture));
        }

        public static string T(string ko, string en) { return Korean ? ko : en; }

        public const string AppName = "JupJup";
        public static string Subtitle { get { return T("유튜브 다운로더", "YouTube downloader"); } }
        public static string WindowTitle { get { return AppName + " - " + Subtitle; } }

        // ---- state copy ----
        public static string Download { get { return T("다운로드", "Download"); } }
        public static string Saved { get { return T("저장했어요!", "Saved!"); } }
        public static string FellBack(int edge) {
            return T("지난번 화질이 없어서 " + edge + "p로 받았어요.", "The quality you picked last time wasn't available, so " + edge + "p was saved.");
        }

        // ---- quality list ----
        public static string BestQuality { get { return T("최고 화질", "Best quality"); } }
        public static string Compat(int edge) { return T("호환용 " + edge + "p", "Compatible " + edge + "p"); }
        public static string Auto { get { return T("자동", "Auto"); } }

        // ---- errors and notices ----
        public static string YouTubeOnly { get { return T("유튜브 링크만 받을 수 있어요.", "Only YouTube links are supported."); } }
        public static string Blocked {
            get { return T("유튜브가 이 영상을 내주지 않았어요. 비공개·연령 제한·멤버십 영상은 받을 수 없어요. 아니라면 잠시 뒤에 다시 해 주세요.",
                           "YouTube wouldn't provide this video. Private, age-restricted and members-only videos can't be saved. Otherwise, try again in a little while."); }
        }
        public static string FolderBadPath { get { return T("저장 폴더를 열 수 없어요. 폴더의 전체 경로를 골라 주세요.", "Can't open the save folder. Pick a full folder path."); } }
        public static string DriveMissing(string root) { return T(root + " 드라이브가 연결돼 있지 않아요.", "Drive " + root + " isn't connected."); }
        public static string FolderCantOpen(string detail) { return T("저장 폴더를 열 수 없어요. ", "Can't open the save folder. ") + detail; }
        public static string FolderGone { get { return T("저장 폴더를 찾을 수 없어요. 폴더를 다시 골라 주세요.", "The save folder can't be found. Pick it again."); } }
        public static string FolderNoWrite { get { return T("저장 폴더에 쓸 수 없어요. 다른 폴더를 골라 주세요.", "Can't write to the save folder. Pick another folder."); } }
        /// <summary>Every "tool is missing" message ends with this, so the window can offer the install button.</summary>
        public static string ClickInstallTools { get { return T("‘도구 설치’를 눌러 주세요.", "Click 'Install tools'."); } }
        public static string ToolMissing(string tool) { return T("필요한 도구(" + tool + ")가 없어요. ", tool + " is missing. ") + ClickInstallTools; }
        public static string ToolsMissing { get { return T("필요한 도구가 없어요. ", "Some tools are missing. ") + ClickInstallTools; } }
        public static string SaveFailed(string detail) { return T("저장하지 못했어요.\n", "Couldn't save.\n") + detail; }
        public static string ExitCode(int code) { return T("종료 코드 ", "Exit code ") + code; }
        public static string NoFinishedFile { get { return T("다 받은 파일을 찾을 수 없어요.", "Couldn't find the finished file."); } }
        public static string NoAudioInFile { get { return T("받은 파일에서 소리를 확인할 수 없어요.", "The downloaded file has no audio that can be read."); } }
        public static string NoVideoAudioInFile { get { return T("받은 파일에서 영상과 소리를 확인할 수 없어요.", "The downloaded file has no video and audio that can be read."); } }
        public static string WrongQuality(int edge, int w, int h) {
            return T("고른 화질은 " + edge + "p인데 받은 영상은 " + w + "x" + h + "예요. 저장하지 않았어요.",
                     "You picked " + edge + "p but the video came in at " + w + "x" + h + ". It wasn't saved.");
        }
        public static string FolderBusy { get { return T("다른 JupJup 창이 이 폴더에 저장하고 있어요. 끝난 뒤에 다시 눌러 주세요.", "Another JupJup window is saving to this folder. Try again when it's done."); } }
        public static string NoVideoFound { get { return T("이 링크에서 영상을 찾지 못했어요.", "Couldn't find a video at this link."); } }
        public static string NothingFound { get { return T("이 링크에서 받을 수 있는 걸 찾지 못했어요.", "Couldn't find anything to save at this link."); } }

        // ---- main window ----
        public static string Close { get { return T("닫기", "Close"); } }
        public static string Settings { get { return T("설정", "Settings"); } }
        public static string Paste { get { return T("붙여넣기", "Paste"); } }
        public static string LinkPlaceholder { get { return T("유튜브 링크를 붙여넣어 주세요", "Paste a YouTube link"); } }
        public static string Link { get { return T("링크", "Link"); } }
        public static string ClickToChangeLink { get { return T("눌러서 링크 바꾸기", "Click to change the link"); } }
        public static string ModeVideo { get { return T("영상", "Video"); } }
        public static string ModeAudio { get { return T("소리", "Audio"); } }
        public static string Quality { get { return T("화질", "Quality"); } }
        public static string AudioFormat { get { return T("소리 형식", "Audio format"); } }
        public static string Cancel { get { return T("취소", "Cancel"); } }
        public static string PressCancelToStop { get { return T("작업을 멈추려면 ‘취소’를 눌러 주세요.", "To stop, click 'Cancel'."); } }
        public static string SaveTo(string name) { return T("📁 저장 위치: ", "📁 Save to: ") + name + " ▾"; }
        public static string FolderNotSet { get { return T("정해지지 않음", "not set"); } }
        public static string ChooseFolderFirst { get { return T("먼저 저장 폴더를 골라 주세요.", "First, pick a folder to save to."); } }
        public static string ChooseFolder { get { return T("폴더 고르기", "Pick folder"); } }
        public static string NoLinkCopied { get { return T("복사한 링크가 없어요. 유튜브 링크를 복사해 주세요.", "No link copied. Copy a YouTube link."); } }
        public static string ClipboardBusy { get { return T("클립보드를 열 수 없어요. 다시 눌러 주세요.", "Couldn't open the clipboard. Try again."); } }
        public static string CheckingLink { get { return T("링크를 확인하고 있어요…", "Checking the link…"); } }
        public static string InstallTools { get { return T("도구 설치", "Install tools"); } }
        public static string NeedsAttention { get { return T("확인이 필요해요.", "Something needs a look."); } }
        public static string Mp3Detail { get { return T("어디서나 재생", "Plays anywhere"); } }
        public static string WavDetail { get { return T("무손실 · 용량 큼", "Lossless · large"); } }
        public static string Original { get { return T("원본 그대로", "Original"); } }
        public static string NoConversion { get { return T("변환 없음", "No conversion"); } }
        public static string Preparing { get { return T("준비하고 있어요…", "Getting ready…"); } }
        public static string OpenFileLocation { get { return T("파일 위치 열기", "Show file"); } }
        public static string NewLink { get { return T("새 링크", "New link"); } }
        public static string SaveCancelled { get { return T("저장을 취소했어요. 다운로드를 다시 누르면 이어서 받아요.", "Download cancelled. Click Download again to resume."); } }
        public static string TimeLeft(string eta) { return T(" · 남은 시간 ", " · ") + eta + T("", " left"); }
        public static string Tidying { get { return T("파일을 정리하고 있어요…", "Tidying up the file…"); } }
        public static string Verifying { get { return T("받은 파일을 확인하고 있어요…", "Checking the downloaded file…"); } }
        public static string Downloading { get { return T("받고 있어요…", "Downloading…"); } }
        public static string PickFolder { get { return T("영상과 소리를 저장할 폴더를 골라 주세요.", "Pick the folder to save videos and audio to."); } }
        public static string InstallingTools { get { return T("도구를 설치하고 있어요. 몇 분 걸릴 수 있어요.", "Installing tools. This can take a few minutes."); } }
        public static string InstallingStep(int i, int n, string name) { return T("도구를 설치하고 있어요 (", "Installing tools (") + i + "/" + n + "): " + name + "…"; }
        public static string WingetMissing { get { return T("이 PC에 winget(앱 설치 관리자)이 없어서 도구를 설치할 수 없어요. Microsoft Store에서 '앱 설치 관리자'를 설치한 뒤 다시 해 주세요.", "winget (App Installer) isn't available on this PC, so the tools can't be installed. Install \"App Installer\" from the Microsoft Store, then try again."); } }
        public static string ToolInstallFailed(string detail) { return T("도구 설치를 시작하지 못했어요.\n", "Couldn't start installing tools.\n") + detail; }
        public static string Retry { get { return T("다시 설치", "Try again"); } }
        public static string ToolsInstalled { get { return T("도구 설치를 마쳤어요!", "Tools installed!"); } }
        public static string ToolsNotInstalled { get { return T("도구를 다 설치하지 못했어요. 인터넷 연결을 확인하고 다시 해 주세요. 그래도 안 되면 앱을 다시 열어 주세요.", "Some tools couldn't be installed. Check your internet connection and try again. If it still doesn't work, reopen the app."); } }
        public static string ToolsMissingList(string list) { return T("필요한 도구가 없어요: ", "Missing tools: ") + list; }

        // ---- trim panel ----
        public static string Trim { get { return T("구간 편집", "Trim"); } }
        public static string TrimTip { get { return T("원하는 구간만 받기", "Save only a part"); } }
        public static string TrimCloseTip { get { return T("구간 편집 닫기 · 전체 받기", "Close trim · save the whole video"); } }
        public static string PlayPart { get { return T("구간 재생", "Play part"); } }
        public static string Pause { get { return T("멈춤", "Pause"); } }
        public static string StartTime { get { return T("시작", "Start"); } }
        public static string EndTime { get { return T("끝", "End"); } }
        public static string PartLength(string length) { return T("길이 ", "Length ") + length; }
        public static string Timeline { get { return T("구간 타임라인", "Section timeline"); } }
        public static string KeyframeNote { get { return T("빠르게 자르느라 시작이 몇 초 앞당겨질 수 있어요.", "Cut fast, so the part can start a few seconds early."); } }
        public static string PreparingPreview { get { return T("미리보기를 준비하고 있어요…", "Preparing the preview…"); } }
        public static string PreviewFailed(string detail) {
            return T("미리보기를 열지 못했어요. 다운로드는 그대로 할 수 있어요.\n", "Couldn't open the preview. You can still download.\n") + detail;
        }
        public static string Crashed(string message, string where, string logPath) {
            return T("예상하지 못한 오류가 났어요.\n", "Something unexpected went wrong.\n") + ErrorDetails(message, where, logPath);
        }
        /// <summary>The message, where it happened and where the full details were written.</summary>
        public static string ErrorDetails(string message, string where, string logPath) {
            return message
                + (string.IsNullOrEmpty(where) ? "" : "\n" + where)
                + (string.IsNullOrEmpty(logPath) ? "" : T("\n자세한 내용: ", "\nDetails: ") + logPath);
        }
        public static string PreviewOutside {
            get { return T("미리보기를 이 PC의 동영상 플레이어로 열었어요. 창 안에서 재생하려면 Windows Media Player가 있어야 해요.",
                           "Opened the preview in this PC's video player. Playing inside the window needs Windows Media Player."); }
        }
        public static string BadTime { get { return T("시간은 1:30이나 1:02:30처럼 적어 주세요.", "Type a time like 1:30 or 1:02:30."); } }

        // ---- settings window ----
        public static string Language { get { return T("언어", "Language"); } }
        public static string LanguageAuto { get { return T("자동 (윈도우 언어)", "Automatic (Windows language)"); } }
        public const string LanguageKorean = "한국어";
        public const string LanguageEnglish = "English";
        public static string SaveSettings { get { return T("저장", "Save"); } }
    }
}
