using System;
using System.IO;
using System.Linq;

namespace JupJup.Tests {
    /// <summary>Regression tests for the public-release review.</summary>
    public static class FinalReviewTests {
        private static string TempDir() {
            string d = Path.Combine(Path.GetTempPath(), "jupjup-final-" + Guid.NewGuid().ToString("N"));
            Directory.CreateDirectory(d); return d;
        }

        public static void PrepareFolder_LeavesNothingInSaveFolder() {
            string d = TempDir();
            try {
                string work = Downloader.PrepareFolder(d);
                Check.True(Directory.GetFileSystemEntries(d).Length == 0, "save folder stays untouched: " + string.Join(", ", Directory.GetFileSystemEntries(d)));
                Check.True(!work.StartsWith(d, StringComparison.OrdinalIgnoreCase), "partial files live outside the save folder: " + work);
                string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
                Check.True(work.StartsWith(Path.Combine(local, "JupJup"), StringComparison.OrdinalIgnoreCase), "under LOCALAPPDATA JupJup: " + work);
                Check.Equal(work, Downloader.PrepareFolder(d), "same folder -> same partial dir (resume works)");
                Downloader.TryRemoveEmpty(work);
            } finally { Directory.Delete(d, true); }
        }

        public static void PrepareFolder_DeletedFolder_IsFolderProblem() {
            string d = Path.Combine(Path.GetTempPath(), "jupjup-gone-" + Guid.NewGuid().ToString("N"));
            Check.Throws<FolderProblem>(() => Downloader.PrepareFolder(d), "folder that no longer exists");
            Check.True(!Directory.Exists(d), "not recreated");
        }

        public static void QualityLabels_FollowLanguage() {
            var best = new QualityOption { Key = "best", Label = "최고 화질", Detail = "2160p · AV1", VideoFormatId = "1", ShortEdge = 2160 };
            var compat = new QualityOption { Key = "compat", Label = "호환용 1080p", Detail = "H.264", ShortEdge = 1080, IsCompat = true };
            var auto = new QualityOption { Key = "best", Label = "최고 화질", Detail = "자동" };
            var plain = new QualityOption { Key = "1440", Label = "1440p", Detail = "VP9", ShortEdge = 1440 };
            Lang.With(false, () => {
                Check.Equal("Best quality", UiText.QualityLabel(best), "best");
                Check.Equal("2160p · AV1", UiText.QualityDetail(best), "best detail");
                Check.Equal("Compatible 1080p", UiText.QualityLabel(compat), "compat");
                Check.Equal("Auto", UiText.QualityDetail(auto), "auto detail");
                Check.Equal("1440p", UiText.QualityLabel(plain), "plain");
            });
            Lang.With(true, () => Check.Equal("최고 화질", UiText.QualityLabel(best), "ko best"));
        }
    }
}
