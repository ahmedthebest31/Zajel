using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.IO;
using System.Runtime.InteropServices;
using System.Text;
using System.Windows.Forms;
using System.Windows.Forms.Automation;

namespace Zajel
{
    /// <summary>
    /// The menu bar and everything it drives: import, save, history, settings,
    /// the About submenu and the screen reader announcement.
    /// </summary>
    public partial class MainForm
    {
        private const string AppVersion = "1.0.0";
        private const string ProjectUrl = "https://github.com/ahmedthebest31/Zajel";
        private const string DonateUrl = "https://www.paypal.com/paypalme/ahmedthebest31";

        private MenuStrip _menu;
        private ToolStripMenuItem _historyItem;
        private ToolStripMenuItem _timeoutItem;
        private ToolStripMenuItem _followItem;
        private ToolStripMenuItem _announceItem;

        private int _announceCount;
        private int _timeoutSeconds;
        private bool _followRedirects;
        private bool _autoAnnounce = true;

        private readonly List<HistoryEntry> _history = new List<HistoryEntry>();
        private CurlResult _lastResult;

        /// <summary>One request kept in memory so History can put its fields back.</summary>
        private class HistoryEntry
        {
            public string Method = "GET";
            public string Url = "";
            public string ParamsText = "";
            public string HeadersText = "";
            public string BodyText = "";
            public string AuthType = "None";
            public string AuthToken = "";
            public string AuthUser = "";
            public string AuthPass = "";
            public string MenuLabel = "";
        }

        private MenuStrip BuildMenu()
        {
            _menu = new MenuStrip();
            _menu.Dock = DockStyle.Fill;
            _menu.BackColor = Black;
            _menu.ForeColor = TextMain;
            _menu.GripStyle = ToolStripGripStyle.Hidden;
            _menu.Padding = new Padding(4, 2, 4, 2);
            _menu.Font = new Font("Segoe UI", 9.75f, FontStyle.Regular, GraphicsUnit.Point);

            ToolStripProfessionalRenderer renderer = new ToolStripProfessionalRenderer(new DarkMenuColors());
            renderer.RoundedEdges = false;
            _menu.Renderer = renderer;

            ToolStripMenuItem file = MakeTopMenu(K.MenuFile);
            file.DropDownItems.Add(MakeItem(K.MenuNewSession,
                Keys.Control | Keys.N, OnNewSession));
            file.DropDownItems.Add(MakeItem(K.MenuImport,
                Keys.Control | Keys.I, OnImportCurl));
            file.DropDownItems.Add(MakeItem(K.MenuSaveResponse,
                Keys.Control | Keys.S, OnSaveResponse));
            file.DropDownItems.Add(new ToolStripSeparator());
            file.DropDownItems.Add(MakeItem(K.MenuOpenLogsFolder,
                Keys.None, OnOpenLogsFolder));
            file.DropDownItems.Add(new ToolStripSeparator());
            ToolStripMenuItem exit = MakeItem(K.MenuExit, Keys.None, OnExit);
            exit.ShortcutKeyDisplayString = "Alt+F4";
            file.DropDownItems.Add(exit);

            ToolStripMenuItem edit = MakeTopMenu(K.MenuEdit);
            edit.DropDownItems.Add(MakeItem(K.MenuCopyCurl,
                Keys.Control | Keys.Shift | Keys.C, OnCopyCommand));
            edit.DropDownItems.Add(MakeItem(K.MenuCopyResponse,
                Keys.Control | Keys.Shift | Keys.R, OnCopyResponse));
            edit.DropDownItems.Add(new ToolStripSeparator());
            edit.DropDownItems.Add(MakeItem(K.MenuToggleMode, Keys.None, OnToggleMode));
            edit.DropDownItems.Add(MakeItem(K.MenuClearAll, Keys.None, OnClearAll));

            _historyItem = MakeTopMenu(K.MenuHistory);
            RebuildHistoryMenu();

            ToolStripMenuItem settings = MakeTopMenu(K.MenuSettings);
            _timeoutItem = MakeItem(K.MenuTimeout, Keys.None, OnPromptTimeout);
            settings.DropDownItems.Add(_timeoutItem);
            _followItem = MakeCheckItem(K.MenuFollow, _followRedirects, OnToggleFollow);
            settings.DropDownItems.Add(_followItem);
            _announceItem = MakeCheckItem(K.MenuAnnounce, _autoAnnounce, OnToggleAnnounce);
            settings.DropDownItems.Add(_announceItem);

            ToolStripMenuItem help = MakeTopMenu(K.MenuHelp);
            ToolStripMenuItem about = MakeTopMenu(K.MenuAbout);
            about.DropDownItems.Add(MakeItem(K.MenuAboutZajel, Keys.None, OnAbout));
            about.DropDownItems.Add(MakeItem(K.MenuOpenGitHub, Keys.None, OnOpenGitHub));
            help.DropDownItems.Add(about);
            help.DropDownItems.Add(MakeItem(K.MenuSupport, Keys.None, OnSupportDonate));

            _menu.Items.Add(file);
            _menu.Items.Add(edit);
            _menu.Items.Add(_historyItem);
            _menu.Items.Add(settings);
            _menu.Items.Add(help);

            MainMenuStrip = _menu;
            UpdateTimeoutLabel();
            return _menu;
        }

        private static ToolStripMenuItem MakeTopMenu(K text)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(L.T(text));
            item.ForeColor = TextMain;
            item.BackColor = Black;
            return item;
        }

        private static ToolStripMenuItem MakeItem(K text, Keys shortcut, EventHandler onClick)
        {
            ToolStripMenuItem item = new ToolStripMenuItem(L.T(text));
            item.ForeColor = TextMain;
            item.BackColor = Black;
            if (shortcut != Keys.None)
            {
                item.ShortcutKeys = shortcut;
            }
            if (onClick != null)
            {
                item.Click += onClick;
            }
            return item;
        }

        private static ToolStripMenuItem MakeCheckItem(K text, bool isChecked, EventHandler onClick)
        {
            ToolStripMenuItem item = MakeItem(text, Keys.None, onClick);
            item.CheckOnClick = true;
            item.Checked = isChecked;
            return item;
        }

        // ------------------------------------------------------------- file menu

        private void OnNewSession(object sender, EventArgs e)
        {
            NewSession(this, EventArgs.Empty);
            _history.Clear();
            RebuildHistoryMenu();
        }

        private void OnImportCurl(object sender, EventArgs e)
        {
            string seed = "";
            try
            {
                if (Clipboard.ContainsText())
                {
                    seed = Clipboard.GetText();
                }
            }
            catch (ExternalException)
            {
                seed = "";
            }

            using (InputDialog dialog = new InputDialog(L.T(K.ImportTitle), L.T(K.ImportLabel), seed, true))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                CurlImportResult parsed = CurlImporter.Parse(dialog.Value);
                if (!parsed.Succeeded)
                {
                    ShowProblem(parsed.Error);
                    return;
                }
                ApplyImport(parsed);
            }
        }

        private void ApplyImport(CurlImportResult parsed)
        {
            if (!_methodBox.Items.Contains(parsed.Method))
            {
                _methodBox.Items.Add(parsed.Method);
            }
            _methodBox.SelectedItem = parsed.Method;
            _urlBox.Text = parsed.Url;
            _headersBox.Text = parsed.HeadersText;
            _bodyBox.Text = parsed.BodyText;
            _paramsBox.Text = "";

            _authTypeBox.SelectedItem = parsed.AuthType;
            _userBox.Text = parsed.AuthUser;
            _passBox.Text = parsed.AuthPass;
            _tokenBox.Text = "";

            if (parsed.TimeoutSeconds > 0)
            {
                _timeoutSeconds = parsed.TimeoutSeconds;
                UpdateTimeoutLabel();
            }

            if (parsed.FollowRedirects)
            {
                _followRedirects = true;
                _followItem.Checked = true;
            }

            UpdatePreview();

            string note = parsed.IgnoredNote();
            _statusLabel.ForeColor = note.Length == 0 ? Color.FromArgb(126, 231, 135) : Flag;
            _statusLabel.Text = note.Length == 0 ? L.T(K.Imported) : L.T(K.ImportedWith, note);
        }

        private void OnSaveResponse(object sender, EventArgs e)
        {
            if (_responseBox.TextLength == 0)
            {
                _statusLabel.ForeColor = TextMuted;
                _statusLabel.Text = L.T(K.NothingToSave);
                return;
            }

            using (SaveFileDialog dialog = new SaveFileDialog())
            {
                dialog.Title = L.T(K.SaveTitle);
                dialog.Filter = L.T(K.SaveFilter);
                dialog.FileName = "zajel-response-" + DateTime.Now.ToString("yyyyMMdd-HHmmss") + ".txt";
                dialog.OverwritePrompt = true;

                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                try
                {
                    File.WriteAllText(dialog.FileName, _responseBox.Text, new UTF8Encoding(true));
                    _statusLabel.ForeColor = Color.FromArgb(126, 231, 135);
                    _statusLabel.Text = L.T(K.SavedTo, Path.GetFileName(dialog.FileName));
                }
                catch (IOException ex)
                {
                    ShowProblem(L.T(K.SaveFailed, ex.Message));
                }
                catch (UnauthorizedAccessException ex)
                {
                    ShowProblem(L.T(K.SaveDenied, ex.Message));
                }
            }
        }

        private void OnOpenLogsFolder(object sender, EventArgs e)
        {
            OpenLogsFolder(this, EventArgs.Empty);
        }

        private void OnExit(object sender, EventArgs e)
        {
            Close();
        }

        // ------------------------------------------------------------ edit menu

        private void OnCopyCommand(object sender, EventArgs e)
        {
            CopyCommand(this, EventArgs.Empty);
        }

        private void OnCopyResponse(object sender, EventArgs e)
        {
            if (_responseBox.TextLength == 0)
            {
                _statusLabel.ForeColor = TextMuted;
                _statusLabel.Text = L.T(K.NothingToCopy);
                return;
            }

            try
            {
                Clipboard.SetText(_responseBox.Text);
                _statusLabel.ForeColor = Color.FromArgb(126, 231, 135);
                _statusLabel.Text = L.T(K.ResponseCopied);
            }
            catch (ExternalException ex)
            {
                ShowProblem(L.T(K.ClipboardBusy, ex.Message));
            }
        }

        private void OnToggleMode(object sender, EventArgs e)
        {
            _modeBox.SelectedIndex = _modeBox.SelectedIndex == 0 ? 1 : 0;
            RenderResponse();
            _statusLabel.ForeColor = TextMuted;
            _statusLabel.Text = _modeBox.SelectedIndex == 1 ? L.T(K.ModeAdvancedStatus) : L.T(K.ModeSimpleStatus);
        }

        private void OnClearAll(object sender, EventArgs e)
        {
            _urlBox.Text = "";
            _paramsBox.Text = "";
            _headersBox.Text = "";
            _bodyBox.Text = "";
            _tokenBox.Text = "";
            _userBox.Text = "";
            _passBox.Text = "";
            _authTypeBox.SelectedItem = "None";
            _lastResult = null;
            _responseBox.Clear();
            _statusLabel.ForeColor = TextMuted;
            _statusLabel.Text = L.T(K.FieldsCleared);
            UpdatePreview();
            _urlBox.Focus();
        }

        // ------------------------------------------------------------- history

        private void AddHistoryEntry(HistoryEntry entry)
        {
            _history.Insert(0, entry);
            while (_history.Count > 15)
            {
                _history.RemoveAt(_history.Count - 1);
            }
            RebuildHistoryMenu();
        }

        private void RebuildHistoryMenu()
        {
            if (_historyItem == null)
            {
                return;
            }

            _historyItem.DropDownItems.Clear();

            if (_history.Count == 0)
            {
                ToolStripMenuItem empty = new ToolStripMenuItem(L.T(K.HistoryEmpty));
                empty.Enabled = false;
                empty.ForeColor = TextMuted;
                _historyItem.DropDownItems.Add(empty);
                return;
            }

            for (int i = 0; i < _history.Count; i++)
            {
                HistoryEntry entry = _history[i];
                ToolStripMenuItem item = new ToolStripMenuItem(entry.MenuLabel);
                item.ForeColor = TextMain;
                item.BackColor = Black;
                HistoryEntry captured = entry;
                item.Click += delegate { RestoreHistory(captured); };
                _historyItem.DropDownItems.Add(item);
            }
        }

        private void RestoreHistory(HistoryEntry entry)
        {
            if (!_methodBox.Items.Contains(entry.Method))
            {
                _methodBox.Items.Add(entry.Method);
            }
            _methodBox.SelectedItem = entry.Method;
            _urlBox.Text = entry.Url;
            _paramsBox.Text = entry.ParamsText;
            _headersBox.Text = entry.HeadersText;
            _bodyBox.Text = entry.BodyText;
            _authTypeBox.SelectedItem = entry.AuthType;
            _tokenBox.Text = entry.AuthToken;
            _userBox.Text = entry.AuthUser;
            _passBox.Text = entry.AuthPass;

            UpdatePreview();
            _statusLabel.ForeColor = TextMuted;
            _statusLabel.Text = L.T(K.HistoryRestored);
        }

        // ------------------------------------------------------------ settings

        private void OnPromptTimeout(object sender, EventArgs e)
        {
            using (InputDialog dialog = new InputDialog(L.T(K.TimeoutTitle), L.T(K.TimeoutLabel),
                _timeoutSeconds.ToString(), false))
            {
                if (dialog.ShowDialog(this) != DialogResult.OK)
                {
                    return;
                }

                int seconds;
                if (!int.TryParse(dialog.Value.Trim(), out seconds) || seconds < 0)
                {
                    ShowProblem(L.T(K.TimeoutInvalid));
                    return;
                }

                _timeoutSeconds = seconds;
                UpdateTimeoutLabel();
                UpdatePreview();
                _statusLabel.ForeColor = TextMuted;
                _statusLabel.Text = seconds == 0 ? L.T(K.TimeoutCleared) : L.T(K.TimeoutSet, seconds);
            }
        }

        private void UpdateTimeoutLabel()
        {
            if (_timeoutItem == null)
            {
                return;
            }

            _timeoutItem.Text = _timeoutSeconds == 0 ? L.T(K.TimeoutNone) : L.T(K.TimeoutValue, _timeoutSeconds);
        }

        private void OnToggleFollow(object sender, EventArgs e)
        {
            _followRedirects = _followItem.Checked;
            UpdatePreview();
            _statusLabel.ForeColor = TextMuted;
            _statusLabel.Text = _followRedirects ? L.T(K.FollowOn) : L.T(K.FollowOff);
        }

        private void OnToggleAnnounce(object sender, EventArgs e)
        {
            _autoAnnounce = _announceItem.Checked;
            _statusLabel.ForeColor = TextMuted;
            _statusLabel.Text = _autoAnnounce ? L.T(K.AnnounceOn) : L.T(K.AnnounceOff);
        }

        // ---------------------------------------------------------------- about

        private void OnAbout(object sender, EventArgs e)
        {
            MessageBox.Show(this, L.T(K.AboutBody, AppVersion), L.T(K.AboutTitle),
                MessageBoxButtons.OK, MessageBoxIcon.Information);
        }

        /// <summary>
        /// Opens the donation page. No dialog and no confirmation, here or anywhere
        /// else in the program: if the browser does not start, the status line says so.
        /// </summary>
        private void OnSupportDonate(object sender, EventArgs e)
        {
            try
            {
                Process.Start(DonateUrl);
            }
            catch (Exception ex)
            {
                _statusLabel.ForeColor = Color.FromArgb(248, 81, 73);
                _statusLabel.Text = L.T(K.BrowserFailed, ex.Message);
            }
        }

        private void OnOpenGitHub(object sender, EventArgs e)
        {
            try
            {
                Process.Start(ProjectUrl);
            }
            catch (Exception ex)
            {
                ShowProblem(L.T(K.BrowserFailed, ex.Message));
            }
        }

        // ------------------------------------------------------- announcements

        /// <summary>
        /// Sends the result to the screen reader without touching the keyboard focus.
        /// A UI Automation notification first, then an MSAA name change as a fallback
        /// for readers that do not listen to notifications.
        /// </summary>
        private void Announce(string text)
        {
            if (!_autoAnnounce || string.IsNullOrEmpty(text))
            {
                return;
            }

            if (_statusLabel == null || _statusLabel.IsDisposed || !_statusLabel.IsHandleCreated
                || !_statusLabel.Visible)
            {
                return;
            }

            // The name has to be a different string for every result, otherwise the
            // name change event below is dropped as a no-op when two results read the
            // same. The alternating zero width space is not spoken.
            _announceCount++;
            string marker = (_announceCount % 2 == 0) ? "\u200B" : "\u200C";
            _statusLabel.AccessibleName = L.T(K.AnnouncePrefix, text) + marker;

            bool raised = false;
            try
            {
                AccessibleObject target = _statusLabel.AccessibilityObject;
                target.RaiseAutomationNotification(
                    AutomationNotificationKind.ActionCompleted,
                    AutomationNotificationProcessing.ImportantMostRecent,
                    text);
                raised = true;
            }
            catch (NotSupportedException)
            {
                raised = false;
            }
            catch (InvalidOperationException)
            {
                raised = false;
            }

            if (!raised)
            {
                try
                {
                    NotifyWinEvent(EVENT_OBJECT_NAMECHANGE, _statusLabel.Handle, OBJID_CLIENT, CHILDID_SELF);
                }
                catch (InvalidOperationException)
                {
                    // No window handle yet: there is nothing to announce to.
                }
            }
        }

        [DllImport("user32.dll")]
        private static extern void NotifyWinEvent(int winEvent, IntPtr hwnd, int objectType, int objectId);

        private const int EVENT_OBJECT_NAMECHANGE = 0x800C;
        private const int OBJID_CLIENT = -4;
        private const int CHILDID_SELF = 0;

        /// <summary>Repaints the response box from the last result in the current mode.</summary>
        private void RenderResponse()
        {
            if (_lastResult == null)
            {
                _responseBox.Clear();
                return;
            }

            string view = _modeBox.SelectedIndex == 1 ? _lastResult.AdvancedView() : _lastResult.SimpleView();
            _responseBox.Text = view;
            _responseBox.Select(0, 0);
        }

        /// <summary>Dark colours for the menu bar and its drop-downs.</summary>
        private class DarkMenuColors : ProfessionalColorTable
        {
            public override Color MenuStripGradientBegin { get { return Black; } }
            public override Color MenuStripGradientEnd { get { return Black; } }
            public override Color ToolStripDropDownBackground { get { return Surface; } }
            public override Color MenuItemSelected { get { return Color.FromArgb(33, 38, 45); } }
            public override Color MenuItemSelectedGradientBegin { get { return Color.FromArgb(33, 38, 45); } }
            public override Color MenuItemSelectedGradientEnd { get { return Color.FromArgb(33, 38, 45); } }
            public override Color MenuItemPressedGradientBegin { get { return Color.FromArgb(22, 27, 34); } }
            public override Color MenuItemPressedGradientEnd { get { return Color.FromArgb(22, 27, 34); } }
            public override Color MenuItemBorder { get { return Border; } }
            public override Color MenuBorder { get { return Border; } }
            public override Color ImageMarginGradientBegin { get { return Surface; } }
            public override Color ImageMarginGradientMiddle { get { return Surface; } }
            public override Color ImageMarginGradientEnd { get { return Surface; } }
            public override Color SeparatorDark { get { return Border; } }
            public override Color SeparatorLight { get { return Border; } }
        }
    }
}
