using System;
using System.IO;
using System.Security.Cryptography;
using System.Text;
using System.Threading;

namespace JupJup {
    /// <summary>One save at a time per folder, across windows. Dispose on the acquiring thread.</summary>
    internal sealed class FolderLock : IDisposable {
        private Mutex mutex;
        private FolderLock(Mutex m) { mutex = m; }

        public static FolderLock Acquire(string folder) {
            string key = Path.GetFullPath(folder).TrimEnd('\\').ToUpperInvariant();
            string hash;
            using (var sha = SHA1.Create()) hash = BitConverter.ToString(sha.ComputeHash(Encoding.UTF8.GetBytes(key))).Replace("-", "");
            var m = new Mutex(false, @"Local\JupJup-folder-" + hash);
            bool owned;
            try { owned = m.WaitOne(0); } catch (AbandonedMutexException) { owned = true; }
            if (!owned) { m.Dispose(); throw new InvalidOperationException("다른 줍줍 창이 이 폴더에 저장하고 있어. 끝난 뒤에 다시 눌러줘."); }
            return new FolderLock(m);
        }

        public void Dispose() {
            if (mutex == null) return;
            try { mutex.ReleaseMutex(); } catch (ApplicationException) { }
            mutex.Dispose(); mutex = null;
        }
    }
}
