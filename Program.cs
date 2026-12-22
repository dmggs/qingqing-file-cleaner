using System;
using System.Collections;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Linq;
using System.Net;
using System.Net.Sockets;
using System.Reflection;
using System.Runtime.InteropServices;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.VisualBasic.FileIO;
using Microsoft.Win32;

namespace FileCleanerNative
{
    public class DiskInfoItem
    {
        public string drive { get; set; }
        public long total { get; set; }
        public long used { get; set; }
        public long free { get; set; }
        public double used_percent { get; set; }
    }

    public class ScanDirItem
    {
        public string id { get; set; }
        public string label { get; set; }
        public string category { get; set; }
        public string path { get; set; }
        public bool enabled { get; set; }
        public string note { get; set; }
    }

    public class FileEntryItem
    {
        public long id { get; set; }
        public string path { get; set; }
        public string name { get; set; }
        public string dir { get; set; }
        public string ext { get; set; }
        public string file_type { get; set; }
        public long size { get; set; }
        public double mtime { get; set; }
        public string category { get; set; }
        public string source_label { get; set; }
        public bool copy_like { get; set; }
        public string dup_group_id { get; set; }
        public int dup_count { get; set; }
    }

    public class DupGroupItem
    {
        public string group_id { get; set; }
        public string hash_short { get; set; }
        public long size { get; set; }
        public int count { get; set; }
        public long reclaimable_size { get; set; }
        public string display_name { get; set; }
        public string file_type { get; set; }
        public List<long> file_ids { get; set; }
    }

    public class SimilarGroupItem
    {
        public string group_id { get; set; }
        public string base_name { get; set; }
        public int count { get; set; }
        public long total_size { get; set; }
        public long reclaimable_size { get; set; }
        public string file_type { get; set; }
        public List<long> file_ids { get; set; }
    }

    public class BucketStatItem
    {
        public string key { get; set; }
        public string label { get; set; }
        public int count { get; set; }
        public long size { get; set; }
        public double percent { get; set; }
    }

    public class TopFileStatItem
    {
        public long id { get; set; }
        public string name { get; set; }
        public long size { get; set; }
        public string category { get; set; }
        public string source_label { get; set; }
        public string path { get; set; }
        public string dir { get; set; }
        public int dup_count { get; set; }
    }

    public class VisualStatsData
    {
        public List<BucketStatItem> by_source { get; set; }
        public List<BucketStatItem> by_type { get; set; }
        public List<TopFileStatItem> top_large_files { get; set; }
        public long reclaimable_size { get; set; }
        public long total_size { get; set; }
        public double reclaimable_percent { get; set; }
    }

    public class ScanSummaryData
    {
        public int total_files { get; set; }
        public long total_size { get; set; }
        public int dup_group_count { get; set; }
        public int dup_file_count { get; set; }
        public long reclaimable_size { get; set; }
        public int similar_group_count { get; set; }
        public long elapsed_ms { get; set; }
        public int thread_count { get; set; }
        public long min_size { get; set; }
        public int skipped_small_count { get; set; }
        public long skipped_small_size { get; set; }
        public int skipped_long_path_count { get; set; }
        public long skipped_long_path_size { get; set; }
    }

    public class ScanResultData
    {
        public ScanSummaryData summary { get; set; }
        public List<FileEntryItem> files { get; set; }
        public List<DupGroupItem> duplicate_groups { get; set; }
        public List<SimilarGroupItem> similar_name_groups { get; set; }
        public VisualStatsData visual_stats { get; set; }
        public List<DiskInfoItem> disk_info { get; set; }
        [ScriptIgnore]
        public List<string> scanned_roots { get; set; }
    }

    public class ScanCacheData
    {
        public long cached_at { get; set; }
        public List<string> scanned_roots { get; set; }
        public ScanResultData result { get; set; }
    }

    public class OpFailItem
    {
        public string path { get; set; }
        public string error { get; set; }
    }

    public class RecycleItem
    {
        public string id { get; set; }
        public string name { get; set; }
        public string orig_path { get; set; }
        public string orig_dir { get; set; }
        public string drive { get; set; }
        public long size { get; set; }
        public double deleted_at { get; set; }
        public bool is_dir { get; set; }
        public string file_type { get; set; }
    }

    public class RecycleSummaryData
    {
        public int count { get; set; }
        public long total_size { get; set; }
    }

    public class RecycleEntry
    {
        public string id;
        public string info_path;
        public string data_path;
        public string orig_path;
        public string drive;
        public long size;
        public bool is_dir;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct SHFILEOPSTRUCT
    {
        public IntPtr hwnd;
        public uint wFunc;
        public string pFrom;
        public string pTo;
        public ushort fFlags;
        public bool fAnyOperationsAborted;
        public IntPtr hNameMappings;
        public string lpszProgressTitle;
    }

    [StructLayout(LayoutKind.Sequential, CharSet = CharSet.Unicode)]
    struct WIN32_FIND_DATAW
    {
        public uint dwFileAttributes;
        public System.Runtime.InteropServices.ComTypes.FILETIME ftCreationTime;
        public System.Runtime.InteropServices.ComTypes.FILETIME ftLastAccessTime;
        public System.Runtime.InteropServices.ComTypes.FILETIME ftLastWriteTime;
        public uint nFileSizeHigh;
        public uint nFileSizeLow;
        public uint dwReserved0;
        public uint dwReserved1;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 260)]
        public string cFileName;
        [MarshalAs(UnmanagedType.ByValTStr, SizeConst = 14)]
        public string cAlternateFileName;
    }

    public class ScanJobState
    {
        public string job_id;
        public string status; // running | done | error | cancelled
        public int phase_hashing;
        public int scanned_count;
        public int hashed_count;
        public int hash_total;
        public volatile bool cancel_requested;
        public string error;
        public string result_json;
    }

    public class RecycleEmptyJobState
    {
        public string job_id;
        public string status; // running | done | cancelled | error
        public int total_items;
        public int done_items;
        public int deleted_files;
        public long freed_bytes;
        public long elapsed_ms;
        public volatile bool cancel_requested;
        public string error;
        public List<OpFailItem> failed;
        public List<DiskInfoItem> disk_info;
        public RecycleSummaryData recycle_summary;
    }

    static class Program
    {
        private const int QuickHashChunk = 64 * 1024;
        private const int QuickHashThreshold = QuickHashChunk * 2;
        private const int FullHashBufSize = 1024 * 1024;
        private const int RecycleBatchSize = 200;

        private const uint FO_DELETE = 3;
        private const ushort FOF_SILENT = 0x0004;
        private const ushort FOF_NOCONFIRMATION = 0x0010;
        private const ushort FOF_ALLOWUNDO = 0x0040;
        private const ushort FOF_NOERRORUI = 0x0400;

        private const uint SHERB_NOCONFIRMATION = 0x00000001;
        private const uint SHERB_NOPROGRESSUI = 0x00000002;
        private const uint SHERB_NOSOUND = 0x00000004;

        private const uint SHCNE_ASSOCCHANGED = 0x08000000;
        private const uint SHCNE_UPDATEITEM = 0x00002000;
        private const uint SHCNF_IDLIST = 0x0000;

        private const uint FILE_ATTRIBUTE_DIRECTORY = 0x00000010;
        private const uint FILE_ATTRIBUTE_NORMAL = 0x00000080;
        private const uint FILE_ATTRIBUTE_REPARSE_POINT = 0x00000400;
        private const int ERROR_FILE_NOT_FOUND = 2;
        private const int ERROR_PATH_NOT_FOUND = 3;
        private static readonly IntPtr INVALID_HANDLE_VALUE = new IntPtr(-1);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern IntPtr FindFirstFileW(string lpFileName, out WIN32_FIND_DATAW lpFindFileData);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool FindNextFileW(IntPtr hFindFile, out WIN32_FIND_DATAW lpFindFileData);

        [DllImport("kernel32.dll", SetLastError = true)]
        private static extern bool FindClose(IntPtr hFindFile);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool SetFileAttributesW(string lpFileName, uint dwFileAttributes);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool DeleteFileW(string lpFileName);

        [DllImport("kernel32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
        private static extern bool RemoveDirectoryW(string lpPathName);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHFileOperationW(ref SHFILEOPSTRUCT FileOp);

        [DllImport("shell32.dll", CharSet = CharSet.Unicode)]
        private static extern int SHEmptyRecycleBinW(IntPtr hwnd, string pszRootPath, uint dwFlags);

        [DllImport("shell32.dll")]
        private static extern void SHChangeNotify(uint wEventId, uint uFlags, IntPtr dwItem1, IntPtr dwItem2);

        private static readonly DateTime UnixEpoch = new DateTime(1970, 1, 1, 0, 0, 0, DateTimeKind.Utc);
        private static readonly Regex CopyNameSuffixRegex = new Regex(
            @"(?:\s*\(\d+\)|\s*（\d+）|\s*-\s*副本(?:\s*\(\d+\)|\s*（\d+）)?|\s*副本\d*)$",
            RegexOptions.IgnoreCase | RegexOptions.Compiled);

        private static string ApiToken;
        private static string UiHtmlContent;
        private static byte[] AppIconIcoBytes;
        private static byte[] AppIconPngBytes;
        private static bool IsHeadless = false;
        private static string CacheFilePath;
        private static long LastCachedAt = 0;
        private static int CacheSaveVersion = 0;
        private static long LastActivityUtcTicks = DateTime.UtcNow.Ticks;
        private static volatile bool ShutdownRequested = false;

        private static readonly object StateLock = new object();
        private static readonly object CacheWriteLock = new object();
        private static ScanJobState CurrentJob = null;
        private static RecycleEmptyJobState CurrentRecycleJob = null;
        private static ScanResultData LastResult = null;
        private static List<string> AllowedRoots = new List<string>();
        private static Dictionary<string, RecycleEntry> RecycleEntryMap = new Dictionary<string, RecycleEntry>(StringComparer.OrdinalIgnoreCase);

        private static JavaScriptSerializer CreateSerializer()
        {
            JavaScriptSerializer ser = new JavaScriptSerializer();
            ser.MaxJsonLength = int.MaxValue;
            ser.RecursionLimit = 64;
            return ser;
        }

        [STAThread]
        static void Main(string[] args)
        {
            int port = 0;
            for (int i = 0; i < args.Length; i++)
            {
                if (args[i] == "--headless")
                {
                    IsHeadless = true;
                }
                else if (args[i] == "--port" && i + 1 < args.Length)
                {
                    int p;
                    if (int.TryParse(args[i + 1], out p) && p >= 0 && p <= 65535)
                    {
                        port = p;
                    }
                    i++;
                }
            }

            string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            CacheFilePath = Path.Combine(localApp, "WeChatFileCleaner", "last_scan_cache.json");

            ApiToken = GenerateRandomHexToken(16);
            UiHtmlContent = LoadEmbeddedUiHtml();
            AppIconIcoBytes = LoadEmbeddedBytes("app.ico");
            AppIconPngBytes = LoadEmbeddedBytes("app-icon.png");
            if (string.IsNullOrEmpty(UiHtmlContent))
            {
                if (!IsHeadless)
                {
                    MessageBox.Show("未能加载内嵌界面资源 ui.html。", "启动失败", MessageBoxButtons.OK, MessageBoxIcon.Error);
                }
                return;
            }

            TcpListener listener = null;
            try
            {
                listener = new TcpListener(IPAddress.Loopback, port);
                listener.Start();
                int actualPort = ((IPEndPoint)listener.LocalEndpoint).Port;
                string url = "http://127.0.0.1:" + actualPort.ToString() + "/";

                if (!IsHeadless)
                {
                    SpawnDesktopWindow(url);
                }

                while (!ShutdownRequested)
                {
                    if (listener.Pending())
                    {
                        TcpClient client = listener.AcceptTcpClient();
                        ThreadPool.QueueUserWorkItem(new WaitCallback(HandleClient), client);
                    }
                    else
                    {
                        Thread.Sleep(20);
                    }
                }
            }
            catch (Exception)
            {
            }
            finally
            {
                if (listener != null)
                {
                    try { listener.Stop(); } catch { }
                }
            }
        }

        private static string LoadEmbeddedUiHtml()
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream s = asm.GetManifestResourceStream("ui.html"))
            {
                if (s == null) return null;
                using (StreamReader sr = new StreamReader(s, Encoding.UTF8))
                {
                    return sr.ReadToEnd();
                }
            }
        }

        private static byte[] LoadEmbeddedBytes(string resourceName)
        {
            Assembly asm = Assembly.GetExecutingAssembly();
            using (Stream s = asm.GetManifestResourceStream(resourceName))
            {
                if (s == null) return null;
                using (MemoryStream ms = new MemoryStream())
                {
                    s.CopyTo(ms);
                    return ms.ToArray();
                }
            }
        }

        private static string GenerateRandomHexToken(int byteLen)
        {
            byte[] buf = new byte[byteLen];
            using (RNGCryptoServiceProvider rng = new RNGCryptoServiceProvider())
            {
                rng.GetBytes(buf);
            }
            StringBuilder sb = new StringBuilder(byteLen * 2);
            for (int i = 0; i < buf.Length; i++)
            {
                sb.Append(buf[i].ToString("x2"));
            }
            return sb.ToString();
        }

        private static bool ConstantTimeEquals(string a, string b)
        {
            if (a == null || b == null || a.Length != b.Length)
            {
                return false;
            }
            int diff = 0;
            for (int i = 0; i < a.Length; i++)
            {
                diff |= a[i] ^ b[i];
            }
            return diff == 0;
        }

        private static void SpawnDesktopWindow(string url)
        {
            string browser = FindAppBrowser();
            if (browser == null)
            {
                try
                {
                    Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
                }
                catch { }
                return;
            }

            string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string profileDir = Path.Combine(localApp, "WeChatFileCleaner", "edge_profile");
            try
            {
                Directory.CreateDirectory(profileDir);
            }
            catch { }

            string args = "--app=\"" + url + "\" --user-data-dir=\"" + profileDir +
                "\" --window-size=1360,860 --no-first-run --no-default-browser-check --disable-sync";

            try
            {
                ProcessStartInfo psi = new ProcessStartInfo(browser, args);
                psi.UseShellExecute = false;
                Process proc = Process.Start(psi);
                if (proc != null)
                {
                    Stopwatch sw = Stopwatch.StartNew();
                    Thread waiter = new Thread(delegate()
                    {
                        try
                        {
                            while (!ShutdownRequested)
                            {
                                Thread.Sleep(1000);
                                if (!proc.HasExited) continue;
                                if (sw.Elapsed.TotalSeconds < 15.0) continue;
                                long lastTicks = Interlocked.Read(ref LastActivityUtcTicks);
                                double idleSec = (DateTime.UtcNow.Ticks - lastTicks) / (double)TimeSpan.TicksPerSecond;
                                if (idleSec >= 12.0)
                                {
                                    ShutdownRequested = true;
                                    break;
                                }
                            }
                        }
                        catch { }
                    });
                    waiter.IsBackground = true;
                    waiter.Start();
                }
            }
            catch
            {
                try
                {
                    Process.Start(new ProcessStartInfo(url) { UseShellExecute = true });
                }
                catch { }
            }
        }

        private static string FindAppBrowser()
        {
            string localApp = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            string[] candidates = new string[]
            {
                @"C:\Program Files (x86)\Microsoft\Edge\Application\msedge.exe",
                @"C:\Program Files\Microsoft\Edge\Application\msedge.exe",
                Path.Combine(localApp, @"Microsoft\Edge\Application\msedge.exe"),
                @"C:\Program Files\Google\Chrome\Application\chrome.exe",
                @"C:\Program Files (x86)\Google\Chrome\Application\chrome.exe",
                Path.Combine(localApp, @"Google\Chrome\Application\chrome.exe")
            };
            for (int i = 0; i < candidates.Length; i++)
            {
                if (File.Exists(candidates[i]))
                {
                    return candidates[i];
                }
            }
            return null;
        }

        private static void SaveCacheAsync(ScanResultData res, List<string> roots)
        {
            if (IsHeadless || res == null || roots == null || roots.Count == 0)
            {
                return;
            }
            long nowSec = (long)(DateTime.UtcNow - UnixEpoch).TotalSeconds;
            LastCachedAt = nowSec;
            int myVersion = Interlocked.Increment(ref CacheSaveVersion);
            List<string> rootsSnapshot = new List<string>(roots);

            // 彻底在后台线程中做 JSON 序列化与写盘，严禁阻塞 HTTP 删除/迁移响应
            ThreadPool.QueueUserWorkItem(delegate(object _)
            {
                lock (CacheWriteLock)
                {
                    if (myVersion != Volatile.Read(ref CacheSaveVersion))
                    {
                        return;
                    }
                    try
                    {
                        ScanResultData snapshot = new ScanResultData();
                        lock (StateLock)
                        {
                            snapshot.summary = res.summary;
                            snapshot.files = res.files != null ? new List<FileEntryItem>(res.files) : new List<FileEntryItem>();
                            snapshot.duplicate_groups = res.duplicate_groups != null ? new List<DupGroupItem>(res.duplicate_groups) : new List<DupGroupItem>();
                            snapshot.similar_name_groups = res.similar_name_groups != null ? new List<SimilarGroupItem>(res.similar_name_groups) : new List<SimilarGroupItem>();
                            snapshot.visual_stats = res.visual_stats;
                            snapshot.disk_info = res.disk_info;
                        }
                        ScanCacheData cache = new ScanCacheData();
                        cache.cached_at = nowSec;
                        cache.scanned_roots = rootsSnapshot;
                        cache.result = snapshot;

                        // 在 StateLock 外执行大 JSON 序列化与写盘，避免阻塞删除/迁移等交互请求
                        string jsonText = CreateSerializer().Serialize(cache);
                        string dir = Path.GetDirectoryName(CacheFilePath);
                        if (!Directory.Exists(dir)) Directory.CreateDirectory(dir);
                        string tmp = CacheFilePath + ".tmp";
                        File.WriteAllText(tmp, jsonText, new UTF8Encoding(false));
                        if (File.Exists(CacheFilePath)) File.Delete(CacheFilePath);
                        File.Move(tmp, CacheFilePath);
                    }
                    catch { }
                }
            });
        }

        private static ScanCacheData LoadCache()
        {
            if (IsHeadless || string.IsNullOrEmpty(CacheFilePath) || !File.Exists(CacheFilePath))
            {
                return null;
            }
            try
            {
                string raw = File.ReadAllText(CacheFilePath, Encoding.UTF8);
                ScanCacheData cache = CreateSerializer().Deserialize<ScanCacheData>(raw);
                if (cache == null || cache.result == null || cache.result.files == null || cache.scanned_roots == null || cache.scanned_roots.Count == 0)
                {
                    return null;
                }
                if (cache.result.similar_name_groups == null)
                {
                    cache.result.similar_name_groups = BuildSimilarNameGroups(cache.result.files);
                }
                cache.result.disk_info = GetDiskInfo();
                cache.result.scanned_roots = cache.scanned_roots;
                return cache;
            }
            catch
            {
                return null;
            }
        }

        private static int FindHeaderEnd(byte[] data, int length)
        {
            for (int i = 0; i <= length - 4; i++)
            {
                if (data[i] == 13 && data[i + 1] == 10 && data[i + 2] == 13 && data[i + 3] == 10)
                {
                    return i;
                }
            }
            return -1;
        }

        private static void WriteResponse(NetworkStream stream, string status, string contentType, byte[] body)
        {
            StringBuilder sb = new StringBuilder();
            sb.Append("HTTP/1.1 ").Append(status).Append("\r\n");
            sb.Append("Content-Type: ").Append(contentType).Append("\r\n");
            sb.Append("Content-Length: ").Append(body.Length).Append("\r\n");
            sb.Append("Cache-Control: no-store\r\n");
            sb.Append("Connection: close\r\n\r\n");
            byte[] headBytes = Encoding.ASCII.GetBytes(sb.ToString());
            stream.Write(headBytes, 0, headBytes.Length);
            if (body.Length > 0)
            {
                stream.Write(body, 0, body.Length);
            }
            stream.Flush();
        }

        private static void WriteJson(NetworkStream stream, string status, string json)
        {
            byte[] bytes = Encoding.UTF8.GetBytes(json);
            WriteResponse(stream, status, "application/json; charset=utf-8", bytes);
        }

        private static void HandleClient(object stateObj)
        {
            TcpClient client = (TcpClient)stateObj;
            try
            {
                client.ReceiveTimeout = 20000;
                client.SendTimeout = 60000;
                using (client)
                using (NetworkStream stream = client.GetStream())
                {
                    MemoryStream ms = new MemoryStream();
                    byte[] tmp = new byte[8192];
                    int headerEnd = -1;
                    while (true)
                    {
                        int n = stream.Read(tmp, 0, tmp.Length);
                        if (n <= 0) return;
                        ms.Write(tmp, 0, n);
                        byte[] arr = ms.GetBuffer();
                        headerEnd = FindHeaderEnd(arr, (int)ms.Length);
                        if (headerEnd >= 0) break;
                        if (ms.Length > 64 * 1024) return;
                    }

                    byte[] allBytes = ms.ToArray();
                    string headerText = Encoding.UTF8.GetString(allBytes, 0, headerEnd);
                    string[] lines = headerText.Split(new string[] { "\r\n" }, StringSplitOptions.None);
                    if (lines.Length == 0) return;

                    string[] reqParts = lines[0].Split(new char[] { ' ' }, StringSplitOptions.RemoveEmptyEntries);
                    if (reqParts.Length < 2) return;
                    string method = reqParts[0].ToUpperInvariant();
                    string target = reqParts[1];

                    Dictionary<string, string> headers = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    for (int i = 1; i < lines.Length; i++)
                    {
                        int colon = lines[i].IndexOf(':');
                        if (colon > 0)
                        {
                            headers[lines[i].Substring(0, colon).Trim()] = lines[i].Substring(colon + 1).Trim();
                        }
                    }

                    int contentLength = 0;
                    string clVal;
                    if (headers.TryGetValue("Content-Length", out clVal))
                    {
                        int.TryParse(clVal, out contentLength);
                    }
                    if (contentLength < 0 || contentLength > 32 * 1024 * 1024) return;

                    int bodyStart = headerEnd + 4;
                    int alreadyRead = allBytes.Length - bodyStart;
                    byte[] bodyBytes = new byte[contentLength];
                    int copied = 0;
                    if (alreadyRead > 0 && contentLength > 0)
                    {
                        copied = Math.Min(alreadyRead, contentLength);
                        Buffer.BlockCopy(allBytes, bodyStart, bodyBytes, 0, copied);
                    }
                    while (copied < contentLength)
                    {
                        int n = stream.Read(bodyBytes, copied, contentLength - copied);
                        if (n <= 0) break;
                        copied += n;
                    }

                    string path = target;
                    string query = "";
                    int qIdx = target.IndexOf('?');
                    if (qIdx >= 0)
                    {
                        path = target.Substring(0, qIdx);
                        query = target.Substring(qIdx + 1);
                    }

                    ProcessRequest(stream, method, path, query, headers, bodyBytes);
                }
            }
            catch
            {
            }
        }

        private static string GetQueryParam(string query, string key)
        {
            if (string.IsNullOrEmpty(query)) return "";
            string[] pairs = query.Split('&');
            for (int i = 0; i < pairs.Length; i++)
            {
                int eq = pairs[i].IndexOf('=');
                if (eq > 0 && pairs[i].Substring(0, eq) == key)
                {
                    return Uri.UnescapeDataString(pairs[i].Substring(eq + 1));
                }
            }
            return "";
        }

        private static void ProcessRequest(
            NetworkStream stream,
            string method,
            string path,
            string query,
            Dictionary<string, string> headers,
            byte[] bodyBytes)
        {
            Interlocked.Exchange(ref LastActivityUtcTicks, DateTime.UtcNow.Ticks);
            JavaScriptSerializer ser = CreateSerializer();

            if (method == "GET")
            {
                if (path == "/favicon.ico" && AppIconIcoBytes != null)
                {
                    WriteResponse(stream, "200 OK", "image/x-icon", AppIconIcoBytes);
                    return;
                }

                if (path == "/app-icon.png" && AppIconPngBytes != null)
                {
                    WriteResponse(stream, "200 OK", "image/png", AppIconPngBytes);
                    return;
                }

                if (path == "/api/ping")
                {
                    WriteJson(stream, "200 OK", "{\"ok\":true}");
                    return;
                }

                if (path == "/" || path == "/index.html")
                {
                    string html = UiHtmlContent.Replace("__API_TOKEN__", ApiToken);
                    byte[] bytes = Encoding.UTF8.GetBytes(html);
                    WriteResponse(stream, "200 OK", "text/html; charset=utf-8", bytes);
                    return;
                }

                if (path == "/api/init")
                {
                    Dictionary<string, object> payload = new Dictionary<string, object>();
                    payload["default_dirs"] = DetectDefaultDirs();
                    payload["disk_info"] = GetDiskInfo();
                    payload["recycle_summary"] = GetRecycleSummary();
                    WriteJson(stream, "200 OK", ser.Serialize(payload));
                    return;
                }

                if (path == "/api/recycle/list")
                {
                    List<RecycleItem> items;
                    Dictionary<string, RecycleEntry> map;
                    long totalSize;
                    ListRecycleBin(out items, out map, out totalSize);
                    lock (StateLock)
                    {
                        RecycleEntryMap = map;
                    }

                    Dictionary<string, long> byDrive = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
                    for (int i = 0; i < items.Count; i++)
                    {
                        string d = items[i].drive;
                        long cur;
                        byDrive.TryGetValue(d, out cur);
                        byDrive[d] = cur + items[i].size;
                    }

                    Dictionary<string, object> resp = new Dictionary<string, object>();
                    resp["items"] = items;
                    resp["total_count"] = items.Count;
                    resp["total_size"] = totalSize;
                    resp["by_drive"] = byDrive;
                    resp["disk_info"] = GetDiskInfo();
                    WriteJson(stream, "200 OK", ser.Serialize(resp));
                    return;
                }

                if (path == "/api/last-scan")
                {
                    ScanCacheData cache = LoadCache();
                    if (cache == null)
                    {
                        WriteJson(stream, "200 OK", "{\"has_cache\":false}");
                        return;
                    }
                    lock (StateLock)
                    {
                        LastResult = cache.result;
                        AllowedRoots = new List<string>(cache.scanned_roots);
                        LastCachedAt = cache.cached_at;
                    }
                    Dictionary<string, object> resp = new Dictionary<string, object>();
                    resp["has_cache"] = true;
                    resp["cached_at"] = cache.cached_at;
                    resp["result"] = cache.result;
                    WriteJson(stream, "200 OK", ser.Serialize(resp));
                    return;
                }

                if (path == "/api/scan/status")
                {
                    string reqJobId = GetQueryParam(query, "job_id");
                    ScanJobState job;
                    lock (StateLock)
                    {
                        job = CurrentJob;
                    }
                    if (job == null || (!string.IsNullOrEmpty(reqJobId) && job.job_id != reqJobId))
                    {
                        WriteJson(stream, "404 Not Found", "{\"error\":\"未找到对应的扫描任务\"}");
                        return;
                    }

                    string phase = Interlocked.CompareExchange(ref job.phase_hashing, 0, 0) == 1 ? "hashing" : "scanning";
                    int scanned = Interlocked.CompareExchange(ref job.scanned_count, 0, 0);
                    int hashed = Interlocked.CompareExchange(ref job.hashed_count, 0, 0);
                    int total = Interlocked.CompareExchange(ref job.hash_total, 0, 0);

                    StringBuilder sb = new StringBuilder(256 + (job.result_json != null ? job.result_json.Length : 0));
                    sb.Append("{\"job_id\":").Append(ser.Serialize(job.job_id));
                    sb.Append(",\"status\":").Append(ser.Serialize(job.status));
                    sb.Append(",\"phase\":").Append(ser.Serialize(phase));
                    sb.Append(",\"scanned_count\":").Append(scanned);
                    sb.Append(",\"hashed_count\":").Append(hashed);
                    sb.Append(",\"hash_total\":").Append(total);
                    if (!string.IsNullOrEmpty(job.error))
                    {
                        sb.Append(",\"error\":").Append(ser.Serialize(job.error));
                    }
                    if (job.status == "done" && job.result_json != null)
                    {
                        sb.Append(",\"result\":").Append(job.result_json);
                    }
                    sb.Append("}");
                    WriteJson(stream, "200 OK", sb.ToString());
                    return;
                }

                if (path == "/api/recycle/empty/status")
                {
                    string reqJobId = GetQueryParam(query, "job_id");
                    RecycleEmptyJobState rjob;
                    lock (StateLock)
                    {
                        rjob = CurrentRecycleJob;
                    }
                    if (rjob == null || (!string.IsNullOrEmpty(reqJobId) && rjob.job_id != reqJobId))
                    {
                        WriteJson(stream, "404 Not Found", "{\"error\":\"未找到对应的清空回收站任务\"}");
                        return;
                    }

                    Dictionary<string, object> resp = new Dictionary<string, object>();
                    resp["job_id"] = rjob.job_id;
                    resp["status"] = rjob.status;
                    resp["total_items"] = Interlocked.CompareExchange(ref rjob.total_items, 0, 0);
                    resp["done_items"] = Interlocked.CompareExchange(ref rjob.done_items, 0, 0);
                    resp["deleted_files"] = Interlocked.CompareExchange(ref rjob.deleted_files, 0, 0);
                    resp["freed_bytes"] = Interlocked.Read(ref rjob.freed_bytes);
                    resp["elapsed_ms"] = Interlocked.Read(ref rjob.elapsed_ms);
                    if (!string.IsNullOrEmpty(rjob.error))
                    {
                        resp["error"] = rjob.error;
                    }
                    if (rjob.status != "running")
                    {
                        resp["failed"] = rjob.failed ?? new List<OpFailItem>();
                        resp["disk_info"] = rjob.disk_info ?? GetDiskInfo();
                        resp["recycle_summary"] = rjob.recycle_summary ?? GetRecycleSummary();
                    }
                    WriteJson(stream, "200 OK", ser.Serialize(resp));
                    return;
                }

                WriteJson(stream, "404 Not Found", "{\"error\":\"接口不存在\"}");
                return;
            }

            if (method == "POST" && path.StartsWith("/api/"))
            {
                string token;
                headers.TryGetValue("X-Cleaner-Token", out token);
                if (!ConstantTimeEquals(token, ApiToken))
                {
                    WriteJson(stream, "403 Forbidden", "{\"error\":\"非法请求：令牌校验失败\"}");
                    return;
                }

                string bodyStr = Encoding.UTF8.GetString(bodyBytes);
                Dictionary<string, object> body = null;
                if (!string.IsNullOrWhiteSpace(bodyStr))
                {
                    try
                    {
                        body = ser.Deserialize<Dictionary<string, object>>(bodyStr);
                    }
                    catch
                    {
                        WriteJson(stream, "400 Bad Request", "{\"error\":\"JSON 请求体格式错误\"}");
                        return;
                    }
                }
                if (body == null)
                {
                    body = new Dictionary<string, object>();
                }

                if (path == "/api/pick-folder")
                {
                    string selected = PickFolderDialog();
                    Dictionary<string, object> res = new Dictionary<string, object>();
                    res["path"] = selected ?? "";
                    WriteJson(stream, "200 OK", ser.Serialize(res));
                    return;
                }

                if (path == "/api/scan/cancel")
                {
                    bool cancelled = false;
                    lock (StateLock)
                    {
                        if (CurrentJob != null && CurrentJob.status == "running")
                        {
                            CurrentJob.cancel_requested = true;
                            cancelled = true;
                        }
                    }
                    WriteJson(stream, "200 OK", cancelled ? "{\"ok\":true,\"cancelling\":true}" : "{\"ok\":true,\"cancelling\":false}");
                    return;
                }

                if (path == "/api/scan")
                {
                    List<ScanDirItem> validDirs = new List<ScanDirItem>();
                    object dirsObj;
                    if (body.TryGetValue("dirs", out dirsObj) && dirsObj is IEnumerable && !(dirsObj is string))
                    {
                        foreach (object itemObj in (IEnumerable)dirsObj)
                        {
                            Dictionary<string, object> d = itemObj as Dictionary<string, object>;
                            if (d == null) continue;
                            string p = GetDictString(d, "path");
                            if (!string.IsNullOrEmpty(p))
                            {
                                try
                                {
                                    if (Directory.Exists(p))
                                    {
                                        string fullDir = Path.GetFullPath(p);
                                        ScanDirItem item = new ScanDirItem();
                                        item.id = GetDictString(d, "id");
                                        item.label = GetDictString(d, "label");
                                        if (string.IsNullOrEmpty(item.label)) item.label = Path.GetFileName(fullDir.TrimEnd('\\'));
                                        item.category = GetDictString(d, "category");
                                        if (string.IsNullOrEmpty(item.category)) item.category = "custom";
                                        item.path = fullDir;
                                        item.enabled = true;
                                        item.note = "";
                                        validDirs.Add(item);
                                    }
                                }
                                catch { }
                            }
                        }
                    }
                    if (validDirs.Count == 0)
                    {
                        WriteJson(stream, "400 Bad Request", "{\"error\":\"请至少选择一个有效的文件夹\"}");
                        return;
                    }

                    long minSize = 0;
                    object msObj;
                    if (body.TryGetValue("min_size", out msObj) && msObj != null)
                    {
                        long parsed;
                        if (long.TryParse(msObj.ToString(), out parsed) && parsed >= 0)
                        {
                            minSize = parsed;
                        }
                    }

                    string jobId = GenerateRandomHexToken(8);
                    ScanJobState job = new ScanJobState();
                    job.job_id = jobId;
                    job.status = "running";

                    lock (StateLock)
                    {
                        if (CurrentJob != null && CurrentJob.status == "running")
                        {
                            WriteJson(stream, "409 Conflict", "{\"error\":\"已有扫描任务正在进行中\"}");
                            return;
                        }
                        CurrentJob = job;
                    }

                    ThreadPool.QueueUserWorkItem(delegate(object _)
                    {
                        try
                        {
                            ScanResultData result = ScanDirectories(validDirs, minSize, job);
                            if (job.cancel_requested)
                            {
                                lock (StateLock)
                                {
                                    if (CurrentJob != null && CurrentJob.job_id == jobId)
                                    {
                                        CurrentJob.status = "cancelled";
                                    }
                                }
                                return;
                            }
                            string rjson = CreateSerializer().Serialize(result);
                            List<string> rootsCopy;
                            lock (StateLock)
                            {
                                LastResult = result;
                                AllowedRoots = new List<string>(result.scanned_roots);
                                rootsCopy = new List<string>(AllowedRoots);
                                if (CurrentJob != null && CurrentJob.job_id == jobId)
                                {
                                    CurrentJob.result_json = rjson;
                                    CurrentJob.status = "done";
                                }
                            }
                            SaveCacheAsync(result, rootsCopy);
                        }
                        catch (Exception ex)
                        {
                            lock (StateLock)
                            {
                                if (CurrentJob != null && CurrentJob.job_id == jobId)
                                {
                                    CurrentJob.error = ex.Message;
                                    CurrentJob.status = "error";
                                }
                            }
                        }
                    });

                    Dictionary<string, object> resp = new Dictionary<string, object>();
                    resp["job_id"] = jobId;
                    WriteJson(stream, "200 OK", ser.Serialize(resp));
                    return;
                }

                if (path == "/api/delete")
                {
                    List<string> paths = ExtractStringList(body, "paths");
                    if (paths.Count == 0)
                    {
                        WriteJson(stream, "400 Bad Request", "{\"error\":\"未指定要删除的文件\"}");
                        return;
                    }
                    bool permanent = false;
                    object permObj;
                    if (body.TryGetValue("permanent", out permObj) && permObj is bool)
                    {
                        permanent = (bool)permObj;
                    }

                    List<string> rootsCopy;
                    lock (StateLock)
                    {
                        rootsCopy = new List<string>(AllowedRoots);
                    }
                    if (rootsCopy.Count == 0)
                    {
                        WriteJson(stream, "400 Bad Request", "{\"error\":\"请先执行扫描后再删除文件\"}");
                        return;
                    }

                    Stopwatch delSw = Stopwatch.StartNew();
                    List<string> deleted;
                    List<OpFailItem> failed;
                    long freedBytes;
                    DeleteFiles(paths, rootsCopy, permanent, out deleted, out failed, out freedBytes);
                    delSw.Stop();

                    Dictionary<string, object> resp = new Dictionary<string, object>();
                    resp["deleted"] = deleted;
                    resp["failed"] = failed;
                    resp["freed_bytes"] = freedBytes;
                    resp["elapsed_ms"] = delSw.ElapsedMilliseconds;
                    if (!permanent)
                    {
                        resp["recycle_summary"] = GetRecycleSummary();
                    }

                    ScanResultData updatedForCache = null;
                    lock (StateLock)
                    {
                        if (LastResult != null)
                        {
                            if (deleted.Count > 0)
                            {
                                RecalculateResult(LastResult, deleted);
                                updatedForCache = LastResult;
                            }
                            // 轻量化响应体：不重复回传庞大的 duplicate_groups 与 similar_name_groups
                            resp["summary"] = LastResult.summary;
                            resp["visual_stats"] = LastResult.visual_stats;
                            resp["disk_info"] = LastResult.disk_info;
                        }
                        else
                        {
                            resp["disk_info"] = GetDiskInfo();
                        }
                    }
                    if (updatedForCache != null)
                    {
                        SaveCacheAsync(updatedForCache, rootsCopy);
                    }

                    WriteJson(stream, "200 OK", ser.Serialize(resp));
                    return;
                }

                if (path == "/api/move")
                {
                    List<string> paths = ExtractStringList(body, "paths");
                    string targetDir = GetDictString(body, "target_dir");
                    if (paths.Count == 0)
                    {
                        WriteJson(stream, "400 Bad Request", "{\"error\":\"未指定要迁移的文件\"}");
                        return;
                    }
                    if (string.IsNullOrWhiteSpace(targetDir) || !Directory.Exists(targetDir))
                    {
                        WriteJson(stream, "400 Bad Request", "{\"error\":\"目标文件夹不存在\"}");
                        return;
                    }

                    List<string> rootsCopy;
                    lock (StateLock)
                    {
                        rootsCopy = new List<string>(AllowedRoots);
                    }
                    if (rootsCopy.Count == 0)
                    {
                        WriteJson(stream, "400 Bad Request", "{\"error\":\"请先执行扫描后再迁移文件\"}");
                        return;
                    }

                    Stopwatch mvSw = Stopwatch.StartNew();
                    List<string> moved;
                    List<OpFailItem> failed;
                    long movedBytes;
                    MoveFiles(paths, targetDir, rootsCopy, out moved, out failed, out movedBytes);
                    mvSw.Stop();

                    Dictionary<string, object> resp = new Dictionary<string, object>();
                    resp["moved"] = moved;
                    resp["failed"] = failed;
                    resp["moved_bytes"] = movedBytes;
                    resp["elapsed_ms"] = mvSw.ElapsedMilliseconds;

                    ScanResultData updatedForCache = null;
                    lock (StateLock)
                    {
                        if (LastResult != null)
                        {
                            if (moved.Count > 0)
                            {
                                RecalculateResult(LastResult, moved);
                                updatedForCache = LastResult;
                            }
                            resp["summary"] = LastResult.summary;
                            resp["visual_stats"] = LastResult.visual_stats;
                            resp["disk_info"] = LastResult.disk_info;
                        }
                        else
                        {
                            resp["disk_info"] = GetDiskInfo();
                        }
                    }
                    if (updatedForCache != null)
                    {
                        SaveCacheAsync(updatedForCache, rootsCopy);
                    }

                    WriteJson(stream, "200 OK", ser.Serialize(resp));
                    return;
                }

                if (path == "/api/recycle/delete")
                {
                    List<string> ids = ExtractStringList(body, "ids");
                    if (ids.Count == 0)
                    {
                        WriteJson(stream, "400 Bad Request", "{\"error\":\"未指定要彻底删除的回收站项目\"}");
                        return;
                    }
                    Stopwatch rSw = Stopwatch.StartNew();
                    List<string> deletedIds;
                    List<OpFailItem> failed;
                    long freedBytes;
                    DeleteRecycleItems(ids, out deletedIds, out failed, out freedBytes);
                    rSw.Stop();

                    Dictionary<string, object> resp = new Dictionary<string, object>();
                    resp["deleted_ids"] = deletedIds;
                    resp["failed"] = failed;
                    resp["freed_bytes"] = freedBytes;
                    resp["elapsed_ms"] = rSw.ElapsedMilliseconds;
                    resp["disk_info"] = GetDiskInfo();
                    resp["recycle_summary"] = GetRecycleSummary();
                    WriteJson(stream, "200 OK", ser.Serialize(resp));
                    return;
                }

                if (path == "/api/recycle/empty/cancel")
                {
                    bool cancelling = false;
                    lock (StateLock)
                    {
                        if (CurrentRecycleJob != null && CurrentRecycleJob.status == "running")
                        {
                            CurrentRecycleJob.cancel_requested = true;
                            cancelling = true;
                        }
                    }
                    WriteJson(stream, "200 OK", cancelling ? "{\"ok\":true,\"cancelling\":true}" : "{\"ok\":true,\"cancelling\":false}");
                    return;
                }

                if (path == "/api/recycle/empty")
                {
                    string driveFilter = GetDictString(body, "drive");
                    string normalizedDrive = "";
                    if (!string.IsNullOrWhiteSpace(driveFilter))
                    {
                        string d = driveFilter.Trim().TrimEnd('\\');
                        if (d.Length == 2 && d[1] == ':')
                        {
                            normalizedDrive = d.ToUpperInvariant();
                        }
                    }

                    string jobId = GenerateRandomHexToken(8);
                    RecycleEmptyJobState rjob = new RecycleEmptyJobState();
                    rjob.job_id = jobId;
                    rjob.status = "running";
                    rjob.failed = new List<OpFailItem>();

                    lock (StateLock)
                    {
                        if (CurrentRecycleJob != null && CurrentRecycleJob.status == "running")
                        {
                            WriteJson(stream, "409 Conflict", "{\"error\":\"已有清空回收站任务正在进行中\"}");
                            return;
                        }
                        CurrentRecycleJob = rjob;
                    }

                    ThreadPool.QueueUserWorkItem(delegate(object _)
                    {
                        EmptyRecycleBinWorker(normalizedDrive, rjob);
                    });

                    Dictionary<string, object> resp = new Dictionary<string, object>();
                    resp["ok"] = true;
                    resp["async"] = true;
                    resp["job_id"] = jobId;
                    WriteJson(stream, "200 OK", ser.Serialize(resp));
                    return;
                }

                if (path == "/api/recycle/restore")
                {
                    List<string> ids = ExtractStringList(body, "ids");
                    if (ids.Count == 0)
                    {
                        WriteJson(stream, "400 Bad Request", "{\"error\":\"未指定要还原的回收站项目\"}");
                        return;
                    }
                    Stopwatch resSw = Stopwatch.StartNew();
                    List<string> restoredIds;
                    List<OpFailItem> failed;
                    RestoreRecycleItems(ids, out restoredIds, out failed);
                    resSw.Stop();

                    Dictionary<string, object> resp = new Dictionary<string, object>();
                    resp["restored_ids"] = restoredIds;
                    resp["failed"] = failed;
                    resp["elapsed_ms"] = resSw.ElapsedMilliseconds;
                    resp["disk_info"] = GetDiskInfo();
                    resp["recycle_summary"] = GetRecycleSummary();
                    WriteJson(stream, "200 OK", ser.Serialize(resp));
                    return;
                }

                if (path == "/api/reveal" || path == "/api/open")
                {
                    string targetPath = GetDictString(body, "path");
                    List<string> rootsCopy;
                    lock (StateLock)
                    {
                        rootsCopy = new List<string>(AllowedRoots);
                    }
                    if (!IsPathWithinRoots(targetPath, rootsCopy))
                    {
                        WriteJson(stream, "400 Bad Request", "{\"ok\":false,\"error\":\"安全校验未通过：文件不在已扫描目录内或已不存在\"}");
                        return;
                    }
                    try
                    {
                        string full = Path.GetFullPath(targetPath);
                        if (path == "/api/reveal")
                        {
                            Process.Start("explorer.exe", "/select,\"" + full + "\"");
                        }
                        else
                        {
                            Process.Start(new ProcessStartInfo(full) { UseShellExecute = true });
                        }
                        WriteJson(stream, "200 OK", "{\"ok\":true}");
                    }
                    catch (Exception ex)
                    {
                        Dictionary<string, object> errObj = new Dictionary<string, object>();
                        errObj["ok"] = false;
                        errObj["error"] = ex.Message;
                        WriteJson(stream, "400 Bad Request", ser.Serialize(errObj));
                    }
                    return;
                }

                if (path == "/api/shutdown")
                {
                    WriteJson(stream, "200 OK", "{\"ok\":true}");
                    ShutdownRequested = true;
                    return;
                }

                WriteJson(stream, "404 Not Found", "{\"error\":\"接口不存在\"}");
                return;
            }

            WriteJson(stream, "404 Not Found", "{\"error\":\"接口不存在\"}");
        }

        private static List<string> ExtractStringList(Dictionary<string, object> body, string key)
        {
            List<string> list = new List<string>();
            object obj;
            if (body.TryGetValue(key, out obj) && obj is IEnumerable && !(obj is string))
            {
                foreach (object item in (IEnumerable)obj)
                {
                    string s = item as string;
                    if (!string.IsNullOrWhiteSpace(s))
                    {
                        list.Add(s);
                    }
                }
            }
            return list;
        }

        private static string GetDictString(Dictionary<string, object> dict, string key)
        {
            object val;
            if (dict.TryGetValue(key, out val) && val != null)
            {
                return val.ToString();
            }
            return "";
        }

        private static List<DiskInfoItem> GetDiskInfo()
        {
            List<DiskInfoItem> list = new List<DiskInfoItem>();
            DriveInfo[] drives = DriveInfo.GetDrives();
            for (int i = 0; i < drives.Length; i++)
            {
                DriveInfo d = drives[i];
                try
                {
                    if (d.DriveType != DriveType.Fixed || !d.IsReady) continue;
                    long total = d.TotalSize;
                    long free = d.AvailableFreeSpace;
                    long used = Math.Max(0, total - free);
                    double pct = total > 0 ? Math.Round((double)used / (double)total * 100.0, 1) : 0.0;
                    DiskInfoItem item = new DiskInfoItem();
                    item.drive = d.Name.TrimEnd('\\');
                    item.total = total;
                    item.used = used;
                    item.free = free;
                    item.used_percent = pct;
                    list.Add(item);
                }
                catch { }
            }
            return list;
        }

        private static string ReadHkcuString(string subKey, string valueName)
        {
            try
            {
                using (RegistryKey key = Registry.CurrentUser.OpenSubKey(subKey, false))
                {
                    if (key == null) return null;
                    string s = key.GetValue(valueName) as string;
                    if (!string.IsNullOrWhiteSpace(s))
                    {
                        return Environment.ExpandEnvironmentVariables(s.Trim());
                    }
                }
            }
            catch { }
            return null;
        }

        private static string ReadFirstLine(string filePath)
        {
            if (!File.Exists(filePath)) return null;
            try
            {
                string content = File.ReadAllText(filePath, Encoding.UTF8).Trim();
                if (string.IsNullOrEmpty(content)) return null;
                string[] lines = content.Split(new char[] { '\r', '\n' }, StringSplitOptions.RemoveEmptyEntries);
                return lines.Length > 0 ? lines[0].Trim().TrimStart('\uFEFF') : null;
            }
            catch
            {
                return null;
            }
        }

        private static bool IsValidAbsDir(string text)
        {
            if (string.IsNullOrWhiteSpace(text)) return false;
            if (text.StartsWith("MyDocument", StringComparison.OrdinalIgnoreCase)) return false;
            try
            {
                string expanded = Environment.ExpandEnvironmentVariables(text.Trim());
                return Path.IsPathRooted(expanded) && Directory.Exists(expanded);
            }
            catch
            {
                return false;
            }
        }

        private static List<ScanDirItem> DetectDefaultDirs()
        {
            List<ScanDirItem> results = new List<ScanDirItem>();
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            Action<string, string, string, string, bool, string> addDir = delegate(string id, string label, string category, string rawPath, bool enabled, string note)
            {
                if (string.IsNullOrWhiteSpace(rawPath)) return;
                try
                {
                    string expanded = Environment.ExpandEnvironmentVariables(rawPath);
                    if (!Directory.Exists(expanded)) return;
                    string full = Path.GetFullPath(expanded).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                    if (full.Length == 2 && full[1] == ':') full += "\\";
                    if (!seen.Add(full)) return;
                    ScanDirItem item = new ScanDirItem();
                    item.id = id;
                    item.label = label;
                    item.category = category;
                    item.path = full;
                    item.enabled = enabled;
                    item.note = note;
                    results.Add(item);
                }
                catch { }
            };

            string userProfile = Environment.GetFolderPath(Environment.SpecialFolder.UserProfile);
            string appData = Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData);

            string regDl = ReadHkcuString(
                @"Software\Microsoft\Windows\CurrentVersion\Explorer\User Shell Folders",
                "{374DE290-123F-4565-9164-39C4925E467B}");
            if (!string.IsNullOrEmpty(regDl))
            {
                addDir("browser_default", "浏览器默认下载", "browser", regDl, true, "系统默认下载目录（Chrome / Edge 等浏览器共用）");
            }
            addDir("browser_downloads_fallback", "浏览器默认下载", "browser", Path.Combine(userProfile, "Downloads"), true, "用户 Downloads 目录");

            HashSet<string> skipAccounts = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            skipAccounts.Add("all_users");
            skipAccounts.Add("backup");
            skipAccounts.Add("all users");
            skipAccounts.Add("wmpf");

            List<string> xwxRoots = new List<string>();
            xwxRoots.Add(Path.Combine(userProfile, "xwechat_files"));
            xwxRoots.Add(Path.Combine(userProfile, "Documents", "xwechat_files"));
            string xwxCfg = Path.Combine(appData, @"Tencent\xwechat\All Users\config");
            if (Directory.Exists(xwxCfg))
            {
                try
                {
                    string[] cfgFiles = Directory.GetFiles(xwxCfg);
                    for (int i = 0; i < cfgFiles.Length; i++)
                    {
                        string line = ReadFirstLine(cfgFiles[i]);
                        if (IsValidAbsDir(line))
                        {
                            string baseDir = Environment.ExpandEnvironmentVariables(line);
                            string cand = Path.Combine(baseDir, "xwechat_files");
                            xwxRoots.Add(Directory.Exists(cand) ? cand : baseDir);
                        }
                    }
                }
                catch { }
            }

            HashSet<string> seenXwxRoots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int r = 0; r < xwxRoots.Count; r++)
            {
                string root = xwxRoots[r];
                if (!Directory.Exists(root)) continue;
                string fullRoot = Path.GetFullPath(root);
                if (!seenXwxRoots.Add(fullRoot)) continue;
                try
                {
                    string[] accDirs = Directory.GetDirectories(fullRoot);
                    Array.Sort(accDirs, StringComparer.OrdinalIgnoreCase);
                    for (int a = 0; a < accDirs.Length; a++)
                    {
                        string accName = Path.GetFileName(accDirs[a]);
                        if (skipAccounts.Contains(accName)) continue;
                        addDir("wx4_file_" + accName, "微信4.0 接收文件 (" + accName + ")", "wechat",
                            Path.Combine(accDirs[a], "msg", "file"), true, "仅扫描接收文件目录，不会触碰聊天记录数据库");
                        addDir("wx4_video_" + accName, "微信4.0 接收视频 (" + accName + ")", "wechat_video",
                            Path.Combine(accDirs[a], "msg", "video"), false, "视频文件通常体积较大，按需勾选扫描");
                    }
                }
                catch { }
            }

            List<string> wx3Roots = new List<string>();
            wx3Roots.Add(Path.Combine(userProfile, "Documents", "WeChat Files"));
            string regWx3 = ReadHkcuString(@"Software\Tencent\WeChat", "FileSavePath");
            if (IsValidAbsDir(regWx3))
            {
                string cand = Path.Combine(regWx3, "WeChat Files");
                wx3Roots.Add(Directory.Exists(cand) ? cand : regWx3);
            }
            string iniLine = ReadFirstLine(Path.Combine(appData, @"Tencent\WeChat\All Users\config\3ebffe94.ini"));
            if (IsValidAbsDir(iniLine))
            {
                string baseDir = Environment.ExpandEnvironmentVariables(iniLine);
                string cand = Path.Combine(baseDir, "WeChat Files");
                wx3Roots.Add(Directory.Exists(cand) ? cand : baseDir);
            }

            HashSet<string> seenWx3Roots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int r = 0; r < wx3Roots.Count; r++)
            {
                string root = wx3Roots[r];
                if (!Directory.Exists(root)) continue;
                string fullRoot = Path.GetFullPath(root);
                if (!seenWx3Roots.Add(fullRoot)) continue;
                try
                {
                    string[] accDirs = Directory.GetDirectories(fullRoot);
                    Array.Sort(accDirs, StringComparer.OrdinalIgnoreCase);
                    for (int a = 0; a < accDirs.Length; a++)
                    {
                        string accName = Path.GetFileName(accDirs[a]);
                        if (skipAccounts.Contains(accName)) continue;
                        addDir("wx3_file_" + accName, "微信3.x 接收文件 (" + accName + ")", "wechat",
                            Path.Combine(accDirs[a], "FileStorage", "File"), true, "仅扫描接收文件目录，不会触碰聊天记录数据库");
                        addDir("wx3_video_" + accName, "微信3.x 接收视频 (" + accName + ")", "wechat_video",
                            Path.Combine(accDirs[a], "FileStorage", "Video"), false, "视频文件通常体积较大，按需勾选扫描");
                    }
                }
                catch { }
            }

            return results;
        }

        private static string ClassifyExt(string ext)
        {
            string e = (ext ?? "").ToLowerInvariant();
            switch (e)
            {
                case ".doc":
                case ".docx":
                case ".xls":
                case ".xlsx":
                case ".ppt":
                case ".pptx":
                case ".pdf":
                case ".txt":
                case ".csv":
                case ".md":
                case ".rtf":
                case ".wps":
                case ".et":
                case ".dps":
                    return "document";
                case ".zip":
                case ".rar":
                case ".7z":
                case ".tar":
                case ".gz":
                case ".bz2":
                case ".xz":
                    return "archive";
                case ".exe":
                case ".msi":
                case ".dmg":
                case ".apk":
                case ".msix":
                case ".appx":
                    return "installer";
                case ".jpg":
                case ".jpeg":
                case ".png":
                case ".gif":
                case ".webp":
                case ".bmp":
                case ".svg":
                case ".ico":
                case ".heic":
                    return "image";
                case ".mp4":
                case ".mov":
                case ".avi":
                case ".mkv":
                case ".wmv":
                case ".flv":
                case ".webm":
                case ".m4v":
                    return "video";
                case ".mp3":
                case ".wav":
                case ".flac":
                case ".aac":
                case ".m4a":
                case ".ogg":
                case ".wma":
                    return "audio";
                default:
                    return "other";
            }
        }

        private static string GetTypeLabel(string key)
        {
            switch (key)
            {
                case "video": return "视频";
                case "document": return "文档";
                case "archive": return "压缩包";
                case "installer": return "安装包";
                case "image": return "图片";
                case "audio": return "音频";
                default: return "其他";
            }
        }

        private static string GetSourceLabel(string key)
        {
            switch (key)
            {
                case "wechat": return "微信接收文件";
                case "wechat_video": return "微信接收视频";
                case "browser": return "浏览器下载";
                default: return "自定义目录";
            }
        }

        private static string ToExtendedPath(string path)
        {
            if (string.IsNullOrEmpty(path)) return path;
            if (path.StartsWith(@"\\?\", StringComparison.Ordinal)) return path;
            if (path.StartsWith(@"\\", StringComparison.Ordinal)) return @"\\?\UNC\" + path.Substring(2);
            return @"\\?\" + path;
        }

        private static string SafeGetFullPath(string path)
        {
            try { return Path.GetFullPath(path); }
            catch { return path ?? ""; }
        }

        private static string JoinChildPath(string dir, string name)
        {
            if (string.IsNullOrEmpty(dir)) return name ?? "";
            if (dir.EndsWith("\\", StringComparison.Ordinal)) return dir + name;
            return dir + "\\" + name;
        }

        private static string GetExtSafe(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return "";
            int idx = fileName.LastIndexOf('.');
            if (idx > 0 && idx < fileName.Length - 1)
            {
                return fileName.Substring(idx).ToLowerInvariant();
            }
            return "";
        }

        private static string GetFileNameWithoutExtSafe(string fileName)
        {
            if (string.IsNullOrEmpty(fileName)) return "";
            int idx = fileName.LastIndexOf('.');
            if (idx > 0)
            {
                return fileName.Substring(0, idx);
            }
            return fileName;
        }

        private static double FileTimeToUnixSeconds(System.Runtime.InteropServices.ComTypes.FILETIME ft)
        {
            try
            {
                long ticks = ((long)ft.dwHighDateTime << 32) | (long)(uint)ft.dwLowDateTime;
                if (ticks <= 0) return 0;
                DateTime utc = DateTime.FromFileTimeUtc(ticks);
                double sec = (utc - UnixEpoch).TotalSeconds;
                return sec < 0 ? 0 : sec;
            }
            catch
            {
                return 0;
            }
        }

        private static bool IsCopyLikeName(string name)
        {
            try
            {
                string stem = GetFileNameWithoutExtSafe(name);
                return !string.IsNullOrEmpty(stem) && CopyNameSuffixRegex.IsMatch(stem);
            }
            catch
            {
                return false;
            }
        }

        private static string GetBaseFileNameKey(string fileName)
        {
            try
            {
                string ext = GetExtSafe(fileName);
                string stem = GetFileNameWithoutExtSafe(fileName);
                string current = (stem ?? "").Trim();
                while (true)
                {
                    string next = CopyNameSuffixRegex.Replace(current, "").Trim();
                    if (next.Length == 0 || next == current) break;
                    current = next;
                }
                return current + ext;
            }
            catch
            {
                return fileName ?? "";
            }
        }

        private static List<SimilarGroupItem> BuildSimilarNameGroups(List<FileEntryItem> files)
        {
            Dictionary<string, List<FileEntryItem>> buckets = new Dictionary<string, List<FileEntryItem>>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < files.Count; i++)
            {
                FileEntryItem f = files[i];
                if (f.size <= 0) continue;
                string key = GetBaseFileNameKey(f.name);
                if (string.IsNullOrWhiteSpace(key)) continue;
                List<FileEntryItem> list;
                if (!buckets.TryGetValue(key, out list))
                {
                    list = new List<FileEntryItem>();
                    buckets[key] = list;
                }
                list.Add(f);
            }

            List<SimilarGroupItem> groups = new List<SimilarGroupItem>();
            foreach (KeyValuePair<string, List<FileEntryItem>> kv in buckets)
            {
                List<FileEntryItem> members = kv.Value;
                if (members.Count < 2) continue;

                // 仅收录包含副本后缀命名，或存在不同大小/不同重复组的历史同名系列
                bool hasCopyLike = false;
                bool hasDiffContent = false;
                long firstSize = members[0].size;
                string firstDup = members[0].dup_group_id;
                for (int i = 0; i < members.Count; i++)
                {
                    if (members[i].copy_like) hasCopyLike = true;
                    if (members[i].size != firstSize) hasDiffContent = true;
                    if (firstDup == null || members[i].dup_group_id != firstDup) hasDiffContent = true;
                }
                if (!hasCopyLike && !hasDiffContent) continue;

                members.Sort(delegate(FileEntryItem a, FileEntryItem b)
                {
                    return b.mtime.CompareTo(a.mtime);
                });

                long totalSize = 0;
                List<long> ids = new List<long>(members.Count);
                for (int i = 0; i < members.Count; i++)
                {
                    totalSize += members[i].size;
                    ids.Add(members[i].id);
                }
                long reclaim = Math.Max(0, totalSize - members[0].size);

                SimilarGroupItem sg = new SimilarGroupItem();
                sg.base_name = kv.Key;
                sg.count = members.Count;
                sg.total_size = totalSize;
                sg.reclaimable_size = reclaim;
                sg.file_type = members[0].file_type;
                sg.file_ids = ids;
                groups.Add(sg);
            }

            groups.Sort(delegate(SimilarGroupItem a, SimilarGroupItem b)
            {
                int c = b.reclaimable_size.CompareTo(a.reclaimable_size);
                if (c != 0) return c;
                c = b.count.CompareTo(a.count);
                if (c != 0) return c;
                return b.total_size.CompareTo(a.total_size);
            });

            for (int i = 0; i < groups.Count; i++)
            {
                groups[i].group_id = "sim_" + (i + 1).ToString();
            }
            return groups;
        }

        private static string BytesToHex(byte[] bytes)
        {
            StringBuilder sb = new StringBuilder(bytes.Length * 2);
            for (int i = 0; i < bytes.Length; i++)
            {
                sb.Append(bytes[i].ToString("x2"));
            }
            return sb.ToString();
        }

        private static bool CalcQuickHash(string filePath, long fileSize, out string digest, out bool isFullHash)
        {
            digest = null;
            isFullHash = false;
            try
            {
                using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete))
                using (SHA256 sha = SHA256.Create())
                {
                    if (fileSize <= QuickHashThreshold)
                    {
                        byte[] hash = sha.ComputeHash(fs);
                        digest = BytesToHex(hash);
                        isFullHash = true;
                        return true;
                    }
                    byte[] head = new byte[QuickHashChunk];
                    int hn = ReadFully(fs, head, QuickHashChunk);
                    sha.TransformBlock(head, 0, hn, head, 0);

                    fs.Seek(Math.Max(0, fileSize - QuickHashChunk), SeekOrigin.Begin);
                    byte[] tail = new byte[QuickHashChunk];
                    int tn = ReadFully(fs, tail, QuickHashChunk);
                    sha.TransformFinalBlock(tail, 0, tn);
                    digest = BytesToHex(sha.Hash);
                    isFullHash = false;
                    return true;
                }
            }
            catch
            {
                return false;
            }
        }

        private static string CalcFullHash(string filePath)
        {
            try
            {
                using (FileStream fs = new FileStream(filePath, FileMode.Open, FileAccess.Read, FileShare.ReadWrite | FileShare.Delete, FullHashBufSize))
                using (SHA256 sha = SHA256.Create())
                {
                    byte[] hash = sha.ComputeHash(fs);
                    return BytesToHex(hash);
                }
            }
            catch
            {
                return null;
            }
        }

        private static int ReadFully(Stream s, byte[] buf, int count)
        {
            int total = 0;
            while (total < count)
            {
                int n = s.Read(buf, total, count - total);
                if (n <= 0) break;
                total += n;
            }
            return total;
        }

        private static VisualStatsData BuildVisualStats(List<FileEntryItem> files, List<DupGroupItem> dupGroups)
        {
            long totalSize = 0;
            Dictionary<string, long[]> srcMap = new Dictionary<string, long[]>();
            Dictionary<string, long[]> typeMap = new Dictionary<string, long[]>();

            for (int i = 0; i < files.Count; i++)
            {
                FileEntryItem f = files[i];
                totalSize += f.size;

                string srcKey = f.category;
                if (srcKey != "wechat" && srcKey != "wechat_video" && srcKey != "browser" && srcKey != "custom")
                {
                    srcKey = "custom";
                }
                long[] sArr;
                if (!srcMap.TryGetValue(srcKey, out sArr))
                {
                    sArr = new long[2];
                    srcMap[srcKey] = sArr;
                }
                sArr[0] += 1;
                sArr[1] += f.size;

                string tKey = string.IsNullOrEmpty(f.file_type) ? "other" : f.file_type;
                long[] tArr;
                if (!typeMap.TryGetValue(tKey, out tArr))
                {
                    tArr = new long[2];
                    typeMap[tKey] = tArr;
                }
                tArr[0] += 1;
                tArr[1] += f.size;
            }

            List<BucketStatItem> bySource = new List<BucketStatItem>();
            foreach (KeyValuePair<string, long[]> kv in srcMap)
            {
                BucketStatItem b = new BucketStatItem();
                b.key = kv.Key;
                b.label = GetSourceLabel(kv.Key);
                b.count = (int)kv.Value[0];
                b.size = kv.Value[1];
                b.percent = totalSize > 0 ? Math.Round((double)b.size / (double)totalSize * 100.0, 1) : 0.0;
                bySource.Add(b);
            }
            bySource.Sort(delegate(BucketStatItem a, BucketStatItem b)
            {
                int c = b.size.CompareTo(a.size);
                return c != 0 ? c : b.count.CompareTo(a.count);
            });

            List<BucketStatItem> byType = new List<BucketStatItem>();
            foreach (KeyValuePair<string, long[]> kv in typeMap)
            {
                BucketStatItem b = new BucketStatItem();
                b.key = kv.Key;
                b.label = GetTypeLabel(kv.Key);
                b.count = (int)kv.Value[0];
                b.size = kv.Value[1];
                b.percent = totalSize > 0 ? Math.Round((double)b.size / (double)totalSize * 100.0, 1) : 0.0;
                byType.Add(b);
            }
            byType.Sort(delegate(BucketStatItem a, BucketStatItem b)
            {
                int c = b.size.CompareTo(a.size);
                return c != 0 ? c : b.count.CompareTo(a.count);
            });

            List<FileEntryItem> sortedFiles = new List<FileEntryItem>(files);
            sortedFiles.Sort(delegate(FileEntryItem a, FileEntryItem b)
            {
                int c = b.size.CompareTo(a.size);
                return c != 0 ? c : b.mtime.CompareTo(a.mtime);
            });

            List<TopFileStatItem> topList = new List<TopFileStatItem>();
            int limit = Math.Min(10, sortedFiles.Count);
            for (int i = 0; i < limit; i++)
            {
                FileEntryItem f = sortedFiles[i];
                TopFileStatItem t = new TopFileStatItem();
                t.id = f.id;
                t.name = f.name;
                t.size = f.size;
                t.category = f.category;
                t.source_label = f.source_label;
                t.path = f.path;
                t.dir = f.dir;
                t.dup_count = f.dup_count;
                topList.Add(t);
            }

            long reclaim = 0;
            for (int i = 0; i < dupGroups.Count; i++)
            {
                reclaim += dupGroups[i].reclaimable_size;
            }
            double reclaimPct = totalSize > 0 ? Math.Round((double)reclaim / (double)totalSize * 100.0, 1) : 0.0;

            VisualStatsData vs = new VisualStatsData();
            vs.by_source = bySource;
            vs.by_type = byType;
            vs.top_large_files = topList;
            vs.reclaimable_size = reclaim;
            vs.total_size = totalSize;
            vs.reclaimable_percent = reclaimPct;
            return vs;
        }

        private class QuickResultPair
        {
            public FileEntryItem File;
            public string Digest;
            public bool IsFull;
        }

        private static ScanResultData ScanDirectories(List<ScanDirItem> dirs, long minSize, ScanJobState job)
        {
            Stopwatch sw = Stopwatch.StartNew();
            int threadCount = Math.Max(1, Math.Min(Environment.ProcessorCount, 8));

            List<FileEntryItem> files = new List<FileEntryItem>();
            HashSet<string> seenFiles = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            List<string> scannedRoots = new List<string>();
            HashSet<string> seenRoots = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            long totalSize = 0;
            int skippedSmallCount = 0;
            long skippedSmallSize = 0;
            int skippedLongPathCount = 0;
            long skippedLongPathSize = 0;
            long nextId = 1;

            Interlocked.Exchange(ref job.phase_hashing, 0);
            Interlocked.Exchange(ref job.scanned_count, 0);
            Interlocked.Exchange(ref job.hashed_count, 0);
            Interlocked.Exchange(ref job.hash_total, 0);

            for (int d = 0; d < dirs.Count; d++)
            {
                if (job.cancel_requested) return null;
                ScanDirItem dirItem = dirs[d];
                string rootFull;
                try
                {
                    if (string.IsNullOrWhiteSpace(dirItem.path) || !Directory.Exists(dirItem.path)) continue;
                    rootFull = Path.GetFullPath(dirItem.path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                }
                catch
                {
                    skippedLongPathCount++;
                    continue;
                }
                if (rootFull.Length == 2 && rootFull[1] == ':') rootFull += "\\";
                if (seenRoots.Add(rootFull))
                {
                    scannedRoots.Add(rootFull);
                }

                Stack<string> stack = new Stack<string>();
                stack.Push(rootFull);
                while (stack.Count > 0)
                {
                    if (job.cancel_requested) return null;
                    string current = stack.Pop();
                    string searchPattern = ToExtendedPath(JoinChildPath(current, "*"));
                    WIN32_FIND_DATAW findData;
                    IntPtr hFind = FindFirstFileW(searchPattern, out findData);
                    if (hFind == INVALID_HANDLE_VALUE)
                    {
                        continue;
                    }

                    try
                    {
                        do
                        {
                            if (job.cancel_requested) return null;
                            string fname = findData.cFileName;
                            if (string.IsNullOrEmpty(fname) || fname == "." || fname == "..") continue;
                            if ((findData.dwFileAttributes & FILE_ATTRIBUTE_REPARSE_POINT) != 0) continue;

                            string childPath = JoinChildPath(current, fname);

                            if ((findData.dwFileAttributes & FILE_ATTRIBUTE_DIRECTORY) != 0)
                            {
                                if (childPath.Length >= 248)
                                {
                                    skippedLongPathCount++;
                                    continue;
                                }
                                stack.Push(childPath);
                                continue;
                            }

                            string lower = fname.ToLowerInvariant();
                            if (lower == "desktop.ini" || lower == "thumbs.db" || fname.StartsWith("~$")) continue;

                            long fileSize = ((long)findData.nFileSizeHigh << 32) | (long)findData.nFileSizeLow;
                            if (childPath.Length >= 260)
                            {
                                skippedLongPathCount++;
                                skippedLongPathSize += fileSize;
                                continue;
                            }

                            if (!seenFiles.Add(childPath)) continue;

                            if (minSize > 0 && fileSize < minSize)
                            {
                                skippedSmallCount++;
                                skippedSmallSize += fileSize;
                                if (((files.Count + skippedSmallCount) & 127) == 0)
                                {
                                    Interlocked.Exchange(ref job.scanned_count, files.Count + skippedSmallCount);
                                }
                                continue;
                            }

                            double mtime = FileTimeToUnixSeconds(findData.ftLastWriteTime);
                            string ext = GetExtSafe(fname);
                            FileEntryItem entry = new FileEntryItem();
                            entry.id = nextId++;
                            entry.path = childPath;
                            entry.name = fname;
                            entry.dir = current;
                            entry.ext = ext;
                            entry.file_type = ClassifyExt(ext);
                            entry.size = fileSize;
                            entry.mtime = Math.Round(mtime, 3);
                            entry.category = dirItem.category;
                            entry.source_label = dirItem.label;
                            entry.copy_like = IsCopyLikeName(fname);
                            entry.dup_group_id = null;
                            entry.dup_count = 1;

                            files.Add(entry);
                            totalSize += fileSize;
                            if (((files.Count + skippedSmallCount) & 63) == 0)
                            {
                                Interlocked.Exchange(ref job.scanned_count, files.Count + skippedSmallCount);
                            }
                        } while (FindNextFileW(hFind, out findData));
                    }
                    finally
                    {
                        FindClose(hFind);
                    }
                }
            }
            Interlocked.Exchange(ref job.scanned_count, files.Count + skippedSmallCount);
            if (job.cancel_requested) return null;

            // 阶段 1：按 size > 0 分组
            Interlocked.Exchange(ref job.phase_hashing, 1);
            Dictionary<long, List<FileEntryItem>> sizeGroups = new Dictionary<long, List<FileEntryItem>>();
            for (int i = 0; i < files.Count; i++)
            {
                if (files[i].size > 0)
                {
                    List<FileEntryItem> grp;
                    if (!sizeGroups.TryGetValue(files[i].size, out grp))
                    {
                        grp = new List<FileEntryItem>();
                        sizeGroups[files[i].size] = grp;
                    }
                    grp.Add(files[i]);
                }
            }

            List<FileEntryItem> quickCandidates = new List<FileEntryItem>();
            foreach (List<FileEntryItem> grp in sizeGroups.Values)
            {
                if (grp.Count >= 2)
                {
                    quickCandidates.AddRange(grp);
                }
            }

            int quickTotal = quickCandidates.Count;
            Interlocked.Exchange(ref job.hash_total, quickTotal);

            // 阶段 2：多线程快速指纹
            ConcurrentBag<QuickResultPair> quickResults = new ConcurrentBag<QuickResultPair>();
            ParallelOptions popts = new ParallelOptions();
            popts.MaxDegreeOfParallelism = threadCount;

            if (quickTotal > 0)
            {
                Parallel.ForEach(quickCandidates, popts, delegate(FileEntryItem item, ParallelLoopState loopState)
                {
                    if (job.cancel_requested)
                    {
                        loopState.Stop();
                        return;
                    }
                    string digest;
                    bool isFull;
                    if (CalcQuickHash(item.path, item.size, out digest, out isFull))
                    {
                        QuickResultPair pair = new QuickResultPair();
                        pair.File = item;
                        pair.Digest = digest;
                        pair.IsFull = isFull;
                        quickResults.Add(pair);
                    }
                    Interlocked.Increment(ref job.hashed_count);
                });
            }
            if (job.cancel_requested) return null;

            Dictionary<string, List<QuickResultPair>> quickBuckets = new Dictionary<string, List<QuickResultPair>>();
            foreach (QuickResultPair pair in quickResults)
            {
                string key = pair.File.size.ToString() + ":" + pair.Digest;
                List<QuickResultPair> list;
                if (!quickBuckets.TryGetValue(key, out list))
                {
                    list = new List<QuickResultPair>();
                    quickBuckets[key] = list;
                }
                list.Add(pair);
            }

            ConcurrentDictionary<string, ConcurrentBag<FileEntryItem>> fullGroups = new ConcurrentDictionary<string, ConcurrentBag<FileEntryItem>>();
            List<FileEntryItem> fullCandidates = new List<FileEntryItem>();

            foreach (List<QuickResultPair> list in quickBuckets.Values)
            {
                if (list.Count < 2) continue;
                bool allFull = true;
                for (int i = 0; i < list.Count; i++)
                {
                    if (!list[i].IsFull) { allFull = false; break; }
                }
                if (allFull)
                {
                    ConcurrentBag<FileEntryItem> bag = fullGroups.GetOrAdd(list[0].Digest, new ConcurrentBag<FileEntryItem>());
                    for (int i = 0; i < list.Count; i++)
                    {
                        bag.Add(list[i].File);
                    }
                }
                else
                {
                    for (int i = 0; i < list.Count; i++)
                    {
                        fullCandidates.Add(list[i].File);
                    }
                }
            }

            Interlocked.Exchange(ref job.hash_total, quickTotal + fullCandidates.Count);

            // 阶段 3：多线程完整 SHA-256
            if (fullCandidates.Count > 0)
            {
                Parallel.ForEach(fullCandidates, popts, delegate(FileEntryItem item, ParallelLoopState loopState)
                {
                    if (job.cancel_requested)
                    {
                        loopState.Stop();
                        return;
                    }
                    string digest = CalcFullHash(item.path);
                    if (digest != null)
                    {
                        ConcurrentBag<FileEntryItem> bag = fullGroups.GetOrAdd(digest, new ConcurrentBag<FileEntryItem>());
                        bag.Add(item);
                    }
                    Interlocked.Increment(ref job.hashed_count);
                });
            }
            if (job.cancel_requested) return null;

            List<KeyValuePair<string, List<FileEntryItem>>> rawGroups = new List<KeyValuePair<string, List<FileEntryItem>>>();
            foreach (KeyValuePair<string, ConcurrentBag<FileEntryItem>> kv in fullGroups)
            {
                Dictionary<long, FileEntryItem> uniq = new Dictionary<long, FileEntryItem>();
                foreach (FileEntryItem fe in kv.Value)
                {
                    uniq[fe.id] = fe;
                }
                if (uniq.Count < 2) continue;
                List<FileEntryItem> members = new List<FileEntryItem>(uniq.Values);
                members.Sort(delegate(FileEntryItem a, FileEntryItem b)
                {
                    return b.mtime.CompareTo(a.mtime);
                });
                rawGroups.Add(new KeyValuePair<string, List<FileEntryItem>>(kv.Key, members));
            }

            rawGroups.Sort(delegate(KeyValuePair<string, List<FileEntryItem>> a, KeyValuePair<string, List<FileEntryItem>> b)
            {
                long recA = a.Value[0].size * (a.Value.Count - 1);
                long recB = b.Value[0].size * (b.Value.Count - 1);
                int c = recB.CompareTo(recA);
                if (c != 0) return c;
                c = b.Value.Count.CompareTo(a.Value.Count);
                if (c != 0) return c;
                return b.Value[0].size.CompareTo(a.Value[0].size);
            });

            List<DupGroupItem> dupGroups = new List<DupGroupItem>();
            long totalReclaimable = 0;
            int totalDupFiles = 0;
            for (int i = 0; i < rawGroups.Count; i++)
            {
                string gid = "dup_" + (i + 1).ToString();
                List<FileEntryItem> members = rawGroups[i].Value;
                long sz = members[0].size;
                int cnt = members.Count;
                long reclaim = sz * (cnt - 1);
                List<long> ids = new List<long>(cnt);
                for (int m = 0; m < cnt; m++)
                {
                    members[m].dup_group_id = gid;
                    members[m].dup_count = cnt;
                    ids.Add(members[m].id);
                }
                DupGroupItem dg = new DupGroupItem();
                dg.group_id = gid;
                dg.hash_short = rawGroups[i].Key.Length >= 12 ? rawGroups[i].Key.Substring(0, 12) : rawGroups[i].Key;
                dg.size = sz;
                dg.count = cnt;
                dg.reclaimable_size = reclaim;
                dg.display_name = members[0].name;
                dg.file_type = members[0].file_type;
                dg.file_ids = ids;
                dupGroups.Add(dg);
                totalReclaimable += reclaim;
                totalDupFiles += cnt;
            }

            List<SimilarGroupItem> similarGroups = BuildSimilarNameGroups(files);

            sw.Stop();
            scannedRoots.Sort(StringComparer.OrdinalIgnoreCase);

            ScanSummaryData summary = new ScanSummaryData();
            summary.total_files = files.Count;
            summary.total_size = totalSize;
            summary.dup_group_count = dupGroups.Count;
            summary.dup_file_count = totalDupFiles;
            summary.reclaimable_size = totalReclaimable;
            summary.similar_group_count = similarGroups.Count;
            summary.elapsed_ms = sw.ElapsedMilliseconds;
            summary.thread_count = threadCount;
            summary.min_size = minSize;
            summary.skipped_small_count = skippedSmallCount;
            summary.skipped_small_size = skippedSmallSize;
            summary.skipped_long_path_count = skippedLongPathCount;
            summary.skipped_long_path_size = skippedLongPathSize;

            ScanResultData res = new ScanResultData();
            res.summary = summary;
            res.files = files;
            res.duplicate_groups = dupGroups;
            res.similar_name_groups = similarGroups;
            res.visual_stats = BuildVisualStats(files, dupGroups);
            res.disk_info = GetDiskInfo();
            res.scanned_roots = scannedRoots;
            return res;
        }

        private static bool IsPathWithinRoots(string targetPath, List<string> allowedRoots)
        {
            if (string.IsNullOrWhiteSpace(targetPath) || allowedRoots == null || allowedRoots.Count == 0)
            {
                return false;
            }
            try
            {
                string fullTarget = Path.GetFullPath(targetPath);
                if (!File.Exists(fullTarget)) return false;
                FileAttributes attr = File.GetAttributes(fullTarget);
                if ((attr & FileAttributes.Directory) != 0 || (attr & FileAttributes.ReparsePoint) != 0)
                {
                    return false;
                }

                for (int i = 0; i < allowedRoots.Count; i++)
                {
                    string root = Path.GetFullPath(allowedRoots[i]).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
                    if (fullTarget.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }
            catch
            {
                return false;
            }
            return false;
        }

        private static string GetUniqueDestPath(string targetDir, string fileName)
        {
            string candidate = Path.Combine(targetDir, fileName);
            if (!File.Exists(candidate)) return candidate;
            string stem = Path.GetFileNameWithoutExtension(fileName);
            string ext = Path.GetExtension(fileName);
            for (int n = 1; n < 10000; n++)
            {
                string next = Path.Combine(targetDir, stem + "_" + n.ToString() + ext);
                if (!File.Exists(next)) return next;
            }
            return Path.Combine(targetDir, stem + "_" + GenerateRandomHexToken(3) + ext);
        }

        private static void MoveFiles(
            List<string> paths,
            string targetDir,
            List<string> allowedRoots,
            out List<string> moved,
            out List<OpFailItem> failed,
            out long movedBytes)
        {
            moved = new List<string>();
            failed = new List<OpFailItem>();
            movedBytes = 0;
            string destRoot = Path.GetFullPath(targetDir).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
            string destRootDrive = Path.GetPathRoot(destRoot) ?? "";
            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

            for (int i = 0; i < paths.Count; i++)
            {
                string raw = paths[i];
                if (string.IsNullOrWhiteSpace(raw)) continue;
                string full;
                try { full = Path.GetFullPath(raw); }
                catch
                {
                    OpFailItem df = new OpFailItem();
                    df.path = raw;
                    df.error = "路径格式无效";
                    failed.Add(df);
                    continue;
                }
                if (!seen.Add(full)) continue;

                if (!IsPathWithinRoots(full, allowedRoots))
                {
                    OpFailItem df = new OpFailItem();
                    df.path = full;
                    df.error = "安全校验未通过：文件不在已扫描目录内或已不存在";
                    failed.Add(df);
                    continue;
                }

                string srcDir = (Path.GetDirectoryName(full) ?? "").TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar);
                if (string.Equals(srcDir, destRoot, StringComparison.OrdinalIgnoreCase))
                {
                    OpFailItem df = new OpFailItem();
                    df.path = full;
                    df.error = "已在目标文件夹中";
                    failed.Add(df);
                    continue;
                }

                long size = 0;
                try { size = new FileInfo(full).Length; } catch { }
                string destPath = GetUniqueDestPath(destRoot, Path.GetFileName(full));
                string srcDrive = Path.GetPathRoot(full) ?? "";

                try
                {
                    if (string.Equals(srcDrive, destRootDrive, StringComparison.OrdinalIgnoreCase))
                    {
                        File.Move(full, destPath);
                    }
                    else
                    {
                        // 跨盘符安全迁移：先复制并核对大小一致后再删除源文件
                        File.Copy(full, destPath, false);
                        FileInfo dstFi = new FileInfo(destPath);
                        if (!dstFi.Exists || dstFi.Length != size)
                        {
                            try { if (File.Exists(destPath)) File.Delete(destPath); } catch { }
                            throw new IOException("复制校验未通过，已保留源文件");
                        }
                        File.Delete(full);
                    }
                    moved.Add(full);
                    movedBytes += size;
                }
                catch (Exception ex)
                {
                    OpFailItem df = new OpFailItem();
                    df.path = full;
                    df.error = ex.Message;
                    failed.Add(df);
                }
            }
        }

        private static void ClearReadOnly(string filePath)
        {
            try
            {
                FileAttributes attr = File.GetAttributes(filePath);
                if ((attr & FileAttributes.ReadOnly) != 0)
                {
                    File.SetAttributes(filePath, attr & ~FileAttributes.ReadOnly);
                }
            }
            catch { }
        }

        private static bool SingleMoveToRecycleBin(string fullPath, out string errorMsg)
        {
            errorMsg = "";
            try
            {
                SHFILEOPSTRUCT op = new SHFILEOPSTRUCT();
                op.hwnd = IntPtr.Zero;
                op.wFunc = FO_DELETE;
                op.pFrom = fullPath + "\0\0";
                op.pTo = null;
                op.fFlags = (ushort)(FOF_ALLOWUNDO | FOF_NOCONFIRMATION | FOF_SILENT | FOF_NOERRORUI);
                op.fAnyOperationsAborted = false;
                op.hNameMappings = IntPtr.Zero;
                op.lpszProgressTitle = null;

                int ret = SHFileOperationW(ref op);
                if (!File.Exists(fullPath))
                {
                    return true;
                }
                if (ret != 0)
                {
                    errorMsg = "移入回收站失败（错误码: " + ret.ToString() + "）";
                }
                else if (op.fAnyOperationsAborted)
                {
                    errorMsg = "回收站操作被系统中止";
                }
                else
                {
                    errorMsg = "文件未被移除，可能正被其他程序占用";
                }
                return false;
            }
            catch (Exception ex)
            {
                errorMsg = ex.Message;
                return false;
            }
        }

        private static string FormatWin32DeleteError(int err)
        {
            if (err == 5) return "访问被拒绝（权限不足或被安全软件拦截）";
            if (err == 32 || err == 33) return "文件正被其他程序占用，请关闭相关软件后重试";
            return "删除失败（Win32 错误码: " + err.ToString() + "）";
        }

        private static void DeleteFiles(
            List<string> paths,
            List<string> allowedRoots,
            bool permanent,
            out List<string> deleted,
            out List<OpFailItem> failed,
            out long freedBytes)
        {
            deleted = new List<string>();
            failed = new List<OpFailItem>();
            freedBytes = 0;

            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            List<KeyValuePair<string, long>> validTargets = new List<KeyValuePair<string, long>>();

            for (int i = 0; i < paths.Count; i++)
            {
                string raw = paths[i];
                if (string.IsNullOrWhiteSpace(raw)) continue;
                string full;
                try { full = Path.GetFullPath(raw); }
                catch
                {
                    OpFailItem df = new OpFailItem();
                    df.path = raw;
                    df.error = "路径格式无效";
                    failed.Add(df);
                    continue;
                }
                if (!seen.Add(full)) continue;

                if (!IsPathWithinRoots(full, allowedRoots))
                {
                    OpFailItem df = new OpFailItem();
                    df.path = full;
                    df.error = "安全校验未通过：文件不在已扫描目录内或已不存在";
                    failed.Add(df);
                    continue;
                }

                long size = 0;
                try { size = new FileInfo(full).Length; } catch { }
                validTargets.Add(new KeyValuePair<string, long>(full, size));
            }

            if (validTargets.Count == 0) return;

            if (permanent)
            {
                // 多线程并发永久删除
                int workers = Math.Max(1, Math.Min(Environment.ProcessorCount, 8));
                ParallelOptions popts = new ParallelOptions();
                popts.MaxDegreeOfParallelism = workers;
                ConcurrentBag<KeyValuePair<string, long>> okBag = new ConcurrentBag<KeyValuePair<string, long>>();
                ConcurrentBag<OpFailItem> failBag = new ConcurrentBag<OpFailItem>();

                Parallel.ForEach(validTargets, popts, delegate(KeyValuePair<string, long> kv)
                {
                    try
                    {
                        int winErr;
                        if (DeleteFileFastW(kv.Key, out winErr))
                        {
                            okBag.Add(kv);
                        }
                        else
                        {
                            OpFailItem df = new OpFailItem();
                            df.path = kv.Key;
                            df.error = FormatWin32DeleteError(winErr);
                            failBag.Add(df);
                        }
                    }
                    catch (Exception ex)
                    {
                        OpFailItem df = new OpFailItem();
                        df.path = kv.Key;
                        df.error = ex.Message;
                        failBag.Add(df);
                    }
                });

                foreach (KeyValuePair<string, long> kv in okBag)
                {
                    deleted.Add(kv.Key);
                    freedBytes += kv.Value;
                }
                foreach (OpFailItem df in failBag)
                {
                    failed.Add(df);
                }
                return;
            }

            // 批量调用 SHFileOperationW 移入回收站（每批最多 200 个）
            for (int start = 0; start < validTargets.Count; start += RecycleBatchSize)
            {
                int count = Math.Min(RecycleBatchSize, validTargets.Count - start);
                StringBuilder pFromSb = new StringBuilder(count * 80);
                for (int j = 0; j < count; j++)
                {
                    if (j > 0) pFromSb.Append('\0');
                    pFromSb.Append(validTargets[start + j].Key);
                }
                pFromSb.Append("\0\0");

                try
                {
                    SHFILEOPSTRUCT op = new SHFILEOPSTRUCT();
                    op.hwnd = IntPtr.Zero;
                    op.wFunc = FO_DELETE;
                    op.pFrom = pFromSb.ToString();
                    op.pTo = null;
                    op.fFlags = (ushort)(FOF_ALLOWUNDO | FOF_NOCONFIRMATION | FOF_SILENT | FOF_NOERRORUI);
                    op.fAnyOperationsAborted = false;
                    op.hNameMappings = IntPtr.Zero;
                    op.lpszProgressTitle = null;

                    SHFileOperationW(ref op);
                }
                catch { }

                for (int j = 0; j < count; j++)
                {
                    KeyValuePair<string, long> kv = validTargets[start + j];
                    if (!File.Exists(kv.Key))
                    {
                        deleted.Add(kv.Key);
                        freedBytes += kv.Value;
                    }
                    else
                    {
                        string err;
                        if (SingleMoveToRecycleBin(kv.Key, out err))
                        {
                            deleted.Add(kv.Key);
                            freedBytes += kv.Value;
                        }
                        else
                        {
                            OpFailItem df = new OpFailItem();
                            df.path = kv.Key;
                            df.error = err;
                            failed.Add(df);
                        }
                    }
                }
            }
        }

        // ================= 回收站模块（读取 $I/$R、批量直删、安全还原） =================

        private static string GetCurrentUserSid()
        {
            return WindowsIdentity.GetCurrent().User.Value;
        }

        private static List<string> GetUserRecycleBinDirs()
        {
            List<string> dirs = new List<string>();
            string sid;
            try { sid = GetCurrentUserSid(); }
            catch { return dirs; }

            DriveInfo[] drives = DriveInfo.GetDrives();
            for (int i = 0; i < drives.Length; i++)
            {
                DriveInfo d = drives[i];
                try
                {
                    if (d.DriveType != DriveType.Fixed || !d.IsReady) continue;
                    string binDir = Path.Combine(d.Name, "$Recycle.Bin", sid);
                    if (Directory.Exists(binDir))
                    {
                        dirs.Add(binDir);
                    }
                }
                catch { }
            }
            return dirs;
        }

        private static bool ParseRecycleInfoFile(string iPath, out long origSize, out double deletedAt, out string origPath)
        {
            origSize = 0;
            deletedAt = 0;
            origPath = "";
            try
            {
                byte[] bytes = File.ReadAllBytes(iPath);
                if (bytes.Length < 28) return false;
                long version = BitConverter.ToInt64(bytes, 0);
                origSize = BitConverter.ToInt64(bytes, 8);
                long fileTime = BitConverter.ToInt64(bytes, 16);
                if (origSize < 0) origSize = 0;
                try
                {
                    DateTime utc = DateTime.FromFileTimeUtc(fileTime);
                    deletedAt = Math.Max(0, (utc - UnixEpoch).TotalSeconds);
                }
                catch { deletedAt = 0; }

                if (version == 2)
                {
                    int charCount = BitConverter.ToInt32(bytes, 24);
                    int byteLen = charCount * 2;
                    if (charCount <= 0 || 28 + byteLen > bytes.Length) return false;
                    origPath = Encoding.Unicode.GetString(bytes, 28, byteLen).TrimEnd('\0');
                }
                else if (version == 1)
                {
                    int maxLen = Math.Min(520, bytes.Length - 24);
                    string raw = Encoding.Unicode.GetString(bytes, 24, maxLen);
                    int zero = raw.IndexOf('\0');
                    origPath = zero >= 0 ? raw.Substring(0, zero) : raw;
                }
                else
                {
                    return false;
                }
                return !string.IsNullOrWhiteSpace(origPath);
            }
            catch
            {
                return false;
            }
        }

        private static void ListRecycleBin(out List<RecycleItem> items, out Dictionary<string, RecycleEntry> entryMap, out long totalSize)
        {
            items = new List<RecycleItem>();
            entryMap = new Dictionary<string, RecycleEntry>(StringComparer.OrdinalIgnoreCase);
            totalSize = 0;

            List<string> binDirs = GetUserRecycleBinDirs();
            for (int b = 0; b < binDirs.Count; b++)
            {
                string binDir = binDirs[b];
                string drive = (Path.GetPathRoot(binDir) ?? "").TrimEnd('\\');
                string[] iFiles;
                try { iFiles = Directory.GetFiles(binDir, "$I*"); }
                catch { continue; }

                for (int i = 0; i < iFiles.Length; i++)
                {
                    try
                    {
                        string iPath = iFiles[i];
                        string iName = Path.GetFileName(iPath);
                        if (iName.Length < 3) continue;
                        string suffix = iName.Substring(2);
                        string rPath = Path.Combine(binDir, "$R" + suffix);

                        bool isFile = File.Exists(rPath);
                        bool isDir = !isFile && Directory.Exists(rPath);
                        if (!isFile && !isDir) continue;

                        long origSize;
                        double deletedAt;
                        string origPath;
                        if (!ParseRecycleInfoFile(iPath, out origSize, out deletedAt, out origPath))
                        {
                            continue;
                        }

                        if (isFile && origSize <= 0)
                        {
                            try { origSize = new FileInfo(rPath).Length; } catch { }
                        }

                        string id = drive.TrimEnd(':') + "_" + suffix;
                        string trimmedOrig = origPath.TrimEnd('\\', '/');
                        int lastSep = trimmedOrig.LastIndexOf('\\');
                        if (lastSep < 0) lastSep = trimmedOrig.LastIndexOf('/');
                        string origName = lastSep >= 0 && lastSep < trimmedOrig.Length - 1 ? trimmedOrig.Substring(lastSep + 1) : trimmedOrig;
                        if (string.IsNullOrEmpty(origName)) origName = origPath;
                        string origDir = lastSep > 0 ? trimmedOrig.Substring(0, lastSep) : "";
                        string ext = isDir ? "" : GetExtSafe(origName);

                        RecycleItem ri = new RecycleItem();
                        ri.id = id;
                        ri.name = origName;
                        ri.orig_path = origPath;
                        ri.orig_dir = origDir;
                        ri.drive = drive;
                        ri.size = origSize;
                        ri.deleted_at = Math.Round(deletedAt, 3);
                        ri.is_dir = isDir;
                        ri.file_type = isDir ? "folder" : ClassifyExt(ext);
                        items.Add(ri);

                        RecycleEntry re = new RecycleEntry();
                        re.id = id;
                        re.info_path = iPath;
                        re.data_path = rPath;
                        re.orig_path = origPath;
                        re.drive = drive;
                        re.size = origSize;
                        re.is_dir = isDir;
                        entryMap[id] = re;

                        totalSize += origSize;
                    }
                    catch
                    {
                        continue;
                    }
                }
            }

            items.Sort(delegate(RecycleItem a, RecycleItem b)
            {
                return b.deleted_at.CompareTo(a.deleted_at);
            });
        }

        private static RecycleSummaryData GetRecycleSummary()
        {
            List<RecycleItem> items;
            Dictionary<string, RecycleEntry> map;
            long totalSize;
            ListRecycleBin(out items, out map, out totalSize);
            RecycleSummaryData sum = new RecycleSummaryData();
            sum.count = items.Count;
            sum.total_size = totalSize;
            return sum;
        }

        private static bool IsPathInsideUserRecycleBins(string targetPath, List<string> binDirs)
        {
            if (string.IsNullOrWhiteSpace(targetPath) || binDirs == null || binDirs.Count == 0) return false;
            try
            {
                string full = Path.GetFullPath(targetPath);
                for (int i = 0; i < binDirs.Count; i++)
                {
                    string root = Path.GetFullPath(binDirs[i]).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar) + Path.DirectorySeparatorChar;
                    if (full.StartsWith(root, StringComparison.OrdinalIgnoreCase))
                    {
                        return true;
                    }
                }
            }
            catch { return false; }
            return false;
        }

        private static bool DeleteFileFastW(string normalPath, out int win32Err)
        {
            win32Err = 0;
            string ext = ToExtendedPath(normalPath);
            if (DeleteFileW(ext)) return true;
            int err = Marshal.GetLastWin32Error();
            if (err == ERROR_FILE_NOT_FOUND || err == ERROR_PATH_NOT_FOUND) return true;
            SetFileAttributesW(ext, FILE_ATTRIBUTE_NORMAL);
            if (DeleteFileW(ext)) return true;
            err = Marshal.GetLastWin32Error();
            if (err == ERROR_FILE_NOT_FOUND || err == ERROR_PATH_NOT_FOUND) return true;
            win32Err = err;
            return false;
        }

        private static bool RemoveEmptyDirFastW(string normalPath, out int win32Err)
        {
            win32Err = 0;
            string ext = ToExtendedPath(normalPath);
            if (RemoveDirectoryW(ext)) return true;
            int err = Marshal.GetLastWin32Error();
            if (err == ERROR_FILE_NOT_FOUND || err == ERROR_PATH_NOT_FOUND) return true;
            SetFileAttributesW(ext, FILE_ATTRIBUTE_NORMAL);
            if (RemoveDirectoryW(ext)) return true;
            err = Marshal.GetLastWin32Error();
            if (err == ERROR_FILE_NOT_FOUND || err == ERROR_PATH_NOT_FOUND) return true;
            win32Err = err;
            return false;
        }

        private static void FlushDeleteFileBatch(List<string> batch, int workers, RecycleEmptyJobState job, ref string firstError, object errLock)
        {
            if (batch.Count == 0) return;
            ParallelOptions popts = new ParallelOptions();
            popts.MaxDegreeOfParallelism = workers;
            string localFirstErr = null;
            Parallel.ForEach(batch, popts, delegate(string fp, ParallelLoopState loopState)
            {
                if (job != null && job.cancel_requested)
                {
                    loopState.Stop();
                    return;
                }
                int err;
                if (DeleteFileFastW(fp, out err))
                {
                    if (job != null) Interlocked.Increment(ref job.deleted_files);
                }
                else
                {
                    if (localFirstErr == null)
                    {
                        Interlocked.CompareExchange(ref localFirstErr, "删除文件失败（Win32 错误码: " + err.ToString() + "）: " + fp, null);
                    }
                }
            });
            batch.Clear();
            if (localFirstErr != null)
            {
                lock (errLock)
                {
                    if (firstError == null) firstError = localFirstErr;
                }
            }
        }

        private static bool DeleteDirectoryFastW(string dirPath, RecycleEmptyJobState job, out string errMsg)
        {
            errMsg = null;
            string firstError = null;
            object errLock = new object();
            int workers = Math.Max(1, Math.Min(Environment.ProcessorCount, 8));

            Stack<string> stack = new Stack<string>();
            List<string> allDirs = new List<string>();
            List<string> fileBatch = new List<string>(512);
            stack.Push(dirPath);

            while (stack.Count > 0)
            {
                if (job != null && job.cancel_requested)
                {
                    errMsg = "已取消";
                    return false;
                }
                string current = stack.Pop();
                string pattern = ToExtendedPath(JoinChildPath(current, "*"));
                WIN32_FIND_DATAW fd;
                IntPtr hFind = FindFirstFileW(pattern, out fd);
                if (hFind == INVALID_HANDLE_VALUE) continue;

                try
                {
                    do
                    {
                        if (job != null && job.cancel_requested) break;
                        string fname = fd.cFileName;
                        if (string.IsNullOrEmpty(fname) || fname == "." || fname == "..") continue;
                        string child = JoinChildPath(current, fname);
                        bool isDir = (fd.dwFileAttributes & FILE_ATTRIBUTE_DIRECTORY) != 0;
                        bool isReparse = (fd.dwFileAttributes & FILE_ATTRIBUTE_REPARSE_POINT) != 0;

                        if (isDir)
                        {
                            if (isReparse)
                            {
                                // 符号链接/联接点绝不递归进入，仅移除链接本身
                                int linkErr;
                                if (!RemoveEmptyDirFastW(child, out linkErr))
                                {
                                    lock (errLock)
                                    {
                                        if (firstError == null) firstError = "移除目录链接失败（Win32 错误码: " + linkErr.ToString() + "）";
                                    }
                                }
                            }
                            else
                            {
                                allDirs.Add(child);
                                stack.Push(child);
                            }
                        }
                        else
                        {
                            fileBatch.Add(child);
                            if (fileBatch.Count >= 512)
                            {
                                FlushDeleteFileBatch(fileBatch, workers, job, ref firstError, errLock);
                            }
                        }
                    } while (FindNextFileW(hFind, out fd));
                }
                finally
                {
                    FindClose(hFind);
                }
            }

            if (job != null && job.cancel_requested)
            {
                errMsg = "已取消";
                return false;
            }

            FlushDeleteFileBatch(fileBatch, workers, job, ref firstError, errLock);

            if (job != null && job.cancel_requested)
            {
                errMsg = "已取消";
                return false;
            }

            // 按路径长度降序移除空子目录，确保最深层先删
            allDirs.Sort(delegate(string a, string b)
            {
                return b.Length.CompareTo(a.Length);
            });
            for (int i = 0; i < allDirs.Count; i++)
            {
                if (job != null && job.cancel_requested)
                {
                    errMsg = "已取消";
                    return false;
                }
                int dirErr;
                if (!RemoveEmptyDirFastW(allDirs[i], out dirErr))
                {
                    lock (errLock)
                    {
                        if (firstError == null) firstError = "移除子目录失败（Win32 错误码: " + dirErr.ToString() + "）";
                    }
                }
            }

            int rootErr;
            if (!RemoveEmptyDirFastW(dirPath, out rootErr))
            {
                lock (errLock)
                {
                    if (firstError == null) firstError = "移除根目录失败（Win32 错误码: " + rootErr.ToString() + "）";
                }
            }

            if (firstError != null)
            {
                errMsg = firstError;
                return false;
            }
            return true;
        }

        private static void DeleteDirectoryForce(string dirPath)
        {
            string err;
            if (!DeleteDirectoryFastW(dirPath, null, out err))
            {
                throw new IOException(err ?? "删除目录失败");
            }
        }

        private static void EmptyRecycleBinWorker(string normalizedDrive, RecycleEmptyJobState job)
        {
            Stopwatch sw = Stopwatch.StartNew();
            ConcurrentBag<OpFailItem> failBag = new ConcurrentBag<OpFailItem>();
            try
            {
                List<string> allBinDirs = GetUserRecycleBinDirs();
                List<string> targetBinDirs = new List<string>();
                for (int i = 0; i < allBinDirs.Count; i++)
                {
                    string bd = allBinDirs[i];
                    string drv = (Path.GetPathRoot(bd) ?? "").TrimEnd('\\').ToUpperInvariant();
                    if (!string.IsNullOrEmpty(normalizedDrive) && !string.Equals(drv, normalizedDrive, StringComparison.OrdinalIgnoreCase))
                    {
                        continue;
                    }
                    targetBinDirs.Add(bd);
                }

                List<RecycleEntry> fileEntries = new List<RecycleEntry>();
                List<RecycleEntry> dirEntries = new List<RecycleEntry>();

                for (int b = 0; b < targetBinDirs.Count; b++)
                {
                    string binDir = targetBinDirs[b];
                    string drive = (Path.GetPathRoot(binDir) ?? "").TrimEnd('\\');
                    Dictionary<string, bool> iMap = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
                    Dictionary<string, bool> rIsDirMap = new Dictionary<string, bool>(StringComparer.OrdinalIgnoreCase);
                    Dictionary<string, long> rSizeMap = new Dictionary<string, long>(StringComparer.OrdinalIgnoreCase);
                    Dictionary<string, string> rNameMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
                    Dictionary<string, string> iNameMap = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);

                    WIN32_FIND_DATAW fd;
                    IntPtr hFind = FindFirstFileW(ToExtendedPath(JoinChildPath(binDir, "*")), out fd);
                    if (hFind == INVALID_HANDLE_VALUE) continue;
                    try
                    {
                        do
                        {
                            string fname = fd.cFileName;
                            if (string.IsNullOrEmpty(fname) || fname == "." || fname == "..") continue;
                            if (string.Equals(fname, "desktop.ini", StringComparison.OrdinalIgnoreCase)) continue;
                            if (fname.Length < 2) continue;

                            if (fname.StartsWith("$I", StringComparison.OrdinalIgnoreCase))
                            {
                                string suffix = fname.Substring(2);
                                iMap[suffix] = true;
                                iNameMap[suffix] = JoinChildPath(binDir, fname);
                            }
                            else if (fname.StartsWith("$R", StringComparison.OrdinalIgnoreCase))
                            {
                                string suffix = fname.Substring(2);
                                bool isDir = (fd.dwFileAttributes & FILE_ATTRIBUTE_DIRECTORY) != 0;
                                rIsDirMap[suffix] = isDir;
                                rSizeMap[suffix] = ((long)fd.nFileSizeHigh << 32) | (long)fd.nFileSizeLow;
                                rNameMap[suffix] = JoinChildPath(binDir, fname);
                            }
                        } while (FindNextFileW(hFind, out fd));
                    }
                    finally
                    {
                        FindClose(hFind);
                    }

                    HashSet<string> suffixes = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                    foreach (string k in iMap.Keys) suffixes.Add(k);
                    foreach (string k in rNameMap.Keys) suffixes.Add(k);

                    foreach (string suffix in suffixes)
                    {
                        string iPath = null;
                        string rPath = null;
                        iNameMap.TryGetValue(suffix, out iPath);
                        rNameMap.TryGetValue(suffix, out rPath);

                        if (iPath != null && !IsPathInsideUserRecycleBins(iPath, targetBinDirs)) continue;
                        if (rPath != null && !IsPathInsideUserRecycleBins(rPath, targetBinDirs)) continue;

                        long sz = 0;
                        string origPath = rPath ?? iPath;
                        if (iPath != null)
                        {
                            long parsedSize;
                            double parsedAt;
                            string parsedOrig;
                            if (ParseRecycleInfoFile(iPath, out parsedSize, out parsedAt, out parsedOrig))
                            {
                                sz = parsedSize;
                                origPath = parsedOrig;
                            }
                        }
                        bool isDir = false;
                        if (rPath != null)
                        {
                            rIsDirMap.TryGetValue(suffix, out isDir);
                            if (!isDir && sz <= 0)
                            {
                                rSizeMap.TryGetValue(suffix, out sz);
                            }
                        }

                        RecycleEntry re = new RecycleEntry();
                        re.id = drive.TrimEnd(':') + "_" + suffix;
                        re.info_path = iPath;
                        re.data_path = rPath;
                        re.orig_path = origPath;
                        re.drive = drive;
                        re.size = sz;
                        re.is_dir = isDir;

                        if (isDir) dirEntries.Add(re);
                        else fileEntries.Add(re);
                    }
                }

                Interlocked.Exchange(ref job.total_items, fileEntries.Count + dirEntries.Count);

                // 阶段 1：多线程并发清理单文件与索引项
                int workers = Math.Max(1, Math.Min(Environment.ProcessorCount, 8));
                if (fileEntries.Count > 0 && !job.cancel_requested)
                {
                    ParallelOptions popts = new ParallelOptions();
                    popts.MaxDegreeOfParallelism = workers;
                    Parallel.ForEach(fileEntries, popts, delegate(RecycleEntry entry, ParallelLoopState loopState)
                    {
                        if (job.cancel_requested)
                        {
                            loopState.Stop();
                            return;
                        }
                        bool ok = true;
                        int err = 0;
                        if (entry.data_path != null)
                        {
                            if (DeleteFileFastW(entry.data_path, out err))
                            {
                                Interlocked.Increment(ref job.deleted_files);
                            }
                            else
                            {
                                ok = false;
                            }
                        }
                        if (entry.info_path != null)
                        {
                            int iErr;
                            if (!DeleteFileFastW(entry.info_path, out iErr) && ok)
                            {
                                ok = false;
                                err = iErr;
                            }
                        }
                        if (ok)
                        {
                            Interlocked.Add(ref job.freed_bytes, entry.size);
                        }
                        else
                        {
                            OpFailItem df = new OpFailItem();
                            df.path = entry.orig_path;
                            df.error = "删除失败（Win32 错误码: " + err.ToString() + "）";
                            failBag.Add(df);
                        }
                        Interlocked.Increment(ref job.done_items);
                    });
                }

                // 阶段 2：逐个使用原生多线程长路径引擎清理文件夹条目
                for (int i = 0; i < dirEntries.Count; i++)
                {
                    if (job.cancel_requested) break;
                    RecycleEntry entry = dirEntries[i];
                    string dirErr = null;
                    bool ok = true;
                    if (entry.data_path != null)
                    {
                        ok = DeleteDirectoryFastW(entry.data_path, job, out dirErr);
                    }
                    if (ok && entry.info_path != null)
                    {
                        int iErr;
                        if (!DeleteFileFastW(entry.info_path, out iErr))
                        {
                            ok = false;
                            dirErr = "删除索引失败（Win32 错误码: " + iErr.ToString() + "）";
                        }
                    }
                    if (ok)
                    {
                        Interlocked.Add(ref job.freed_bytes, entry.size);
                    }
                    else if (!job.cancel_requested)
                    {
                        OpFailItem df = new OpFailItem();
                        df.path = entry.orig_path;
                        df.error = dirErr ?? "删除文件夹失败";
                        failBag.Add(df);
                    }
                    Interlocked.Increment(ref job.done_items);
                }

                lock (StateLock)
                {
                    RecycleEntryMap.Clear();
                }
                try { SHChangeNotify(SHCNE_ASSOCCHANGED, SHCNF_IDLIST, IntPtr.Zero, IntPtr.Zero); } catch { }

                sw.Stop();
                Interlocked.Exchange(ref job.elapsed_ms, sw.ElapsedMilliseconds);
                job.failed = new List<OpFailItem>(failBag);
                job.disk_info = GetDiskInfo();
                job.recycle_summary = GetRecycleSummary();
                job.status = job.cancel_requested ? "cancelled" : "done";
            }
            catch (Exception ex)
            {
                sw.Stop();
                Interlocked.Exchange(ref job.elapsed_ms, sw.ElapsedMilliseconds);
                job.error = ex.Message;
                job.failed = new List<OpFailItem>(failBag);
                job.disk_info = GetDiskInfo();
                job.recycle_summary = GetRecycleSummary();
                job.status = "error";
            }
        }

        private static void DeleteRecycleItems(
            List<string> ids,
            out List<string> deletedIds,
            out List<OpFailItem> failed,
            out long freedBytes)
        {
            deletedIds = new List<string>();
            failed = new List<OpFailItem>();
            freedBytes = 0;

            List<string> binDirs = GetUserRecycleBinDirs();
            List<RecycleEntry> targets = new List<RecycleEntry>();
            lock (StateLock)
            {
                if (RecycleEntryMap.Count == 0)
                {
                    List<RecycleItem> tmpItems;
                    Dictionary<string, RecycleEntry> tmpMap;
                    long tmpSize;
                    ListRecycleBin(out tmpItems, out tmpMap, out tmpSize);
                    RecycleEntryMap = tmpMap;
                }
                HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
                for (int i = 0; i < ids.Count; i++)
                {
                    string id = ids[i];
                    if (string.IsNullOrWhiteSpace(id) || !seen.Add(id)) continue;
                    RecycleEntry entry;
                    if (!RecycleEntryMap.TryGetValue(id, out entry))
                    {
                        OpFailItem df = new OpFailItem();
                        df.path = id;
                        df.error = "未找到该回收站项目，请刷新后重试";
                        failed.Add(df);
                        continue;
                    }
                    if (!IsPathInsideUserRecycleBins(entry.data_path, binDirs) || !IsPathInsideUserRecycleBins(entry.info_path, binDirs))
                    {
                        OpFailItem df = new OpFailItem();
                        df.path = entry.orig_path;
                        df.error = "安全校验未通过：路径不在当前用户回收站内";
                        failed.Add(df);
                        continue;
                    }
                    targets.Add(entry);
                }
            }

            if (targets.Count == 0) return;

            int workers = Math.Max(1, Math.Min(Environment.ProcessorCount, 8));
            ParallelOptions popts = new ParallelOptions();
            popts.MaxDegreeOfParallelism = workers;
            ConcurrentBag<RecycleEntry> okBag = new ConcurrentBag<RecycleEntry>();
            ConcurrentBag<OpFailItem> failBag = new ConcurrentBag<OpFailItem>();

            Parallel.ForEach(targets, popts, delegate(RecycleEntry entry)
            {
                try
                {
                    if (entry.is_dir)
                    {
                        if (Directory.Exists(entry.data_path))
                        {
                            DeleteDirectoryForce(entry.data_path);
                        }
                    }
                    else
                    {
                        int fErr;
                        if (!DeleteFileFastW(entry.data_path, out fErr))
                        {
                            throw new IOException("删除文件失败（Win32 错误码: " + fErr.ToString() + "）");
                        }
                    }
                    if (!string.IsNullOrEmpty(entry.info_path))
                    {
                        int iErr;
                        if (!DeleteFileFastW(entry.info_path, out iErr))
                        {
                            throw new IOException("删除索引失败（Win32 错误码: " + iErr.ToString() + "）");
                        }
                    }
                    okBag.Add(entry);
                }
                catch (Exception ex)
                {
                    OpFailItem df = new OpFailItem();
                    df.path = entry.orig_path;
                    df.error = ex.Message;
                    failBag.Add(df);
                }
            });

            lock (StateLock)
            {
                foreach (RecycleEntry entry in okBag)
                {
                    deletedIds.Add(entry.id);
                    freedBytes += entry.size;
                    RecycleEntryMap.Remove(entry.id);
                }
            }
            foreach (OpFailItem df in failBag)
            {
                failed.Add(df);
            }
            try { SHChangeNotify(SHCNE_ASSOCCHANGED, SHCNF_IDLIST, IntPtr.Zero, IntPtr.Zero); } catch { }
        }

        private static string GetUniqueRestorePath(string targetPath, bool isDir)
        {
            if (!File.Exists(targetPath) && !Directory.Exists(targetPath))
            {
                return targetPath;
            }
            string parent = Path.GetDirectoryName(targetPath) ?? "";
            string stem = isDir ? Path.GetFileName(targetPath.TrimEnd('\\')) : Path.GetFileNameWithoutExtension(targetPath);
            string ext = isDir ? "" : (Path.GetExtension(targetPath) ?? "");
            string candidate = Path.Combine(parent, stem + "_restored" + ext);
            if (!File.Exists(candidate) && !Directory.Exists(candidate)) return candidate;
            for (int n = 1; n < 1000; n++)
            {
                string next = Path.Combine(parent, stem + "_restored_" + n.ToString() + ext);
                if (!File.Exists(next) && !Directory.Exists(next)) return next;
            }
            return Path.Combine(parent, stem + "_restored_" + GenerateRandomHexToken(3) + ext);
        }

        private static void RestoreRecycleItems(
            List<string> ids,
            out List<string> restoredIds,
            out List<OpFailItem> failed)
        {
            restoredIds = new List<string>();
            failed = new List<OpFailItem>();
            List<string> binDirs = GetUserRecycleBinDirs();

            lock (StateLock)
            {
                if (RecycleEntryMap.Count == 0)
                {
                    List<RecycleItem> tmpItems;
                    Dictionary<string, RecycleEntry> tmpMap;
                    long tmpSize;
                    ListRecycleBin(out tmpItems, out tmpMap, out tmpSize);
                    RecycleEntryMap = tmpMap;
                }
            }

            HashSet<string> seen = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < ids.Count; i++)
            {
                string id = ids[i];
                if (string.IsNullOrWhiteSpace(id) || !seen.Add(id)) continue;
                RecycleEntry entry;
                lock (StateLock)
                {
                    if (!RecycleEntryMap.TryGetValue(id, out entry))
                    {
                        OpFailItem df = new OpFailItem();
                        df.path = id;
                        df.error = "未找到该回收站项目，请刷新后重试";
                        failed.Add(df);
                        continue;
                    }
                }

                if (!IsPathInsideUserRecycleBins(entry.data_path, binDirs) || !IsPathInsideUserRecycleBins(entry.info_path, binDirs))
                {
                    OpFailItem df = new OpFailItem();
                    df.path = entry.orig_path;
                    df.error = "安全校验未通过：路径不在当前用户回收站内";
                    failed.Add(df);
                    continue;
                }

                try
                {
                    string parent = Path.GetDirectoryName(entry.orig_path.TrimEnd('\\'));
                    if (!string.IsNullOrEmpty(parent) && !Directory.Exists(parent))
                    {
                        Directory.CreateDirectory(parent);
                    }
                    string dest = GetUniqueRestorePath(entry.orig_path, entry.is_dir);
                    if (entry.is_dir)
                    {
                        Directory.Move(entry.data_path, dest);
                    }
                    else
                    {
                        File.Move(entry.data_path, dest);
                    }
                    if (File.Exists(entry.info_path))
                    {
                        ClearReadOnly(entry.info_path);
                        File.Delete(entry.info_path);
                    }
                    restoredIds.Add(entry.id);
                    lock (StateLock)
                    {
                        RecycleEntryMap.Remove(entry.id);
                    }
                }
                catch (Exception ex)
                {
                    OpFailItem df = new OpFailItem();
                    df.path = entry.orig_path;
                    df.error = ex.Message;
                    failed.Add(df);
                }
            }
            try { SHChangeNotify(SHCNE_ASSOCCHANGED, SHCNF_IDLIST, IntPtr.Zero, IntPtr.Zero); } catch { }
        }

        private static void RecalculateResult(ScanResultData res, List<string> removedPaths)
        {
            HashSet<string> rmSet = new HashSet<string>(StringComparer.OrdinalIgnoreCase);
            for (int i = 0; i < removedPaths.Count; i++)
            {
                rmSet.Add(SafeGetFullPath(removedPaths[i]));
            }

            List<FileEntryItem> remaining = new List<FileEntryItem>(res.files.Count);
            Dictionary<long, FileEntryItem> byId = new Dictionary<long, FileEntryItem>();
            long totalSize = 0;
            for (int i = 0; i < res.files.Count; i++)
            {
                FileEntryItem f = res.files[i];
                if (rmSet.Contains(SafeGetFullPath(f.path))) continue;
                f.dup_group_id = null;
                f.dup_count = 1;
                remaining.Add(f);
                byId[f.id] = f;
                totalSize += f.size;
            }

            List<DupGroupItem> newGroups = new List<DupGroupItem>();
            long totalReclaim = 0;
            int totalDupFiles = 0;

            for (int i = 0; i < res.duplicate_groups.Count; i++)
            {
                DupGroupItem g = res.duplicate_groups[i];
                List<FileEntryItem> members = new List<FileEntryItem>();
                for (int j = 0; j < g.file_ids.Count; j++)
                {
                    FileEntryItem fe;
                    if (byId.TryGetValue(g.file_ids[j], out fe))
                    {
                        members.Add(fe);
                    }
                }
                if (members.Count < 2) continue;
                members.Sort(delegate(FileEntryItem a, FileEntryItem b)
                {
                    return b.mtime.CompareTo(a.mtime);
                });
                long sz = members[0].size;
                int cnt = members.Count;
                long reclaim = sz * (cnt - 1);
                List<long> ids = new List<long>(cnt);
                for (int m = 0; m < cnt; m++)
                {
                    members[m].dup_group_id = g.group_id;
                    members[m].dup_count = cnt;
                    ids.Add(members[m].id);
                }
                DupGroupItem ng = new DupGroupItem();
                ng.group_id = g.group_id;
                ng.hash_short = g.hash_short;
                ng.size = sz;
                ng.count = cnt;
                ng.reclaimable_size = reclaim;
                ng.display_name = members[0].name;
                ng.file_type = members[0].file_type;
                ng.file_ids = ids;
                newGroups.Add(ng);
                totalReclaim += reclaim;
                totalDupFiles += cnt;
            }

            newGroups.Sort(delegate(DupGroupItem a, DupGroupItem b)
            {
                int c = b.reclaimable_size.CompareTo(a.reclaimable_size);
                if (c != 0) return c;
                c = b.count.CompareTo(a.count);
                if (c != 0) return c;
                return b.size.CompareTo(a.size);
            });

            List<SimilarGroupItem> similarGroups = BuildSimilarNameGroups(remaining);

            res.files = remaining;
            res.duplicate_groups = newGroups;
            res.similar_name_groups = similarGroups;
            res.summary.total_files = remaining.Count;
            res.summary.total_size = totalSize;
            res.summary.dup_group_count = newGroups.Count;
            res.summary.dup_file_count = totalDupFiles;
            res.summary.reclaimable_size = totalReclaim;
            res.summary.similar_group_count = similarGroups.Count;
            res.visual_stats = BuildVisualStats(remaining, newGroups);
            res.disk_info = GetDiskInfo();
        }

        private static string PickFolderDialog()
        {
            string selected = "";
            Thread t = new Thread(delegate()
            {
                try
                {
                    using (Form owner = new Form())
                    {
                        owner.TopMost = true;
                        owner.StartPosition = FormStartPosition.CenterScreen;
                        owner.ShowInTaskbar = false;
                        owner.Size = new Size(0, 0);
                        using (FolderBrowserDialog dlg = new FolderBrowserDialog())
                        {
                            dlg.Description = "选择文件夹";
                            dlg.ShowNewFolderButton = true;
                            if (dlg.ShowDialog(owner) == DialogResult.OK)
                            {
                                selected = dlg.SelectedPath ?? "";
                            }
                        }
                    }
                }
                catch { }
            });
            t.SetApartmentState(ApartmentState.STA);
            t.Start();
            t.Join();
            return selected;
        }
    }
}
