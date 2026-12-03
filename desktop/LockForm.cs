using QRCoder;
using System.Text.Json;
using static Pr00f.Theme;

namespace Pr00f;

/// Der Sperrbildschirm. Modus "pc": ganzer PC, immer im Vordergrund.
/// Modus "apps" (DAWN0): erscheint nur, wenn eine gesperrte App (z. B. die DAW) vorne ist.
public class LockForm : Form
{
    readonly Config cfg;
    readonly PhoneServer server;
    readonly Action onUnlocked;
    readonly bool wholePc;
    readonly object gate = new();
    readonly HashSet<int> done = new();
    readonly Dictionary<int, (Color c, string t)> status = new();
    readonly FlowLayoutPanel taskPanel;
    readonly Panel content;
    readonly TextBox pinBox;
    readonly Button unlockBtn;
    readonly List<Form> covers = new();
    readonly System.Windows.Forms.Timer guard = new() { Interval = 400 };
    bool allowClose;

    bool UseAi => cfg.AiCheck && cfg.ApiKey.Trim() != "";
    int S(int v) => (int)(v * DeviceDpi / 96f);

    public LockForm(Config cfg, PhoneServer server, Action onUnlocked)
    {
        this.cfg = cfg; this.server = server; this.onUnlocked = onUnlocked;
        wholePc = cfg.Mode != "apps";
        Text = "PR00F";
        Icon = AppIcon();
        FormBorderStyle = FormBorderStyle.None;
        StartPosition = FormStartPosition.Manual;
        Bounds = Screen.PrimaryScreen!.Bounds;
        TopMost = true;
        ShowInTaskbar = false;
        BackColor = Bg;
        ForeColor = Theme.Text;

        content = new Panel { Size = new Size(S(1000), S(700)), BackColor = Bg };
        Controls.Add(content);
        Resize += (_, _) => Center();

        var title = L("PR00F", 40, Cyan, true); title.Location = new Point(0, 0);
        var sub = L(wholePc ? "Show me first.  Erst die Aufgaben, dann der PC." : "DAWN0.  Erst die Aufgaben, dann die Musik.", 15, Dim);
        sub.Location = new Point(S(6), S(80));
        taskPanel = new FlowLayoutPanel
        {
            Location = new Point(0, S(140)), Size = new Size(S(580), S(450)),
            FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true
        };
        content.Controls.AddRange(new Control[] { title, sub, taskPanel });

        if (UseAi)
        {
            server.NewToken();
            string url = $"http://{PhoneServer.LocalIp()}:{cfg.Port}/{server.Token}";
            var png = new PngByteQRCode(new QRCodeGenerator().CreateQrCode(url, QRCodeGenerator.ECCLevel.M)).GetGraphic(10);
            var qr = new PictureBox
            {
                Location = new Point(S(640), S(140)), Size = new Size(S(320), S(320)),
                SizeMode = PictureBoxSizeMode.Zoom, BackColor = Color.White,
                Image = Image.FromStream(new MemoryStream(png))
            };
            var hint = L("Mit der Handy-Kamera scannen und für jede Aufgabe ein Beweisfoto machen. Handy und PC müssen im selben WLAN sein.", 11, Dim, false, S(330));
            hint.Location = new Point(S(640), S(470));
            var urlLabel = L(url, 9, Dim, false, S(340));
            urlLabel.Location = new Point(S(640), S(545));
            content.Controls.AddRange(new Control[] { qr, hint, urlLabel });
            server.StateJson = StateJson;
            server.OnPhoto = HandlePhoto;
        }

        pinBox = new TextBox
        {
            Location = new Point(0, S(630)), Width = S(150), UseSystemPasswordChar = true,
            Font = new Font("Segoe UI", 14), PlaceholderText = "PIN", BackColor = Card, ForeColor = Theme.Text, BorderStyle = BorderStyle.FixedSingle
        };
        pinBox.KeyDown += (_, e) => { if (e.KeyCode == Keys.Enter) { e.SuppressKeyPress = true; TryPin(); } };
        var pinBtn = B("Notfall-Freigabe", false);
        pinBtn.Location = new Point(S(160), S(624));
        pinBtn.Click += (_, _) => TryPin();
        unlockBtn = B("PC freigeben", true);
        unlockBtn.Location = new Point(S(640), S(612));
        unlockBtn.Visible = false;
        unlockBtn.Click += (_, _) => { cfg.Unlock(); Finish(); };
        content.Controls.AddRange(new Control[] { pinBox, pinBtn, unlockBtn });

        FormClosing += (_, e) => { if (!allowClose && e.CloseReason == CloseReason.UserClosing) e.Cancel = true; };
        guard.Tick += (_, _) => Guard();
        Shown += (_, _) =>
        {
            Center();
            RenderTasks();
            if (wholePc)
            {
                foreach (var scr in Screen.AllScreens.Where(x => !x.Primary))
                {
                    var f = new Form
                    {
                        FormBorderStyle = FormBorderStyle.None, StartPosition = FormStartPosition.Manual,
                        Bounds = scr.Bounds, BackColor = Bg, TopMost = true, ShowInTaskbar = false
                    };
                    f.FormClosing += (_, e) => { if (!allowClose && e.CloseReason == CloseReason.UserClosing) e.Cancel = true; };
                    f.Show();
                    covers.Add(f);
                }
                KeyHook.On();
                guard.Start();
            }
        };
    }

    /// Startet die Sperre: ganzer PC sofort, DAWN0 erst, wenn eine gesperrte App nach vorne kommt.
    public void Begin()
    {
        if (wholePc) Show();
        else guard.Start();
    }

    void Center() => content.Location = new Point(Math.Max(0, (ClientSize.Width - content.Width) / 2), Math.Max(0, (ClientSize.Height - content.Height) / 2));

    /// Hält das Fenster vorne. Im DAWN0-Modus nur, solange eine gesperrte App vorne ist.
    void Guard()
    {
        if (wholePc)
        {
            TopMost = true;
            foreach (var f in covers) f.TopMost = true;
            if (ActiveForm == null) Activate();
            return;
        }
        var fg = Native.ForegroundProcess();
        if (fg != "" && cfg.IsBlockedApp(fg))
        {
            if (!Visible) Show();
            TopMost = true;
            Activate();
        }
        else if (fg != "" && Visible && ActiveForm == null)
        {
            Hide(); // andere App gewählt – Sperre ausblenden, die DAW bleibt trotzdem gesperrt
        }
    }

    void RenderTasks()
    {
        taskPanel.SuspendLayout();
        taskPanel.Controls.Clear();
        var tasks = cfg.Tasks;
        if (tasks.Count == 0) taskPanel.Controls.Add(L("Keine Aufgaben eingestellt.", 15, Dim));
        lock (gate)
        {
            for (int i = 0; i < tasks.Count; i++)
            {
                int idx = i;
                var card = new FlowLayoutPanel
                {
                    FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoSize = true,
                    AutoSizeMode = AutoSizeMode.GrowAndShrink, BackColor = Card, Padding = new Padding(S(14)),
                    Margin = new Padding(0, 0, 0, S(10)), MinimumSize = new Size(S(550), 0)
                };
                card.Controls.Add(L(tasks[i], 15, Theme.Text, true, S(520)));
                if (done.Contains(i)) card.Controls.Add(L("✅ erledigt", 12, Green));
                else
                {
                    if (status.TryGetValue(i, out var st)) card.Controls.Add(L(st.t, 11, st.c, false, S(520)));
                    if (UseAi) card.Controls.Add(L("📷 Beweisfoto mit dem Handy machen", 11, Dim));
                    else
                    {
                        var b = B("Erledigt", true);
                        b.Click += (_, _) => { lock (gate) done.Add(idx); RenderTasks(); };
                        card.Controls.Add(b);
                    }
                }
                taskPanel.Controls.Add(card);
            }
        }
        bool all = AllDone();
        unlockBtn.Text = (wholePc ? "PC" : "DAW") + " freigeben (" + (cfg.FreeMinutes > 0 ? cfg.FreeMinutes + " Min)" : "bis Mitternacht)");
        unlockBtn.Visible = all;
        taskPanel.ResumeLayout();
    }

    bool AllDone() { lock (gate) return Enumerable.Range(0, cfg.Tasks.Count).All(done.Contains); }

    string StateJson()
    {
        lock (gate)
            return JsonSerializer.Serialize(cfg.Tasks.Select((t, i) => new
            {
                name = t,
                done = done.Contains(i),
                msg = status.TryGetValue(i, out var s) ? s.t : ""
            }));
    }

    async Task<(bool ok, string reason)> HandlePhoto(int i, byte[] jpeg)
    {
        lock (gate)
        {
            if (i < 0 || i >= cfg.Tasks.Count || done.Contains(i)) return (false, "Diese Aufgabe gibt es nicht oder sie ist schon erledigt.");
            status[i] = (Dim, "🤖 KI prüft das Foto …");
        }
        if (IsHandleCreated) BeginInvoke((Action)RenderTasks);
        (bool ok, string reason) r;
        try { r = await Ai.Check(cfg.ApiKey.Trim(), cfg.Model, cfg.Tasks[i], jpeg); }
        catch (Exception ex) { r = (false, "Fehler: " + ex.Message); }
        lock (gate)
        {
            if (r.ok) { done.Add(i); status.Remove(i); }
            else status[i] = (Red, "❌ " + r.reason);
        }
        if (IsHandleCreated) BeginInvoke((Action)RenderTasks);
        return r;
    }

    void TryPin()
    {
        if (cfg.CheckPin(pinBox.Text)) { cfg.Unlock(); Finish(); }
        else { pinBox.Clear(); pinBox.PlaceholderText = "Falsche PIN"; }
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing)
        {
            guard.Stop(); guard.Dispose();
            KeyHook.Off();
            server.ClearToken();
            allowClose = true;
            foreach (var f in covers) f.Dispose();
        }
        base.Dispose(disposing);
    }

    void Finish()
    {
        allowClose = true;
        guard.Stop();
        KeyHook.Off();
        server.ClearToken();
        server.StateJson = () => "[]";
        server.OnPhoto = (_, _) => Task.FromResult((false, ""));
        foreach (var f in covers) f.Close();
        Close();
        onUnlocked();
    }
}
