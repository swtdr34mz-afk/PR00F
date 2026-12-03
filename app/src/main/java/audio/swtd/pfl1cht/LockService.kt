package audio.swtd.pfl1cht

import android.accessibilityservice.AccessibilityService
import android.content.Intent
import android.os.Handler
import android.os.Looper
import android.os.PowerManager
import android.os.SystemClock
import android.view.accessibility.AccessibilityEvent
import android.view.inputmethod.InputMethodManager

/** Merkt, welche App gerade vorne ist, und schiebt bei aktiver Sperre den Sperrbildschirm davor. */
class LockService : AccessibilityService() {
    private val handler = Handler(Looper.getMainLooper())
    private var lastPkg = ""
    private var lastLaunch = 0L

    private val tick = object : Runnable {
        override fun run() { check(lastPkg); handler.postDelayed(this, 15_000) }
    }

    override fun onServiceConnected() { handler.post(tick) }
    override fun onDestroy() { handler.removeCallbacks(tick); super.onDestroy() }
    override fun onInterrupt() {}

    override fun onAccessibilityEvent(e: AccessibilityEvent) {
        if (e.eventType != AccessibilityEvent.TYPE_WINDOW_STATE_CHANGED) return
        val pkg = e.packageName?.toString() ?: return
        if (pkg in keyboards()) return // Tastatur zählt nicht als App-Wechsel
        lastPkg = pkg
        check(pkg)
    }

    private fun keyboards(): Set<String> =
        (getSystemService(INPUT_METHOD_SERVICE) as InputMethodManager).enabledInputMethodList.map { it.packageName }.toSet()

    private fun allowed(pkg: String, p: Prefs): Boolean {
        if (pkg == packageName || pkg == "com.android.systemui" || pkg == "android") return true
        if (pkg.contains("dialer") || pkg.contains("incallui") || pkg == "com.android.phone" || pkg == "com.android.server.telecom") return true
        if (pkg == p.camPkg && System.currentTimeMillis() < p.camUntil) return true
        return false
    }

    private fun check(pkg: String) {
        if (pkg.isEmpty()) return
        if (!(getSystemService(POWER_SERVICE) as PowerManager).isInteractive) return
        val p = Prefs(this)
        if (!p.locked || allowed(pkg, p)) return
        val now = SystemClock.elapsedRealtime()
        if (now - lastLaunch < 500) return
        lastLaunch = now
        startActivity(Intent(this, LockActivity::class.java)
            .addFlags(Intent.FLAG_ACTIVITY_NEW_TASK or Intent.FLAG_ACTIVITY_SINGLE_TOP))
    }
}
