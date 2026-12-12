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

    internal enum LinkKind { Video, Error }

    internal sealed class SaveRequest {
        public LinkInfo Info;
        public string Folder;
        public string Mode;           // video | audio
        public QualityOption Quality;
        public string AudioFormat;    // mp3 | wav | original
        public SectionRange Section;  // null = the whole video
    }

    internal sealed class SectionRange {
        public double Start;          // seconds
        public double End;
    }

    internal sealed class SavedFile {
        public string Path;
        public string Kind;           // video | audio
        public int Width;
        public int Height;
        public string Codec;          // AV1 | VP9 | H.264 | MP3 | WAV | Opus ...
        public long Bytes;
    }

    internal sealed class SaveResult {
        public List<SavedFile> Files = new List<SavedFile>();
        public bool QualityFellBack;
        public SectionRange Section;  // the part that was saved, null for the whole video
    }

    internal sealed class Progress {
        public double Percent = -1;   // -1 = unknown
        public string Speed;
        public string Eta;
        public string Phase;          // lookup | download | process | verify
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
        public string Error;
        public string AudioFormatId;
        public string AudioCodec;
        public string PreviewUrl;     // muxed low-quality H.264+AAC stream, null if YouTube gave none
        public Storyboard Storyboard; // seek preview images, null if none
    }
}
