package audio.swtd.pfl1cht

import android.app.Activity
import android.content.ClipData
import android.content.Intent
import android.os.Bundle
import android.os.Handler
import android.os.Looper
import android.provider.MediaStore
import android.view.Gravity
import android.widget.LinearLayout
import android.widget.Toast
import kotlin.concurrent.thread

class LockActivity : Activity() {
    private lateinit var p: Prefs
    private var photoTask = -1
    private val status = mutableMapOf<Int, Pair<Int, String>>() // Aufgabe -> (Farbe, Text)

    override fun onCreate(b: Bundle?) {
        super.onCreate(b)
        p = Prefs(this)
        window.statusBarColor = BG
        window.navigationBarColor = BG
        photoTask = b?.getInt("photoTask", -1) ?: -1
    }

    override fun onSaveInstanceState(out: Bundle) { super.onSaveInstanceState(out); out.putInt("photoTask", photoTask) }

    override fun onResume() {
        super.onResume()
        if (!p.locked) { finish(); return }
        render()
    }

    @Deprecated("Zurück bleibt auf dem Sperrbildschirm")
    override fun onBackPressed() { /* nichts */ }

    private fun render() {
        val col = column()
        col.add(label("PFL1CHT", 30f, CYAN, true), 0)
        col.add(label("Erst die Pflicht, dann das Handy.", 16f, DIM), 4)

        if (p.tasks.isNotEmpty()) renderTasks(col)
        if (p.quizOn && p.allTasksDone()) renderQuiz(col)
        else if (p.quizOn) col.add(label("Danach kommt noch ein Lernquiz (${p.needed} richtige Antworten).", 15f, DIM), 16)

        if (p.allTasksDone() && p.quizDone()) {
            col.add(label("Alles erledigt! 🎉", 26f, GREEN, true), 24)
            val frei = if (p.freeMinutes > 0) "${p.freeMinutes} Minuten" else "den Rest des Tages"
            col.add(btn("Handy freigeben ($frei)") { p.unlock(); finish() }, 12)
        }

        val row = LinearLayout(this).apply { orientation = LinearLayout.HORIZONTAL; gravity = Gravity.CENTER }
        row.addView(btn("Notruf", false) { startActivity(Intent(Intent.ACTION_DIAL)) },
            LinearLayout.LayoutParams(0, LinearLayout.LayoutParams.WRAP_CONTENT, 1f).apply { marginEnd = dp(8) })
        row.addView(btn("PIN", false) { pinUnlock() },
            LinearLayout.LayoutParams(0, LinearLayout.LayoutParams.WRAP_CONTENT, 1f).apply { marginStart = dp(8) })
        col.add(row, 40)
        setContentView(scroll(col))
    }

    private fun renderTasks(col: LinearLayout) {
        col.add(label("Aufgaben", 20f, TEXT, true), 24)
        val ai = p.aiCheck && p.apiKey.isNotBlank()
        p.tasks.forEachIndexed { i, t ->
            val c = col.add(card(), 10)
            c.add(label(t, 19f, TEXT, true), 0)
            if ("$i" in p.done) {
                c.add(label("✅ erledigt", 16f, GREEN), 6)
            } else {
                status[i]?.let { (color, msg) -> c.add(label(msg, 15f, color), 6) }
                if (ai) c.add(btn("📷 Beweisfoto machen") { takePhoto(i) }, 10)
                else c.add(btn("Erledigt") { p.done = p.done + "$i"; render() }, 10)
            }
        }
    }

    private fun takePhoto(i: Int) {
        val f = PhotoProvider.file(cacheDir)
        f.delete() // altes Foto darf nicht wiederverwendet werden
        val intent = Intent(MediaStore.ACTION_IMAGE_CAPTURE)
            .putExtra(MediaStore.EXTRA_OUTPUT, PhotoProvider.URI)
            .addFlags(Intent.FLAG_GRANT_WRITE_URI_PERMISSION or Intent.FLAG_GRANT_READ_URI_PERMISSION)
        intent.clipData = ClipData.newRawUri("", PhotoProvider.URI)
        val cam = intent.resolveActivity(packageManager)
        if (cam == null) { Toast.makeText(this, "Keine Kamera-App gefunden", Toast.LENGTH_LONG).show(); return }
        p.camPkg = cam.packageName
        p.camUntil = System.currentTimeMillis() + 3 * 60_000
        photoTask = i
        startActivityForResult(intent, 42)
    }

    @Deprecated("Einfacher Kamera-Rückruf")
    override fun onActivityResult(req: Int, res: Int, data: Intent?) {
        super.onActivityResult(req, res, data)
        p.camUntil = 0
        if (req != 42) return
        val i = photoTask
        val f = PhotoProvider.file(cacheDir)
        if (res != RESULT_OK || i < 0 || !f.exists() || f.length() == 0L) return
        val task = p.tasks.getOrNull(i) ?: return
        status[i] = DIM to "🤖 KI prüft das Foto …"
        render()
        thread {
            val result = runCatching {
                val jpeg = Ai.shrink(f) ?: error("Foto konnte nicht gelesen werden")
                Ai.check(p.apiKey, p.model, task, jpeg)
            }.getOrElse { false to "Fehler: ${it.message}" }
            f.delete()
            runOnUiThread {
                if (result.first) { p.done = p.done + "$i"; status.remove(i) }
                else status[i] = RED to "❌ ${result.second}"
                render()
            }
        }
    }

    private fun renderQuiz(col: LinearLayout) {
        if (p.progress >= p.needed) return
        col.add(label("Lernquiz  ⭐ ${p.progress} / ${p.needed}", 20f, TEXT, true), 24)
        val q = Quiz.next(p.quizType, p.mathMax)
        val c = col.add(card(), 10)
        c.add(label(q.prompt, 18f, DIM), 0)
        c.add(label(q.big, 52f, TEXT, true).apply { gravity = Gravity.CENTER }, 8)
        val feedback = c.add(label("", 18f, TEXT, true).apply { gravity = Gravity.CENTER }, 8)
        q.answers.forEach { a ->
            c.add(btn(a) {
                if (a == q.correct) {
                    p.progress = p.progress + 1
                    feedback.setTextColor(GREEN); feedback.text = "Richtig! 🎉"
                    Handler(Looper.getMainLooper()).postDelayed({ render() }, 700)
                } else {
                    feedback.setTextColor(RED); feedback.text = "Fast! Probier nochmal."
                }
            }.apply { textSize = 26f }, 10)
        }
    }

    private fun pinUnlock() {
        askPin("PIN eingeben") { pin ->
            if (pin == null) return@askPin
            if (pin == p.pin) { p.unlock(); finish() }
            else Toast.makeText(this, "Falsche PIN", Toast.LENGTH_SHORT).show()
        }
    }
}
