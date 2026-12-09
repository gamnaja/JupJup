using System.Collections.Generic;

namespace JupJup {
    internal sealed class QualityOption {
        public string Key;            // best | {edge} | {edge}-60 | {edge}-hdr | compat
        public string Label;          // 최고 화질 | 1080p | 1080p 60 | 2160p HDR | 호환용 1080p
        public string Detail;         // 2160p · AV1 | VP9 | H.264
        public string VideoFormatId;
        public int ShortEdge;
        public int Fps;
        public bool IsHdr;
        public bool IsCompat;
        public string Codec;          // AV1 | VP9 | H.264 ...
        public override string ToString() { return Label; }
    }

    internal sealed class MediaItem {
        public string Kind;           // video | image
        public string Url;
        public string ThumbnailUrl;
        public string Id;
        public string Extension;
        public int Index;
        public bool Selected;
        public MediaItem() { Selected = true; }
    }

    internal enum LinkKind { Video, Images, Mixed, Error }

    internal sealed class SaveRequest {
        public LinkInfo Info;
        public string Folder;
        public string Mode;           // video | audio | items
        public QualityOption Quality;
        public string AudioFormat;    // mp3 | wav | original
        public CookieOptions Cookies = new CookieOptions();
    }

    internal sealed class SavedFile {
        public string Path;
        public string Kind;           // video | audio | image
        public int Width;
        public int Height;
        public string Codec;          // AV1 | VP9 | H.264 | MP3 | WAV | Opus ...
        public long Bytes;
    }

    internal sealed class SaveResult {
        public List<SavedFile> Files = new List<SavedFile>();
        public bool QualityFellBack;
        public bool IndexFailed;      // media saved, but .jupjup-index.json could not be written
    }

    internal sealed class Progress {
        public double Percent = -1;   // -1 = unknown
        public string Speed;
        public string Eta;
        public string Phase;          // lookup | download | process | verify
    }

    /// <summary>Login connection. Only the path or the browser name is passed on; cookie content is never read here.</summary>
    internal sealed class CookieOptions {
        public string CookiesFile;
        public bool FromFirefox;
        public List<string> YtDlpArgs() { return Args(); }
        public List<string> GalleryDlArgs() { return Args(); }
        private List<string> Args() {
            if (!string.IsNullOrEmpty(CookiesFile)) return new List<string> { "--cookies", CookiesFile };
            if (FromFirefox) return new List<string> { "--cookies-from-browser", "firefox" };
            return new List<string>();
        }
    }

    internal sealed class LinkInfo {
        public LinkKind Kind;
        public string Url;
        public string Id;
        public string Title;
        public string Site;
        public double DurationSec;
        public string ThumbnailUrl;
        public List<QualityOption> Qualities = new List<QualityOption>();
        public List<MediaItem> Items = new List<MediaItem>();
        public string Error;
        public string AudioFormatId;
        public string AudioCodec;
        public bool NeedsLogin;
    }
}
