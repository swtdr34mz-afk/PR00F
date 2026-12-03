using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using System.Security.Cryptography;
using System.Text;

namespace Pr00f;

/// Kleiner Webserver im WLAN: Das Handy öffnet die Seite über den QR-Code und schickt die Beweisfotos.
public class PhoneServer
{
    readonly TcpListener listener;
    public string Token { get; private set; } = "";
    public Func<string> StateJson = () => "[]";
    public Func<int, byte[], Task<(bool ok, string reason)>> OnPhoto = (_, _) => Task.FromResult((false, ""));

    public PhoneServer(int port) { listener = new TcpListener(IPAddress.Any, port); }

    public void Start() { listener.Start(); _ = Loop(); }
    public void NewToken() => Token = Convert.ToHexString(RandomNumberGenerator.GetBytes(8)).ToLowerInvariant();
    public void ClearToken() => Token = "";

    public static string LocalIp()
    {
        foreach (var ni in NetworkInterface.GetAllNetworkInterfaces())
        {
            if (ni.OperationalStatus != OperationalStatus.Up || ni.NetworkInterfaceType == NetworkInterfaceType.Loopback) continue;
            var props = ni.GetIPProperties();
            if (props.GatewayAddresses.Count == 0) continue;
            foreach (var a in props.UnicastAddresses)
                if (a.Address.AddressFamily == AddressFamily.InterNetwork) return a.Address.ToString();
        }
        return "127.0.0.1";
    }

    async Task Loop()
    {
        while (true)
        {
            TcpClient c;
            try { c = await listener.AcceptTcpClientAsync(); } catch { return; }
            _ = Handle(c);
        }
    }

    async Task Handle(TcpClient c)
    {
        using (c)
        {
            try
            {
                var s = c.GetStream();
                var head = new List<byte>();
                var one = new byte[1];
                while (head.Count < 16384)
                {
                    if (await s.ReadAsync(one) == 0) return;
                    head.Add(one[0]);
                    int k = head.Count;
                    if (k >= 4 && head[k - 4] == 13 && head[k - 3] == 10 && head[k - 2] == 13 && head[k - 1] == 10) break;
                }
                var lines = Encoding.ASCII.GetString(head.ToArray()).Split("\r\n");
                var first = lines[0].Split(' ');
                if (first.Length < 2) return;
                string method = first[0], path = first[1].Split('?')[0];
                int len = 0;
                foreach (var line in lines)
                    if (line.StartsWith("Content-Length:", StringComparison.OrdinalIgnoreCase))
                        int.TryParse(line[15..].Trim(), out len);
                if (len > 15_000_000) { await Send(s, 413, "text/plain", "Foto zu groß"); return; }
                var body = new byte[len];
                int got = 0;
                while (got < len) { int n = await s.ReadAsync(body.AsMemory(got, len - got)); if (n == 0) break; got += n; }

                var parts = path.Trim('/').Split('/');
                if (Token == "")
                { await Send(s, 200, "text/html; charset=utf-8", Page.Idle); return; }
                if (parts.Length == 0 || parts[0] != Token)
                { await Send(s, 404, "text/html; charset=utf-8", Page.Expired); return; }

                if (parts.Length == 1 && method == "GET")
                    await Send(s, 200, "text/html; charset=utf-8", Page.Main);
                else if (parts.Length == 2 && parts[1] == "state")
                    await Send(s, 200, "application/json", StateJson());
                else if (parts.Length == 3 && parts[1] == "photo" && method == "POST" && int.TryParse(parts[2], out int i))
                {
                    var (ok, reason) = await OnPhoto(i, body);
                    var json = System.Text.Json.JsonSerializer.Serialize(new { ok, reason });
                    await Send(s, 200, "application/json", json);
                }
                else await Send(s, 404, "text/plain", "Nicht gefunden");
            }
            catch { }
        }
    }

    static async Task Send(NetworkStream s, int code, string type, string text)
    {
        var body = Encoding.UTF8.GetBytes(text);
        var head = $"HTTP/1.1 {code} OK\r\nContent-Type: {type}\r\nContent-Length: {body.Length}\r\nCache-Control: no-store\r\nConnection: close\r\n\r\n";
        await s.WriteAsync(Encoding.ASCII.GetBytes(head));
        await s.WriteAsync(body);
    }
}

static class Page
{
    const string Style = "<meta name=viewport content='width=device-width,initial-scale=1'><style>body{background:#0B0F14;color:#E6EDF3;font-family:system-ui,sans-serif;margin:0;padding:24px}h1{color:#22D3EE;margin:0 0 4px}p{color:#8B98A5}.card{background:#151B23;border-radius:14px;padding:16px;margin:12px 0}.t{font-size:20px;font-weight:700}.m{margin-top:8px}.ok{color:#4ADE80}.no{color:#F87171}label.b{display:block;margin-top:12px;background:#22D3EE;color:#0B0F14;text-align:center;padding:14px;border-radius:14px;font-size:18px;font-weight:700}input{display:none}</style>";

    public static readonly string Idle = $"<!doctype html><html><head>{Style}</head><body><h1>PR00F</h1><p>Der PC ist gerade nicht gesperrt.</p></body></html>";
    public static readonly string Expired = $"<!doctype html><html><head>{Style}</head><body><h1>PR00F</h1><p>Dieser QR-Code ist abgelaufen. Scan den Code auf dem PC noch einmal.</p></body></html>";

    public static readonly string Main = "<!doctype html><html><head><meta charset=utf-8><title>PR00F</title>" + Style + """
</head><body><h1>PR00F</h1><p>Show me first. Mach für jede Aufgabe ein Beweisfoto.</p><div id=list></div>
<script>
const base = location.pathname.replace(/\/$/, '');
const msg = {};
async function load() {
  const tasks = await (await fetch(base + '/state')).json();
  const list = document.getElementById('list');
  list.innerHTML = '';
  tasks.forEach((t, i) => {
    const c = document.createElement('div'); c.className = 'card';
    const n = document.createElement('div'); n.className = 't'; n.textContent = t.name; c.appendChild(n);
    const m = document.createElement('div'); m.className = 'm';
    if (t.done) { m.className += ' ok'; m.textContent = '✅ erledigt'; c.appendChild(m); }
    else {
      const info = msg[i] || t.msg || '';
      if (info) { m.textContent = info; if (info.startsWith('❌')) m.className += ' no'; c.appendChild(m); }
      const l = document.createElement('label'); l.className = 'b'; l.textContent = '📷 Beweisfoto machen';
      const inp = document.createElement('input'); inp.type = 'file'; inp.accept = 'image/*'; inp.setAttribute('capture', 'environment');
      inp.onchange = () => { if (inp.files[0]) send(i, inp.files[0]); };
      l.appendChild(inp); c.appendChild(l);
    }
    list.appendChild(c);
  });
  if (tasks.length && tasks.every(t => t.done)) {
    const d = document.createElement('div'); d.className = 'card ok t'; d.textContent = 'Alles erledigt! 🎉 Du kannst den PC jetzt freigeben.'; list.appendChild(d);
  }
}
async function shrink(file) {
  const bmp = await createImageBitmap(file);
  const s = Math.min(1, 1024 / Math.max(bmp.width, bmp.height));
  const cv = document.createElement('canvas'); cv.width = Math.round(bmp.width * s); cv.height = Math.round(bmp.height * s);
  cv.getContext('2d').drawImage(bmp, 0, 0, cv.width, cv.height);
  return await new Promise(r => cv.toBlob(r, 'image/jpeg', 0.8));
}
async function send(i, file) {
  msg[i] = '🤖 KI prüft das Foto …'; load();
  try {
    const blob = await shrink(file);
    const r = await (await fetch(base + '/photo/' + i, { method: 'POST', body: blob })).json();
    msg[i] = r.ok ? '' : '❌ ' + r.reason;
  } catch (e) { msg[i] = '❌ Verbindung fehlgeschlagen'; }
  load();
}
load(); setInterval(load, 5000);
</script></body></html>
""";
}
