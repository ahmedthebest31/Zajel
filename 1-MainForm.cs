using System;
using System.Collections.Generic;
using System.IO;
using System.Drawing;
using System.Runtime.InteropServices;
using System.Windows.Forms;

namespace Zajel
{
    /// <summary>
    /// The window. This file builds the controls and the dark theme;
    /// MainForm.Actions.cs holds what they do.
    /// </summary>
    public partial class MainForm : Form
    {
        // Palette: pure black background, white text, high contrast.
        private static readonly Color Black = Color.FromArgb(0, 0, 0);
        private static readonly Color Surface = Color.FromArgb(13, 17, 23);
        private static readonly Color Border = Color.FromArgb(48, 54, 61);
        private static readonly Color TextMain = Color.FromArgb(255, 255, 255);
        private static readonly Color TextMuted = Color.FromArgb(139, 148, 158);
        private static readonly Color Accent = Color.FromArgb(88, 166, 255);
        private static readonly Color Cyan = Color.FromArgb(86, 182, 194);
        private static readonly Color Flag = Color.FromArgb(229, 192, 123);
        private static readonly Color UrlColor = Color.FromArgb(97, 175, 239);

        private readonly RequestBuilder _builder = new RequestBuilder();
        private readonly CurlExecutor _executor = new CurlExecutor();
        private readonly Logger _logger = new Logger();

        private ComboBox _methodBox;
        private TextBox _urlBox;
        private Button _sendButton;
        private TabControl _tabs;
        private TextBox _paramsBox;
        private TextBox _headersBox;
        private TextBox _bodyBox;
        private ComboBox _authTypeBox;
        private TextBox _tokenBox;
        private TextBox _userBox;
        private TextBox _passBox;
        private Button _formatButton;
        private RichTextBox _previewBox;
        private Button _copyButton;
        private RichTextBox _responseBox;
        private Label _statusLabel;
        private ComboBox _modeBox;
        private Label _logLabel;
        private Button _newSessionButton;
        private Button _openLogButton;
        private Button _openFolderButton;
        private Button _clearLogButton;

        private bool _busy;

        // True while a code box is changing its scrollbars, so the resize that
        // the change causes cannot run the same code again.
        private bool _adjustingScrollBars;

        public MainForm()
        {
            BuildWindow();
            BuildLayout();
            ApplyTabOrder();
            ApplyTheme();
            HookEvents();

            try
            {
                _logger.StartNewSession("");
            }
            catch (IOException ex)
            {
                MessageBox.Show(this, L.T(K.LogStartFailed, ex.Message),
                    L.T(K.AppTitle), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            catch (UnauthorizedAccessException ex)
            {
                MessageBox.Show(this, L.T(K.LogFolderDenied, ex.Message),
                    L.T(K.AppTitle), MessageBoxButtons.OK, MessageBoxIcon.Warning);
            }
            ShowLogFile();
            UpdatePreview();
            UpdateAllScrollBars();
        }

        private void BuildWindow()
        {
            Text = L.T(K.AppTitle);
            StartPosition = FormStartPosition.CenterScreen;
            MinimumSize = new Size(900, 680);
            Size = new Size(1060, 830);
            KeyPreview = true;
            Font = new Font("Segoe UI", 9.75f, FontStyle.Regular, GraphicsUnit.Point);
            BackColor = Black;
            ForeColor = TextMain;
        }

        private void BuildLayout()
        {
            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.BackColor = Black;
            root.ColumnCount = 1;
            root.RowCount = 6;
            root.Padding = new Padding(0);
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 30f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 78f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 40f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 110f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 60f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 50f));

            root.Controls.Add(BuildMenu(), 0, 0);
            root.Controls.Add(BuildTopBar(), 0, 1);
            root.Controls.Add(BuildTabs(), 0, 2);
            root.Controls.Add(BuildPreview(), 0, 3);
            root.Controls.Add(BuildResponseArea(), 0, 4);
            root.Controls.Add(BuildBottomBar(), 0, 5);
            Controls.Add(root);
        }

        private Control BuildTopBar()
        {
            TableLayoutPanel bar = new TableLayoutPanel();
            bar.Dock = DockStyle.Fill;
            bar.ColumnCount = 3;
            bar.RowCount = 2;
            bar.Padding = new Padding(10, 6, 10, 6);
            bar.BackColor = Black;
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 130f));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            bar.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 190f));
            bar.RowStyles.Add(new RowStyle(SizeType.Absolute, 24f));
            bar.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            bar.Controls.Add(MakeLabel(L.T(K.MethodLabel)), 0, 0);
            bar.Controls.Add(MakeLabel(L.T(K.UrlLabel)), 1, 0);
            bar.Controls.Add(MakeLabel(""), 2, 0);

            _methodBox = new ComboBox();
            _methodBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _methodBox.Dock = DockStyle.Fill;
            _methodBox.Margin = new Padding(0, 0, 8, 0);
            _methodBox.AccessibleName = L.T(K.MethodLabel);
            _methodBox.Items.AddRange(new object[] { "GET", "POST", "PUT", "PATCH", "DELETE", "HEAD" });
            _methodBox.SelectedIndex = 0;

            _urlBox = new TextBox();
            _urlBox.Dock = DockStyle.Fill;
            _urlBox.Margin = new Padding(0, 0, 8, 0);
            _urlBox.BorderStyle = BorderStyle.FixedSingle;
            _urlBox.Font = new Font("Consolas", 10.5f, FontStyle.Regular, GraphicsUnit.Point);
            _urlBox.AccessibleName = L.T(K.UrlLabel);

            _sendButton = MakeButton(L.T(K.SendButton));
            _sendButton.Dock = DockStyle.Fill;
            _sendButton.Margin = new Padding(0);

            bar.Controls.Add(_methodBox, 0, 1);
            bar.Controls.Add(_urlBox, 1, 1);
            bar.Controls.Add(_sendButton, 2, 1);
            return bar;
        }

        private Control BuildTabs()
        {
            _tabs = new TabControl();
            _tabs.Dock = DockStyle.Fill;
            _tabs.DrawMode = TabDrawMode.OwnerDrawFixed;
            _tabs.ItemSize = new Size(140, 30);
            _tabs.SizeMode = TabSizeMode.Fixed;
            _tabs.DrawItem += DrawTab;

            TabPage paramsPage = MakePage(L.T(K.ParamsTab));
            _paramsBox = MakeCodeBox("paramsBox", L.T(K.ParamsTab));
            paramsPage.Controls.Add(_paramsBox);

            TabPage headersPage = MakePage(L.T(K.HeadersTab));
            _headersBox = MakeCodeBox("headersBox", L.T(K.HeadersTab));
            headersPage.Controls.Add(_headersBox);

            TabPage authPage = MakePage(L.T(K.AuthTab));
            authPage.Controls.Add(BuildAuthPanel());

            TabPage bodyPage = MakePage(L.T(K.BodyTab));
            bodyPage.Controls.Add(BuildBodyPanel());

            _tabs.TabPages.Add(paramsPage);
            _tabs.TabPages.Add(headersPage);
            _tabs.TabPages.Add(authPage);
            _tabs.TabPages.Add(bodyPage);
            return _tabs;
        }

        private Control BuildAuthPanel()
        {
            TableLayoutPanel grid = new TableLayoutPanel();
            grid.Dock = DockStyle.Fill;
            grid.ColumnCount = 2;
            grid.RowCount = 5;
            grid.Padding = new Padding(8);
            grid.BackColor = Surface;
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 150f));
            grid.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 34f));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 34f));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 34f));
            grid.RowStyles.Add(new RowStyle(SizeType.Absolute, 34f));
            grid.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));

            _authTypeBox = new ComboBox();
            _authTypeBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _authTypeBox.Dock = DockStyle.Fill;
            _authTypeBox.Margin = new Padding(0, 0, 0, 6);
            _authTypeBox.Items.AddRange(new object[] { "None", "Bearer", "Basic" });
            _authTypeBox.SelectedIndex = 0;
            _authTypeBox.AccessibleName = L.T(K.AuthTypeLabel);

            _tokenBox = MakeField(L.T(K.BearerLabel), true);
            _userBox = MakeField(L.T(K.BasicUserLabel), false);
            _passBox = MakeField(L.T(K.BasicPassLabel), true);

            grid.Controls.Add(MakeLabel(L.T(K.AuthTypeLabel)), 0, 0);
            grid.Controls.Add(_authTypeBox, 1, 0);
            grid.Controls.Add(MakeLabel(L.T(K.BearerLabel)), 0, 1);
            grid.Controls.Add(_tokenBox, 1, 1);
            grid.Controls.Add(MakeLabel(L.T(K.BasicUserLabel)), 0, 2);
            grid.Controls.Add(_userBox, 1, 2);
            grid.Controls.Add(MakeLabel(L.T(K.BasicPassLabel)), 0, 3);
            grid.Controls.Add(_passBox, 1, 3);
            return grid;
        }

        private Control BuildBodyPanel()
        {
            _bodyBox = MakeCodeBox("bodyBox", L.T(K.BodyTab));

            _formatButton = MakeButton(L.T(K.FormatButton));
            _formatButton.Dock = DockStyle.Right;
            _formatButton.Width = 220;

            Panel footer = new Panel();
            footer.Dock = DockStyle.Bottom;
            footer.Height = 40;
            footer.Padding = new Padding(0, 6, 0, 0);
            footer.BackColor = Surface;
            footer.TabIndex = 1;
            footer.Controls.Add(_formatButton);

            Panel host = new Panel();
            host.Dock = DockStyle.Fill;
            host.BackColor = Surface;
            host.Controls.Add(_bodyBox);
            host.Controls.Add(footer);
            return host;
        }

        private Control BuildPreview()
        {
            Panel host = new Panel();
            host.Dock = DockStyle.Fill;
            host.Padding = new Padding(10, 4, 10, 6);
            host.BackColor = Black;

            Panel header = new Panel();
            header.Dock = DockStyle.Top;
            header.Height = 28;
            header.BackColor = Black;
            header.TabIndex = 0;

            Label title = MakeLabel(L.T(K.PreviewTitle));
            title.Dock = DockStyle.Left;
            title.Width = 220;
            title.Font = new Font("Segoe UI", 10f, FontStyle.Bold, GraphicsUnit.Point);

            _copyButton = MakeButton(L.T(K.CopyButton));
            _copyButton.Dock = DockStyle.Right;
            _copyButton.Width = 140;
            _copyButton.Height = 26;


            header.Controls.Add(_copyButton);
            header.Controls.Add(title);

            _previewBox = new RichTextBox();
            _previewBox.Dock = DockStyle.Fill;
            _previewBox.ReadOnly = true;
            _previewBox.BorderStyle = BorderStyle.None;
            _previewBox.BackColor = Black;
            _previewBox.ForeColor = TextMain;
            _previewBox.Font = new Font("Consolas", 10.5f, FontStyle.Regular, GraphicsUnit.Point);
            _previewBox.WordWrap = true;
            _previewBox.ScrollBars = RichTextBoxScrollBars.Vertical;
            _previewBox.AccessibleName = L.T(K.PreviewTitle);

            host.Controls.Add(_previewBox);
            host.Controls.Add(header);
            return host;
        }

        private Control BuildResponseArea()
        {
            Panel header = new Panel();
            header.Dock = DockStyle.Top;
            header.Height = 34;
            header.Padding = new Padding(10, 0, 10, 0);
            header.BackColor = Black;
            header.TabIndex = 0;

            _statusLabel = MakeLabel(L.T(K.StatusReady));
            _statusLabel.Dock = DockStyle.Fill;
            _statusLabel.Font = new Font("Segoe UI", 10f, FontStyle.Bold, GraphicsUnit.Point);


            _modeBox = new ComboBox();
            _modeBox.DropDownStyle = ComboBoxStyle.DropDownList;
            _modeBox.Dock = DockStyle.Right;
            _modeBox.Width = 160;
            _modeBox.Items.AddRange(new object[] { L.T(K.ModeSimple), L.T(K.ModeAdvanced) });
            _modeBox.SelectedIndex = 0;
            _modeBox.AccessibleName = L.T(K.ModeAccessible);

            header.Controls.Add(_statusLabel);
            header.Controls.Add(_modeBox);

            _responseBox = new RichTextBox();
            _responseBox.Dock = DockStyle.Fill;
            _responseBox.ReadOnly = true;
            _responseBox.BorderStyle = BorderStyle.None;
            _responseBox.BackColor = Surface;
            _responseBox.ForeColor = TextMain;
            _responseBox.Font = new Font("Consolas", 10f, FontStyle.Regular, GraphicsUnit.Point);
            _responseBox.WordWrap = false;
            _responseBox.ScrollBars = RichTextBoxScrollBars.Both;
            _responseBox.AccessibleName = L.T(K.ResponseAccessible);

            Panel body = new Panel();
            body.Dock = DockStyle.Fill;
            body.Padding = new Padding(10, 0, 10, 6);
            body.BackColor = Black;
            body.TabIndex = 1;
            body.Controls.Add(_responseBox);

            Panel area = new Panel();
            area.Dock = DockStyle.Fill;
            area.BackColor = Black;
            area.Controls.Add(body);
            area.Controls.Add(header);
            return area;
        }

        private Control BuildBottomBar()
        {
            Panel bar = new Panel();
            bar.Dock = DockStyle.Fill;
            bar.Padding = new Padding(10, 6, 10, 8);
            bar.BackColor = Black;

            _clearLogButton = MakeLogButton(L.T(K.ClearLogButton), 120);
            _openFolderButton = MakeLogButton(L.T(K.LogsFolderButton), 140);
            _openLogButton = MakeLogButton(L.T(K.OpenLogButton), 120);
            _newSessionButton = MakeLogButton(L.T(K.NewSessionButton), 130);

            _logLabel = MakeLabel("");
            _logLabel.Dock = DockStyle.Fill;
            _logLabel.TextAlign = ContentAlignment.MiddleLeft;
            _logLabel.ForeColor = TextMuted;


            bar.Controls.Add(_logLabel);
            bar.Controls.Add(_clearLogButton);
            bar.Controls.Add(_openFolderButton);
            bar.Controls.Add(_openLogButton);
            bar.Controls.Add(_newSessionButton);
            return bar;
        }

        private Button MakeLogButton(string text, int width)
        {
            Button b = MakeButton(text);
            b.Dock = DockStyle.Left;
            b.Width = width;
            return b;
        }

        /// <summary>
        /// TabIndex inside each container, in the order a person reads the screen:
        /// method, URL, send, then the tabs, then the preview, the response, and the log buttons.
        /// </summary>
        private void ApplyTabOrder()
        {
            _methodBox.TabIndex = 0;
            _urlBox.TabIndex = 1;
            _sendButton.TabIndex = 2;

            _copyButton.TabIndex = 0;
            _previewBox.TabIndex = 1;

            _modeBox.TabIndex = 0;
            _responseBox.TabIndex = 0;

            _authTypeBox.TabIndex = 0;
            _tokenBox.TabIndex = 1;
            _userBox.TabIndex = 2;
            _passBox.TabIndex = 3;

            _bodyBox.TabIndex = 0;
            _formatButton.TabIndex = 0;
            _paramsBox.TabIndex = 0;
            _headersBox.TabIndex = 0;

            _newSessionButton.TabIndex = 0;
            _openLogButton.TabIndex = 1;
            _openFolderButton.TabIndex = 2;
            _clearLogButton.TabIndex = 3;
        }

        private void ApplyTheme()
        {
            foreach (Control c in AllControls(this))
            {
                if (c is Label)
                {
                    c.BackColor = Color.Transparent;
                    c.ForeColor = TextMain;
                }
                else if (c is TextBox)
                {
                    c.BackColor = Surface;
                    c.ForeColor = TextMain;
                }
                else if (c is ComboBox)
                {
                    c.BackColor = Surface;
                    c.ForeColor = TextMain;
                    ((ComboBox)c).FlatStyle = FlatStyle.Flat;
                }
                else if (c is Button)
                {
                    StyleButton((Button)c);
                }
            }

            _tabs.BackColor = Black;
            foreach (TabPage page in _tabs.TabPages)
            {
                page.BackColor = Surface;
                page.ForeColor = TextMain;
            }

            EnableDarkTitleBar();
        }

        private static void StyleButton(Button b)
        {
            b.FlatStyle = FlatStyle.Flat;
            b.BackColor = Color.FromArgb(22, 27, 34);
            b.ForeColor = TextMain;
            b.FlatAppearance.BorderColor = Border;
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(33, 38, 45);
            b.FlatAppearance.MouseDownBackColor = Color.FromArgb(48, 54, 61);
            b.UseVisualStyleBackColor = false;
            b.Cursor = Cursors.Hand;
        }

        private void DrawTab(object sender, DrawItemEventArgs e)
        {
            TabPage page = _tabs.TabPages[e.Index];
            bool selected = (e.State & DrawItemState.Selected) == DrawItemState.Selected;
            using (SolidBrush back = new SolidBrush(selected ? Surface : Black))
            {
                e.Graphics.FillRectangle(back, e.Bounds);
            }
            using (SolidBrush text = new SolidBrush(selected ? TextMain : TextMuted))
            {
                StringFormat format = new StringFormat();
                format.Alignment = StringAlignment.Center;
                format.LineAlignment = StringAlignment.Center;
                e.Graphics.DrawString(page.Text, e.Font, text, e.Bounds, format);
                format.Dispose();
            }
            using (Pen pen = new Pen(selected ? Accent : Border))
            {
                e.Graphics.DrawRectangle(pen, e.Bounds.X, e.Bounds.Y, e.Bounds.Width - 1, e.Bounds.Height - 1);
            }
        }

        private static Label MakeLabel(string text)
        {
            Label l = new Label();
            l.Text = text;
            l.AutoSize = false;
            l.Height = 22;
            l.ForeColor = TextMain;
            l.BackColor = Color.Transparent;
            l.TextAlign = ContentAlignment.MiddleLeft;
            return l;
        }

        private static Button MakeButton(string text)
        {
            Button b = new Button();
            b.Text = text;
            b.Height = 28;
            b.FlatStyle = FlatStyle.Flat;
            return b;
        }

        private TextBox MakeField(string accessibleName, bool secret)
        {
            TextBox box = new TextBox();
            box.Dock = DockStyle.Fill;
            box.Margin = new Padding(0, 0, 0, 6);
            box.BorderStyle = BorderStyle.FixedSingle;
            box.BackColor = Surface;
            box.ForeColor = TextMain;
            box.Font = new Font("Consolas", 10f, FontStyle.Regular, GraphicsUnit.Point);
            box.UseSystemPasswordChar = secret;
            box.AccessibleName = accessibleName;
            return box;
        }

        private static TabPage MakePage(string text)
        {
            TabPage page = new TabPage(text);
            page.BackColor = Surface;
            page.ForeColor = TextMain;
            page.Padding = new Padding(6);
            return page;
        }

        private static TextBox MakeCodeBox(string name, string accessibleName)
        {
            TextBox box = new TextBox();
            box.Dock = DockStyle.Fill;
            box.Multiline = true;
            box.AcceptsReturn = true;
            box.AcceptsTab = true;
            box.ScrollBars = ScrollBars.None;
            box.WordWrap = false;
            box.BorderStyle = BorderStyle.None;
            box.BackColor = Surface;
            box.ForeColor = TextMain;
            box.Font = new Font("Consolas", 10.5f, FontStyle.Regular, GraphicsUnit.Point);
            box.Name = name;
            box.AccessibleName = accessibleName;
            return box;
        }

        private static List<Control> AllControls(Control root)
        {
            List<Control> list = new List<Control>();
            foreach (Control c in root.Controls)
            {
                list.Add(c);
                list.AddRange(AllControls(c));
            }
            return list;
        }

        private void EnableDarkTitleBar()
        {
            try
            {
                int on = 1;
                int size = Marshal.SizeOf(typeof(int));
                int first = DwmSetWindowAttribute(Handle, 20, ref on, size);
                if (first != 0)
                {
                    DwmSetWindowAttribute(Handle, 19, ref on, size);
                }
            }
            catch (DllNotFoundException)
            {
                // No dwmapi on very old Windows; the title bar simply stays light.
            }
            catch (EntryPointNotFoundException)
            {
                // Same: cosmetic only.
            }
        }

        [DllImport("dwmapi.dll", SetLastError = true)]
        private static extern int DwmSetWindowAttribute(IntPtr hwnd, int attribute, ref int value, int size);

        [DllImport("user32.dll", CharSet = CharSet.Auto)]
        private static extern IntPtr SendMessage(IntPtr hWnd, int msg, IntPtr wParam, IntPtr lParam);

        private const int WM_SETREDRAW = 11;
        private const int EM_GETFIRSTVISIBLELINE = 0xCE;
        private const int EM_LINESCROLL = 0xB6;
    }
}
