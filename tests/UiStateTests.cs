namespace JupJup.Tests {
    public static class UiStateTests {
        public static void SaveButton_Cases() {
            Check.Equal("줍기", UiText.SaveButton(UiState.Video, 0, false), "video");
            Check.Equal("줍기", UiText.SaveButton(UiState.Audio, 0, false), "audio");
            Check.Equal("3장 줍기", UiText.SaveButton(UiState.Items, 3, false), "images");
            Check.Equal("4개 줍기", UiText.SaveButton(UiState.Items, 4, true), "mixed");
            Check.Equal("줍기", UiText.SaveButton(UiState.Items, 0, false), "none selected");
        }

        public static void Done_Video() {
            var r = new SaveResult();
            r.Files.Add(new SavedFile { Kind = "video", Width = 3840, Height = 2160, Codec = "AV1", Bytes = 432013312 });
            Check.Equal("주웠어! · 2160p AV1 · 412MB", UiText.Done(r, "video"), "video done");
        }

        public static void Done_Audio_And_Items() {
            var a = new SaveResult(); a.Files.Add(new SavedFile { Kind = "audio", Codec = "MP3", Bytes = 5 * 1048576 });
            Check.Equal("주웠어! · MP3 · 5MB", UiText.Done(a, "audio"), "audio done");
            var i = new SaveResult(); i.Files.Add(new SavedFile { Kind = "image" }); i.Files.Add(new SavedFile { Kind = "image" });
            Check.Equal("주웠어! · 이미지 2장", UiText.Done(i, "items"), "items done");
        }

        public static void Done_FellBack_AddsNote() {
            var r = new SaveResult { QualityFellBack = true };
            r.Files.Add(new SavedFile { Kind = "video", Width = 1280, Height = 720, Codec = "VP9", Bytes = 10 * 1048576 });
            Check.Equal("주웠어! · 720p VP9 · 10MB\n기억한 화질이 없어서 720p로 받았어.", UiText.Done(r, "video"), "fallback note");
        }

        public static void Size_Units() {
            Check.Equal("850KB", UiText.Size(850 * 1024), "KB");
            Check.Equal("412MB", UiText.Size(432013312), "MB");
            Check.Equal("1.2GB", UiText.Size(1288490189), "GB");
            Check.Equal("0KB", UiText.Size(0), "zero");
        }
    }
}
