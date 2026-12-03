package audio.swtd.pfl1cht

import android.app.Activity
import android.content.ComponentName
import android.content.Intent
import android.net.Uri
import android.os.Build
import android.os.Bundle
import android.provider.Settings
import android.view.View
import android.widget.Toast

/** Einstellungen – nur mit PIN. */
class MainActivity : Activity() {
    private lateinit var p: Prefs
    private var authed = false
    private var asking = false

    override fun onCreate(b: Bundle?) {
        super.onCreate(b)
        p = Prefs(this)
        window.statusBarColor = BG
        window.navigationBarColor = BG
    }

    override fun onResume() {
        super.onResume()
        when {
            p.pin.isEmpty() -> setupPin()
            authed -> renderSettings()
            !asking -> {
                asking = true
                setContentView(scroll(column()))
                askPin("PIN für die Einstellungen") { pin ->
                    asking = false
                    if (pin == p.pin) { authed = true; renderSettings() }
                    else { if (pin != null) Toast.makeText(this, "Falsche PIN", Toast.LENGTH_SHORT).show(); finish() }
                }
            }
        }
    }

    private fun serviceOn(): Boolean {
        val s = Settings.Secure.getString(contentResolver, Settings.Secure.ENABLED_ACCESSIBILITY_SERVICES) ?: ""
        val me = ComponentName(this, LockService::class.java)
        return s.split(':').any { ComponentName.unflattenFromString(it) == me }
    }

    private fun setupPin() {
        val col = column()
        col.add(label("PFL1CHT", 30f, CYAN, true), 0)
        col.add(label("Erst die Pflicht, dann das Handy. Leg zuerst eine PIN fest (mindestens 4 Ziffern). Mit ihr kommst du in die Einstellungen und kannst das Handy im Notfall freigeben.", 16f, DIM), 8)
        val a = col.add(input("PIN", "", number = true), 20)
        val b = col.add(input("PIN wiederholen", "", number = true), 8)
        col.add(btn("PIN speichern") {
            val x = a.text.toString()
            when {
                x.length < 4 -> Toast.makeText(this, "Mindestens 4 Ziffern", Toast.LENGTH_SHORT).show()
                x != b.text.toString() -> Toast.makeText(this, "PINs sind nicht gleich", Toast.LENGTH_SHORT).show()
                else -> { p.pin = x; authed = true; renderSettings() }
            }
        }, 20)
        setContentView(scroll(col))
    }

    private fun renderSettings() {
        val col = column()
        col.add(label("PFL1CHT", 30f, CYAN, true), 0)
        col.add(label("Version ${packageManager.getPackageInfo(packageName, 0).versionName}", 13f, DIM), 2)

        // Dienst
        val svc = col.add(card(), 20)
        if (serviceOn()) svc.add(label("✅ Sperr-Dienst läuft", 17f, GREEN, true), 0)
        else {
            svc.add(label("⚠️ Sperr-Dienst ist aus", 17f, RED, true), 0)
            svc.add(label("Einmal einschalten: Bedienungshilfen → Installierte Apps → PFL1CHT Sperre → An.", 15f, DIM), 6)
            svc.add(btn("Bedienungshilfen öffnen") { openSystem(Intent(Settings.ACTION_ACCESSIBILITY_SETTINGS)) }, 10)
            if (Build.VERSION.SDK_INT >= 33) {
                svc.add(label("Schalter ausgegraut? Dann zuerst: App-Info → ⋮ (oben rechts) → „Eingeschränkte Einstellungen zulassen“.", 15f, DIM), 10)
                svc.add(btn("App-Info öffnen", false) {
                    openSystem(Intent(Settings.ACTION_APPLICATION_DETAILS_SETTINGS, Uri.parse("package:$packageName")))
                }, 8)
            }
        }

        val on = col.add(toggle("Sperre aktiv", p.enabled), 20)

        // Aufgaben
        col.add(label("Aufgaben (eine pro Zeile)", 20f, TEXT, true), 24)
        val tasks = col.add(input("z. B.\nSpülmaschine ausräumen\nZimmer aufräumen\nHausaufgaben fertig", p.tasks.joinToString("\n"), multi = true), 8)
        val ai = col.add(toggle("Beweisfoto mit KI prüfen (ChatGPT)", p.aiCheck), 14)
        val key = col.add(input("OpenAI-API-Schlüssel (sk-…)", p.apiKey, secret = true), 8)
        val model = col.add(input("Modell", p.model), 8)
        col.add(label("Ohne Schlüssel kann man die Aufgaben einfach abhaken. Den Schlüssel gibt es auf platform.openai.com → API keys. Jede Prüfung kostet etwa einen Bruchteil eines Cents.", 14f, DIM), 6)

        // Quiz
        col.add(label("Lernquiz (für Kinder)", 20f, TEXT, true), 24)
        val quiz = col.add(toggle("Lernquiz nach den Aufgaben", p.quizOn), 8)
        val quizBox = col.add(card(), 8)
        val qtype = quizBox.add(choice(listOf("math" to "Rechnen", "words" to "Wörter (der/die/das, Bilder)", "mix" to "Gemischt"), p.quizType), 0)
        quizBox.add(label("Zahlenraum", 16f, DIM), 10)
        val max = quizBox.add(choice(listOf("10" to "bis 10", "20" to "bis 20", "100" to "bis 100"), "${p.mathMax}"), 4)
        quizBox.add(label("Richtige Antworten bis zur Freigabe", 16f, DIM), 10)
        val needed = quizBox.add(input("5", "${p.needed}", number = true), 4)
        fun sync() { quizBox.visibility = if (quiz.isChecked) View.VISIBLE else View.GONE }
        quiz.setOnCheckedChangeListener { _, _ -> sync() }; sync()

        // Freie Zeit
        col.add(label("Freie Zeit nach Erledigung", 20f, TEXT, true), 24)
        val free = col.add(input("Minuten (0 = bis Mitternacht)", "${p.freeMinutes}", number = true), 8)
        col.add(label("Danach sperrt sich das Handy wieder und die Aufgaben beginnen von vorn.", 14f, DIM), 4)

        fun save() {
            p.enabled = on.isChecked
            p.tasks = tasks.text.toString().lines()
            p.aiCheck = ai.isChecked
            p.apiKey = key.text.toString().trim()
            p.model = model.text.toString().trim().ifEmpty { "gpt-4o-mini" }
            p.quizOn = quiz.isChecked
            p.quizType = qtype.picked().ifEmpty { "mix" }
            p.mathMax = max.picked().toIntOrNull() ?: 10
            p.needed = (needed.text.toString().toIntOrNull() ?: 5).coerceIn(1, 50)
            p.freeMinutes = (free.text.toString().toIntOrNull() ?: 60).coerceIn(0, 24 * 60)
        }

        col.add(btn("Speichern") { save(); Toast.makeText(this, "Gespeichert", Toast.LENGTH_SHORT).show() }, 28)
        col.add(btn("Speichern & jetzt sperren", false) {
            save()
            if (!serviceOn()) { Toast.makeText(this, "Erst den Sperr-Dienst einschalten", Toast.LENGTH_LONG).show(); return@btn }
            p.enabled = true; p.lockNow(); authed = false
            startActivity(Intent(this, LockActivity::class.java).addFlags(Intent.FLAG_ACTIVITY_NEW_TASK))
            finish()
        }, 10)
        col.add(btn("PIN ändern", false) { p.pin = ""; setupPin() }, 10)
        setContentView(scroll(col))
    }

    /** Systemeinstellungen öffnen – dafür 5 Minuten Sperre aussetzen. */
    private fun openSystem(i: Intent) {
        p.passUntil = System.currentTimeMillis() + 5 * 60_000
        startActivity(i)
    }
}
