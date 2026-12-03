package audio.swtd.pfl1cht

import android.app.AlertDialog
import android.content.Context
import android.content.res.ColorStateList
import android.graphics.Typeface
import android.graphics.drawable.GradientDrawable
import android.text.InputType
import android.view.Gravity
import android.view.View
import android.view.ViewGroup.LayoutParams.MATCH_PARENT
import android.view.ViewGroup.LayoutParams.WRAP_CONTENT
import android.widget.*

const val BG = 0xFF0B0F14.toInt()
const val CARD = 0xFF151B23.toInt()
const val CYAN = 0xFF22D3EE.toInt()
const val TEXT = 0xFFE6EDF3.toInt()
const val DIM = 0xFF8B98A5.toInt()
const val RED = 0xFFF87171.toInt()
const val GREEN = 0xFF4ADE80.toInt()

fun Context.dp(v: Int) = (v * resources.displayMetrics.density).toInt()

fun Context.label(s: String, size: Float = 16f, color: Int = TEXT, bold: Boolean = false) = TextView(this).apply {
    text = s; textSize = size; setTextColor(color)
    if (bold) typeface = Typeface.DEFAULT_BOLD
}

fun Context.btn(s: String, filled: Boolean = true, onClick: () -> Unit) = Button(this).apply {
    text = s; isAllCaps = false; textSize = 18f
    setTextColor(if (filled) BG else CYAN)
    background = GradientDrawable().apply {
        cornerRadius = dp(14).toFloat()
        if (filled) setColor(CYAN) else { setColor(0); setStroke(dp(2), CYAN) }
    }
    setPadding(dp(16), dp(14), dp(16), dp(14))
    setOnClickListener { onClick() }
}

fun Context.card() = LinearLayout(this).apply {
    orientation = LinearLayout.VERTICAL
    setPadding(dp(16), dp(14), dp(16), dp(14))
    background = GradientDrawable().apply { cornerRadius = dp(14).toFloat(); setColor(CARD) }
}

fun Context.column() = LinearLayout(this).apply {
    orientation = LinearLayout.VERTICAL
    setPadding(dp(20), dp(28), dp(20), dp(28))
}

fun <T : View> LinearLayout.add(v: T, top: Int = 12): T {
    addView(v, LinearLayout.LayoutParams(MATCH_PARENT, WRAP_CONTENT).apply { topMargin = context.dp(top) })
    return v
}

fun Context.scroll(content: View) = ScrollView(this).apply {
    setBackgroundColor(BG); isFillViewport = true; addView(content)
}

fun Context.input(hint: String, value: String, multi: Boolean = false, number: Boolean = false, secret: Boolean = false) =
    EditText(this).apply {
        this.hint = hint; setText(value); setTextColor(TEXT); setHintTextColor(DIM); textSize = 17f
        inputType = when {
            number -> InputType.TYPE_CLASS_NUMBER
            secret -> InputType.TYPE_CLASS_TEXT or InputType.TYPE_TEXT_VARIATION_PASSWORD
            multi -> InputType.TYPE_CLASS_TEXT or InputType.TYPE_TEXT_FLAG_MULTI_LINE or InputType.TYPE_TEXT_FLAG_CAP_SENTENCES
            else -> InputType.TYPE_CLASS_TEXT
        }
        if (multi) { minLines = 3; gravity = Gravity.TOP }
        backgroundTintList = ColorStateList.valueOf(CYAN)
    }

fun Context.toggle(s: String, on: Boolean) = Switch(this).apply {
    text = s; isChecked = on; textSize = 17f; setTextColor(TEXT)
    thumbTintList = ColorStateList.valueOf(CYAN)
}

fun Context.choice(options: List<Pair<String, String>>, selected: String, onPick: (String) -> Unit = {}) = RadioGroup(this).apply {
    options.forEachIndexed { i, (key, name) ->
        addView(RadioButton(context).apply {
            id = 1000 + i; text = name; textSize = 17f; setTextColor(TEXT)
            buttonTintList = ColorStateList.valueOf(CYAN)
            isChecked = key == selected
            setOnClickListener { onPick(key) }
            tag = key
        })
    }
}

fun RadioGroup.picked(): String = findViewById<RadioButton>(checkedRadioButtonId)?.tag as? String ?: ""

fun Context.askPin(title: String, onResult: (String?) -> Unit) {
    val field = EditText(this).apply {
        inputType = InputType.TYPE_CLASS_NUMBER or InputType.TYPE_NUMBER_VARIATION_PASSWORD
        setTextColor(TEXT); textSize = 22f; gravity = Gravity.CENTER
    }
    AlertDialog.Builder(this, android.R.style.Theme_Material_Dialog_Alert)
        .setTitle(title).setView(field)
        .setPositiveButton("OK") { _, _ -> onResult(field.text.toString()) }
        .setNegativeButton("Abbrechen") { _, _ -> onResult(null) }
        .setOnCancelListener { onResult(null) }
        .show()
}
