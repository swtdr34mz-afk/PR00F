using static Pr00f.Theme;

namespace Pr00f;

static class Program
{
    [STAThread]
    static void Main()
    {
        using var mutex = new Mutex(true, "SWTD-PR00F", out bool first);
        if (!first) return;
        ApplicationConfiguration.Initialize();
        Application.Run(new App());
    }
}

/// Läuft im Hintergrund (Symbol neben der Uhr) und sperrt, sobald die freie Zeit vorbei ist.
class App : ApplicationContext
{
    readonly Config cfg = Config.Load();
    readonly PhoneServer server;
    readonly NotifyIcon tray;
    readonly System.Windows.Forms.Timer timer = new() { Interval = 5000 };
    LockForm? lockForm;

    public App()
    {
        server = new PhoneServer(cfg.Port);
        try { server.Start(); }
        catch (Exception ex) { MessageBox.Show($"Handy-Verbindung konnte nicht starten (Port {cfg.Port}): {ex.Message}", "PR00F"); }

        var menu = new ContextMenuStrip();
        menu.Items.Add("Einstellungen …", null, (_, _) => OpenSettings(false));
        menu.Items.Add("Jetzt sperren", null, (_, _) => LockNow());
        menu.Items.Add("Beenden …", null, (_, _) => Quit());
        tray = new NotifyIcon { Icon = AppIcon(), Text = "PR00F", Visible = true, ContextMenuStrip = menu };
        tray.DoubleClick += (_, _) => OpenSettings(false);

        timer.Tick += (_, _) => Tick();
        timer.Start();
        if (cfg.PinHash == "") OpenSettings(true);
        Tick();
    }

    void Tick()
    {
        if (cfg.Locked && cfg.PinHash != "" && lockForm == null)
        {
            lockForm = new LockForm(cfg, server, () => { lockForm?.Dispose(); lockForm = null; Tick(); });
            lockForm.Begin();
        }
        string t = !cfg.Enabled ? "PR00F – aus"
            : cfg.Locked ? (cfg.Mode == "apps" ? "PR00F – DAW gesperrt" : "PR00F – gesperrt")
            : $"PR00F – frei bis {cfg.UnlockedUntil:HH:mm}";
        tray.Text = t;
    }

    void OpenSettings(bool first)
    {
        if (lockForm != null && cfg.Mode != "apps") return;
        if (!first && !AskPin("PIN für die Einstellungen")) return;
        using var f = new SettingsForm(cfg);
        if (f.ShowDialog() == DialogResult.OK && f.LockAfter) { cfg.Enabled = true; LockNow(); }
        else if (first && cfg.PinHash == "") { tray.Visible = false; ExitThread(); }
        // Einstellungen geändert: offene Sperre neu aufbauen
        if (lockForm != null) { var old = lockForm; lockForm = null; old.Dispose(); }
        Tick();
    }

    void LockNow()
    {
        if (!cfg.Enabled || cfg.PinHash == "") { OpenSettings(cfg.PinHash == ""); return; }
        cfg.UnlockedUntil = DateTime.MinValue;
        cfg.Save();
        Tick();
    }

    void Quit()
    {
        if (!AskPin("PIN zum Beenden")) return;
        tray.Visible = false;
        KeyHook.Off();
        Environment.Exit(0);
    }

    bool AskPin(string title)
    {
        var pin = PinDialog.Ask(title);
        if (pin == null) return false;
        if (cfg.CheckPin(pin)) return true;
        MessageBox.Show("Falsche PIN", "PR00F");
        return false;
    }
}
