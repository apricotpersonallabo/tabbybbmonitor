namespace BatteryTray;

internal sealed partial class SettingsForm
{
    private readonly ComboBox _displayMode = new() { Name = "DisplayMode", DropDownStyle = ComboBoxStyle.DropDownList };
    private readonly Button _back = new() { Name = "Back", AutoSize = true, Visible = false };
    private TableLayoutPanel _root = null!;
    private TableLayoutPanel _deviceLayout = null!;
    private SplitContainer _split = null!;
    private bool _detailsOpen;
    private bool _layingOut;
    private bool Touch => DisplayLayout.UseTouch((DisplayMode)_displayMode.SelectedIndex);
    private int Px(int value) => DisplayLayout.Pixels(value, DeviceDpi);

    private void ConfigureDisplay(DisplayMode mode)
    {
        var text = I18n.DisplayText;
        _displayMode.Items.AddRange([text.Auto, text.Compact, text.Touch]);
        _displayMode.SelectedIndex = Enum.IsDefined(mode) ? (int)mode : 0;
        _back.Text = text.Back;
        _back.Click += (_, _) =>
        {
            _detailsOpen = false;
            ArrangeDevices();
            _grid.Focus();
        };
        void OpenDetails()
        {
            if (SelectedDevice is null) return;
            _detailsOpen = true;
            ArrangeDevices();
            _monitorDevice.Focus();
        }
        _grid.CellClick += (_, e) =>
        {
            if (e.RowIndex >= 0 && e.ColumnIndex > 0 && _split.Panel2Collapsed)
                OpenDetails();
        };
        _grid.KeyDown += (_, e) =>
        {
            if (e.KeyCode != Keys.Enter || !_split.Panel2Collapsed) return;
            e.SuppressKeyPress = true;
            OpenDetails();
        };
        _split.Panel2.Enter += (_, _) => _detailsOpen = true;
        _grid.Enter += (_, _) => { if (!_layingOut) _detailsOpen = false; };
        _displayMode.SelectedIndexChanged += (_, _) => ApplyDensity();
        _split.SizeChanged += (_, _) => ArrangeDevices();
        _split.Panel1.SizeChanged += (_, _) => FitColumns();
        ClientSizeChanged += (_, _) => ArrangeWindow();
        var initialDpi = DeviceDpi;
        ApplyDensity();
        Load += (_, _) =>
        {
            FitScreen();
            if (DeviceDpi != initialDpi) ApplyDensity();
            else ArrangeWindow();
        };
        DpiChanged += (_, _) => BeginInvoke(() => { FitScreen(); ApplyDensity(); });
    }

    private void FitScreen()
    {
        var area = Screen.FromControl(this).WorkingArea;
        if (WindowState != FormWindowState.Normal) return;
        Size = new Size(Math.Min(Width, area.Width), Math.Min(Height, area.Height));
        if (Visible && !area.Contains(Bounds))
            Location = new Point(Math.Clamp(Left, area.Left, Math.Max(area.Left, area.Right - Width)),
                Math.Clamp(Top, area.Top, Math.Max(area.Top, area.Bottom - Height)));
    }

    protected override void WndProc(ref Message m)
    {
        base.WndProc(ref m);
        if (m.Msg == 0x007E && IsHandleCreated) // WM_DISPLAYCHANGE, including rotation without a DPI change
            BeginInvoke(() => { FitScreen(); ArrangeWindow(); });
    }

    private void ApplyDensity()
    {
        var touch = Touch;
        var target = touch ? Px(44) : 0;
        void ResizeTargets(Control parent)
        {
            parent.SuspendLayout();
            try
            {
                ResizeChildren(parent);
            }
            finally
            {
                parent.ResumeLayout();
            }
        }
        void ResizeChildren(Control parent)
        {
            foreach (Control child in parent.Controls)
            {
                if (child is Button or CheckBox or LinkLabel or ComboBox or NumericUpDown or TextBox)
                {
                    child.MinimumSize = new Size(0, target);
                    if (child is ComboBox combo)
                    {
                        combo.DrawMode = touch ? DrawMode.OwnerDrawFixed : DrawMode.Normal;
                        combo.DrawItem -= DrawChoice;
                        if (touch)
                        {
                            combo.ItemHeight = Math.Max(Font.Height, target - Px(6));
                            combo.DrawItem += DrawChoice;
                        }
                    }
                }
                else if (child is not DataGridView && child.HasChildren) ResizeTargets(child);
            }
        }
        ResizeTargets(this);
        _tabs!.Padding = new Point(Px(7), Px(touch ? 12 : 5));
        _searchBox.Margin = new Padding(0, Px(3), Px(8), 0);
        _showUnavailable.Margin = new Padding(0, Px(3), Px(8), 0);
        _grid.RowTemplate.MinimumHeight = Px(touch ? 52 : 32);
        foreach (DataGridViewRow row in _grid.Rows)
            row.MinimumHeight = _grid.RowTemplate.MinimumHeight;
        _grid.ColumnHeadersHeight = Px(touch ? 44 : 36);
        ArrangeWindow();
    }

    private static void DrawChoice(object? sender, DrawItemEventArgs e)
    {
        if (sender is not ComboBox combo || e.Index < 0) return;
        e.DrawBackground();
        TextRenderer.DrawText(e.Graphics, combo.GetItemText(combo.Items[e.Index]), combo.Font,
            e.Bounds, e.ForeColor, TextFormatFlags.VerticalCenter | TextFormatFlags.SingleLine |
            TextFormatFlags.EndEllipsis | TextFormatFlags.NoPrefix |
            (I18n.IsRightToLeft ? TextFormatFlags.RightToLeft | TextFormatFlags.Right : 0));
        e.DrawFocusRectangle();
    }

    private void ArrangeWindow()
    {
        var small = ClientSize.Height < Px(580) || ClientSize.Width < Px(780);
        _root.RowStyles[0].Height = small ? 0 : Px(76);
        _tabs!.TabPages[0].Padding = new Padding(Px(small ? 2 : 12));
        ArrangeDevices();
    }

    private DialogResult ShowMessage(string message, string title, MessageBoxButtons buttons, MessageBoxIcon icon)
    {
        if (!Touch) return MessageBox.Show(this, message, title, buttons, icon);
        var area = Screen.FromControl(this).WorkingArea;
        using var dialog = new Form
        {
            Text = title, StartPosition = FormStartPosition.CenterParent, ShowInTaskbar = false,
            RightToLeft = RightToLeft, RightToLeftLayout = RightToLeftLayout,
            MinimizeBox = false, MaximizeBox = false, Font = Font,
            Size = new Size(Math.Min(Px(460), area.Width), Math.Min(Px(260), area.Height))
        };
        var body = new Panel { Dock = DockStyle.Fill, AutoScroll = true };
        var label = new Label { Text = message, UseMnemonic = false, AutoSize = true, Padding = new Padding(Px(12)) };
        body.Controls.Add(label);
        body.Resize += (_, _) => label.MaximumSize = new Size(Math.Max(1, body.ClientSize.Width - SystemInformation.VerticalScrollBarWidth), 0);
        var actions = new TableLayoutPanel { Dock = DockStyle.Bottom, Height = Px(56), ColumnCount = 2 };
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        actions.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 50));
        var ok = new Button { Text = "OK", DialogResult = DialogResult.OK, Dock = DockStyle.Fill };
        actions.Controls.Add(ok, 1, 0);
        dialog.AcceptButton = ok;
        if (buttons == MessageBoxButtons.OKCancel)
        {
            var cancel = new Button { Text = I18n.Get(TextId.Cancel), DialogResult = DialogResult.Cancel, Dock = DockStyle.Fill };
            actions.Controls.Add(cancel, 0, 0);
            dialog.CancelButton = cancel;
        }
        dialog.Controls.Add(body);
        dialog.Controls.Add(actions);
        return dialog.ShowDialog(this);
    }

    private void ArrangeDevices()
    {
        if (_layingOut || _split.Width <= 0) return;
        _layingOut = true;
        try
        {
            var narrow = DisplayLayout.SinglePane(_split.ClientSize.Width, DeviceDpi);
            var detail = narrow && _detailsOpen;
            _split.Panel1Collapsed = detail;
            _split.Panel2Collapsed = narrow && !detail;
            if (!narrow)
                _split.SplitterDistance = _split.Width - Px(320) - _split.SplitterWidth;
            _back.Visible = detail;
            foreach (Control item in new Control[] { _searchBox, _showUnavailable, _rediscoverButton, _deviceCountLabel })
                item.Visible = !detail;
            var width = Math.Max(1, _split.Width - Px(36));
            _searchBox.Width = Math.Min(width, Px(210));
            _showUnavailable.MaximumSize = _rediscoverButton.MaximumSize = new Size(width, 0);
            var line = Px(Touch ? 56 : 42);
            var rows = narrow && !detail && ClientSize.Height >= Px(460) ? 2 : 1;
            if (!detail && width < Px(360)) rows = 3;
            var bannerHeight = _isOnboarding ? _root.GetRowHeights()[1] : 0;
            _root.Height = Math.Max(ClientSize.Height, bannerHeight + Px(330) + rows * line);
            _deviceLayout.RowStyles[0].Height = line * rows;
            FitColumns();
        }
        finally { _layingOut = false; }
    }

    private void FitColumns()
    {
        if (_split.Panel1Collapsed) return;
        var width = _grid.ClientSize.Width;
        _grid.Columns["BluetoothAddress"]!.Visible = width >= Px(490);
        _grid.Columns["State"]!.Visible = width >= Px(380);
        _grid.Columns["Enabled"]!.Visible = width >= Px(310);
        _grid.Columns["Name"]!.MinimumWidth = Px(50);
        _grid.Columns["Name"]!.DefaultCellStyle.WrapMode = DataGridViewTriState.True;
    }

    private void ConfigureColumns(TabPage page, TableLayoutPanel table)
    {
        var cells = table.Controls.Cast<Control>().Select(c =>
            (Control: c, Row: table.GetRow(c), Column: table.GetColumn(c), Span: table.GetColumnSpan(c))).ToArray();
        var rows = table.RowCount;
        bool? stacked = null;
        void Reflow()
        {
            var narrow = page.ClientSize.Width < Px(660);
            page.Padding = new Padding(Px(narrow ? 6 : 24));
            var width = Math.Max(Px(90), page.ClientSize.Width - page.Padding.Horizontal -
                SystemInformation.VerticalScrollBarWidth - Px(narrow ? 12 : 242));
            table.SuspendLayout();
            if (stacked != narrow)
            {
                stacked = narrow;
                table.RowCount = rows * 2;
                foreach (var cell in cells)
                {
                    table.SetColumnSpan(cell.Control, narrow ? 2 : cell.Span);
                    table.SetCellPosition(cell.Control, narrow
                        ? new TableLayoutPanelCellPosition(0, cell.Row * 2 + cell.Column)
                        : new TableLayoutPanelCellPosition(cell.Column, cell.Row));
                }
                if (!narrow) table.RowCount = rows;
            }
            table.ColumnStyles[0].Width = narrow ? 0 : Px(230);
            foreach (var cell in cells)
            {
                if (!narrow && cell.Column == 0) continue;
                cell.Control.MaximumSize = new Size(width, 0);
                if (cell.Control is ComboBox) cell.Control.Width = Math.Min(width, Px(260));
                if (cell.Control is FlowLayoutPanel flow)
                {
                    if (flow.FlowDirection == FlowDirection.LeftToRight) flow.WrapContents = true;
                    foreach (Control child in flow.Controls)
                        child.MaximumSize = new Size(Math.Max(1, width - child.Margin.Horizontal), 0);
                }
            }
            table.ResumeLayout();
        }
        page.SizeChanged += (_, _) => Reflow();
        page.DpiChangedAfterParent += (_, _) => Reflow();
        Reflow();
    }
}
