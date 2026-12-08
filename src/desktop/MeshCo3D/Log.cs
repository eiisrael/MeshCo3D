using System;
using System.Diagnostics;
using System.Globalization;
using System.IO;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;

namespace MeshCo3D;

internal static class Log
{
    private static readonly object Gate = new object();
    private const long MaxFileBytes = 5L * 1024L * 1024L;
    private const int MaxFiles = 30;
    private const int MaxMessageLength = 16000;
    private static readonly int ProcessId = Process.GetCurrentProcess().Id;
    private static readonly string SessionName = "session-" + DateTime.Now.ToString("yyyyMMdd-HHmmss", CultureInfo.InvariantCulture) + "-" + ProcessId.ToString(CultureInfo.InvariantCulture);
    private static readonly Regex SecretPair = new Regex(@"(?i)\b(password|passwd|pwd|token|access[_-]?token|refresh[_-]?token|authorization|cookie|set-cookie|api[_-]?key|client[_-]?secret|secret)\b(\s*[:=]\s*)(?:Bearer\s+[^\s,;]+|Basic\s+[^\s,;]+|""[^""]*""|'[^']*'|[^\s,;]+)", RegexOptions.Compiled);
    private static readonly Regex BearerValue = new Regex(@"(?i)\b(Bearer|Basic)\s+[A-Za-z0-9._~+/-]+=*", RegexOptions.Compiled);
    private static readonly Regex UrlValue = new Regex(@"https?://[^\s""'<>]+", RegexOptions.Compiled);
    private static readonly Regex FileUrlValue = new Regex(@"(?i)file://[^\s""'<>]+", RegexOptions.Compiled);
    private static long _sequence;
    private static int _segment;
    private static bool _retentionChecked;

    public static string LogDirectory
    {
        get
        {
            return Path.Combine(
                Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData),
                "MeshCo3D",
                "Logs");
        }
    }

    public static string CurrentLogPath
    {
        get
        {
            lock (Gate)
            {
                return SegmentPath(_segment);
            }
        }
    }

    // Compatibility with the original reconstruction: all existing Log.W calls keep working.
    public static void W(string message)
    {
        string value = message ?? "";
        string upper = value.ToUpperInvariant();
        string level = (upper.Contains("ERRO") || upper.Contains("FALHOU") || upper.Contains("FALHA")) ? "ERROR" :
            ((upper.Contains("RECUSADO") || upper.Contains("INTERROMPIDO") || upper.Contains("BLOQUEADO")) ? "WARN" : "INFO");
        Write(level, "legacy", value);
    }

    public static void Trace(string source, string message)
    {
        Write("TRACE", source, message);
    }

    public static void Info(string source, string message)
    {
        Write("INFO", source, message);
    }

    public static void Warn(string source, string message)
    {
        Write("WARN", source, message);
    }

    public static void Error(string source, string message)
    {
        Write("ERROR", source, message);
    }

    public static void Exception(string source, Exception exception, string context)
    {
        if (exception == null)
        {
            Error(source, context ?? "Exceção nula");
            return;
        }

        StringBuilder builder = new StringBuilder();
        if (!string.IsNullOrWhiteSpace(context))
        {
            builder.Append(context).Append(" | ");
        }
        builder.Append(exception.GetType().FullName).Append(": ").Append(exception.Message);
        if (!string.IsNullOrWhiteSpace(exception.StackTrace))
        {
            builder.AppendLine().Append(exception.StackTrace);
        }
        if (exception.InnerException != null)
        {
            builder.AppendLine().Append("Inner: ")
                .Append(exception.InnerException.GetType().FullName)
                .Append(": ").Append(exception.InnerException.Message);
        }
        Error(source, builder.ToString());
    }

    public static string SafeUrl(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
        {
            return "";
        }
        string safe = FileUrlValue.Replace(value, "file://[recurso-local]");
        return UrlValue.Replace(safe, delegate(Match match)
        {
            return SanitizeUrlMatch(match.Value);
        });
    }

    public static string SafeValue(string value)
    {
        return Redact(value ?? "");
    }

    private static string SanitizeUrlMatch(string value)
    {
        string candidate = value ?? "";
        string suffix = "";
        while (candidate.Length > 0 && ".,);]}".IndexOf(candidate[candidate.Length - 1]) >= 0)
        {
            suffix = candidate[candidate.Length - 1] + suffix;
            candidate = candidate.Substring(0, candidate.Length - 1);
        }

        Uri uri;
        if (!Uri.TryCreate(candidate, UriKind.Absolute, out uri))
        {
            return "[URL REDIGIDA]" + suffix;
        }

        string safe = uri.GetLeftPart(UriPartial.Path);
        if (!string.IsNullOrEmpty(uri.UserInfo))
        {
            safe = uri.Scheme + "://" + uri.Host + (uri.IsDefaultPort ? "" : ":" + uri.Port.ToString(CultureInfo.InvariantCulture)) + uri.AbsolutePath;
        }
        return safe + suffix;
    }

    private static string Redact(string value)
    {
        string safe = value ?? "";
        if (safe.Length > MaxMessageLength)
        {
            safe = safe.Substring(0, MaxMessageLength) + " [mensagem truncada]";
        }
        safe = SecretPair.Replace(safe, "$1$2[REDACTED]");
        safe = BearerValue.Replace(safe, "$1 [REDACTED]");
        safe = FileUrlValue.Replace(safe, "file://[recurso-local]");
        safe = UrlValue.Replace(safe, delegate(Match match)
        {
            return SanitizeUrlMatch(match.Value);
        });
        return safe;
    }

    private static string EscapeJson(string value)
    {
        StringBuilder builder = new StringBuilder((value ?? "").Length + 16);
        string text = value ?? "";
        for (int i = 0; i < text.Length; i++)
        {
            char c = text[i];
            switch (c)
            {
                case '"': builder.Append("\\\""); break;
                case '\\': builder.Append("\\\\"); break;
                case '\n': builder.Append("\\n"); break;
                case '\r': builder.Append("\\r"); break;
                case '\t': builder.Append("\\t"); break;
                default:
                    if (c < 32)
                    {
                        builder.Append("\\u").Append(((int)c).ToString("x4", CultureInfo.InvariantCulture));
                    }
                    else
                    {
                        builder.Append(c);
                    }
                    break;
            }
        }
        return builder.ToString();
    }

    private static string SegmentPath(int segment)
    {
        string suffix = segment == 0 ? "" : "-" + segment.ToString("000", CultureInfo.InvariantCulture);
        return Path.Combine(LogDirectory, SessionName + suffix + ".jsonl");
    }

    private static void Write(string level, string source, string message)
    {
        try
        {
            string safeSource = Redact(source ?? "app");
            string safeMessage = Redact(message ?? "");
            string timestamp = DateTimeOffset.Now.ToString("yyyy-MM-ddTHH:mm:ss.fffzzz", CultureInfo.InvariantCulture);
            long sequence = Interlocked.Increment(ref _sequence);
            int threadId = Thread.CurrentThread.ManagedThreadId;
            string line = "{"
                + "\"ts\":\"" + EscapeJson(timestamp) + "\","
                + "\"seq\":" + sequence.ToString(CultureInfo.InvariantCulture) + ","
                + "\"level\":\"" + EscapeJson(level) + "\","
                + "\"source\":\"" + EscapeJson(safeSource) + "\","
                + "\"pid\":" + ProcessId.ToString(CultureInfo.InvariantCulture) + ","
                + "\"tid\":" + threadId.ToString(CultureInfo.InvariantCulture) + ","
                + "\"message\":\"" + EscapeJson(safeMessage) + "\""
                + "}";

            lock (Gate)
            {
                Directory.CreateDirectory(LogDirectory);
                string path = SegmentPath(_segment);
                FileInfo info = new FileInfo(path);
                bool rotated = info.Exists && info.Length >= MaxFileBytes;
                if (rotated)
                {
                    _segment++;
                    path = SegmentPath(_segment);
                }
                File.AppendAllText(path, line + Environment.NewLine, new UTF8Encoding(false));
                if (!_retentionChecked || rotated)
                {
                    _retentionChecked = true;
                    PruneOldFiles();
                }
            }
        }
        catch (Exception ex)
        {
            try
            {
                Debug.WriteLine("MeshCo3D logger failure: " + ex.GetType().Name + ": " + ex.Message);
            }
            catch (Exception)
            {
            }
        }
    }

    private static void PruneOldFiles()
    {
        try
        {
            DirectoryInfo directory = new DirectoryInfo(LogDirectory);
            FileInfo[] files = directory.GetFiles("session-*.jsonl");
            Array.Sort(files, delegate(FileInfo a, FileInfo b)
            {
                return b.LastWriteTimeUtc.CompareTo(a.LastWriteTimeUtc);
            });
            for (int i = MaxFiles; i < files.Length; i++)
            {
                try
                {
                    files[i].Delete();
                }
                catch (Exception)
                {
                }
            }
        }
        catch (Exception)
        {
        }
    }
}
