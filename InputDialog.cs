using System;
using System.Drawing;
using System.Windows.Forms;

namespace Zajel
{
    /// <summary>
    /// Small dark dialog with one text box. Used for pasting a curl command
    /// (multiline) and for typing the request timeout (single line).
    /// </summary>
    public class InputDialog : Form
    {
        private static readonly Color Black = Color.FromArgb(0, 0, 0);
        private static readonly Color Surface = Color.FromArgb(13, 17, 23);
        private static readonly Color Border = Color.FromArgb(48, 54, 61);
        private static readonly Color TextMain = Color.FromArgb(255, 255, 255);
        private static readonly Color TextMuted = Color.FromArgb(139, 148, 158);

        private readonly TextBox _input;

        public string Value
        {
            get { return _input.Text; }
        }

        public InputDialog(string title, string labelText, string initialValue, bool multiline)
        {
            Text = title;
            BackColor = Black;
            ForeColor = TextMain;
            Font = new Font("Segoe UI", 9.75f, FontStyle.Regular, GraphicsUnit.Point);
            FormBorderStyle = FormBorderStyle.FixedDialog;
            StartPosition = FormStartPosition.CenterParent;
            ShowInTaskbar = false;
            MinimizeBox = false;
            MaximizeBox = false;
            KeyPreview = true;
            ClientSize = new Size(760, multiline ? 380 : 170);

            TableLayoutPanel root = new TableLayoutPanel();
            root.Dock = DockStyle.Fill;
            root.ColumnCount = 1;
            root.RowCount = 3;
            root.Padding = new Padding(12);
            root.BackColor = Black;
            root.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, multiline ? 48f : 30f));
            root.RowStyles.Add(new RowStyle(SizeType.Percent, 100f));
            root.RowStyles.Add(new RowStyle(SizeType.Absolute, 46f));

            Label label = new Label();
            label.Text = labelText;
            label.Dock = DockStyle.Fill;
            label.ForeColor = TextMain;
            label.BackColor = Color.Transparent;
            label.TextAlign = ContentAlignment.TopLeft;

            _input = new TextBox();
            _input.Dock = DockStyle.Fill;
            _input.Multiline = multiline;
            _input.AcceptsReturn = multiline;
            _input.WordWrap = multiline;
            _input.ScrollBars = multiline ? ScrollBars.Both : ScrollBars.None;
            _input.BorderStyle = BorderStyle.FixedSingle;
            _input.BackColor = Surface;
            _input.ForeColor = TextMain;
            _input.Font = new Font("Consolas", 10f, FontStyle.Regular, GraphicsUnit.Point);
            _input.Text = initialValue == null ? "" : initialValue;
            _input.AccessibleName = labelText;
            _input.TabIndex = 0;

            Button ok = MakeButton(L.T(K.ButtonOk));
            ok.DialogResult = DialogResult.OK;
            ok.TabIndex = 1;


            Button cancel = MakeButton(L.T(K.ButtonCancel));
            cancel.DialogResult = DialogResult.Cancel;
            cancel.TabIndex = 2;


            FlowLayoutPanel buttons = new FlowLayoutPanel();
            buttons.Dock = DockStyle.Fill;
            buttons.FlowDirection = FlowDirection.RightToLeft;
            buttons.BackColor = Black;
            buttons.Padding = new Padding(0, 8, 0, 0);
            buttons.Controls.Add(ok);
            buttons.Controls.Add(cancel);

            root.Controls.Add(label, 0, 0);
            root.Controls.Add(_input, 0, 1);
            root.Controls.Add(buttons, 0, 2);
            Controls.Add(root);

            AcceptButton = ok;
            CancelButton = cancel;
        }

        private static Button MakeButton(string text)
        {
            Button b = new Button();
            b.Text = text;
            b.Width = 120;
            b.Height = 30;
            b.FlatStyle = FlatStyle.Flat;
            b.BackColor = Color.FromArgb(22, 27, 34);
            b.ForeColor = TextMain;
            b.FlatAppearance.BorderColor = Border;
            b.FlatAppearance.BorderSize = 1;
            b.FlatAppearance.MouseOverBackColor = Color.FromArgb(33, 38, 45);
            b.UseVisualStyleBackColor = false;
            b.Cursor = Cursors.Hand;
            return b;
        }
    }
}
