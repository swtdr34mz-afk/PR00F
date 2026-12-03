package audio.swtd.pfl1cht

import android.content.Context
import java.util.Calendar

class Prefs(c: Context) {
    private val sp = c.getSharedPreferences("pfl1cht", Context.MODE_PRIVATE)
    private fun ed() = sp.edit()

    var enabled: Boolean get() = sp.getBoolean("enabled", false); set(v) { ed().putBoolean("enabled", v).apply() }
    var pin: String get() = sp.getString("pin", "")!!; set(v) { ed().putString("pin", v).apply() }
    var tasks: List<String>
        get() = sp.getString("tasks", "")!!.lines().map { it.trim() }.filter { it.isNotEmpty() }
        set(v) { ed().putString("tasks", v.joinToString("\n")).apply() }
    var done: Set<String> get() = sp.getStringSet("done", emptySet())!!.toSet(); set(v) { ed().putStringSet("done", v).apply() }
    var aiCheck: Boolean get() = sp.getBoolean("ai", true); set(v) { ed().putBoolean("ai", v).apply() }
    var apiKey: String get() = sp.getString("key", "")!!; set(v) { ed().putString("key", v).apply() }
    var model: String get() = sp.getString("model", "gpt-4o-mini")!!; set(v) { ed().putString("model", v).apply() }
    var quizOn: Boolean get() = sp.getBoolean("quiz", false); set(v) { ed().putBoolean("quiz", v).apply() }
    var quizType: String get() = sp.getString("qtype", "mix")!!; set(v) { ed().putString("qtype", v).apply() }
    var mathMax: Int get() = sp.getInt("max", 10); set(v) { ed().putInt("max", v).apply() }
    var needed: Int get() = sp.getInt("needed", 5); set(v) { ed().putInt("needed", v).apply() }
    var progress: Int get() = sp.getInt("progress", 0); set(v) { ed().putInt("progress", v).apply() }
    var freeMinutes: Int get() = sp.getInt("free", 60); set(v) { ed().putInt("free", v).apply() }
    var unlockedUntil: Long get() = sp.getLong("until", 0); set(v) { ed().putLong("until", v).apply() }
    var passUntil: Long get() = sp.getLong("pass", 0); set(v) { ed().putLong("pass", v).apply() }
    var camPkg: String get() = sp.getString("campkg", "")!!; set(v) { ed().putString("campkg", v).apply() }
    var camUntil: Long get() = sp.getLong("camuntil", 0); set(v) { ed().putLong("camuntil", v).apply() }

    val locked: Boolean
        get() {
            val now = System.currentTimeMillis()
            return enabled && now >= unlockedUntil && now >= passUntil
        }

    fun allTasksDone() = tasks.indices.all { "$it" in done }
    fun quizDone() = !quizOn || progress >= needed

    fun unlock() {
        val now = System.currentTimeMillis()
        unlockedUntil = if (freeMinutes > 0) now + freeMinutes * 60_000L else Calendar.getInstance().apply {
            add(Calendar.DAY_OF_YEAR, 1); set(Calendar.HOUR_OF_DAY, 0); set(Calendar.MINUTE, 0)
            set(Calendar.SECOND, 0); set(Calendar.MILLISECOND, 0)
        }.timeInMillis
        done = emptySet(); progress = 0
    }

    fun lockNow() { unlockedUntil = 0; passUntil = 0 }
}
