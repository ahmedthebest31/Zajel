using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Text;
using System.Threading.Tasks;
using System.Web.Script.Serialization;
using System.Windows.Forms;

namespace Zajel
{
    /// <summary>
    /// What the window does: live preview and colouring, sending, JSON checking,
    /// and the log actions. UI building lives in MainForm.cs.
    /// </summary>
    public partial class MainForm
    {
        private void HookEvents()
        {
            _urlBox.TextChanged += InputChanged;
            _paramsBox.TextChanged += InputChanged;
            _headersBox.TextChanged += InputChanged;
            _bodyBox.TextChanged += InputChanged;
            _tokenBox.TextChanged += InputChanged;
            _userBox.TextChanged += InputChanged;
            _passBox.TextChanged += InputChanged;
            _methodBox.SelectedIndexChanged += InputChanged;
            _authTypeBox.SelectedIndexChanged += InputChanged;

            _paramsBox.Resize += CodeBoxResized;
            _headersBox.Resize += CodeBoxResized;
            _bodyBox.Resize += CodeBoxResized;

            _copyButton.Click += CopyCommand;
            _sendButton.Click += SendClicked;
            _formatButton.Click += FormatJson;
            _newSessionButton.Click += NewSession;
            _openLogButton.Click += OpenLogFile;
            _openFolderButton.Click += OpenLogsFolder;
            _clearLogButton.Click += ClearLogFile;
            KeyDown -= FormKeyDown;
            KeyDown += FormKeyDown;
        }

        // ---------------------------------------------------------------- inputs

        /// <summary>Copies the form into the builder. Throws FormatException for a bad line.</summary>
        private void PullInputs()
        {
            _builder.Method = (string)_methodBox.SelectedItem;
            _builder.Url = _urlBox.Text;
            _builder.ParamsText = _paramsBox.Text;
            _builder.HeadersText = _headersBox.Text;
            _builder.BodyText = _bodyBox.Text;
            _builder.AuthType = (string)_authTypeBox.SelectedItem;
            _builder.AuthToken = _tokenBox.Text;
            _builder.AuthUser = _userBox.Text;
            _builder.AuthPass = _passBox.Text;
            _builder.TimeoutSeconds = _timeoutSeconds;
            _builder.FollowRedirects = _followRedirects;
        }

        private void InputChanged(object sender, EventArgs e)
        {
            UpdateAllScrollBars();
            UpdatePreview();
        }

        private void CodeBoxResized(object sender, EventArgs e)
        {
            UpdateScrollBars(sender as TextBox);
        }

        private void UpdateAllScrollBars()
        {
            UpdateScrollBars(_paramsBox);
            UpdateScrollBars(_headersBox);
            UpdateScrollBars(_bodyBox);
        }

        /// <summary>
        /// A box stays clean while the text fits and grows a scrollbar only when the
        /// text is bigger than the box. The caret and the scroll position survive the
        /// switch, so it never fights the person typing.
        /// </summary>
        // True while a code box is changing its scrollbars, so the resize that
        // the change causes cannot run the same code again.
        private bool _adjustingScrollBars;

        private void UpdateScrollBars(TextBox box)
        {
            if (box == null || box.IsDisposed || !box.IsHandleCreated || _adjustingScrollBars)
            {
                return;
            }

            // Setting ScrollBars throws the box's window away and makes a new one, and
            // the new window reports its size, which arrives back here. The flag stops
            // that from piling up inside itself.
            _adjustingScrollBars = true;
            try
            {
                ScrollBars current = box.ScrollBars;
                bool verticalShowing = current == ScrollBars.Vertical || current == ScrollBars.Both;
                bool horizontalShowing = current == ScrollBars.Horizontal || current == ScrollBars.Both;

                // A scrollbar takes room from the box, so ClientSize already has that
                // room taken off. Measuring against ClientSize alone makes the answer
                // depend on the scrollbar that is about to change, and a box whose text
                // sits close to the edge then flips between two answers for ever,
                // making a new window each time. Adding the room back makes the answer
                // depend only on the size the box has to work with.
                int freeWidth = box.ClientSize.Width +
                    (verticalShowing ? SystemInformation.VerticalScrollBarWidth : 0);
                int freeHeight = box.ClientSize.Height +
                    (horizontalShowing ? SystemInformation.HorizontalScrollBarHeight : 0);

                int firstLine = SendMessage(box.Handle, EM_GETFIRSTVISIBLELINE, IntPtr.Zero, IntPtr.Zero).ToInt32();
                int selectionStart = box.SelectionStart;
                int selectionLength = box.SelectionLength;

                bool needsVertical = false;
                bool needsHorizontal = false;

                if (box.TextLength > 0)
                {
                    int lastTop = box.GetPositionFromCharIndex(box.TextLength - 1).Y;
                    needsVertical = lastTop + box.Font.Height > freeHeight;
                    needsHorizontal = LongestLineWidth(box) > freeWidth;
                }

                ScrollBars wanted;
                if (needsVertical && needsHorizontal)
                {
                    wanted = ScrollBars.Both;
                }
                else if (needsVertical)
                {
                    wanted = ScrollBars.Vertical;
                }
                else if (needsHorizontal)
                {
                    wanted = ScrollBars.Horizontal;
                }
                else
                {
                    wanted = ScrollBars.None;
                }

                if (current == wanted)
                {
                    return;
                }

                box.ScrollBars = wanted;
                box.SelectionStart = selectionStart;
                box.SelectionLength = selectionLength;

                int nowFirst = SendMessage(box.Handle, EM_GETFIRSTVISIBLELINE, IntPtr.Zero, IntPtr.Zero).ToInt32();
                if (nowFirst != firstLine)
                {
                    SendMessage(box.Handle, EM_LINESCROLL, IntPtr.Zero, new IntPtr(firstLine - nowFirst));
                }
            }
            finally
            {
                _adjustingScrollBars = false;
            }
        }

        /// <summary>Width in pixels of the widest line, without wrapping.</summary>
        private static int LongestLineWidth(TextBox box)
        {
            string text = box.Text;
            int widest = 0;
            int start = 0;

            for (int i = 0; i <= text.Length; i++)
            {
                if (i == text.Length || text[i] == '\n' || text[i] == '\r')
                {
                    if (i > start)
                    {
                        string line = text.Substring(start, i - start);
                        Size size = TextRenderer.MeasureText(line, box.Font, Size.Empty,
                            TextFormatFlags.NoPadding | TextFormatFlags.SingleLine);
                        if (size.Width > widest)
                        {
                            widest = size.Width;
                        }
                    }
                    start = i + 1;
                }
            }

            return widest;
        }

        /// <summary>Rebuilds the command line and repaints it with its colours.</summary>
        private void UpdatePreview()
        {
            try
            {
                PullInputs();
                string command = _builder.BuildPreview();
                RenderPreview(command, false);
            }
            catch (UriFormatException ex)
            {
                RenderPreview("$ curl" + Environment.NewLine + "!! " + ex.Message, true);
            }
            catch (FormatException ex)
            {
                RenderPreview("$ curl" + Environment.NewLine + "!! " + ex.Message, true);
            }
        }

        /// <summary>
        /// Writes the command into the preview box and colours it: $ muted,
        /// curl cyan, flags yellow, the URL blue, everything else white.
        /// </summary>
        private void RenderPreview(string command, bool isError)
        {
            SendMessage(_previewBox.Handle, WM_SETREDRAW, IntPtr.Zero, IntPtr.Zero);
            try
            {
                _previewBox.Text = command;
                if (isError)
                {
                    _previewBox.SelectAll();
                    _previewBox.SelectionColor = Color.FromArgb(248, 81, 73);
                    _previewBox.Select(0, 0);
                    return;
                }

                int index = 0;
                while (index < command.Length)
                {
                    int start;
                    int length;
                    ReadToken(command, ref index, out start, out length);
                    if (length == 0)
                    {
                        continue;
                    }
                    _previewBox.Select(start, length);
                    _previewBox.SelectionColor = TokenColor(command.Substring(start, length));
                }
                _previewBox.Select(0, 0);
                _previewBox.SelectionColor = TextMain;
            }
            finally
            {
                SendMessage(_previewBox.Handle, WM_SETREDRAW, new IntPtr(1), IntPtr.Zero);
                _previewBox.Invalidate();
            }
        }

        private Color TokenColor(string token)
        {
            if (token == "$")
            {
                return TextMuted;
            }
            if (token == "curl")
            {
                return Cyan;
            }
            if (token.StartsWith("-", StringComparison.Ordinal))
            {
                return Flag;
            }
            if (token.StartsWith("@", StringComparison.Ordinal) ||
                token.IndexOf("://", StringComparison.Ordinal) >= 0 ||
                token.StartsWith("\"@", StringComparison.Ordinal))
            {
                return UrlColor;
            }
            return TextMain;
        }

        /// <summary>
        /// Reads one space-separated token, keeping double-quoted text together and
        /// treating a backslash-quote as part of the token.
        /// </summary>
        private static void ReadToken(string text, ref int index, out int start, out int length)
        {
            while (index < text.Length && (text[index] == ' ' || text[index] == '\n' || text[index] == '\r'))
            {
                index++;
            }
            start = index;
            bool quoted = false;
            while (index < text.Length)
            {
                char c = text[index];
                if (c == '\\' && index + 1 < text.Length)
                {
                    index += 2;
                    continue;
                }
                if (c == '"')
                {
                    quoted = !quoted;
                    index++;
                    continue;
                }
                if (!quoted && (c == ' ' || c == '\n' || c == '\r'))
                {
                    break;
                }
                index++;
            }
            length = index - start;
        }

        private void CopyCommand(object sender, EventArgs e)
        {
            try
            {
                string command = _builder.BuildPreview();
                if (command.StartsWith("$ ", StringComparison.Ordinal))
                {
                    command = command.Substring(2);
                }
                Clipboard.SetText(command);
                _statusLabel.Text = L.T(K.CommandCopied);
            }
            catch (FormatException ex)
            {
                ShowProblem(ex.Message);
            }
            catch (System.Runtime.InteropServices.ExternalException ex)
            {
                ShowProblem(L.T(K.ClipboardBusy, ex.Message));
            }
        }

        // ---------------------------------------------------------------- sending

        private void SendClicked(object sender, EventArgs e)
        {
            StartRequest();
        }

        private void FormKeyDown(object sender, KeyEventArgs e)
        {
            if (e.Control && e.KeyCode == Keys.Enter)
            {
                e.SuppressKeyPress = true;
                StartRequest();
            }
        }

        /// <summary>Validates the inputs, then runs curl on a worker thread.</summary>
        private void StartRequest()
        {
            if (_busy)
            {
                return;
            }

            string bodyFile = null;
            List<string> args;
            string commandLine;
            string method;
            string fullUrl;
            HistoryEntry entry;

            try
            {
                PullInputs();

                if (_builder.Url.Length == 0)
                {
                    ShowProblem(L.T(K.UrlRequired));
                    _urlBox.Focus();
                    return;
                }

                if (_builder.HasBody)
                {
                    bodyFile = _executor.WriteBodyFile(_builder.BodyText);
                }

                bool verbose = _modeBox.SelectedIndex == 1;
                args = _builder.BuildArguments(bodyFile, verbose);
                commandLine = "curl " + RequestBuilder.JoinArguments(args);
                method = _builder.Method;
                fullUrl = _builder.BuildFullUrl();

                entry = new HistoryEntry();
                entry.Method = method;
                entry.Url = fullUrl;
                entry.ParamsText = _paramsBox.Text;
                entry.HeadersText = _headersBox.Text;
                entry.BodyText = _bodyBox.Text;
                entry.AuthType = (string)_authTypeBox.SelectedItem;
                entry.AuthToken = _tokenBox.Text;
                entry.AuthUser = _userBox.Text;
                entry.AuthPass = _passBox.Text;
            }
            catch (UriFormatException ex)
            {
                ShowProblem(L.T(K.UrlInvalid, ex.Message));
                return;
            }
            catch (FormatException ex)
            {
                ShowProblem(ex.Message);
                return;
            }
            catch (IOException ex)
            {
                ShowProblem(L.T(K.TempFileFailed, ex.Message));
                return;
            }
            catch (UnauthorizedAccessException ex)
            {
                ShowProblem(L.T(K.TempFileFailed, ex.Message));
                return;
            }

            _busy = true;
            _sendButton.Enabled = false;
            _statusLabel.ForeColor = TextMuted;
            _statusLabel.Text = L.T(K.Sending);

            string curlPath = CurlExecutor.DefaultCurlPath();
            int timeoutMs = _timeoutSeconds > 0 ? (_timeoutSeconds + 15) * 1000 : 120000;
            Task<CurlResult> job = Task.Factory.StartNew<CurlResult>(
                delegate { return _executor.Execute(curlPath, args, bodyFile, commandLine, timeoutMs); });

            job.ContinueWith(delegate(Task<CurlResult> finished)
            {
                CurlResult result;
                if (finished.IsFaulted)
                {
                    result = new CurlResult();
                    result.Succeeded = false;
                    result.Error = L.T(K.UnexpectedError, finished.Exception.GetBaseException().Message);
                }
                else
                {
                    result = finished.Result;
                }

                try
                {
                    BeginInvoke(new Action(delegate { FinishRequest(entry, result); }));
                }
                catch (InvalidOperationException)
                {
                    // The window closed while the request was running; nothing left to update.
                }
            });
        }

        /// <summary>Shows the result, writes the log line and re-enables the form.</summary>
        private void FinishRequest(HistoryEntry entry, CurlResult result)
        {
            _busy = false;
            _sendButton.Enabled = true;

            string reason = "";
            if (result.Succeeded)
            {
                reason = result.StatusLine;
                int firstSpace = reason.IndexOf(' ');
                if (firstSpace > 0 && reason.Length > firstSpace + 4)
                {
                    reason = reason.Substring(firstSpace + 4).Trim();
                }
                _statusLabel.Text = L.T(K.StatusLine, result.StatusCode, reason, result.ElapsedMs);
                _statusLabel.ForeColor = StatusColor(result.StatusCode);
            }
            else
            {
                _statusLabel.Text = L.T(K.RequestFailed, result.ElapsedMs);
                _statusLabel.ForeColor = Color.FromArgb(248, 81, 73);
            }

            _lastResult = result;
            RenderResponse();

            entry.MenuLabel = BuildHistoryLabel(entry.Method, entry.Url, result);
            AddHistoryEntry(entry);

            try
            {
                _logger.LogRequest(entry.Method, entry.Url, result);
                ShowLogFile();
            }
            catch (IOException ex)
            {
                _statusLabel.Text = _statusLabel.Text + "   |   " + L.T(K.LogWriteFailed, ex.Message);
            }
            catch (UnauthorizedAccessException ex)
            {
                _statusLabel.Text = _statusLabel.Text + "   |   " + L.T(K.LogWriteFailed, ex.Message);
            }

            Announce(BuildAnnouncement(result, reason));
        }

        /// <summary>The sentence the screen reader hears, for example "200 OK in 320 ms".</summary>
        private static string BuildAnnouncement(CurlResult result, string reason)
        {
            if (!result.Succeeded)
            {
                string error = result.Error == null ? "" : result.Error;
                int newline = error.IndexOfAny(new char[] { '\r', '\n' });
                if (newline >= 0)
                {
                    error = error.Substring(0, newline);
                }
                return L.T(K.AnnounceFailed, error);
            }

            string text = result.StatusCode.ToString();
            if (reason != null && reason.Length > 0)
            {
                text = text + " " + reason;
            }
            return L.T(K.AnnounceSuccess, text, result.ElapsedMs);
        }

        /// <summary>One line for the History menu: method, short URL, outcome, time.</summary>
        private static string BuildHistoryLabel(string method, string url, CurlResult result)
        {
            string shortUrl = url == null ? "" : url;
            if (shortUrl.Length > 60)
            {
                shortUrl = shortUrl.Substring(0, 57) + "...";
            }
            string outcome = result.Succeeded ? result.StatusCode.ToString() : L.T(K.HistoryFailed);
            return L.T(K.HistoryLabel, method, shortUrl, outcome, result.ElapsedMs);
        }

        private Color StatusColor(int code)
        {
            if (code >= 200 && code < 300)
            {
                return Color.FromArgb(126, 231, 135);
            }
            if (code >= 300 && code < 400)
            {
                return Cyan;
            }
            if (code >= 400 && code < 500)
            {
                return Flag;
            }
            if (code >= 500)
            {
                return Color.FromArgb(248, 81, 73);
            }
            return TextMain;
        }

        private void ShowProblem(string message)
        {
            _statusLabel.ForeColor = Color.FromArgb(248, 81, 73);
            _statusLabel.Text = message;
            MessageBox.Show(this, message, L.T(K.AppTitle), MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }

        // ---------------------------------------------------------------- json

        /// <summary>Validates the body with JavaScriptSerializer, then re-indents it.</summary>
        private void FormatJson(object sender, EventArgs e)
        {
            string text = _bodyBox.Text.Trim();
            if (text.Length == 0)
            {
                _statusLabel.ForeColor = TextMuted;
                _statusLabel.Text = L.T(K.NoJson);
                return;
            }

            try
            {
                JavaScriptSerializer serializer = new JavaScriptSerializer();
                serializer.MaxJsonLength = int.MaxValue;
                object parsed = serializer.DeserializeObject(text);
                string compact = serializer.Serialize(parsed);
                _bodyBox.Text = JsonPretty.Format(compact);
                _bodyBox.Select(0, 0);
                _statusLabel.ForeColor = Color.FromArgb(126, 231, 135);
                _statusLabel.Text = L.T(K.JsonValid);
            }
            catch (ArgumentException ex)
            {
                ShowProblem(L.T(K.JsonInvalid, ex.Message));
            }
            catch (InvalidOperationException ex)
            {
                ShowProblem(L.T(K.JsonInvalid, ex.Message));
            }
        }

        /// <summary>Re-indents compact JSON text. No dependencies, no re-parsing.</summary>
        private static class JsonPretty
        {
            public static string Format(string compact)
            {
                StringBuilder sb = new StringBuilder();
                int depth = 0;
                bool inString = false;
                for (int i = 0; i < compact.Length; i++)
                {
                    char c = compact[i];
                    if (inString)
                    {
                        sb.Append(c);
                        if (c == '\\' && i + 1 < compact.Length)
                        {
                            sb.Append(compact[i + 1]);
                            i++;
                        }
                        else if (c == '"')
                        {
                            inString = false;
                        }
                        continue;
                    }

                    if (c == '"')
                    {
                        inString = true;
                        sb.Append(c);
                    }
                    else if (c == '{' || c == '[')
                    {
                        char next = NextNonSpace(compact, i + 1);
                        sb.Append(c);
                        if (next == '}' || next == ']')
                        {
                            sb.Append(next);
                            i = IndexOfNextNonSpace(compact, i + 1);
                        }
                        else
                        {
                            depth++;
                            sb.AppendLine();
                            sb.Append(new string(' ', depth * 2));
                        }
                    }
                    else if (c == '}' || c == ']')
                    {
                        depth--;
                        sb.AppendLine();
                        sb.Append(new string(' ', depth * 2));
                        sb.Append(c);
                    }
                    else if (c == ',')
                    {
                        sb.Append(',');
                        sb.AppendLine();
                        sb.Append(new string(' ', depth * 2));
                    }
                    else if (c == ':')
                    {
                        sb.Append(": ");
                    }
                    else if (!char.IsWhiteSpace(c))
                    {
                        sb.Append(c);
                    }
                }
                return sb.ToString();
            }

            private static char NextNonSpace(string text, int from)
            {
                int i = IndexOfNextNonSpace(text, from);
                return i < text.Length ? text[i] : '\0';
            }

            private static int IndexOfNextNonSpace(string text, int from)
            {
                int i = from;
                while (i < text.Length && char.IsWhiteSpace(text[i]))
                {
                    i++;
                }
                return i;
            }
        }

        // ---------------------------------------------------------------- logs

        private void ShowLogFile()
        {
            _logLabel.Text = L.T(K.LogLabelPrefix, Path.GetFileName(_logger.CurrentFile));
        }

        /// <summary>
        /// Starts a fresh log file. The session takes its name from the URL host when
        /// there is one, otherwise it is named after the date and time.
        /// </summary>
        private void NewSession(object sender, EventArgs e)
        {
            string name = "";
            try
            {
                Uri uri = new Uri(_urlBox.Text.Trim());
                name = uri.Host;
            }
            catch (UriFormatException)
            {
                name = "";
            }

            try
            {
                string file = _logger.StartNewSession(name);
                ShowLogFile();
                _statusLabel.ForeColor = TextMuted;
                _statusLabel.Text = L.T(K.NewSessionStatus, Path.GetFileName(file));
            }
            catch (IOException ex)
            {
                ShowProblem(L.T(K.NewSessionFailed, ex.Message));
            }
            catch (UnauthorizedAccessException ex)
            {
                ShowProblem(L.T(K.LogFolderDenied, ex.Message));
            }
        }

        private void OpenLogFile(object sender, EventArgs e)
        {
            try
            {
                if (!File.Exists(_logger.CurrentFile))
                {
                    ShowProblem(L.T(K.NoLogYet, _logger.CurrentFile));
                    return;
                }
                Process.Start(_logger.CurrentFile);
            }
            catch (Exception ex)
            {
                ShowProblem(L.T(K.OpenLogFailed, ex.Message));
            }
        }

        private void OpenLogsFolder(object sender, EventArgs e)
        {
            try
            {
                Directory.CreateDirectory(_logger.LogsFolder);
                Process.Start("explorer.exe", "\"" + _logger.LogsFolder + "\"");
            }
            catch (Exception ex)
            {
                ShowProblem(L.T(K.OpenFolderFailed, ex.Message));
            }
        }

        private void ClearLogFile(object sender, EventArgs e)
        {
            DialogResult answer = MessageBox.Show(this,
                L.T(K.ClearLogConfirm),
                L.T(K.ClearLogTitle), MessageBoxButtons.YesNo, MessageBoxIcon.Question);
            if (answer != DialogResult.Yes)
            {
                return;
            }

            try
            {
                _logger.ClearCurrent();
                _statusLabel.ForeColor = TextMuted;
                _statusLabel.Text = L.T(K.LogCleared);
            }
            catch (IOException ex)
            {
                ShowProblem(L.T(K.ClearLogFailed, ex.Message));
            }
            catch (UnauthorizedAccessException ex)
            {
                ShowProblem(L.T(K.LogWriteDenied, ex.Message));
            }
        }
    }
}
