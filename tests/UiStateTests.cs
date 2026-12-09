namespace JupJup.Tests {
    public static class UiStateTests {
        public static void SaveButton_Cases() {
            Lang.With(true, () => {
                Check.Equal("줍기", UiText.SaveButton(UiState.Video, 0, false), "video");
                Check.Equal("줍기", UiText.SaveButton(UiState.Audio, 0, false), "audio");
                Check.Equal("3장 줍기", UiText.SaveButton(UiState.Items, 3, false), "images");
                Check.Equal("4개 줍기", UiText.SaveButton(UiState.Items, 4, true), "mixed");
                Check.Equal("줍기", UiText.SaveButton(UiState.Items, 0, false), "none selected");
            });
        }

        public static void SaveButton_English() {
            Lang.With(false, () => {
                Check.Equal("Save", UiText.SaveButton(UiState.Video, 0, false), "video");
                Check.Equal("Save", UiText.SaveButton(UiState.Audio, 0, false), "audio");
                Check.Equal("Save 3 images", UiText.SaveButton(UiState.Items, 3, false), "images");
                Check.Equal("Save 1 image", UiText.SaveButton(UiState.Items, 1, false), "one image");
                Check.Equal("Save 4 items", UiText.SaveButton(UiState.Items, 4, true), "mixed");
                Check.Equal("Save", UiText.SaveButton(UiState.Items, 0, false), "none selected");
            });
        }

        private static SaveResult Video(int w, int h, string codec, long bytes, bool fellBack = false) {
            var r = new SaveResult { QualityFellBack = fellBack };
            r.Files.Add(new SavedFile { Kind = "video", Width = w, Height = h, Codec = codec, Bytes = bytes });
            return r;
        }

        public static void Done_Video() {
            Lang.With(true, () => Check.Equal("주웠어! · 2160p AV1 · 412MB", UiText.Done(Video(3840, 2160, "AV1", 432013312), "video"), "video done"));
            Lang.With(false, () => Check.Equal("Saved! · 2160p AV1 · 412MB", UiText.Done(Video(3840, 2160, "AV1", 432013312), "video"), "video done en"));
        }

        public static void Done_Audio_And_Items() {
            var a = new SaveResult(); a.Files.Add(new SavedFile { Kind = "audio", Codec = "MP3", Bytes = 5 * 1048576 });
            var i = new SaveResult(); i.Files.Add(new SavedFile { Kind = "image" }); i.Files.Add(new SavedFile { Kind = "image" });
            Lang.With(true, () => {
                Check.Equal("주웠어! · MP3 · 5MB", UiText.Done(a, "audio"), "audio done");
                Check.Equal("주웠어! · 이미지 2장", UiText.Done(i, "items"), "items done");
            });
            Lang.With(false, () => {
                Check.Equal("Saved! · MP3 · 5MB", UiText.Done(a, "audio"), "audio done en");
                Check.Equal("Saved! · 2 images", UiText.Done(i, "items"), "items done en");
            });
        }

        public static void Done_FellBack_AddsNote() {
            Lang.With(true, () => Check.Equal("주웠어! · 720p VP9 · 10MB\n기억한 화질이 없어서 720p로 받았어.",
                UiText.Done(Video(1280, 720, "VP9", 10 * 1048576, true), "video"), "fallback note"));
            Lang.With(false, () => Check.Equal("Saved! · 720p VP9 · 10MB\nThe quality you picked last time wasn't available, so I saved 720p.",
                UiText.Done(Video(1280, 720, "VP9", 10 * 1048576, true), "video"), "fallback note en"));
        }

        public static void Done_IndexFailed_English() {
            var r = Video(1280, 720, "VP9", 10 * 1048576); r.IndexFailed = true;
            Lang.With(false, () => Check.Equal("Saved! · 720p VP9 · 10MB\nCouldn't write the log file (.jupjup-index.json).", UiText.Done(r, "video"), "index failed en"));
        }

        private static SaveResult Items(int videos, int images) {
            var r = new SaveResult();
            for (int n = 0; n < videos; n++) r.Files.Add(new SavedFile { Kind = "video" });
            for (int n = 0; n < images; n++) r.Files.Add(new SavedFile { Kind = "image" });
            return r;
        }

        public static void ItemsSummary_English() {
            Lang.With(false, () => {
                Check.Equal("1 image", Downloader.ItemsSummary(Items(0, 1)), "one image");
                Check.Equal("3 videos", Downloader.ItemsSummary(Items(3, 0)), "videos");
                Check.Equal("5 items · 2 videos · 3 images", Downloader.ItemsSummary(Items(2, 3)), "mixed");
                Check.Equal("2 items · 1 video · 1 image", Downloader.ItemsSummary(Items(1, 1)), "singular mixed");
            });
        }

        public static void Size_Units() {
            Check.Equal("850KB", UiText.Size(850 * 1024), "KB");
            Check.Equal("412MB", UiText.Size(432013312), "MB");
            Check.Equal("1.2GB", UiText.Size(1288490189), "GB");
            Check.Equal("0KB", UiText.Size(0), "zero");
        }
    }
}
