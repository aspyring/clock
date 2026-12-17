using System.Globalization;
using System.Text;
using System.Text.Json;

namespace ClockApp;

record SessionState(DateTime StartedAt);

static class Program
{
    [STAThread]
    static void Main()
    {
        ApplicationConfiguration.Initialize();
        Application.Run(new MainForm());
    }
}

class MainForm : Form
{
    static readonly string DataDir = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.MyDocuments), "clock");
    static readonly string CsvPath = Path.Combine(DataDir, "log.csv");
    static readonly string StatePath = Path.Combine(DataDir, "session.json");

    DateTime? startedAt;

    readonly Label dateLabel = new() { AutoSize = true, Font = new Font("Segoe UI", 11f) };
    readonly Label timerLabel = new() { AutoSize = true, Text = "00:00:00", Font = new Font("Consolas", 36f, FontStyle.Bold) };
    readonly Label statusLabel = new() { AutoSize = true, Font = new Font("Segoe UI", 10f) };
    readonly Label promptLabel = new() { AutoSize = true, Text = "What did you work on?", Margin = new Padding(3, 12, 3, 4) };
    readonly TextBox notesBox = new() { Multiline = true, Dock = DockStyle.Fill, ScrollBars = ScrollBars.Vertical };
    readonly Button clockInBtn = new() { Text = "Clock In", AutoSize = true, Padding = new Padding(8, 4, 8, 4) };
    readonly Button clockOutBtn = new() { Text = "Clock Out", AutoSize = true, Padding = new Padding(8, 4, 8, 4) };
    readonly Button resetBtn = new() { Text = "Reset", AutoSize = true, Padding = new Padding(8, 4, 8, 4) };
    readonly System.Windows.Forms.Timer ticker = new() { Interval = 500 };

    public MainForm()
    {
        Text = "clock in clock out";
        ClientSize = new Size(460, 440);
        MinimumSize = new Size(420, 400);
        StartPosition = FormStartPosition.CenterScreen;

        var buttons = new FlowLayoutPanel { AutoSize = true, Dock = DockStyle.Fill, Margin = new Padding(0, 12, 0, 0) };
        buttons.Controls.AddRange(new Control[] { clockInBtn, clockOutBtn, resetBtn });

        var layout = new TableLayoutPanel
        {
            Dock = DockStyle.Fill,
            Padding = new Padding(16),
            ColumnCount = 1,
            RowCount = 6
        };
        layout.ColumnStyles.Add(new ColumnStyle(SizeType.Percent, 100));
        for (int i = 0; i < 6; i++)
            layout.RowStyles.Add(i == 4 ? new RowStyle(SizeType.Percent, 100) : new RowStyle(SizeType.AutoSize));

        layout.Controls.Add(dateLabel, 0, 0);
        layout.Controls.Add(timerLabel, 0, 1);
        layout.Controls.Add(statusLabel, 0, 2);
        layout.Controls.Add(promptLabel, 0, 3);
        layout.Controls.Add(notesBox, 0, 4);
        layout.Controls.Add(buttons, 0, 5);
        Controls.Add(layout);

        clockInBtn.Click += (_, _) => ClockIn();
        clockOutBtn.Click += (_, _) => ClockOut();
        resetBtn.Click += (_, _) => Reset();
        ticker.Tick += (_, _) => Tick();

        LoadState(); 
        ApplyState();
        Tick();
        ticker.Start();
    }

    // actions

    void ClockIn()
    {
        startedAt = DateTime.Now;
        try
        {
            Directory.CreateDirectory(DataDir);
            File.WriteAllText(StatePath, JsonSerializer.Serialize(new SessionState(startedAt.Value)));
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show("Clocked in, but the session couldn't be saved to disk, so it won't survive closing the app.\n\n" + ex.Message,
                "Warning", MessageBoxButtons.OK, MessageBoxIcon.Warning);
        }
        ApplyState();
        notesBox.Focus();
    }

    void ClockOut()
    {
        if (startedAt is null) return;

        var notes = notesBox.Text.Trim();
        if (notes.Length == 0)
        {
            MessageBox.Show("Write what you did before clocking out.", "Description required",
                MessageBoxButtons.OK, MessageBoxIcon.Information);
            notesBox.Focus();
            return;
        }

        var start = startedAt.Value;
        var end = DateTime.Now;
        var duration = end - start;

        try
        {
            AppendCsv(start, end, duration, notes);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            MessageBox.Show("Couldn't write to the CSV (is it open in Excel?). You're still clocked in, so close it and try again.\n\n" + ex.Message,
                "Save failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return;
        }

        ClearSession();
        MessageBox.Show($"Logged {FormatSpan(duration)} on {start:yyyy-MM-dd}.", "Clocked out",
            MessageBoxButtons.OK, MessageBoxIcon.Information);
    }

    void Reset()
    {
        if (startedAt is null) return;

        var answer = MessageBox.Show(
            "Discard the current session? The timer and your notes will be cleared and nothing will be saved to the CSV.",
            "Reset session", MessageBoxButtons.YesNo, MessageBoxIcon.Warning,
            MessageBoxDefaultButton.Button2); // "No" is the default, so a stray Enter won't reset
        if (answer == DialogResult.Yes) ClearSession();
    }

    // states
    void ClearSession()
    {
        startedAt = null;
        try { if (File.Exists(StatePath)) File.Delete(StatePath); } catch (IOException) { }
        notesBox.Clear();
        ApplyState();
    }

    void LoadState()
    {
        try
        {
            if (!File.Exists(StatePath)) return;
            startedAt = JsonSerializer.Deserialize<SessionState>(File.ReadAllText(StatePath))?.StartedAt;
        }
        catch (Exception ex) when (ex is IOException or JsonException)
        {
            startedAt = null;
        }
    }

    void ApplyState()
    {
        bool on = startedAt.HasValue;
        clockInBtn.Enabled = !on;
        clockOutBtn.Enabled = on;
        resetBtn.Enabled = on;
        notesBox.Enabled = on;
        statusLabel.Text = on
            ? $"Clocked in since {startedAt!.Value:HH:mm:ss} ({startedAt.Value:yyyy-MM-dd})"
            : "Not clocked in";
        if (!on) timerLabel.Text = "00:00:00";
    }

    void Tick()
    {
        dateLabel.Text = DateTime.Now.ToString("dddd, d MMMM yyyy");
        if (startedAt.HasValue)
            timerLabel.Text = FormatSpan(DateTime.Now - startedAt.Value);
    }

    // csv
    static void AppendCsv(DateTime start, DateTime end, TimeSpan d, string notes)
    {
        Directory.CreateDirectory(DataDir);
        bool newFile = !File.Exists(CsvPath);

        using var writer = new StreamWriter(CsvPath, append: true, new UTF8Encoding(true));
        if (newFile)
            writer.WriteLine("Date,Clock In,Clock Out,Duration (HH:MM:SS),Duration (minutes),Description");

        writer.WriteLine(string.Join(",",
            start.ToString("yyyy-MM-dd"),
            start.ToString("HH:mm:ss"),
            end.ToString("HH:mm:ss"),
            FormatSpan(d),
            d.TotalMinutes.ToString("F1", CultureInfo.InvariantCulture),
            Quote(notes)));
    }

    static string Quote(string s)
    {
        var flat = s.Replace("\r", " ").Replace("\n", " ");
        return "\"" + flat.Replace("\"", "\"\"") + "\"";
    }

    static string FormatSpan(TimeSpan t) => $"{(int)t.TotalHours:00}:{t.Minutes:00}:{t.Seconds:00}";
}
