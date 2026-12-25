// Copyright (c) 2019-2026 Chris Pulman and contributors. All rights reserved.
// Chris Pulman and contributors licenses this file to you under the MIT license.
// See the LICENSE file in the project root for full license information.
using System;
using System.Drawing;
using System.Linq;
using System.Reactive.Disposables;
using System.Reactive.Linq;
using System.Threading;
using System.Windows.Forms;
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Appearance;
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Composition;
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Shell.Taskbar;
using CP.ReactiveUI.Primitives.Windows.Reactive.Desktop.Windows;
using ReactiveUI;
using ReactiveUI.Binding.Reactive;
using ReactiveUI.Reactive;

namespace CP.ReactiveUI.Primitives.Windows.Reactive.Example.FormsExample;

internal sealed class OperationsCenterForm : Form, IViewFor<OperationsCenterViewModel>
{
    private static readonly Color Canvas = Color.FromArgb(10, 17, 30);
    private static readonly Color Surface = Color.FromArgb(18, 29, 49);
    private static readonly Color SurfaceRaised = Color.FromArgb(26, 40, 65);
    private static readonly Color Accent = Color.FromArgb(44, 201, 186);
    private static readonly Color AccentBlue = Color.FromArgb(75, 139, 245);
    private static readonly Color PrimaryText = Color.FromArgb(235, 241, 250);
    private static readonly Color SecondaryText = Color.FromArgb(151, 166, 188);
    private static readonly Color Border = Color.FromArgb(44, 59, 82);

    internal Label StatusLabel { get; } = CreateLabel("Ready", 10F, FontStyle.Bold, Accent);
    internal Label LastRefreshLabel { get; } = CreateLabel("Not refreshed", 9F, FontStyle.Regular, SecondaryText);
    internal Label WindowCountLabel { get; } = CreateMetricValue();
    internal Label ProcessCountLabel { get; } = CreateMetricValue();
    internal Label DisplayCountLabel { get; } = CreateMetricValue();
    internal Label EventCountLabel { get; } = CreateMetricValue();
    internal Label InputIdleLabel { get; } = CreateLabel("Unknown", 22F, FontStyle.Bold, AccentBlue);
    internal Label ClipboardSummaryLabel { get; } = CreateLabel(string.Empty, 10F, FontStyle.Regular, PrimaryText);
    internal Label WindowDetailsLabel { get; } = CreateLabel("Select a window to inspect its native state.", 10F, FontStyle.Regular, SecondaryText);
    internal Button RefreshAllButton { get; } = CreateButton("REFRESH ALL", AccentBlue);
    internal Button RefreshWindowsButton { get; } = CreateButton("Refresh windows", AccentBlue);
    internal Button RefreshProcessesButton { get; } = CreateButton("Refresh processes", AccentBlue);
    internal Button RefreshDisplaysButton { get; } = CreateButton("Refresh displays", AccentBlue);
    internal Button RefreshClipboardButton { get; } = CreateButton("Sample clipboard", AccentBlue);
    internal Button BringToFrontButton { get; } = CreateButton("Bring to front", Accent);
    internal Button RestoreWindowButton { get; } = CreateButton("Restore", SurfaceRaised);
    internal Button WriteClipboardButton { get; } = CreateButton("Write text to clipboard", Accent);
    internal Button CopyReportButton { get; } = CreateButton("Copy diagnostic report", AccentBlue);
    internal Button ClearEventsButton { get; } = CreateButton("Clear stream", SurfaceRaised);
    internal Button PlaySoundButton { get; } = CreateButton("Play safe notification", SurfaceRaised);
    internal CheckBox InputCaptureCheckBox { get; } = CreateCheckBox("Enable global keyboard/mouse diagnostics (opt-in)");
    internal CheckBox PauseEventsCheckBox { get; } = CreateCheckBox("Pause event capture");
    internal CheckBox KeepAwakeCheckBox { get; } = CreateCheckBox("Temporarily prevent system sleep while this view is active");
    internal TextBox ClipboardDraftTextBox { get; } = CreateTextBox(multiline: true);
    internal TextBox EventSearchTextBox { get; } = CreateTextBox(multiline: false);
    internal ComboBox EventCategoryComboBox { get; } = new ComboBox();
    internal DataGridView WindowsGrid { get; } = CreateGrid();
    internal DataGridView ProcessesGrid { get; } = CreateGrid();
    internal DataGridView DisplaysGrid { get; } = CreateGrid();
    internal DataGridView CapabilitiesGrid { get; } = CreateGrid();
    internal DataGridView EventsGrid { get; } = CreateGrid();

    private readonly TaskbarButton _taskbarButton;
    private IDisposable _activation;

    public OperationsCenterForm(OperationsCenterViewModel viewModel)
    {
        ViewModel = viewModel ?? throw new ArgumentNullException(nameof(viewModel));
        Text = "ReactiveUI Windows Operations Center (System.Reactive)";
        BackColor = Canvas;
        ForeColor = PrimaryText;
        Font = new Font("Segoe UI", 9F, FontStyle.Regular, GraphicsUnit.Point);
        MinimumSize = new Size(1_080, 720);
        Size = new Size(1_420, 900);
        StartPosition = FormStartPosition.CenterScreen;
        AutoScaleMode = AutoScaleMode.Dpi;
        _taskbarButton = this.CreateTaskbarButton();

        ConfigureGrids();
        Controls.Add(CreateShell());
        ConfigureBindings();
    }

    public OperationsCenterViewModel ViewModel { get; set; }

    object IViewFor.ViewModel
    {
        get => ViewModel;
        set => ViewModel = value as OperationsCenterViewModel;
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            _activation?.Dispose();
            _taskbarButton?.Dispose();
        }

        base.Dispose(disposing);
    }

    // The bindings and the view model are active while the window exists. WhenActivated also ends them while the form is hidden, but this form never hides.
    // It is not used here, because in ReactiveUI.WinForms 28.1.0 it needs a type of ReactiveUI.Primitives 10 that version 11 does not have.
    protected override void OnHandleCreated(EventArgs e)
    {
        base.OnHandleCreated(e);
        _activation = ConnectViewModel();
    }

    protected override void OnHandleDestroyed(EventArgs e)
    {
        _activation?.Dispose();
        base.OnHandleDestroyed(e);
    }

    private static Button CreateButton(string text, Color backColor)
    {
        return new Button
        {
            AutoSize = true,
            BackColor = backColor,
            FlatStyle = FlatStyle.Flat,
            ForeColor = PrimaryText,
            Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold, GraphicsUnit.Point),
            Margin = new Padding(6),
            Padding = new Padding(12, 6, 12, 6),
            Text = text,
            UseVisualStyleBackColor = false,
        };
    }

    private static CheckBox CreateCheckBox(string text)
    {
        return new CheckBox
        {
            AutoSize = true,
            ForeColor = PrimaryText,
            Text = text,
            Margin = new Padding(8),
        };
    }

    private static DataGridView CreateGrid()
    {
        var grid = new DataGridView
        {
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AllowUserToResizeRows = false,
            AutoGenerateColumns = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Surface,
            BorderStyle = BorderStyle.None,
            CellBorderStyle = DataGridViewCellBorderStyle.SingleHorizontal,
            ColumnHeadersBorderStyle = DataGridViewHeaderBorderStyle.None,
            ColumnHeadersHeight = 38,
            Dock = DockStyle.Fill,
            EnableHeadersVisualStyles = false,
            GridColor = Border,
            MultiSelect = false,
            ReadOnly = true,
            RowHeadersVisible = false,
            RowTemplate = { Height = 34 },
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
        };
        grid.ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = SurfaceRaised,
            ForeColor = SecondaryText,
            Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold, GraphicsUnit.Point),
            SelectionBackColor = SurfaceRaised,
            SelectionForeColor = PrimaryText,
        };
        grid.DefaultCellStyle = new DataGridViewCellStyle
        {
            BackColor = Surface,
            ForeColor = PrimaryText,
            SelectionBackColor = Color.FromArgb(34, 74, 105),
            SelectionForeColor = Color.White,
            Padding = new Padding(4),
        };
        grid.AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle { BackColor = Color.FromArgb(21, 34, 56), ForeColor = PrimaryText };
        return grid;
    }

    private static Label CreateLabel(string text, float size, FontStyle style, Color color)
    {
        return new Label
        {
            AutoSize = true,
            ForeColor = color,
            Font = new Font("Segoe UI", size, style, GraphicsUnit.Point),
            Text = text,
        };
    }

    private static Label CreateMetricValue() => CreateLabel("0", 25F, FontStyle.Bold, PrimaryText);

    private static TextBox CreateTextBox(bool multiline)
    {
        return new TextBox
        {
            AcceptsReturn = multiline,
            BackColor = Color.FromArgb(12, 22, 38),
            BorderStyle = BorderStyle.FixedSingle,
            ForeColor = PrimaryText,
            Multiline = multiline,
            ScrollBars = multiline ? ScrollBars.Vertical : ScrollBars.None,
        };
    }

    private static Panel CreateMetricCard(string title, Label value, string caption, Color indicator)
    {
        var card = new Panel
        {
            BackColor = Surface,
            Margin = new Padding(8),
            Padding = new Padding(18, 15, 18, 15),
            Size = new Size(245, 128),
        };
        var bar = new Panel { BackColor = indicator, Dock = DockStyle.Left, Width = 4 };
        var titleLabel = CreateLabel(title.ToUpperInvariant(), 8F, FontStyle.Bold, SecondaryText);
        titleLabel.Location = new Point(21, 15);
        value.Location = new Point(18, 40);
        var captionLabel = CreateLabel(caption, 8.5F, FontStyle.Regular, SecondaryText);
        captionLabel.Location = new Point(21, 94);
        card.Controls.Add(captionLabel);
        card.Controls.Add(value);
        card.Controls.Add(titleLabel);
        card.Controls.Add(bar);
        return card;
    }

    private static Panel CreateSection(string title, Control content)
    {
        var panel = new Panel { BackColor = Surface, Dock = DockStyle.Fill, Padding = new Padding(14) };
        var heading = CreateLabel(title, 11F, FontStyle.Bold, PrimaryText);
        heading.Dock = DockStyle.Top;
        heading.Height = 31;
        content.Dock = DockStyle.Fill;
        panel.Controls.Add(content);
        panel.Controls.Add(heading);
        return panel;
    }

    private static TabPage CreateTab(string text)
    {
        return new TabPage
        {
            BackColor = Canvas,
            ForeColor = PrimaryText,
            Padding = new Padding(12),
            Text = text,
            UseVisualStyleBackColor = false,
        };
    }

    private static void AddColumn(DataGridView grid, string property, string header, float fillWeight, int minimumWidth = 60)
    {
        grid.Columns.Add(new DataGridViewTextBoxColumn
        {
            DataPropertyName = property,
            FillWeight = fillWeight,
            HeaderText = header,
            MinimumWidth = minimumWidth,
            Name = property,
            ReadOnly = true,
        });
    }

    private void ApplyTheme(ThemeSnapshot theme)
    {
        if (theme is null)
        {
            return;
        }

        // The colors of the client area belong to the dark design of this application. Only the title bar and the accents follow Windows.
        _ = DwmApi.SetImmersiveDarkMode(Handle, theme.AppMode == WindowsColorMode.Dark && !theme.IsHighContrast);
        StatusLabel.ForeColor = theme.IsHighContrast ? Accent : theme.Accent.Light2;
        RefreshAllButton.BackColor = theme.IsHighContrast ? AccentBlue : theme.Accent.Dark1;
    }

    private void ConfigureBindings()
    {
        WindowsGrid.DataSource = ViewModel.Windows;
        ProcessesGrid.DataSource = ViewModel.Processes;
        DisplaysGrid.DataSource = ViewModel.Displays;
        CapabilitiesGrid.DataSource = ViewModel.Capabilities;
        EventsGrid.DataSource = ViewModel.FilteredEvents;
        EventCategoryComboBox.DataSource = ViewModel.EventCategories;
    }

    private IDisposable ConnectViewModel()
    {
        var activation = new CompositeDisposable();
        activation.Add(ViewModel.Activate());

        activation.Add(this.Bind(ViewModel, viewModel => viewModel.EventSearch, view => view.EventSearchTextBox.Text));
        activation.Add(this.Bind(ViewModel, viewModel => viewModel.EventCategory, view => view.EventCategoryComboBox.Text));
        activation.Add(this.Bind(ViewModel, viewModel => viewModel.ClipboardDraft, view => view.ClipboardDraftTextBox.Text));
        activation.Add(this.Bind(ViewModel, viewModel => viewModel.InputCaptureEnabled, view => view.InputCaptureCheckBox.Checked));
        activation.Add(this.Bind(ViewModel, viewModel => viewModel.EventCapturePaused, view => view.PauseEventsCheckBox.Checked));
        activation.Add(this.Bind(ViewModel, viewModel => viewModel.KeepAwake, view => view.KeepAwakeCheckBox.Checked));

        activation.Add(this.BindCommand(ViewModel, viewModel => viewModel.RefreshAllCommand, view => view.RefreshAllButton));
        activation.Add(this.BindCommand(ViewModel, viewModel => viewModel.RefreshWindowsCommand, view => view.RefreshWindowsButton));
        activation.Add(this.BindCommand(ViewModel, viewModel => viewModel.RefreshProcessesCommand, view => view.RefreshProcessesButton));
        activation.Add(this.BindCommand(ViewModel, viewModel => viewModel.RefreshDisplaysCommand, view => view.RefreshDisplaysButton));
        activation.Add(this.BindCommand(ViewModel, viewModel => viewModel.RefreshClipboardCommand, view => view.RefreshClipboardButton));
        activation.Add(this.BindCommand(ViewModel, viewModel => viewModel.BringToFrontCommand, view => view.BringToFrontButton));
        activation.Add(this.BindCommand(ViewModel, viewModel => viewModel.RestoreWindowCommand, view => view.RestoreWindowButton));
        activation.Add(this.BindCommand(ViewModel, viewModel => viewModel.WriteClipboardCommand, view => view.WriteClipboardButton));
        activation.Add(this.BindCommand(ViewModel, viewModel => viewModel.CopyReportCommand, view => view.CopyReportButton));
        activation.Add(this.BindCommand(ViewModel, viewModel => viewModel.ClearEventsCommand, view => view.ClearEventsButton));
        activation.Add(this.BindCommand(ViewModel, viewModel => viewModel.PlayNotificationCommand, view => view.PlaySoundButton));

        activation.Add(ViewModel.WhenAnyValue(viewModel => viewModel.Status).Subscribe(value => StatusLabel.Text = value));
        activation.Add(ViewModel.WhenAnyValue(viewModel => viewModel.LastRefresh).Subscribe(value => LastRefreshLabel.Text = value));
        activation.Add(ViewModel.WhenAnyValue(viewModel => viewModel.WindowCount).Subscribe(value => WindowCountLabel.Text = value.ToString("N0")));
        activation.Add(ViewModel.WhenAnyValue(viewModel => viewModel.ProcessCount).Subscribe(value => ProcessCountLabel.Text = value.ToString("N0")));
        activation.Add(ViewModel.WhenAnyValue(viewModel => viewModel.DisplayCount).Subscribe(value => DisplayCountLabel.Text = value.ToString("N0")));
        activation.Add(ViewModel.WhenAnyValue(viewModel => viewModel.EventCount).Subscribe(value => EventCountLabel.Text = value.ToString("N0")));
        activation.Add(ViewModel.WhenAnyValue(viewModel => viewModel.InputIdle).Subscribe(value => InputIdleLabel.Text = value));
        activation.Add(ViewModel.WhenAnyValue(viewModel => viewModel.ClipboardSummary).Subscribe(value => ClipboardSummaryLabel.Text = value));
        activation.Add(ViewModel.WhenAnyValue(viewModel => viewModel.SelectedWindow).Subscribe(UpdateWindowDetails));
        activation.Add(ViewModel.WhenAnyValue(viewModel => viewModel.RefreshProgress).Subscribe(ShowRefreshProgress));
        activation.Add(ViewModel.WhenAnyValue(viewModel => viewModel.Theme).Subscribe(ApplyTheme));
        activation.Add(ViewModel.WindowRequests.ObserveOn(SynchronizationContext.Current ?? new WindowsFormsSynchronizationContext()).Subscribe(HandleWindowRequest));

        activation.Add(Observable.FromEventPattern<EventHandler, EventArgs>(
                handler => WindowsGrid.SelectionChanged += handler,
                handler => WindowsGrid.SelectionChanged -= handler)
            .Subscribe(_ => ViewModel.SelectedWindow = WindowsGrid.CurrentRow?.DataBoundItem as WindowSnapshot));
        return activation;
    }

    private void ConfigureGrids()
    {
        AddColumn(WindowsGrid, nameof(WindowSnapshot.HandleHex), "HANDLE", 22F, 100);
        AddColumn(WindowsGrid, nameof(WindowSnapshot.ProcessName), "PROCESS", 25F, 110);
        AddColumn(WindowsGrid, nameof(WindowSnapshot.Caption), "CAPTION", 70F, 180);
        AddColumn(WindowsGrid, nameof(WindowSnapshot.ClassName), "CLASS", 36F, 120);
        AddColumn(WindowsGrid, nameof(WindowSnapshot.Bounds), "BOUNDS", 32F, 140);
        AddColumn(WindowsGrid, nameof(WindowSnapshot.Visible), "VISIBLE", 16F, 70);

        AddColumn(ProcessesGrid, nameof(ProcessSnapshot.Id), "PID", 15F, 70);
        AddColumn(ProcessesGrid, nameof(ProcessSnapshot.Name), "PROCESS", 35F, 120);
        AddColumn(ProcessesGrid, nameof(ProcessSnapshot.WorkingSetText), "WORKING SET", 22F, 100);
        AddColumn(ProcessesGrid, nameof(ProcessSnapshot.ThreadCount), "THREADS", 16F, 75);
        AddColumn(ProcessesGrid, nameof(ProcessSnapshot.MainWindowTitle), "MAIN WINDOW", 65F, 180);

        AddColumn(DisplaysGrid, nameof(DisplaySnapshot.Name), "DEVICE", 30F, 130);
        AddColumn(DisplaysGrid, nameof(DisplaySnapshot.Resolution), "RESOLUTION", 24F, 110);
        AddColumn(DisplaysGrid, nameof(DisplaySnapshot.Bounds), "VIRTUAL BOUNDS", 32F, 150);
        AddColumn(DisplaysGrid, nameof(DisplaySnapshot.WorkingArea), "WORKING AREA", 32F, 150);
        AddColumn(DisplaysGrid, nameof(DisplaySnapshot.Primary), "PRIMARY", 16F, 75);

        AddColumn(CapabilitiesGrid, nameof(CapabilitySnapshot.Capability), "CAPABILITY", 28F, 160);
        AddColumn(CapabilitiesGrid, nameof(CapabilitySnapshot.State), "STATE", 18F, 95);
        AddColumn(CapabilitiesGrid, nameof(CapabilitySnapshot.Detail), "OBSERVATION", 65F, 250);

        AddColumn(EventsGrid, nameof(OperationsEvent.Time), "TIME", 17F, 100);
        AddColumn(EventsGrid, nameof(OperationsEvent.Category), "CATEGORY", 18F, 100);
        AddColumn(EventsGrid, nameof(OperationsEvent.Severity), "LEVEL", 16F, 90);
        AddColumn(EventsGrid, nameof(OperationsEvent.Message), "EVENT", 80F, 300);

        EventsGrid.CellFormatting += (_, eventArgs) =>
        {
            if (eventArgs.RowIndex < 0 || EventsGrid.Rows[eventArgs.RowIndex].DataBoundItem is not OperationsEvent item)
            {
                return;
            }

            eventArgs.CellStyle.ForeColor = item.Severity == "Unavailable" || item.Severity == "Warning"
                ? Color.FromArgb(255, 191, 105)
                : item.Severity == "Success" ? Accent : PrimaryText;
        };
    }

    private Control CreateAboutTabContent()
    {
        var content = new TableLayoutPanel
        {
            BackColor = Surface,
            ColumnCount = 2,
            Dock = DockStyle.Fill,
            Padding = new Padding(28),
            RowCount = 2,
        };
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 52F));
        content.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 48F));
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 75F));
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        var title = CreateLabel("Real Windows APIs, composed reactively", 20F, FontStyle.Bold, PrimaryText);
        var subtitle = CreateLabel("All observations stay on this machine. Unsupported capabilities report errors instead of hiding them.", 10F, FontStyle.Regular, SecondaryText);
        subtitle.MaximumSize = new Size(620, 0);
        var heading = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        heading.Controls.Add(title);
        heading.Controls.Add(subtitle);
        content.Controls.Add(heading, 0, 0);
        content.SetColumnSpan(heading, 2);

        var reactiveApis = CreateLabel(
            "REACTIVE PIPELINES" + Environment.NewLine + Environment.NewLine
            + "• DisplayTopology.ObserveChanges" + Environment.NewLine
            + "• ClipboardNative.ClipboardUpdateEvents" + Environment.NewLine
            + "• EnvironmentMonitor.EnvironmentChangeEvents" + Environment.NewLine
            + "• WinEventHook lifecycle/title streams" + Environment.NewLine
            + "• PowerBroadcastListener" + Environment.NewLine
            + "• WindowsSessionListener" + Environment.NewLine
            + "• KeyboardHook / MouseHook (explicit opt-in)" + Environment.NewLine
            + "• SharedMessageWindow handle lifecycle" + Environment.NewLine
            + "• ThemeMonitor for the title bar and the accents" + Environment.NewLine
            + "• HotKeys and NotificationIcon to open this window",
            10F,
            FontStyle.Regular,
            PrimaryText);
        reactiveApis.Dock = DockStyle.Fill;

        var nativeApis = CreateLabel(
            "SNAPSHOTS & SAFE ACTIONS" + Environment.NewLine + Environment.NewLine
            + "• InteropWindow enumeration, fill and queries" + Environment.NewLine
            + "• DisplayInfo / NativeRect core values" + Environment.NewLine
            + "• NativeInput last-input diagnostics" + Environment.NewLine
            + "• DwmApi composition and accent status" + Environment.NewLine
            + "• Clipboard access-token reads/writes" + Environment.NewLine
            + "• SystemStateApi temporary sleep policy" + Environment.NewLine
            + "• WinMm system notification" + Environment.NewLine
            + "• InternetExplorerVersion integration probe" + Environment.NewLine
            + "• TaskbarButton progress of REFRESH ALL",
            10F,
            FontStyle.Regular,
            PrimaryText);
        nativeApis.Dock = DockStyle.Fill;
        content.Controls.Add(reactiveApis, 0, 1);
        content.Controls.Add(nativeApis, 1, 1);
        return content;
    }

    private Control CreateClipboardTabContent()
    {
        var split = new SplitContainer
        {
            BackColor = Canvas,
            Dock = DockStyle.Fill,
            Orientation = Orientation.Vertical,
            SplitterDistance = 650,
            SplitterWidth = 10,
        };

        ClipboardSummaryLabel.AutoSize = false;
        ClipboardSummaryLabel.Dock = DockStyle.Fill;
        ClipboardSummaryLabel.Padding = new Padding(6);
        var left = new TableLayoutPanel { BackColor = Surface, ColumnCount = 1, Dock = DockStyle.Fill, Padding = new Padding(18), RowCount = 5 };
        left.RowStyles.Add(new RowStyle(SizeType.Absolute, 38F));
        left.RowStyles.Add(new RowStyle(SizeType.Percent, 48F));
        left.RowStyles.Add(new RowStyle(SizeType.Absolute, 34F));
        left.RowStyles.Add(new RowStyle(SizeType.Percent, 52F));
        left.RowStyles.Add(new RowStyle(SizeType.Absolute, 52F));
        left.Controls.Add(CreateLabel("Clipboard diagnostics", 14F, FontStyle.Bold, PrimaryText), 0, 0);
        left.Controls.Add(ClipboardSummaryLabel, 0, 1);
        left.Controls.Add(CreateLabel("Explicit write payload", 9F, FontStyle.Bold, SecondaryText), 0, 2);
        ClipboardDraftTextBox.Dock = DockStyle.Fill;
        left.Controls.Add(ClipboardDraftTextBox, 0, 3);
        var clipboardActions = new FlowLayoutPanel { Dock = DockStyle.Fill };
        clipboardActions.Controls.Add(RefreshClipboardButton);
        clipboardActions.Controls.Add(WriteClipboardButton);
        clipboardActions.Controls.Add(CopyReportButton);
        left.Controls.Add(clipboardActions, 0, 4);

        var right = new TableLayoutPanel { BackColor = Surface, ColumnCount = 1, Dock = DockStyle.Fill, Padding = new Padding(20), RowCount = 7 };
        right.RowStyles.Add(new RowStyle(SizeType.Absolute, 42F));
        right.RowStyles.Add(new RowStyle(SizeType.Absolute, 32F));
        right.RowStyles.Add(new RowStyle(SizeType.Absolute, 68F));
        right.RowStyles.Add(new RowStyle(SizeType.Absolute, 52F));
        right.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
        right.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
        right.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        right.Controls.Add(CreateLabel("Input & power guardrails", 14F, FontStyle.Bold, PrimaryText), 0, 0);
        right.Controls.Add(CreateLabel("Last user input idle", 9F, FontStyle.Bold, SecondaryText), 0, 1);
        right.Controls.Add(InputIdleLabel, 0, 2);
        right.Controls.Add(InputCaptureCheckBox, 0, 3);
        right.Controls.Add(KeepAwakeCheckBox, 0, 4);
        right.Controls.Add(PlaySoundButton, 0, 5);
        var privacy = CreateLabel("Input hooks are off by default, never mark events handled, and are disposed with view activation. Keep-awake is temporary and is reset on deactivation.", 9F, FontStyle.Regular, SecondaryText);
        privacy.MaximumSize = new Size(510, 0);
        right.Controls.Add(privacy, 0, 6);

        split.Panel1.Controls.Add(left);
        split.Panel2.Controls.Add(right);
        return split;
    }

    private Control CreateDisplayTabContent()
    {
        var panel = new TableLayoutPanel { BackColor = Canvas, ColumnCount = 1, Dock = DockStyle.Fill, RowCount = 2 };
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        var actions = new FlowLayoutPanel { BackColor = Surface, Dock = DockStyle.Fill, Padding = new Padding(8) };
        actions.Controls.Add(RefreshDisplaysButton);
        actions.Controls.Add(CreateLabel("Reactive WM_DISPLAYCHANGE stream + fresh User32 display snapshots", 9F, FontStyle.Regular, SecondaryText));
        panel.Controls.Add(actions, 0, 0);
        panel.Controls.Add(DisplaysGrid, 0, 1);
        return panel;
    }

    private Control CreateEventsTabContent()
    {
        var panel = new TableLayoutPanel { BackColor = Canvas, ColumnCount = 1, Dock = DockStyle.Fill, RowCount = 2 };
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 64F));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        var filters = new FlowLayoutPanel { BackColor = Surface, Dock = DockStyle.Fill, Padding = new Padding(8), WrapContents = false };
        filters.Controls.Add(CreateLabel("Category", 9F, FontStyle.Bold, SecondaryText));
        EventCategoryComboBox.BackColor = Color.FromArgb(12, 22, 38);
        EventCategoryComboBox.DropDownStyle = ComboBoxStyle.DropDownList;
        EventCategoryComboBox.ForeColor = PrimaryText;
        EventCategoryComboBox.Width = 150;
        filters.Controls.Add(EventCategoryComboBox);
        filters.Controls.Add(CreateLabel("Filter", 9F, FontStyle.Bold, SecondaryText));
        EventSearchTextBox.Width = 280;
        filters.Controls.Add(EventSearchTextBox);
        filters.Controls.Add(PauseEventsCheckBox);
        filters.Controls.Add(ClearEventsButton);
        panel.Controls.Add(filters, 0, 0);
        panel.Controls.Add(EventsGrid, 0, 1);
        return panel;
    }

    private Control CreateHeader()
    {
        var header = new TableLayoutPanel
        {
            BackColor = Surface,
            ColumnCount = 3,
            Dock = DockStyle.Top,
            Height = 82,
            Padding = new Padding(22, 12, 18, 10),
        };
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 65F));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 20F));
        header.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 15F));

        var brand = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        brand.Controls.Add(CreateLabel("WINDOWS OPERATIONS CENTER", 17F, FontStyle.Bold, PrimaryText));
        brand.Controls.Add(CreateLabel("ReactiveUI 28 .Reactive • System.Reactive interoperability • safe operator controls", 9F, FontStyle.Regular, SecondaryText));
        header.Controls.Add(brand, 0, 0);

        var state = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false };
        state.Controls.Add(StatusLabel);
        state.Controls.Add(LastRefreshLabel);
        header.Controls.Add(state, 1, 0);
        RefreshAllButton.Anchor = AnchorStyles.Right | AnchorStyles.Top;
        header.Controls.Add(RefreshAllButton, 2, 0);
        return header;
    }

    private Control CreateOverviewTabContent()
    {
        var layout = new TableLayoutPanel { BackColor = Canvas, ColumnCount = 1, Dock = DockStyle.Fill, RowCount = 3 };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 155F));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 86F));

        var metrics = new FlowLayoutPanel { BackColor = Canvas, Dock = DockStyle.Fill, Padding = new Padding(0, 4, 0, 4), WrapContents = false };
        metrics.Controls.Add(CreateMetricCard("Windows", WindowCountLabel, "InteropWindow snapshot", AccentBlue));
        metrics.Controls.Add(CreateMetricCard("Processes", ProcessCountLabel, "Local process inventory", Color.FromArgb(160, 113, 247)));
        metrics.Controls.Add(CreateMetricCard("Displays", DisplayCountLabel, "Live display topology", Accent));
        metrics.Controls.Add(CreateMetricCard("Events", EventCountLabel, "Bounded reactive stream", Color.FromArgb(245, 166, 35)));
        layout.Controls.Add(metrics, 0, 0);
        layout.Controls.Add(CreateSection("Capability matrix", CapabilitiesGrid), 0, 1);

        var safety = new Panel { BackColor = SurfaceRaised, Dock = DockStyle.Fill, Padding = new Padding(18, 13, 18, 10) };
        var safetyTitle = CreateLabel("SAFE BY DESIGN", 9F, FontStyle.Bold, Accent);
        safetyTitle.Dock = DockStyle.Top;
        var safetyText = CreateLabel("No shutdown, sleep, registry writes, process termination, input injection, or arbitrary window movement. Interactive actions are explicit and report native failures.", 9F, FontStyle.Regular, SecondaryText);
        safetyText.Dock = DockStyle.Fill;
        safety.Controls.Add(safetyText);
        safety.Controls.Add(safetyTitle);
        layout.Controls.Add(safety, 0, 2);
        return layout;
    }

    private Control CreateProcessesTabContent()
    {
        var panel = new TableLayoutPanel { BackColor = Canvas, ColumnCount = 1, Dock = DockStyle.Fill, RowCount = 2 };
        panel.RowStyles.Add(new RowStyle(SizeType.Absolute, 58F));
        panel.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));
        var actions = new FlowLayoutPanel { BackColor = Surface, Dock = DockStyle.Fill, Padding = new Padding(8) };
        actions.Controls.Add(RefreshProcessesButton);
        actions.Controls.Add(CreateLabel("Read-only working set, thread count, and main-window correlation", 9F, FontStyle.Regular, SecondaryText));
        panel.Controls.Add(actions, 0, 0);
        panel.Controls.Add(ProcessesGrid, 0, 1);
        return panel;
    }

    private Control CreateShell()
    {
        var shell = new Panel { BackColor = Canvas, Dock = DockStyle.Fill };
        var tabs = new TabControl
        {
            Appearance = TabAppearance.FlatButtons,
            Dock = DockStyle.Fill,
            Font = new Font("Segoe UI Semibold", 9F, FontStyle.Bold, GraphicsUnit.Point),
            ItemSize = new Size(145, 34),
            Padding = new Point(16, 6),
            SizeMode = TabSizeMode.Fixed,
        };

        var overview = CreateTab("OVERVIEW");
        overview.Controls.Add(CreateOverviewTabContent());
        var windows = CreateTab("WINDOWS");
        windows.Controls.Add(CreateWindowsTabContent());
        var processes = CreateTab("PROCESSES");
        processes.Controls.Add(CreateProcessesTabContent());
        var displays = CreateTab("DISPLAYS");
        displays.Controls.Add(CreateDisplayTabContent());
        var clipboard = CreateTab("CLIPBOARD / INPUT");
        clipboard.Controls.Add(CreateClipboardTabContent());
        var eventsPage = CreateTab("EVENT STREAM");
        eventsPage.Controls.Add(CreateEventsTabContent());
        var about = CreateTab("API MAP");
        about.Controls.Add(CreateAboutTabContent());
        tabs.TabPages.AddRange(new[] { overview, windows, processes, displays, clipboard, eventsPage, about });
        shell.Controls.Add(tabs);
        shell.Controls.Add(CreateHeader());
        return shell;
    }

    private Control CreateWindowsTabContent()
    {
        var layout = new TableLayoutPanel { BackColor = Canvas, ColumnCount = 1, Dock = DockStyle.Fill, RowCount = 2 };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 62F));
        layout.RowStyles.Add(new RowStyle(SizeType.Percent, 100F));

        var actions = new FlowLayoutPanel { BackColor = Surface, Dock = DockStyle.Fill, Padding = new Padding(8), WrapContents = false };
        actions.Controls.Add(RefreshWindowsButton);
        actions.Controls.Add(BringToFrontButton);
        actions.Controls.Add(RestoreWindowButton);
        actions.Controls.Add(CreateLabel("Actions operate only on the selected live HWND.", 9F, FontStyle.Regular, SecondaryText));
        layout.Controls.Add(actions, 0, 0);

        var split = new SplitContainer { BackColor = Canvas, Dock = DockStyle.Fill, SplitterDistance = 1_000, SplitterWidth = 10 };
        split.Panel1.Controls.Add(WindowsGrid);
        var details = new Panel { BackColor = Surface, Dock = DockStyle.Fill, Padding = new Padding(18) };
        var title = CreateLabel("NATIVE WINDOW", 10F, FontStyle.Bold, Accent);
        title.Dock = DockStyle.Top;
        WindowDetailsLabel.AutoSize = false;
        WindowDetailsLabel.Dock = DockStyle.Fill;
        WindowDetailsLabel.Padding = new Padding(0, 15, 0, 0);
        details.Controls.Add(WindowDetailsLabel);
        details.Controls.Add(title);
        split.Panel2.Controls.Add(details);
        layout.Controls.Add(split, 0, 1);
        return layout;
    }

    private void HandleWindowRequest(WindowRequest request)
    {
        if (request == WindowRequest.Close)
        {
            Close();
            return;
        }

        if (WindowState == FormWindowState.Minimized)
        {
            _ = this.AsInteropWindow().Restore();
        }

        Activate();
    }

    private void ShowRefreshProgress(double? progress) =>
        _ = progress.HasValue ? _taskbarButton.SetProgress(progress.Value) : _taskbarButton.ClearProgress();

    private void UpdateWindowDetails(WindowSnapshot window)
    {
        WindowDetailsLabel.Text = window == null
            ? "Select a window to inspect its native state."
            : window.HandleHex + Environment.NewLine + Environment.NewLine
              + "Process  " + window.ProcessName + " (" + window.ProcessId + ")" + Environment.NewLine
              + "Caption  " + (string.IsNullOrEmpty(window.Caption) ? "(none)" : window.Caption) + Environment.NewLine
              + "Class    " + window.ClassName + Environment.NewLine
              + "Bounds   " + window.Bounds + Environment.NewLine + Environment.NewLine
              + "Visible     " + window.Visible + Environment.NewLine
              + "Minimized   " + window.Minimized + Environment.NewLine
              + "Maximized   " + window.Maximized;
    }
}
