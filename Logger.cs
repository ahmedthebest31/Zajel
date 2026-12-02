using System;
using System.Globalization;
using System.IO;
using System.Text;

namespace Zajel
{
    /// <summary>
    /// One log file per session, inside a "logs" folder next to the exe.
    /// A session starts by itself at launch (named with the date and time) and
    /// can be replaced at any moment with a new named session.
    /// </summary>
    public class Logger
    {
        private string _currentFile = "";
        private string _sessionName = "";

        public Logger()
        {
            LogsFolder = Path.Combine(AppFolder(), "logs");
        }

        /// <summary>The folder every session log lives in.</summary>
        public string LogsFolder { get; private set; }

        /// <summary>Full path of the log file being written right now.</summary>
        public string CurrentFile
        {
            get { return _currentFile; }
        }

        public string SessionName
        {
            get { return _sessionName; }
        }

        /// <summary>
        /// Starts a fresh log file. name may be empty, in which case the file is
        /// named after the date and time. Returns the full path.
        /// </summary>
        public string StartNewSession(string name)
        {
            try
            {
                Directory.CreateDirectory(LogsFolder);
            }
            catch (UnauthorizedAccessException)
            {
                UseFallbackFolder();
                Directory.CreateDirectory(LogsFolder);
            }

            string clean = Sanitize(name);
            if (clean.Length == 0)
            {
                clean = "session";
            }

            string stamp = DateTime.Now.ToString("yyyy-MM-dd_HH-mm-ss", CultureInfo.InvariantCulture);
            string file = Path.Combine(LogsFolder, clean + "_" + stamp + ".log");

            _sessionName = clean;
            _currentFile = file;

            StringBuilder head = new StringBuilder();
            head.AppendLine("Zajel session: " + clean);
            head.AppendLine("Started: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
            head.AppendLine("------------------------------------------------------------");
            File.WriteAllText(file, head.ToString(), new UTF8Encoding(false));
            return file;
        }

        /// <summary>
        /// Appends one finished request: time, method, URL, elapsed time, the full
        /// curl command, and a summary of the response.
        /// </summary>
        public void LogRequest(string method, string url, CurlResult result)
        {
            if (_currentFile.Length == 0)
            {
                StartNewSession("");
            }

            StringBuilder sb = new StringBuilder();
            sb.AppendLine("[" + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture) + "] " +
                method + " " + url);
            sb.AppendLine("Elapsed: " + result.ElapsedMs.ToString(CultureInfo.InvariantCulture) + " ms");
            sb.AppendLine("Status: " + (result.StatusCode > 0 ? result.StatusCode.ToString(CultureInfo.InvariantCulture) + " " + result.StatusLine : "no status line"));
            sb.AppendLine("Command: " + result.CommandLine);
            sb.AppendLine("Response summary: " + Summarize(result));
            sb.AppendLine("------------------------------------------------------------");

            File.AppendAllText(_currentFile, sb.ToString(), new UTF8Encoding(false));
        }

        /// <summary>
        /// Moves the logs under %LOCALAPPDATA%\Zajel\logs. Used when the exe sits in a
        /// folder Windows does not let a normal user write to, such as Program Files.
        /// </summary>
        private void UseFallbackFolder()
        {
            string local = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
            LogsFolder = Path.Combine(Path.Combine(local, "Zajel"), "logs");
        }

        /// <summary>Empties the current log file but keeps the same file name.</summary>
        public void ClearCurrent()
        {
            if (_currentFile.Length == 0)
            {
                return;
            }

            StringBuilder head = new StringBuilder();
            head.AppendLine("Zajel session: " + _sessionName);
            head.AppendLine("Cleared: " + DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss", CultureInfo.InvariantCulture));
            head.AppendLine("------------------------------------------------------------");
            File.WriteAllText(_currentFile, head.ToString(), new UTF8Encoding(false));
        }

        /// <summary>Folder that holds the exe, falling back to the current directory.</summary>
        public static string AppFolder()
        {
            try
            {
                System.Reflection.Assembly entry = System.Reflection.Assembly.GetEntryAssembly();
                string exe = entry == null ? null : entry.Location;
                if (!string.IsNullOrEmpty(exe))
                {
                    string dir = Path.GetDirectoryName(exe);
                    if (!string.IsNullOrEmpty(dir))
                    {
                        return dir;
                    }
                }
            }
            catch (ArgumentException)
            {
                // Fall through to the current directory below.
            }
            return Directory.GetCurrentDirectory();
        }

        private static string Summarize(CurlResult result)
        {
            if (!result.Succeeded)
            {
                return FirstLine(result.Error, 400);
            }

            string body = result.Body.Replace("\r", " ").Replace("\n", " ").Trim();
            if (body.Length == 0)
            {
                return "(empty body)";
            }
            if (body.Length > 400)
            {
                body = body.Substring(0, 400) + " ...";
            }
            return body;
        }

        private static string FirstLine(string text, int max)
        {
            if (text == null)
            {
                return "";
            }
            int nl = text.IndexOfAny(new char[] { '\r', '\n' });
            string line = nl < 0 ? text : text.Substring(0, nl);
            return line.Length > max ? line.Substring(0, max) : line;
        }

        private static string Sanitize(string name)
        {
            if (name == null)
            {
                return "";
            }

            StringBuilder sb = new StringBuilder();
            char[] invalid = Path.GetInvalidFileNameChars();
            foreach (char c in name.Trim())
            {
                bool bad = false;
                foreach (char x in invalid)
                {
                    if (c == x)
                    {
                        bad = true;
                        break;
                    }
                }
                if (!bad)
                {
                    sb.Append(c == ' ' ? '_' : c);
                }
            }
            string clean = sb.ToString();
            if (clean.Length > 60)
            {
                clean = clean.Substring(0, 60);
            }
            return clean;
        }
    }
}
