// Local chapter transfer. Build with Profile.cs, one launcher for each Steam installation.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Security.Cryptography;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Obj = System.Collections.Generic.Dictionary<string, object>;

internal sealed partial class AutoBridge32 : IDisposable {
    const int Limit = 32 * 1024 * 1024;
    readonly string folder, plain, receipt;
    readonly int from;
    string created;
    internal AutoBridge32(string path, int n) {
        if (n != 2 && n != 3) throw new ArgumentException();
        folder = path; from = n;
        plain = Path.Combine(folder, "sorcerySaveState" + n + ".json");
        receipt = plain + ".ko32-owner";
    }
    static void Regular(string path) {
        if ((File.GetAttributes(path) & FileAttributes.ReparsePoint) != 0)
            throw new IOException("Linked path");
    }
    static string Hash(byte[] data) {
        using (var h = SHA256.Create()) return BitConverter.ToString(h.ComputeHash(data));
    }
    static byte[] Read(string path, int max = Limit) {
        Regular(path);
        using (var s = File.Open(path, FileMode.Open, FileAccess.Read, FileShare.Read)) {
            if (s.Length < 1 || s.Length > max) throw new InvalidDataException();
            using (var r = new BinaryReader(s)) return r.ReadBytes((int)s.Length);
        }
    }
    static byte[] Expand(byte[] gzip) {
        if (gzip.Length < 18 || gzip[0] != 31 || gzip[1] != 139 || gzip[2] != 8)
            throw new InvalidDataException();
        uint size = BitConverter.ToUInt32(gzip, gzip.Length - 4);
        if (size == 0 || size > Limit) throw new InvalidDataException();
        using (var input = new GZipStream(new MemoryStream(gzip), CompressionMode.Decompress))
        using (var output = new MemoryStream()) {
            var buffer = new byte[65536];
            int count;
            uint crc = 0xffffffff;
            while ((count = input.Read(buffer, 0, buffer.Length)) > 0) {
                if (output.Length + count > size) throw new InvalidDataException();
                output.Write(buffer, 0, count);
                for (int i = 0; i < count; i++) {
                    crc ^= buffer[i];
                    for (int b = 0; b < 8; b++) crc = (crc >> 1) ^ ((crc & 1) == 0 ? 0u : 0xedb88320u);
                }
            }
            if (size != output.Length || ~crc != BitConverter.ToUInt32(gzip, gzip.Length - 8))
                throw new InvalidDataException();
            return output.ToArray();
        }
    }
    bool Finished(byte[] data) {
        var json = new JavaScriptSerializer { MaxJsonLength = Limit, RecursionLimit = 128 };
        var root = (Obj)json.DeserializeObject(new UTF8Encoding(false, true).GetString(data));
        int index = (int)root["currentWaypointIndex"];
        var wp = (Obj)((object[])root["playerWaypoints"])[index];
        var story = (Obj)root["storyState"];
        var chunks = (object[])story["Chunks"];
        if ((int)wp["index"] != index || (string)wp["locationReference"] !=
            (from == 2 ? "BaklandsFinal" : "OnToMampang") ||
            (string)wp["stitchPath"] != ":endofBook" || chunks.Length == 0) return false;
        var last = (Obj)chunks.Last();
        var vars = (Obj)((Obj)story["InitialLogicContext"])["Variables"];
        int start = (int)vars["starting_book"];
        return start >= 1 && start <= from && (string)last["EntryStitchName"] == ":endofBook:two"
            && ((object[])last["Options"]).Length == 0;
    }
    string Latest() {
        var re = new Regex("^" + Regex.Escape(Path.GetFileName(plain)) + @"\.([0-9]+)\.gz$", RegexOptions.IgnoreCase);
        long max = -1; string file = null;
        foreach (var path in Directory.GetFiles(folder)) {
            var match = re.Match(Path.GetFileName(path));
            if (!match.Success) continue;
            long version = long.Parse(match.Groups[1].Value);
            if (version.ToString() != match.Groups[1].Value || version == max) throw new InvalidDataException();
            if (version > max) { max = version; file = path; }
        }
        return file;
    }
    static void Publish(string target, byte[] data) {
        string tmp = target + "." + Guid.NewGuid().ToString("N") + ".tmp";
        using (var stream = new FileStream(tmp, FileMode.CreateNew, FileAccess.Write, FileShare.None)) {
            stream.Write(data, 0, data.Length);
            stream.Flush(true);
        }
        try { File.Move(tmp, target); }
        finally { if (File.Exists(tmp)) File.Delete(tmp); }
    }
    bool ClearOwned(string expected) {
        if (!File.Exists(receipt)) return true;
        var owner = Encoding.ASCII.GetString(Read(receipt, 128));
        if (expected != null && owner != expected) return false;
        if (File.Exists(plain)) {
            if (owner != Hash(Read(plain))) return false;
            File.Delete(plain);
        }
        File.Delete(receipt);
        return true;
    }
    internal string Prepare() {
        if (!Directory.Exists(folder)) return "absent";
        Regular(Path.GetDirectoryName(folder)); Regular(folder);
        if (!ClearOwned(null)) return "conflict";
        bool exists = File.Exists(plain);
        string source = Latest();
        if (source == null) return exists ? "conflict" : "absent";
        byte[] packed = Read(source), raw = Expand(packed);
        if (!Finished(raw)) return exists ? "conflict" : "unfinished";
        if (exists) return raw.SequenceEqual(Read(plain)) ? "same" : "conflict";
        if (source != Latest() || !packed.SequenceEqual(Read(source))) throw new IOException("Save changed");
        string owner = Hash(raw);
        Publish(receipt, Encoding.ASCII.GetBytes(owner));
        try { Publish(plain, raw); }
        catch { File.Delete(receipt); throw; }
        created = owner;
        if (source != Latest() || !packed.SequenceEqual(Read(source))) throw new IOException("Save changed");
        return "ready";
    }
    public void Dispose() {
        if (created == null) return;
        Regular(Path.GetDirectoryName(folder)); Regular(folder);
        ClearOwned(created);
        created = null;
    }
}

internal static class KoreanPlay32 {
    static void Note(string text) { MessageBox.Show(text, "소서리 한글 패치", MessageBoxButtons.OK, MessageBoxIcon.Information); }
    [STAThread] static int Main() {
        int book = AutoProfile.Book;
        string id = AutoProfile.Id;
        string game = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "Play" + book);
        string exe = Path.Combine(game, book == 2 ? "Sorcery!.exe" : "Sorcery! " + book + ".exe");
        string folder = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "inkle", id);
        using (var guard = new Mutex(false, @"Local\SorceryKo32_" + id)) {
            try {
                if (!guard.WaitOne(0)) { Note("이미 실행 중인 한글판을 먼저 종료해 주세요."); return 2; }
            } catch (AbandonedMutexException) { }
            try {
                if (!File.Exists(exe)) { Note("게임 파일을 찾을 수 없습니다. 설치한 한글판 폴더 안에서 시작 파일을 실행해 주세요."); return 3; }
                foreach (var name in new [] {"Sorcery!", "Sorcery! 3", "Sorcery! 4"})
                    if (Process.GetProcessesByName(name).Length > 0) { Note("실행 중인 소서리를 먼저 종료해 주세요."); return 2; }
#if GATE33
                if (book == 2 && AutoBridge32.RestoreGate(folder) == "blocked")
                    Note("카레 성문에 도착하기 직전의 기록을 확인할 수 없어 기존 저장을 그대로 두었습니다.");
#endif
                using (var bridge = book == 2 ? null : new AutoBridge32(folder, book - 1)) {
                    if (bridge != null) {
                        string status;
                        try { status = bridge.Prepare(); }
                        catch (Exception) { status = "invalid"; }
                        if (status == "invalid" || status == "conflict")
                            Note("앞 편의 마지막 저장을 확인할 수 없거나 기존 계승 파일과 달라 자동 계승을 건너뛰었습니다.\n이번에는 ‘이 기기의 저장 파일 사용’을 선택하지 마세요. 새로 시작하거나 현재 편을 이어 할 수 있습니다.");
                    }
                    using (var process = Process.Start(new ProcessStartInfo(exe) {WorkingDirectory=game, UseShellExecute=false})) {
                        process.WaitForExit();
                        return process.ExitCode;
                    }
                }
            } catch (Exception e) { Note("게임을 실행하거나 계승 파일을 정리하는 중에 문제가 생겼습니다.\n" + e.Message); return 4; }
            finally { guard.ReleaseMutex(); }
        }
    }
}
