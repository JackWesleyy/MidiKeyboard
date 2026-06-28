using MidiKeyboard.Client.Audio;
using MidiKeyboard.Client.Controls;
using MidiKeyboard.Client.Models;
using MidiKeyboard.Client.Recording;
using MidiKeyboard.Client.Services;
using System.Text.Json;

namespace MidiKeyboard.Client;

public partial class Form1 : Form
{
    private readonly PresetManager presetManager;
    private readonly KeyMapManager keyMapManager;
    private readonly IAudioEngine audioEngine;
    private readonly TransportService transportService;
    private readonly RecordingService recordingService;
    private readonly PlaybackService playbackService;
    private readonly MetronomeService metronomeService;
    private readonly System.Windows.Forms.Timer transportUiTimer;
    private readonly Dictionary<Keys, KeyMapping> keyLookup = new();
    private readonly HashSet<Keys> pressedKeys = new();
    private readonly Dictionary<Keys, int> pressedKeyNotes = new();
    private readonly Dictionary<int, int> activeNoteCounts = new();
    private List<InstrumentPreset> presets = new();
    private KeyMap keyMap = KeyMap.CreateDefault();
    private InstrumentPreset currentPreset = CreateDefaultSoundFontPreset();
    private bool updatingUi;
    private int octaveOffset;
    private readonly string soundFontSettingsPath = Path.Combine(AppContext.BaseDirectory, "soundfont.json");

    private ComboBox presetBox = null!;
    private TextBox nameTextBox = null!;
    private TextBox descriptionTextBox = null!;
    private ComboBox typeBox = null!;
    private ComboBox waveformBox = null!;
    private TextBox soundFontPathTextBox = null!;
    private NumericUpDown bankNumber = null!;
    private ComboBox programBox = null!;
    private TrackBar volumeBar = null!;
    private TrackBar attackBar = null!;
    private TrackBar decayBar = null!;
    private TrackBar sustainBar = null!;
    private TrackBar releaseBar = null!;
    private TrackBar filterCutoffBar = null!;
    private TrackBar resonanceBar = null!;
    private TrackBar reverbBar = null!;
    private TrackBar chorusBar = null!;
    private TrackBar detuneBar = null!;
    private TrackBar portamentoBar = null!;
    private TrackBar octaveBar = null!;
    private Label volumeValueLabel = null!;
    private Label attackValueLabel = null!;
    private Label decayValueLabel = null!;
    private Label sustainValueLabel = null!;
    private Label releaseValueLabel = null!;
    private Label filterCutoffValueLabel = null!;
    private Label resonanceValueLabel = null!;
    private Label reverbValueLabel = null!;
    private Label chorusValueLabel = null!;
    private Label detuneValueLabel = null!;
    private Label portamentoValueLabel = null!;
    private Label octaveValueLabel = null!;
    private DataGridView keyMapGrid = null!;
    private PianoKeyboardControl pianoKeyboard = null!;
    private Label statusLabel = null!;
    private NumericUpDown bpmNumber = null!;
    private NumericUpDown beatsPerMeasureNumber = null!;
    private CheckBox metronomeCheckBox = null!;
    private TrackBar metronomeVolumeBar = null!;
    private Label metronomeVolumeValueLabel = null!;
    private ComboBox countInBox = null!;
    private Label transportStatusLabel = null!;
    private Label positionLabel = null!;
    private Label durationLabel = null!;

    public Form1()
    {
        presetManager = new PresetManager();
        keyMapManager = new KeyMapManager();
        audioEngine = new AudioEngineHost();
        transportService = new TransportService();
        recordingService = new RecordingService();
        playbackService = new PlaybackService();
        metronomeService = new MetronomeService();
        transportUiTimer = new System.Windows.Forms.Timer { Interval = 80 };

        BuildUi();
        ConfigureTransportServices();
        LoadState();

        KeyPreview = true;
        KeyDown += Form1_KeyDown;
        KeyUp += Form1_KeyUp;
        transportUiTimer.Tick += (_, _) => UpdateTransportLabels();
        transportUiTimer.Start();
    }

    private void BuildUi()
    {
        Text = "Midi Keyboard Studio";
        StartPosition = FormStartPosition.CenterScreen;
        MinimumSize = new Size(1360, 920);
        Size = new Size(1520, 980);
        BackColor = Color.FromArgb(18, 22, 28);
        ForeColor = Color.FromArgb(232, 237, 244);
        Font = new Font("Segoe UI", 9.5F, FontStyle.Regular, GraphicsUnit.Point);

        Controls.Clear();

        var root = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 5,
            Padding = new Padding(16),
            BackColor = BackColor
        };
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 70));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 166));
        root.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 178));
        root.RowStyles.Add(new RowStyle(SizeType.Absolute, 30));
        Controls.Add(root);

        root.Controls.Add(BuildTopBar(), 0, 0);
        root.Controls.Add(BuildTransportPanel(), 0, 1);
        root.Controls.Add(BuildMainContent(), 0, 2);

        pianoKeyboard = new PianoKeyboardControl
        {
            Dock = DockStyle.Fill,
            StartMidiNote = 60,
            OctaveCount = 3,
            Font = new Font("Segoe UI", 8.5F, FontStyle.Bold, GraphicsUnit.Point),
            Margin = new Padding(0, 14, 0, 8)
        };
        pianoKeyboard.NoteOn += (_, args) => TriggerNoteOn(args.MidiNote, 100);
        pianoKeyboard.NoteOff += (_, args) => TriggerNoteOff(args.MidiNote);
        root.Controls.Add(pianoKeyboard, 0, 3);

        statusLabel = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.FromArgb(164, 174, 190),
            Text = "Ready"
        };
        root.Controls.Add(statusLabel, 0, 4);
    }

    private Control BuildTopBar()
    {
        var top = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 9,
            RowCount = 1,
            BackColor = BackColor,
            Margin = new Padding(0)
        };
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 270));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 122));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 6));

        var title = new Label
        {
            Text = "Midi Keyboard Studio",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            Font = new Font("Segoe UI", 18F, FontStyle.Bold, GraphicsUnit.Point),
            ForeColor = Color.White
        };
        top.Controls.Add(title, 0, 0);

        presetBox = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList,
            Margin = new Padding(0, 18, 10, 14)
        };
        presetBox.SelectedIndexChanged += PresetBox_SelectedIndexChanged;
        top.Controls.Add(presetBox, 1, 0);

        top.Controls.Add(CreateButton("保存", SavePreset_Click), 2, 0);
        top.Controls.Add(CreateButton("新建", NewPreset_Click), 3, 0);
        top.Controls.Add(CreateButton("删除", DeletePreset_Click), 4, 0);
        top.Controls.Add(CreateButton("导入", ImportPreset_Click), 5, 0);
        top.Controls.Add(CreateButton("导出", ExportPreset_Click), 6, 0);
        top.Controls.Add(CreateButton("导入音色库", ImportSoundFont_Click), 7, 0);

        top.Controls.Clear();
        top.ColumnStyles.Clear();
        top.ColumnCount = 4;
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 270));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        top.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 122));

        top.Controls.Add(title, 0, 0);
        top.Controls.Add(new Label
        {
            Text = "音色库",
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleRight,
            ForeColor = Color.FromArgb(206, 214, 225),
            Margin = new Padding(0, 18, 10, 14)
        }, 1, 0);

        soundFontPathTextBox = new TextBox
        {
            Dock = DockStyle.Fill,
            ReadOnly = true,
            Margin = new Padding(0, 18, 10, 14)
        };
        top.Controls.Add(soundFontPathTextBox, 2, 0);
        top.Controls.Add(CreateButton("选择音色库", ImportSoundFont_Click, 112), 3, 0);

        return top;
    }

    private Control BuildTransportPanel()
    {
        var panel = CreateSurfacePanel("录音 / 播放");
        panel.Margin = new Padding(0, 0, 12, 12);

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Padding = new Padding(12, 42, 12, 8),
            BackColor = panel.BackColor
        };
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 38));
        layout.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        panel.Controls.Add(layout);

        var settingsRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = new Padding(0)
        };

        bpmNumber = CreateNumber(40, 240, 120, 62);
        bpmNumber.ValueChanged += TransportParameterChanged;
        settingsRow.Controls.Add(CreateInlineLabel("速度(BPM)"));
        settingsRow.Controls.Add(bpmNumber);

        beatsPerMeasureNumber = CreateNumber(1, 16, 4, 46);
        beatsPerMeasureNumber.ValueChanged += TransportParameterChanged;
        settingsRow.Controls.Add(CreateInlineLabel("每小节拍数"));
        settingsRow.Controls.Add(beatsPerMeasureNumber);

        metronomeCheckBox = new CheckBox
        {
            Text = "节拍器",
            Checked = true,
            AutoSize = true,
            ForeColor = Color.FromArgb(232, 237, 244),
            Margin = new Padding(18, 8, 4, 0)
        };
        metronomeCheckBox.CheckedChanged += TransportParameterChanged;
        settingsRow.Controls.Add(metronomeCheckBox);

        metronomeVolumeBar = new TrackBar
        {
            Minimum = 0,
            Maximum = 100,
            Value = 35,
            Width = 100,
            TickStyle = TickStyle.None,
            Margin = new Padding(8, 7, 0, 0)
        };
        metronomeVolumeBar.ValueChanged += TransportParameterChanged;
        metronomeVolumeValueLabel = new Label
        {
            Width = 38,
            Height = 30,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.FromArgb(164, 174, 190),
            Margin = new Padding(2, 4, 10, 0)
        };
        settingsRow.Controls.Add(CreateInlineLabel("节拍器音量"));
        settingsRow.Controls.Add(metronomeVolumeBar);
        settingsRow.Controls.Add(metronomeVolumeValueLabel);

        countInBox = new ComboBox
        {
            DropDownStyle = ComboBoxStyle.DropDownList,
            Width = 92,
            Margin = new Padding(4, 6, 12, 0)
        };
        countInBox.Items.AddRange(new object[] { "无", "1 小节", "2 小节" });
        countInBox.SelectedIndex = 1;
        settingsRow.Controls.Add(CreateInlineLabel("录制前预备"));
        settingsRow.Controls.Add(countInBox);
        layout.Controls.Add(settingsRow, 0, 0);

        var buttonRow = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = new Padding(0)
        };
        buttonRow.Controls.Add(CreateButton("播放", PlayTransport_Click, 72, 1));
        buttonRow.Controls.Add(CreateButton("停止", StopTransport_Click, 72, 1));
        buttonRow.Controls.Add(CreateButton("录制", RecordTransport_Click, 82, 1));
        buttonRow.Controls.Add(CreateButton("清空", ClearRecording_Click, 72, 1));
        buttonRow.Controls.Add(CreateButton("保存录音", SaveRecording_Click, 104, 1));
        buttonRow.Controls.Add(CreateButton("加载录音", LoadRecording_Click, 104, 1));
        layout.Controls.Add(buttonRow, 0, 1);

        var readout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 3,
            RowCount = 1,
            Margin = new Padding(0)
        };
        readout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));
        readout.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 180));
        readout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));

        transportStatusLabel = CreateReadoutLabel("已停止");
        positionLabel = CreateReadoutLabel("第 1 小节 第 1 拍");
        durationLabel = CreateReadoutLabel("00:00.000");
        readout.Controls.Add(transportStatusLabel, 0, 0);
        readout.Controls.Add(positionLabel, 1, 0);
        readout.Controls.Add(durationLabel, 2, 0);
        layout.Controls.Add(readout, 0, 2);

        UpdateTransportLabels();
        return panel;
    }

    private NumericUpDown CreateNumber(int min, int max, int value, int width)
    {
        return new NumericUpDown
        {
            Minimum = min,
            Maximum = max,
            Value = value,
            Width = width,
            Height = 28,
            Margin = new Padding(4, 6, 10, 0)
        };
    }

    private Label CreateInlineLabel(string text)
    {
        return new Label
        {
            Text = text,
            AutoSize = true,
            Height = 30,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.FromArgb(206, 214, 225),
            Margin = new Padding(4, 9, 0, 0)
        };
    }

    private Label CreateReadoutLabel(string text)
    {
        return new Label
        {
            Text = text,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.FromArgb(184, 211, 236),
            Font = new Font("Segoe UI", 10.5F, FontStyle.Bold, GraphicsUnit.Point)
        };
    }

    private Control BuildMainContent()
    {
        var split = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 2,
            RowCount = 1,
            BackColor = BackColor,
            Margin = new Padding(0)
        };
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 560));
        split.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        split.Controls.Add(BuildTuningPanelV2(), 0, 0);
        split.Controls.Add(BuildKeyMapPanel(), 1, 0);
        return split;
    }

    private Control BuildTuningPanelV2()
    {
        var panel = CreateSurfacePanel("演奏参数");
        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Top,
            AutoSize = true,
            AutoSizeMode = AutoSizeMode.GrowAndShrink,
            ColumnCount = 3,
            RowCount = 0,
            Padding = new Padding(12, 42, 12, 12)
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 78));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 72));
        panel.Controls.Add(table);

        programBox = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        programBox.Items.AddRange(ProgramItem.CreateAll().Cast<object>().ToArray());
        programBox.SelectedIndexChanged += ParameterChanged;
        AddTuningControl(table, "乐器", programBox);

        octaveBar = AddTuningSlider(table, "八度", -2, 2, 0, out octaveValueLabel);
        volumeBar = AddTuningSlider(table, "音量", 0, 1000, 480, out volumeValueLabel);
        attackBar = AddTuningSlider(table, "起音", 1, 5000, 5, out attackValueLabel);
        releaseBar = AddTuningSlider(table, "释音", 1, 5000, 320, out releaseValueLabel);
        reverbBar = AddTuningSlider(table, "混响", 0, 1000, 50, out reverbValueLabel);
        chorusBar = AddTuningSlider(table, "合唱", 0, 1000, 0, out chorusValueLabel);

        return panel;
    }

    private Control BuildTuningPanel()
    {
        var panel = CreateSurfacePanel("演奏参数");
        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = false,
            ColumnCount = 6,
            RowCount = 0,
            Padding = new Padding(12, 42, 12, 12)
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 78));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 58));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 78));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 58));
        panel.Controls.Add(table);

        programBox = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        programBox.Items.AddRange(ProgramItem.CreateAll().Cast<object>().ToArray());
        programBox.SelectedIndexChanged += ParameterChanged;
        AddWideLabeledControl(table, "乐器", programBox);

        octaveBar = AddSlider(table, "八度", -2, 2, 0, out octaveValueLabel, 0);
        volumeBar = AddSlider(table, "音量", 0, 1000, 480, out volumeValueLabel, 3);
        attackBar = AddSlider(table, "起音", 1, 5000, 5, out attackValueLabel, 0);
        decayBar = AddSlider(table, "衰减", 0, 5000, 200, out decayValueLabel, 3);
        sustainBar = AddSlider(table, "延音", 0, 1000, 800, out sustainValueLabel, 0);
        releaseBar = AddSlider(table, "释音", 1, 5000, 320, out releaseValueLabel, 3);
        filterCutoffBar = AddSlider(table, "截止", 20, 20000, 12000, out filterCutoffValueLabel, 0);
        resonanceBar = AddSlider(table, "共振", 1, 200, 7, out resonanceValueLabel, 3);
        reverbBar = AddSlider(table, "混响", 0, 1000, 50, out reverbValueLabel, 0);
        chorusBar = AddSlider(table, "合唱", 0, 1000, 0, out chorusValueLabel, 3);
        detuneBar = AddSlider(table, "微调", -50, 50, 0, out detuneValueLabel, 0);
        portamentoBar = AddSlider(table, "滑音", 0, 1000, 0, out portamentoValueLabel, 3);

        return panel;
    }

    private Control BuildParameterPanel()
    {
        var panel = CreateSurfacePanel("音色参数");
        var table = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            AutoScroll = true,
            ColumnCount = 3,
            RowCount = 0,
            Padding = new Padding(12, 42, 12, 12)
        };
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 132));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        table.ColumnStyles.Add(new ColumnStyle(SizeType.Absolute, 92));
        panel.Controls.Add(table);

        nameTextBox = new TextBox { Dock = DockStyle.Fill };
        nameTextBox.TextChanged += ParameterChanged;
        AddLabeledControl(table, "预设名称", nameTextBox);

        typeBox = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        typeBox.Items.AddRange(new object[] { "内置合成音色", "音色库音色" });
        typeBox.SelectedIndexChanged += ParameterChanged;
        AddLabeledControl(table, "音色类型", typeBox);

        waveformBox = new ComboBox { Dock = DockStyle.Fill, DropDownStyle = ComboBoxStyle.DropDownList };
        waveformBox.Items.AddRange(WaveformItem.CreateAll().Cast<object>().ToArray());
        waveformBox.SelectedIndexChanged += ParameterChanged;
        AddLabeledControl(table, "波形", waveformBox);

        soundFontPathTextBox = new TextBox { Dock = DockStyle.Fill, ReadOnly = true };
        AddLabeledControl(table, "音色库文件", soundFontPathTextBox);

        bankNumber = new NumericUpDown
        {
            Dock = DockStyle.Left,
            Minimum = 0,
            Maximum = 127,
            Width = 90
        };
        bankNumber.ValueChanged += ParameterChanged;
        AddLabeledControl(table, "音色库分组", bankNumber);

        programBox = new ComboBox
        {
            Dock = DockStyle.Fill,
            DropDownStyle = ComboBoxStyle.DropDownList
        };
        programBox.Items.AddRange(ProgramItem.CreateAll().Cast<object>().ToArray());
        programBox.SelectedIndexChanged += ParameterChanged;
        AddLabeledControl(table, "乐器编号", programBox);

        volumeBar = AddSlider(table, "音量", 0, 1000, 350, out volumeValueLabel);
        attackBar = AddSlider(table, "起音时间", 1, 5000, 20, out attackValueLabel);
        decayBar = AddSlider(table, "衰减时间", 0, 5000, 200, out decayValueLabel);
        sustainBar = AddSlider(table, "延音电平", 0, 1000, 800, out sustainValueLabel);
        releaseBar = AddSlider(table, "释音时间", 1, 5000, 250, out releaseValueLabel);
        filterCutoffBar = AddSlider(table, "滤波截止", 20, 20000, 12000, out filterCutoffValueLabel);
        resonanceBar = AddSlider(table, "滤波共振", 1, 200, 7, out resonanceValueLabel);
        reverbBar = AddSlider(table, "混响", 0, 1000, 50, out reverbValueLabel);
        chorusBar = AddSlider(table, "合唱", 0, 1000, 0, out chorusValueLabel);
        detuneBar = AddSlider(table, "微调音高", -50, 50, 0, out detuneValueLabel);
        portamentoBar = AddSlider(table, "滑音时间", 0, 1000, 0, out portamentoValueLabel);
        octaveBar = AddSlider(table, "八度", -2, 2, 0, out octaveValueLabel);

        descriptionTextBox = new TextBox
        {
            Dock = DockStyle.Fill,
            Multiline = true,
            Height = 54,
            ScrollBars = ScrollBars.Vertical
        };
        descriptionTextBox.TextChanged += ParameterChanged;
        AddLabeledControl(table, "说明", descriptionTextBox);

        return panel;
    }

    private Control BuildKeyMapPanel()
    {
        var panel = CreateSurfacePanel("Key Mapping");

        var content = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            RowCount = 2,
            ColumnCount = 1,
            Padding = new Padding(12, 42, 12, 12)
        };
        content.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        content.RowStyles.Add(new RowStyle(SizeType.Percent, 100));
        panel.Controls.Add(content);

        var buttons = new FlowLayoutPanel
        {
            Dock = DockStyle.Fill,
            FlowDirection = FlowDirection.LeftToRight,
            WrapContents = false,
            Margin = new Padding(0)
        };
        buttons.Controls.Add(CreateButton("Save Mapping", SaveKeyMap_Click, 120));
        buttons.Controls.Add(CreateButton("Default", RestoreDefaultKeyMap_Click, 92));
        buttons.Controls.Add(CreateButton("Legacy", RestoreLegacyKeyMap_Click, 92));
        content.Controls.Add(buttons, 0, 0);

        keyMapGrid = new DataGridView
        {
            Dock = DockStyle.Fill,
            AllowUserToAddRows = false,
            AllowUserToDeleteRows = false,
            AutoSizeColumnsMode = DataGridViewAutoSizeColumnsMode.Fill,
            BackgroundColor = Color.FromArgb(28, 33, 42),
            BorderStyle = BorderStyle.None,
            EnableHeadersVisualStyles = false,
            RowHeadersVisible = false,
            SelectionMode = DataGridViewSelectionMode.FullRowSelect,
            MultiSelect = false,
            DefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.White,
                ForeColor = Color.Black,
                SelectionBackColor = Color.FromArgb(126, 211, 255),
                SelectionForeColor = Color.Black
            },
            AlternatingRowsDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(238, 243, 248),
                ForeColor = Color.Black,
                SelectionBackColor = Color.FromArgb(126, 211, 255),
                SelectionForeColor = Color.Black
            },
            ColumnHeadersDefaultCellStyle = new DataGridViewCellStyle
            {
                BackColor = Color.FromArgb(218, 226, 235),
                ForeColor = Color.Black,
                SelectionBackColor = Color.FromArgb(218, 226, 235),
                SelectionForeColor = Color.Black,
                Font = new Font("Segoe UI", 9.5F, FontStyle.Bold, GraphicsUnit.Point)
            }
        };
        keyMapGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Key", FillWeight = 35 });
        keyMapGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "MIDI Note", FillWeight = 35 });
        keyMapGrid.Columns.Add(new DataGridViewTextBoxColumn { HeaderText = "Note", FillWeight = 40, ReadOnly = true });
        keyMapGrid.CellEndEdit += KeyMapGrid_CellEndEdit;
        content.Controls.Add(keyMapGrid, 0, 1);

        return panel;
    }

    private Panel CreateSurfacePanel(string titleText)
    {
        var panel = new Panel
        {
            Dock = DockStyle.Fill,
            Margin = new Padding(0, 0, 8, 0),
            BackColor = Color.FromArgb(28, 33, 42)
        };

        var title = new Label
        {
            Text = titleText,
            Dock = DockStyle.Top,
            Height = 36,
            Padding = new Padding(12, 8, 0, 0),
            Font = new Font(Font, FontStyle.Bold),
            ForeColor = Color.White,
            BackColor = Color.FromArgb(36, 43, 54)
        };
        panel.Controls.Add(title);
        return panel;
    }

    private Button CreateButton(string text, EventHandler onClick, int width = 84, int topMargin = 18)
    {
        var button = new Button
        {
            Text = text,
            Width = width,
            Height = 34,
            Margin = new Padding(4, topMargin, 4, 4),
            FlatStyle = FlatStyle.Flat,
            BackColor = Color.FromArgb(50, 60, 76),
            ForeColor = Color.White
        };
        button.FlatAppearance.BorderColor = Color.FromArgb(78, 92, 114);
        button.Click += onClick;
        return button;
    }

    private void AddLabeledControl(TableLayoutPanel table, string labelText, Control control)
    {
        var row = table.RowCount++;
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, Math.Max(36, control.Height + 8)));

        var label = new Label
        {
            Text = labelText,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.FromArgb(206, 214, 225)
        };

        control.Margin = new Padding(0, 4, 8, 4);
        table.Controls.Add(label, 0, row);
        table.Controls.Add(control, 1, row);
        table.SetColumnSpan(control, 2);
    }

    private void AddWideLabeledControl(TableLayoutPanel table, string labelText, Control control)
    {
        var row = table.RowCount++;
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, Math.Max(36, control.Height + 8)));

        var label = new Label
        {
            Text = labelText,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.FromArgb(206, 214, 225)
        };

        control.Margin = new Padding(0, 4, 8, 4);
        table.Controls.Add(label, 0, row);
        table.Controls.Add(control, 1, row);
        table.SetColumnSpan(control, Math.Max(1, table.ColumnCount - 1));
    }

    private void AddTuningControl(TableLayoutPanel table, string labelText, Control control)
    {
        var row = table.RowCount++;
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, 40));

        var label = CreateTuningLabel(labelText);
        control.Margin = new Padding(0, 5, 0, 5);
        table.Controls.Add(label, 0, row);
        table.Controls.Add(control, 1, row);
        table.SetColumnSpan(control, 2);
    }

    private TrackBar AddTuningSlider(
    TableLayoutPanel table,
    string labelText,
    int min,
    int max,
    int value,
    out Label valueLabel)
    {
        var row = table.RowCount++;
        table.RowStyles.Add(new RowStyle(SizeType.Absolute, 44));

        var label = CreateTuningLabel(labelText);
        label.Margin = new Padding(0);

        var sliderHost = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            ColumnCount = 1,
            RowCount = 3,
            Margin = new Padding(0),
            Padding = new Padding(0),
            BackColor = table.BackColor
        };

        sliderHost.RowStyles.Add(new RowStyle(SizeType.Percent, 50));
        sliderHost.RowStyles.Add(new RowStyle(SizeType.Absolute, 28));
        sliderHost.RowStyles.Add(new RowStyle(SizeType.Percent, 50));

        var slider = new TrackBar
        {
            Dock = DockStyle.Fill,
            AutoSize = false,
            Height = 28,
            Minimum = min,
            Maximum = max,
            TickStyle = TickStyle.None,
            Value = Math.Clamp(value, min, max),
            Margin = new Padding(0),
            BackColor = table.BackColor
        };

        sliderHost.Controls.Add(slider, 0, 1);

        var localValueLabel = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleRight,
            ForeColor = Color.FromArgb(184, 211, 236),
            Margin = new Padding(0),
            BackColor = table.BackColor
        };

        valueLabel = localValueLabel;

        slider.ValueChanged += ParameterChanged;

        table.Controls.Add(label, 0, row);
        table.Controls.Add(sliderHost, 1, row);
        table.Controls.Add(localValueLabel, 2, row);

        return slider;
    }

    private Label CreateTuningLabel(string text)
    {
        return new Label
        {
            Text = text,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.FromArgb(232, 237, 244),
            Margin = new Padding(0)
        };
    }

    private TrackBar AddSlider(
        TableLayoutPanel table,
        string labelText,
        int min,
        int max,
        int value,
        out Label valueLabel,
        int startColumn = 0)
    {
        var row = startColumn == 0 ? table.RowCount++ : table.RowCount - 1;

        if (startColumn == 0)
        {
            table.RowStyles.Add(new RowStyle(SizeType.Absolute, 42));
        }

        var label = new Label
        {
            Text = labelText,
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleLeft,
            ForeColor = Color.FromArgb(206, 214, 225)
        };
        var slider = new TrackBar
        {
            Dock = DockStyle.Fill,
            Minimum = min,
            Maximum = max,
            TickStyle = TickStyle.None,
            Value = Math.Clamp(value, min, max),
            Margin = new Padding(0, 6, 8, 0)
        };
        valueLabel = new Label
        {
            Dock = DockStyle.Fill,
            TextAlign = ContentAlignment.MiddleRight,
            ForeColor = Color.FromArgb(164, 174, 190)
        };

        slider.ValueChanged += ParameterChanged;
        table.Controls.Add(label, startColumn, row);
        table.Controls.Add(slider, startColumn + 1, row);
        table.Controls.Add(valueLabel, startColumn + 2, row);
        return slider;
    }

    private void LoadState()
    {
        keyMap = keyMapManager.Load(out var keyMapError);
        RefreshKeyLookup();
        RefreshKeyMapGrid();
        LoadSoundFontState();

        if (!string.IsNullOrWhiteSpace(keyMapError))
        {
            ShowError("Keymap Load Failed", keyMapError);
        }

        if (!string.IsNullOrWhiteSpace(audioEngine.StatusMessage))
        {
            SetStatus(audioEngine.StatusMessage);
        }

        if (!string.IsNullOrWhiteSpace(metronomeService.StatusMessage))
        {
            SetStatus(metronomeService.StatusMessage);
        }

        ApplyTransportControls();
        UpdateTransportLabels();
    }

    private void LoadSoundFontState()
    {
        Directory.CreateDirectory(presetManager.SoundFontDirectory);

        var settings = ReadSoundFontSettings()
            ?? FindSoundFontSettingsFromFolder()
            ?? FindSoundFontSettingsFromOldPreset()
            ?? new SoundFontSettings();

        currentPreset = CreateDefaultSoundFontPreset();
        currentPreset.SoundFontPath = settings.SoundFontPath ?? string.Empty;
        currentPreset.Program = Math.Clamp(settings.Program, 0, 127);
        currentPreset.Volume = Math.Clamp(settings.Volume, 0, 1);
        currentPreset.Attack = Math.Clamp(settings.Attack, 0.001, 5);
        currentPreset.Decay = Math.Clamp(settings.Decay, 0, 5);
        currentPreset.Sustain = Math.Clamp(settings.Sustain, 0, 1);
        currentPreset.Release = Math.Clamp(settings.Release, 0.001, 5);
        currentPreset.FilterCutoff = Math.Clamp(settings.FilterCutoff, 20, 20000);
        currentPreset.FilterResonance = Math.Clamp(settings.FilterResonance, 0.1, 20);
        currentPreset.ReverbAmount = Math.Clamp(settings.ReverbAmount, 0, 1);
        currentPreset.ChorusAmount = Math.Clamp(settings.ChorusAmount, 0, 1);
        currentPreset.Detune = Math.Clamp(settings.Detune, -50, 50);
        currentPreset.Portamento = Math.Clamp(settings.Portamento, 0, 1);

        updatingUi = true;
        soundFontPathTextBox.Text = currentPreset.SoundFontPath;
        SelectProgram(currentPreset.Program);
        volumeBar.Value = ToTrack(currentPreset.Volume, 0, 1, 1000);
        attackBar.Value = SecondsToSliderValue(currentPreset.Attack, attackBar);
        releaseBar.Value = SecondsToSliderValue(currentPreset.Release, releaseBar);
        reverbBar.Value = ToTrack(currentPreset.ReverbAmount, 0, 1, 1000);
        chorusBar.Value = ToTrack(currentPreset.ChorusAmount, 0, 1, 1000);
        octaveBar.Value = octaveOffset;
        UpdateParameterLabels();
        updatingUi = false;

        ApplyCurrentPresetToEngine();
    }

    private SoundFontSettings? ReadSoundFontSettings()
    {
        try
        {
            if (!File.Exists(soundFontSettingsPath))
            {
                return null;
            }

            var json = File.ReadAllText(soundFontSettingsPath);
            return JsonSerializer.Deserialize<SoundFontSettings>(json, new JsonSerializerOptions
            {
                PropertyNameCaseInsensitive = true
            });
        }
        catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
        {
            ShowError("音色库设置读取失败", ex.Message);
            return null;
        }
    }

    private SoundFontSettings? FindSoundFontSettingsFromFolder()
    {
        var path = Directory
            .EnumerateFiles(presetManager.SoundFontDirectory, "*.sf2")
            .OrderBy(file => file, StringComparer.CurrentCultureIgnoreCase)
            .FirstOrDefault();

        return string.IsNullOrWhiteSpace(path) ? null : new SoundFontSettings { SoundFontPath = path };
    }

    private SoundFontSettings? FindSoundFontSettingsFromOldPreset()
    {
        var presetDirectory = presetManager.PresetDirectory;
        if (!Directory.Exists(presetDirectory))
        {
            return null;
        }

        foreach (var file in Directory.EnumerateFiles(presetDirectory, "*.json").OrderBy(path => path))
        {
            try
            {
                using var document = JsonDocument.Parse(File.ReadAllText(file));
                var root = document.RootElement;

                if (!root.TryGetProperty("SoundFontPath", out var pathProperty))
                {
                    continue;
                }

                var path = pathProperty.GetString();
                if (string.IsNullOrWhiteSpace(path) || !File.Exists(path))
                {
                    continue;
                }

                var settings = new SoundFontSettings { SoundFontPath = path };

                if (root.TryGetProperty("Program", out var program) && program.TryGetInt32(out var programValue))
                {
                    settings.Program = programValue;
                }

                if (root.TryGetProperty("Volume", out var volume) && volume.TryGetDouble(out var volumeValue))
                {
                    settings.Volume = volumeValue;
                }

                return settings;
            }
            catch (Exception ex) when (ex is JsonException or IOException or UnauthorizedAccessException)
            {
            }
        }

        return null;
    }

    private void SaveSoundFontSettings()
    {
        var settings = new SoundFontSettings
        {
            SoundFontPath = currentPreset.SoundFontPath,
            Program = currentPreset.Program,
            Volume = currentPreset.Volume,
            Attack = currentPreset.Attack,
            Decay = currentPreset.Decay,
            Sustain = currentPreset.Sustain,
            Release = currentPreset.Release,
            FilterCutoff = currentPreset.FilterCutoff,
            FilterResonance = currentPreset.FilterResonance,
            ReverbAmount = currentPreset.ReverbAmount,
            ChorusAmount = currentPreset.ChorusAmount,
            Detune = currentPreset.Detune,
            Portamento = currentPreset.Portamento
        };

        try
        {
            var json = JsonSerializer.Serialize(settings, new JsonSerializerOptions { WriteIndented = true });
            File.WriteAllText(soundFontSettingsPath, json);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            SetStatus($"音色库设置保存失败: {ex.Message}");
        }
    }

    private void ConfigureTransportServices()
    {
        playbackService.NoteOn = (midiNote, velocity) => RunOnUi(() => TriggerNoteOn(midiNote, velocity, recordEvent: false));
        playbackService.NoteOff = midiNote => RunOnUi(() => TriggerNoteOff(midiNote, recordEvent: false));
        playbackService.Completed = () => RunOnUi(() =>
        {
            if (transportService.IsPlaying)
            {
                StopTransport(releaseNotes: true);
                SetStatus("Playback finished");
            }
        });
    }

    private void TransportParameterChanged(object? sender, EventArgs e)
    {
        if (updatingUi)
        {
            return;
        }

        ApplyTransportControls();
        UpdateTransportLabels();
    }

    private void ApplyTransportControls()
    {
        transportService.ApplySettings(
            (double)bpmNumber.Value,
            (int)beatsPerMeasureNumber.Value,
            4,
            480,
            metronomeCheckBox.Checked);

        metronomeService.IsMetronomeEnabled = metronomeCheckBox.Checked;
        metronomeService.Volume = metronomeVolumeBar.Value / 100.0;
        metronomeVolumeValueLabel.Text = $"{metronomeVolumeBar.Value}%";
    }

    private void PlayTransport_Click(object? sender, EventArgs e)
    {
        StopTransport(releaseNotes: true);
        ApplyTransportControls();

        var recording = recordingService.GetRecording();
        transportService.StartPlaying();

        if (recording.HasEvents)
        {
            if (metronomeCheckBox.Checked)
            {
                metronomeService.Start(transportService.BPM, transportService.BeatsPerMeasure);
            }

            playbackService.PlayRecording(recording, transportService.BPM, transportService.PPQ);
            SetStatus($"Playing recording: {recording.Name}");
        }
        else
        {
            metronomeService.Start(transportService.BPM, transportService.BeatsPerMeasure, forceAudible: true);
            SetStatus("Playing metronome");
        }

        UpdateTransportLabels();
    }

    private void StopTransport_Click(object? sender, EventArgs e)
    {
        StopTransport(releaseNotes: true);
        SetStatus("Stopped");
    }

    private void RecordTransport_Click(object? sender, EventArgs e)
    {
        StopTransport(releaseNotes: true);
        ApplyTransportControls();

        var countInBars = GetCountInBars();
        if (countInBars > 0)
        {
            transportService.StartCountIn();
            metronomeService.Start(
                transportService.BPM,
                transportService.BeatsPerMeasure,
                forceAudible: true,
                beatLimit: countInBars * transportService.BeatsPerMeasure,
                completed: () => RunOnUi(StartActualRecording));
            SetStatus($"Count in: {countInBars} bar(s)");
        }
        else
        {
            StartActualRecording();
        }

        UpdateTransportLabels();
    }

    private void StartActualRecording()
    {
        StopTransportOnly();
        ApplyTransportControls();
        ReleaseAllNotes(recordEvents: false);

        recordingService.StartRecording(
            transportService.BPM,
            transportService.BeatsPerMeasure,
            transportService.BeatUnit,
            transportService.PPQ);
        transportService.StartRecording();

        if (metronomeCheckBox.Checked)
        {
            metronomeService.Start(transportService.BPM, transportService.BeatsPerMeasure);
        }

        SetStatus("Recording");
        UpdateTransportLabels();
    }

    private void ClearRecording_Click(object? sender, EventArgs e)
    {
        StopTransport(releaseNotes: true);
        recordingService.ClearRecording();
        SetStatus("Recording cleared");
        UpdateTransportLabels();
    }

    private void SaveRecording_Click(object? sender, EventArgs e)
    {
        if (recordingService.IsRecording)
        {
            StopTransport(releaseNotes: true);
        }

        var recording = recordingService.GetRecording();
        if (!recording.HasEvents)
        {
            var result = MessageBox.Show(
                "The current recording is empty. Save it anyway?",
                "Save Recording",
                MessageBoxButtons.YesNo,
                MessageBoxIcon.Question);

            if (result != DialogResult.Yes)
            {
                return;
            }
        }

        using var dialog = new SaveFileDialog
        {
            Title = "Save Recording",
            Filter = "Midi Keyboard Recording (*.mkr.json)|*.mkr.json|JSON (*.json)|*.json",
            DefaultExt = "mkr.json",
            FileName = $"{SanitizeFileName(recording.Name)}.mkr.json"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            recordingService.SaveRecording(dialog.FileName);
            SetStatus($"Saved recording: {Path.GetFileName(dialog.FileName)}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ShowError("Save Recording Failed", ex.Message);
        }
    }

    private void LoadRecording_Click(object? sender, EventArgs e)
    {
        StopTransport(releaseNotes: true);

        using var dialog = new OpenFileDialog
        {
            Title = "Load Recording",
            Filter = "Midi Keyboard Recording (*.mkr.json)|*.mkr.json|JSON (*.json)|*.json|All Files (*.*)|*.*"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            var recording = recordingService.LoadRecording(dialog.FileName);
            updatingUi = true;
            bpmNumber.Value = (decimal)Math.Clamp(recording.BPM, (double)bpmNumber.Minimum, (double)bpmNumber.Maximum);
            beatsPerMeasureNumber.Value = Math.Clamp(recording.BeatsPerMeasure, (int)beatsPerMeasureNumber.Minimum, (int)beatsPerMeasureNumber.Maximum);
            updatingUi = false;
            ApplyTransportControls();
            SetStatus($"Loaded recording: {recording.Name}");
            UpdateTransportLabels();
        }
        catch (Exception ex) when (ex is System.Text.Json.JsonException or IOException or UnauthorizedAccessException)
        {
            ShowError("Load Recording Failed", ex.Message);
        }
    }

    private void StopTransport(bool releaseNotes)
    {
        var wasRecording = recordingService.IsRecording;
        playbackService.StopPlayback();
        StopTransportOnly();

        if (releaseNotes)
        {
            ReleaseAllNotes(recordEvents: wasRecording);
        }

        if (wasRecording)
        {
            recordingService.StopRecording();
        }

        transportService.Stop();
        UpdateTransportLabels();
    }

    private void StopTransportOnly()
    {
        metronomeService.Stop();
        playbackService.StopPlayback();
    }

    private int GetCountInBars()
    {
        return countInBox.SelectedIndex switch
        {
            1 => 1,
            2 => 2,
            _ => 0
        };
    }

    private void UpdateTransportLabels()
    {
        if (transportStatusLabel == null)
        {
            return;
        }

        var seconds = 0.0;
        var status = "已停止";

        if (recordingService.IsRecording)
        {
            seconds = recordingService.ElapsedSeconds;
            status = "录制中";
        }
        else if (playbackService.IsPlaying)
        {
            seconds = playbackService.CurrentSeconds;
            status = "播放中";
        }
        else if (transportService.IsCountIn)
        {
            seconds = transportService.CurrentSeconds;
            status = "预备拍";
        }
        else if (transportService.IsPlaying)
        {
            seconds = transportService.CurrentSeconds;
            status = "播放中";
        }

        var tick = transportService.SecondsToTicks(seconds);
        var (bar, beat) = transportService.GetBarBeat(tick);
        var recording = recordingService.GetRecording();

        transportStatusLabel.Text = status;
        positionLabel.Text = $"第 {bar} 小节 第 {beat} 拍";
        durationLabel.Text = $"当前位置 {FormatSeconds(seconds)}   录音长度 {FormatSeconds(recording.DurationSeconds)}";
    }

    private static string FormatSeconds(double seconds)
    {
        seconds = Math.Max(0, seconds);
        var minutes = (int)(seconds / 60);
        var wholeSeconds = (int)(seconds % 60);
        var milliseconds = (int)Math.Round((seconds - Math.Floor(seconds)) * 1000);
        return $"{minutes:00}:{wholeSeconds:00}.{milliseconds:000}";
    }

    private void RunOnUi(Action action)
    {
        if (IsDisposed)
        {
            return;
        }

        if (InvokeRequired)
        {
            try
            {
                BeginInvoke(action);
            }
            catch (InvalidOperationException)
            {
            }

            return;
        }

        action();
    }

    private void RefreshPresetBox(string? selectedId)
    {
        updatingUi = true;
        presetBox.DataSource = null;
        presetBox.DisplayMember = nameof(InstrumentPreset.DisplayName);
        presetBox.DataSource = presets;

        if (!string.IsNullOrWhiteSpace(selectedId))
        {
            var index = presets.FindIndex(preset => preset.Id.Equals(selectedId, StringComparison.OrdinalIgnoreCase));
            if (index >= 0)
            {
                presetBox.SelectedIndex = index;
            }
        }

        updatingUi = false;

        if (presetBox.SelectedItem is InstrumentPreset selectedPreset)
        {
            SelectPreset(selectedPreset);
        }
    }

    private void SelectPreset(InstrumentPreset preset)
    {
        currentPreset = preset;
        updatingUi = true;

        nameTextBox.Text = preset.Name;
        descriptionTextBox.Text = preset.Description;
        typeBox.SelectedIndex = preset.Type == InstrumentPresetType.SoundFont ? 1 : 0;
        SelectWaveform(preset.Waveform);
        soundFontPathTextBox.Text = preset.SoundFontPath;
        bankNumber.Value = Math.Clamp(preset.Bank, (int)bankNumber.Minimum, (int)bankNumber.Maximum);
        SelectProgram(preset.Program);
        volumeBar.Value = ToTrack(preset.Volume, 0, 1, 1000);
        attackBar.Value = SecondsToSliderValue(preset.Attack, attackBar);
        decayBar.Value = ToTrack(preset.Decay, 0, 5, 1000);
        sustainBar.Value = ToTrack(preset.Sustain, 0, 1, 1000);
        releaseBar.Value = SecondsToSliderValue(preset.Release, releaseBar);
        filterCutoffBar.Value = (int)Math.Clamp(Math.Round(preset.FilterCutoff), filterCutoffBar.Minimum, filterCutoffBar.Maximum);
        resonanceBar.Value = ToTrack(preset.FilterResonance, 0, 20, 10);
        reverbBar.Value = ToTrack(preset.ReverbAmount, 0, 1, 1000);
        chorusBar.Value = ToTrack(preset.ChorusAmount, 0, 1, 1000);
        detuneBar.Value = (int)Math.Clamp(Math.Round(preset.Detune), detuneBar.Minimum, detuneBar.Maximum);
        portamentoBar.Value = ToTrack(preset.Portamento, 0, 1, 1000);
        octaveBar.Value = octaveOffset;

        UpdateParameterLabels();
        UpdateControlAvailability();
        updatingUi = false;

        ApplyCurrentPresetToEngine();
    }

    private void SelectProgram(int program)
    {
        program = Math.Clamp(program, 0, 127);
        foreach (var item in programBox.Items.OfType<ProgramItem>())
        {
            if (item.Program == program)
            {
                programBox.SelectedItem = item;
                return;
            }
        }

        programBox.SelectedIndex = 0;
    }

    private void SelectWaveform(SynthWaveform waveform)
    {
        foreach (var item in waveformBox.Items.OfType<WaveformItem>())
        {
            if (item.Waveform == waveform)
            {
                waveformBox.SelectedItem = item;
                return;
            }
        }

        waveformBox.SelectedIndex = 0;
    }

    private void ApplyControlsToCurrentPreset()
    {
        currentPreset.Type = InstrumentPresetType.SoundFont;
        currentPreset.Name = string.IsNullOrWhiteSpace(currentPreset.SoundFontPath)
            ? "SoundFont"
            : Path.GetFileNameWithoutExtension(currentPreset.SoundFontPath);
        currentPreset.Volume = volumeBar.Value / 1000.0;
        currentPreset.Attack = SliderValueToSeconds(attackBar);
        currentPreset.Release = SliderValueToSeconds(releaseBar);
        currentPreset.ReverbAmount = reverbBar.Value / 1000.0;
        currentPreset.ChorusAmount = chorusBar.Value / 1000.0;
        currentPreset.Bank = 0;

        if (programBox.SelectedItem is ProgramItem program)
        {
            currentPreset.Program = program.Program;
        }

        octaveOffset = octaveBar.Value;
        pianoKeyboard.StartMidiNote = Math.Clamp(60 + octaveOffset * 12, 0, 127);
        soundFontPathTextBox.Text = currentPreset.SoundFontPath;

        UpdateParameterLabels();
        RefreshKeyMapNoteNames();
    }

    private void ApplyCurrentPresetToEngine()
    {
        if (currentPreset == null)
        {
            return;
        }

        try
        {
            audioEngine.ApplyPreset(currentPreset);
            SetStatus(string.IsNullOrWhiteSpace(audioEngine.StatusMessage)
                ? $"Loaded preset: {currentPreset.Name}"
                : audioEngine.StatusMessage);
        }
        catch (Exception ex) when (ex is InvalidOperationException or IOException)
        {
            SetStatus($"Audio error: {ex.Message}");
        }
    }

    private void UpdateParameterLabels()
    {
        volumeValueLabel.Text = $"{volumeBar.Value / 1000.0:0.00}";
        attackValueLabel.Text = $"{SliderValueToSeconds(attackBar):0.000}s";
        releaseValueLabel.Text = $"{SliderValueToSeconds(releaseBar):0.000}s";
        reverbValueLabel.Text = $"{reverbBar.Value / 1000.0:0.00}";
        chorusValueLabel.Text = $"{chorusBar.Value / 1000.0:0.00}";
        octaveValueLabel.Text = octaveBar.Value == 0 ? "0" : $"{octaveBar.Value:+#;-#}";
    }

    private void UpdateControlAvailability()
    {
    }

    private void PresetBox_SelectedIndexChanged(object? sender, EventArgs e)
    {
        if (updatingUi)
        {
            return;
        }

        if (presetBox.SelectedItem is InstrumentPreset preset)
        {
            SelectPreset(preset);
        }
    }

    private void ParameterChanged(object? sender, EventArgs e)
    {
        if (updatingUi || currentPreset == null)
        {
            return;
        }

        ApplyControlsToCurrentPreset();
        SaveSoundFontSettings();
        ApplyCurrentPresetToEngine();
    }

    private void SavePreset_Click(object? sender, EventArgs e)
    {
        if (currentPreset == null)
        {
            return;
        }

        try
        {
            ApplyControlsToCurrentPreset();
            currentPreset.Normalize();
            presetManager.SavePreset(currentPreset);
            presets = presets.OrderBy(preset => preset.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
            RefreshPresetBox(currentPreset.Id);
            SetStatus($"Saved preset: {currentPreset.Name}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ShowError("Save Preset Failed", ex.Message);
        }
    }

    private void NewPreset_Click(object? sender, EventArgs e)
    {
        if (currentPreset == null)
        {
            currentPreset = new InstrumentPreset { Name = "New Preset" };
        }

        try
        {
            ApplyControlsToCurrentPreset();
            var newPreset = currentPreset.CloneAsNew($"{currentPreset.Name} Copy");
            newPreset.Normalize();
            presetManager.SavePreset(newPreset);
            presets.Add(newPreset);
            presets = presets.OrderBy(preset => preset.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
            RefreshPresetBox(newPreset.Id);
            SetStatus($"Created preset: {newPreset.Name}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ShowError("Create Preset Failed", ex.Message);
        }
    }

    private void DeletePreset_Click(object? sender, EventArgs e)
    {
        if (currentPreset == null)
        {
            return;
        }

        var result = MessageBox.Show(
            $"Delete preset \"{currentPreset.Name}\"?",
            "Delete Preset",
            MessageBoxButtons.YesNo,
            MessageBoxIcon.Question);

        if (result != DialogResult.Yes)
        {
            return;
        }

        try
        {
            presetManager.DeletePreset(currentPreset);
            presets.RemoveAll(preset => preset.Id == currentPreset.Id);

            if (presets.Count == 0)
            {
                presets = presetManager.LoadPresets(out _);
            }

            RefreshPresetBox(presets.FirstOrDefault()?.Id);
            SetStatus("Preset deleted");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ShowError("Delete Preset Failed", ex.Message);
        }
    }

    private void ImportPreset_Click(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog
        {
            Title = "Import Preset",
            Filter = "Preset JSON (*.json)|*.json|All Files (*.*)|*.*"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            var imported = presetManager.ImportPreset(dialog.FileName, presets);
            presets.Add(imported);
            presets = presets.OrderBy(preset => preset.Name, StringComparer.CurrentCultureIgnoreCase).ToList();
            RefreshPresetBox(imported.Id);
            SetStatus($"Imported preset: {imported.Name}");
        }
        catch (Exception ex) when (ex is System.Text.Json.JsonException or IOException or UnauthorizedAccessException)
        {
            ShowError("Import Preset Failed", ex.Message);
        }
    }

    private void ExportPreset_Click(object? sender, EventArgs e)
    {
        if (currentPreset == null)
        {
            return;
        }

        ApplyControlsToCurrentPreset();

        using var dialog = new SaveFileDialog
        {
            Title = "Export Preset",
            Filter = "Preset JSON (*.json)|*.json",
            FileName = $"{SanitizeFileName(currentPreset.Name)}.json"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            presetManager.ExportPreset(currentPreset, dialog.FileName);
            SetStatus($"Exported preset: {Path.GetFileName(dialog.FileName)}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ShowError("Export Preset Failed", ex.Message);
        }
    }

    private void ImportSoundFont_Click(object? sender, EventArgs e)
    {
        using var dialog = new OpenFileDialog
        {
            Title = "选择音色库文件",
            Filter = "SoundFont 2 (*.sf2)|*.sf2|All Files (*.*)|*.*"
        };

        if (dialog.ShowDialog(this) != DialogResult.OK)
        {
            return;
        }

        try
        {
            var copiedPath = presetManager.ImportSoundFont(dialog.FileName);
            currentPreset.SoundFontPath = copiedPath;
            currentPreset.Name = Path.GetFileNameWithoutExtension(copiedPath);
            soundFontPathTextBox.Text = copiedPath;
            ApplyControlsToCurrentPreset();
            SaveSoundFontSettings();
            ApplyCurrentPresetToEngine();
            SetStatus($"已选择音色库: {Path.GetFileName(copiedPath)}");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ShowError("选择音色库失败", ex.Message);
        }
    }

    private void RefreshKeyMapGrid()
    {
        updatingUi = true;
        keyMapGrid.Rows.Clear();

        foreach (var mapping in keyMap.Mappings)
        {
            keyMapGrid.Rows.Add(mapping.Key, mapping.MidiNote, MusicNote.GetName(GetEffectiveMidiNote(mapping.MidiNote)));
        }

        updatingUi = false;
    }

    private int GetEffectiveMidiNote(int mappedMidiNote)
    {
        return Math.Clamp(mappedMidiNote + octaveOffset * 12, 0, 127);
    }

    private void RefreshKeyMapNoteNames()
    {
        if (keyMapGrid == null)
        {
            return;
        }

        foreach (DataGridViewRow row in keyMapGrid.Rows)
        {
            if (row.IsNewRow)
            {
                continue;
            }

            if (int.TryParse(row.Cells[1].Value?.ToString(), out var midiNote))
            {
                row.Cells[2].Value = MusicNote.GetName(GetEffectiveMidiNote(midiNote));
            }
        }
    }

    private void RefreshKeyLookup()
    {
        keyLookup.Clear();
        keyMap.Normalize();

        foreach (var mapping in keyMap.Mappings)
        {
            if (KeyMapManager.TryParseKey(mapping.Key, out var key))
            {
                keyLookup[key] = mapping;
            }
        }
    }

    private bool TryApplyGridToKeyMap()
    {
        var mappings = new List<KeyMapping>();
        var seenKeys = new HashSet<string>(StringComparer.OrdinalIgnoreCase);

        foreach (DataGridViewRow row in keyMapGrid.Rows)
        {
            var keyText = row.Cells[0].Value?.ToString()?.Trim().ToUpperInvariant() ?? string.Empty;
            var midiText = row.Cells[1].Value?.ToString() ?? string.Empty;

            if (!KeyMapManager.TryParseKey(keyText, out var keyCode))
            {
                ShowError("Invalid Key", $"Key \"{keyText}\" is not supported.");
                return false;
            }

            if (!int.TryParse(midiText, out var midiNote) || midiNote is < 0 or > 127)
            {
                ShowError("Invalid MIDI Note", $"MIDI note for key \"{keyText}\" must be 0 to 127.");
                return false;
            }

            var displayKey = KeyMapManager.KeyCodeToDisplay(keyCode);
            if (!seenKeys.Add(displayKey))
            {
                ShowError("Duplicate Key", $"Key \"{displayKey}\" is mapped more than once.");
                return false;
            }

            mappings.Add(new KeyMapping(displayKey, midiNote));
            row.Cells[0].Value = displayKey;
            row.Cells[2].Value = MusicNote.GetName(GetEffectiveMidiNote(midiNote));
        }

        keyMap = new KeyMap { Mappings = mappings };
        keyMap.Normalize();
        RefreshKeyLookup();
        return true;
    }

    private void SaveKeyMap_Click(object? sender, EventArgs e)
    {
        if (!TryApplyGridToKeyMap())
        {
            return;
        }

        try
        {
            keyMapManager.Save(keyMap);
            SetStatus("Saved keymap.json");
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            ShowError("Save Keymap Failed", ex.Message);
        }
    }

    private void RestoreDefaultKeyMap_Click(object? sender, EventArgs e)
    {
        keyMap = keyMapManager.RestoreDefault();
        RefreshKeyLookup();
        RefreshKeyMapGrid();
        SetStatus("Restored default three-octave mapping");
    }

    private void RestoreLegacyKeyMap_Click(object? sender, EventArgs e)
    {
        keyMap = keyMapManager.RestoreLegacy();
        RefreshKeyLookup();
        RefreshKeyMapGrid();
        SetStatus("Restored legacy one-octave mapping");
    }

    private void KeyMapGrid_CellEndEdit(object? sender, DataGridViewCellEventArgs e)
    {
        if (e.RowIndex < 0)
        {
            return;
        }

        var row = keyMapGrid.Rows[e.RowIndex];
        if (int.TryParse(row.Cells[1].Value?.ToString(), out var midiNote))
        {
            row.Cells[2].Value = MusicNote.GetName(GetEffectiveMidiNote(midiNote));
        }
    }

    private void Form1_KeyDown(object? sender, KeyEventArgs e)
    {
        if (IsInputEditing())
        {
            return;
        }

        if (!keyLookup.TryGetValue(e.KeyCode, out var mapping))
        {
            return;
        }

        if (!pressedKeys.Add(e.KeyCode))
        {
            e.SuppressKeyPress = true;
            return;
        }

        var midiNote = GetEffectiveMidiNote(mapping.MidiNote);
        pressedKeyNotes[e.KeyCode] = midiNote;
        TriggerNoteOn(midiNote, 100);
        e.SuppressKeyPress = true;
    }

    private void Form1_KeyUp(object? sender, KeyEventArgs e)
    {
        if (!pressedKeyNotes.TryGetValue(e.KeyCode, out var midiNote))
        {
            return;
        }

        pressedKeyNotes.Remove(e.KeyCode);
        pressedKeys.Remove(e.KeyCode);
        TriggerNoteOff(midiNote);
        e.SuppressKeyPress = true;
    }

    private void TriggerNoteOn(int midiNote, int velocity = 100, bool recordEvent = true)
    {
        if (InvokeRequired)
        {
            RunOnUi(() => TriggerNoteOn(midiNote, velocity, recordEvent));
            return;
        }

        midiNote = Math.Clamp(midiNote, 0, 127);
        velocity = Math.Clamp(velocity, 1, 127);
        activeNoteCounts.TryGetValue(midiNote, out var count);
        activeNoteCounts[midiNote] = count + 1;

        if (count == 0)
        {
            try
            {
                audioEngine.NoteOn(midiNote);
            }
            catch (InvalidOperationException ex)
            {
                SetStatus($"Audio error: {ex.Message}");
            }

            if (recordEvent && recordingService.IsRecording)
            {
                recordingService.AddNoteOn(midiNote, velocity);
            }
        }

        pianoKeyboard.SetNoteActive(midiNote, true);
    }

    private void TriggerNoteOff(int midiNote, bool recordEvent = true)
    {
        if (InvokeRequired)
        {
            RunOnUi(() => TriggerNoteOff(midiNote, recordEvent));
            return;
        }

        midiNote = Math.Clamp(midiNote, 0, 127);

        if (!activeNoteCounts.TryGetValue(midiNote, out var count))
        {
            return;
        }

        count--;

        if (count <= 0)
        {
            activeNoteCounts.Remove(midiNote);
            audioEngine.NoteOff(midiNote);

            if (recordEvent && recordingService.IsRecording)
            {
                recordingService.AddNoteOff(midiNote);
            }

            pianoKeyboard.SetNoteActive(midiNote, false);
            return;
        }

        activeNoteCounts[midiNote] = count;
    }

    private void ReleaseAllNotes(bool recordEvents = false)
    {
        if (recordEvents && recordingService.IsRecording)
        {
            foreach (var midiNote in activeNoteCounts.Keys.ToList())
            {
                recordingService.AddNoteOff(midiNote);
            }
        }

        pressedKeys.Clear();
        pressedKeyNotes.Clear();
        activeNoteCounts.Clear();
        audioEngine.AllNotesOff(true);
        pianoKeyboard.ClearActiveNotes();
    }

    private bool IsInputEditing()
    {
        var control = ActiveControl;

        while (control != null)
        {
            if (control is TextBoxBase or ComboBox or NumericUpDown or DataGridView)
            {
                return true;
            }

            control = control.Parent;
        }

        return false;
    }

    protected override void OnDeactivate(EventArgs e)
    {
        ReleaseAllNotes(recordEvents: recordingService.IsRecording);
        base.OnDeactivate(e);
    }

    protected override void OnFormClosing(FormClosingEventArgs e)
    {
        StopTransport(releaseNotes: true);
        transportUiTimer.Stop();
        transportUiTimer.Dispose();
        metronomeService.Dispose();
        audioEngine.Dispose();
        base.OnFormClosing(e);
    }

    private void SetStatus(string? message)
    {
        statusLabel.Text = string.IsNullOrWhiteSpace(message) ? "Ready" : message;
    }

    private void ShowError(string title, string message)
    {
        MessageBox.Show(this, message, title, MessageBoxButtons.OK, MessageBoxIcon.Warning);
    }

    private static int ToTrack(double value, double min, double max, int scale)
    {
        return (int)Math.Clamp(Math.Round(value * scale), min * scale, max * scale);
    }

    private static int SecondsToSliderValue(double seconds, TrackBar bar)
    {
        var value = (int)Math.Round(seconds * 1000.0);
        return Math.Clamp(value, bar.Minimum, bar.Maximum);
    }

    private static double SliderValueToSeconds(TrackBar bar)
    {
        return Math.Clamp(bar.Value / 1000.0, 0.001, 5.0);
    }

    private static string SanitizeFileName(string name)
    {
        var invalid = Path.GetInvalidFileNameChars();
        var safe = new string(name.Select(ch => invalid.Contains(ch) ? '_' : ch).ToArray());
        return string.IsNullOrWhiteSpace(safe) ? "preset" : safe;
    }

    private static InstrumentPreset CreateDefaultSoundFontPreset()
    {
        return new InstrumentPreset
        {
            Name = "SoundFont",
            Type = InstrumentPresetType.SoundFont,
            Waveform = SynthWaveform.Sine,
            Volume = 0.48,
            Attack = 0.005,
            Decay = 0.2,
            Sustain = 0.8,
            Release = 0.32,
            FilterCutoff = 12000,
            FilterResonance = 0.7,
            ReverbAmount = 0.05,
            ChorusAmount = 0,
            Detune = 0,
            Portamento = 0,
            Bank = 0,
            Program = 0
        };
    }

    private sealed class SoundFontSettings
    {
        public string SoundFontPath { get; set; } = string.Empty;
        public int Program { get; set; }
        public double Volume { get; set; } = 0.48;
        public double Attack { get; set; } = 0.005;
        public double Decay { get; set; } = 0.2;
        public double Sustain { get; set; } = 0.8;
        public double Release { get; set; } = 0.32;
        public double FilterCutoff { get; set; } = 12000;
        public double FilterResonance { get; set; } = 0.7;
        public double ReverbAmount { get; set; } = 0.05;
        public double ChorusAmount { get; set; }
        public double Detune { get; set; }
        public double Portamento { get; set; }
    }

    private sealed class WaveformItem
    {
        private WaveformItem(SynthWaveform waveform, string name)
        {
            Waveform = waveform;
            Name = name;
        }

        public SynthWaveform Waveform { get; }
        public string Name { get; }

        public override string ToString()
        {
            return Name;
        }

        public static IReadOnlyList<WaveformItem> CreateAll()
        {
            return new[]
            {
                new WaveformItem(SynthWaveform.Sine, "正弦波 - 柔和纯净"),
                new WaveformItem(SynthWaveform.Square, "方波 - 电子感强"),
                new WaveformItem(SynthWaveform.Saw, "锯齿波 - 明亮厚实"),
                new WaveformItem(SynthWaveform.Triangle, "三角波 - 圆润"),
                new WaveformItem(SynthWaveform.Noise, "噪声 - 打击/效果")
            };
        }
    }

    private sealed class ProgramItem
    {
        private ProgramItem(int program, string name)
        {
            Program = program;
            Name = name;
        }

        public int Program { get; }
        public string Name { get; }

        public override string ToString()
        {
            return $"{Program + 1:000} {Name}";
        }

        public static IReadOnlyList<ProgramItem> CreateAll()
        {
            return GeneralMidiNames
                .Select((name, index) => new ProgramItem(index, name))
                .ToList();
        }
    }

    private static readonly string[] GeneralMidiNames =
    {
        "原声大钢琴",
        "明亮原声钢琴",
        "电钢琴",
        "酒吧钢琴",
        "电钢琴 1",
        "电钢琴 2",
        "羽管键琴",
        "击弦古钢琴",
        "钢片琴",
        "钟琴",
        "八音盒",
        "颤音琴",
        "马林巴",
        "木琴",
        "管钟",
        "扬琴",
        "拉杆风琴",
        "打击风琴",
        "摇滚风琴",
        "教堂风琴",
        "簧风琴",
        "手风琴",
        "口琴",
        "探戈手风琴",
        "尼龙弦吉他",
        "钢弦吉他",
        "爵士吉他",
        "清音电吉他",
        "闷音电吉他",
        "过载吉他",
        "失真吉他",
        "吉他泛音",
        "原声贝斯",
        "指弹贝斯",
        "拨片贝斯",
        "无品贝斯",
        "击弦贝斯 1",
        "击弦贝斯 2",
        "合成贝斯 1",
        "合成贝斯 2",
        "小提琴",
        "中提琴",
        "大提琴",
        "低音提琴",
        "颤音弦乐",
        "拨奏弦乐",
        "竖琴",
        "定音鼓",
        "弦乐合奏 1",
        "弦乐合奏 2",
        "合成弦乐 1",
        "合成弦乐 2",
        "人声合唱 啊",
        "人声合唱 呜",
        "合成人声",
        "管弦乐冲击",
        "小号",
        "长号",
        "大号",
        "弱音小号",
        "圆号",
        "铜管合奏",
        "合成铜管 1",
        "合成铜管 2",
        "高音萨克斯",
        "中音萨克斯",
        "次中音萨克斯",
        "上低音萨克斯",
        "双簧管",
        "英国管",
        "巴松管",
        "单簧管",
        "短笛",
        "长笛",
        "竖笛",
        "排箫",
        "吹瓶音",
        "尺八",
        "口哨",
        "陶笛",
        "方波主音",
        "锯齿主音",
        "汽笛主音",
        "吹奏主音",
        "合成弦主音",
        "人声主音",
        "五度主音",
        "贝斯加主音",
        "新世纪铺底",
        "温暖铺底",
        "复合合成铺底",
        "合唱铺底",
        "弓弦铺底",
        "金属铺底",
        "光环铺底",
        "扫频铺底",
        "雨声效果",
        "电影配乐效果",
        "水晶效果",
        "氛围效果",
        "明亮效果",
        "精灵效果",
        "回声效果",
        "科幻效果",
        "西塔琴",
        "班卓琴",
        "三味线",
        "古筝",
        "卡林巴",
        "风笛",
        "民间提琴",
        "唢呐",
        "铃铛",
        "阿哥哥鼓",
        "钢鼓",
        "木鱼",
        "太鼓",
        "旋律鼓",
        "合成鼓",
        "反向镲",
        "吉他滑弦噪声",
        "呼吸噪声",
        "海浪声",
        "鸟鸣",
        "电话铃声",
        "直升机",
        "掌声",
        "枪声"
    };
}
    
