using Microsoft.Win32;
using static Pr00f.Theme;

namespace Pr00f;

public class SettingsForm : Form
{
    public bool LockAfter { get; private set; }

    public SettingsForm(Config cfg)
    {
        bool first = cfg.PinHash == "";
        int S(int v) => (int)(v * DeviceDpi / 96f);
        int W = S(470);
        Text = "PR00F – Einstellungen";
        Icon = AppIcon();
        StartPosition = FormStartPosition.CenterScreen;
        BackColor = Bg; ForeColor = Theme.Text;
        Font = new Font("Segoe UI", 10);
        ClientSize = new Size(S(530), S(780));
        FormBorderStyle = FormBorderStyle.FixedDialog;
        MaximizeBox = false;

        var f = new FlowLayoutPanel { Dock = DockStyle.Fill, FlowDirection = FlowDirection.TopDown, WrapContents = false, AutoScroll = true, Padding = new Padding(S(18)) };
        Controls.Add(f);

        Label H(string s) => new() { Text = s, AutoSize = true, Font = new Font("Segoe UI", 12, FontStyle.Bold), ForeColor = Cyan, Margin = new Padding(0, S(16), 0, S(4)) };
        Label D(string s) => new() { Text = s, AutoSize = true, MaximumSize = new Size(W, 0), ForeColor = Dim, Margin = new Padding(0, S(2), 0, S(4)) };
        TextBox T(string v, bool multi = false, bool secret = false) => new()
        {
            Text = v, Width = W, Multiline = multi, Height = multi ? S(110) : S(28), ScrollBars = multi ? ScrollBars.Vertical : ScrollBars.None,
            UseSystemPasswordChar = secret, BackColor = Card, ForeColor = Theme.Text, BorderStyle = BorderStyle.FixedSingle
        };
        CheckBox C(string s, bool v) => new() { Text = s, Checked = v, AutoSize = true, ForeColor = Theme.Text, Margin = new Padding(0, S(6), 0, S(2)) };
        NumericUpDown N(int v, int max) => new() { Minimum = 0, Maximum = max, Value = Math.Clamp(v, 0, max), Width = S(120), BackColor = Card, ForeColor = Theme.Text };

        f.Controls.Add(new Label { Text = "PR00F", AutoSize = true, Font = new Font("Segoe UI", 24, FontStyle.Bold), ForeColor = Cyan });
        f.Controls.Add(D("Show me first. Version " + Application.ProductVersion.Split('+')[0]));

        var enabled = C("Sperre aktiv", cfg.Enabled);
        f.Controls.Add(enabled);

        f.Controls.Add(H("Was wird gesperrt?"));
        var modePc = new RadioButton { Text = "Der ganze PC", Checked = cfg.Mode != "apps", AutoSize = true, ForeColor = Theme.Text };
        var modeApps = new RadioButton { Text = "Nur bestimmte Programme (DAWN0)", Checked = cfg.Mode == "apps", AutoSize = true, ForeColor = Theme.Text };
        f.Controls.Add(modePc); f.Controls.Add(modeApps);
        var apps = T(string.Join("\r\n", cfg.Apps), multi: true);
        f.Controls.Add(D("Programme, eins pro Zeile (Anfang des Programmnamens, wie im Task-Manager unter „Details“):"));
        f.Controls.Add(apps);
        void Sync() => apps.Enabled = modeApps.Checked;
        modeApps.CheckedChanged += (_, _) => Sync(); Sync();

        f.Controls.Add(H("Aufgaben (eine pro Zeile)"));
        var tasks = T(string.Join("\r\n", cfg.Tasks), multi: true);
        f.Controls.Add(tasks);

        f.Controls.Add(H("KI-Beweisfoto"));
        var ai = C("Beweisfoto mit KI prüfen (ChatGPT)", cfg.AiCheck);
        f.Controls.Add(ai);
        f.Controls.Add(D("OpenAI-API-Schlüssel (platform.openai.com → API keys). Ohne Schlüssel hakt man die Aufgaben am PC selbst ab."));
        var key = T(cfg.ApiKey, secret: true); f.Controls.Add(key);
        f.Controls.Add(D("Modell"));
        var model = T(cfg.Model); f.Controls.Add(model);
        f.Controls.Add(D("Port für das Handy (Änderung wirkt nach Neustart von PR00F)"));
        var port = N(cfg.Port, 65535); port.Minimum = 1024; f.Controls.Add(port);

        f.Controls.Add(H("Freie Zeit nach Erledigung"));
        f.Controls.Add(D("Minuten (0 = bis Mitternacht). Danach wird wieder gesperrt."));
        var free = N(cfg.FreeMinutes, 24 * 60); f.Controls.Add(free);

        var auto = C("Mit Windows starten", cfg.Autostart);
        f.Controls.Add(auto);

        f.Controls.Add(H(first ? "PIN festlegen (mindestens 4 Ziffern)" : "PIN ändern (leer lassen = bleibt)"));
        var pin1 = T("", secret: true); var pin2 = T("", secret: true);
        pin1.PlaceholderText = "PIN"; pin2.PlaceholderText = "PIN wiederholen";
        f.Controls.Add(pin1); f.Controls.Add(pin2);

        bool Save()
        {
            if (pin1.Text != "" || first)
            {
                if (pin1.Text.Length < 4 || !pin1.Text.All(char.IsDigit)) { MessageBox.Show("Die PIN braucht mindestens 4 Ziffern.", "PR00F"); return false; }
                if (pin1.Text != pin2.Text) { MessageBox.Show("Die beiden PINs sind nicht gleich.", "PR00F"); return false; }
                cfg.PinHash = Config.Hash(pin1.Text);
            }
            var lines = (string s) => s.Split(new[] { "\r\n", "\n" }, StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries).ToList();
            cfg.Enabled = enabled.Checked;
            cfg.Mode = modeApps.Checked ? "apps" : "pc";
            cfg.Apps = lines(apps.Text);
            cfg.Tasks = lines(tasks.Text);
            cfg.AiCheck = ai.Checked;
            cfg.ApiKey = key.Text.Trim();
            cfg.Model = model.Text.Trim() == "" ? "gpt-4o-mini" : model.Text.Trim();
            cfg.Port = (int)port.Value;
            cfg.FreeMinutes = (int)free.Value;
            cfg.Autostart = auto.Checked;
            cfg.Save();
            try
            {
                using var k = Registry.CurrentUser.CreateSubKey(@"Software\Microsoft\Windows\CurrentVersion\Run");
                if (cfg.Autostart) k.SetValue("PR00F", $"\"{Environment.ProcessPath}\"");
                else k.DeleteValue("PR00F", false);
            }
            catch { }
            return true;
        }

        var save = B("Speichern", true);
        save.Margin = new Padding(0, S(20), 0, S(6));
        save.Click += (_, _) => { if (Save()) { DialogResult = DialogResult.OK; Close(); } };
        var saveLock = B("Speichern & jetzt sperren", false);
        saveLock.Click += (_, _) => { if (Save()) { LockAfter = true; DialogResult = DialogResult.OK; Close(); } };
        f.Controls.Add(save); f.Controls.Add(saveLock);
        f.Controls.Add(D("Hinweis: Wer die PIN kennt, kann jederzeit freigeben. Strg+Alt+Entf lässt sich unter Windows nicht sperren."));
    }
}

/// Kleines PIN-Fenster für Einstellungen und Beenden.
static class PinDialog
{
    public static string? Ask(string title)
    {
        using var f = new Form
        {
            Text = "PR00F", Icon = AppIcon(), StartPosition = FormStartPosition.CenterScreen, FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false, MinimizeBox = false, BackColor = Bg, ForeColor = Theme.Text, Font = new Font("Segoe UI", 11),
            AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, Padding = new Padding(16), TopMost = true
        };
        var p = new FlowLayoutPanel { FlowDirection = FlowDirection.TopDown, AutoSize = true, WrapContents = false };
        var box = new TextBox { Width = 220, UseSystemPasswordChar = true, BackColor = Card, ForeColor = Theme.Text, BorderStyle = BorderStyle.FixedSingle };
        var ok = B("OK", true);
        ok.Click += (_, _) => { f.DialogResult = DialogResult.OK; f.Close(); };
        f.AcceptButton = ok;
        p.Controls.Add(new Label { Text = title, AutoSize = true });
        p.Controls.Add(box); p.Controls.Add(ok);
        f.Controls.Add(p);
        return f.ShowDialog() == DialogResult.OK ? box.Text : null;
    }
}
