package audio.swtd.pfl1cht

import android.graphics.Bitmap
import android.graphics.BitmapFactory
import android.util.Base64
import org.json.JSONArray
import org.json.JSONObject
import java.io.ByteArrayOutputStream
import java.io.File
import java.net.HttpURLConnection
import java.net.URL

object Ai {
    private const val SYSTEM = "Du bist ein strenger, aber fairer Prüfer in einer Handy-Sperr-App. " +
        "Jemand muss eine Aufgabe erledigen, bevor er sein Handy benutzen darf, und schickt dazu ein frisch aufgenommenes Beweisfoto. " +
        "Prüfe, ob das Foto glaubhaft zeigt, dass die Aufgabe vollständig erledigt ist. " +
        "Lehne ab: Fotos von Bildschirmen oder ausgedruckten Bildern, unscharfe oder unpassende Fotos und Fotos, die nur zeigen, dass die Aufgabe angefangen wurde. " +
        "Antworte nur als JSON: {\"erledigt\": true oder false, \"grund\": \"ein kurzer, freundlicher Satz auf Deutsch\"}"

    /** Verkleinert das Foto auf höchstens 1024 px und gibt JPEG-Bytes zurück. */
    fun shrink(f: File): ByteArray? {
        val o = BitmapFactory.Options().apply { inJustDecodeBounds = true }
        BitmapFactory.decodeFile(f.path, o)
        if (o.outWidth <= 0) return null
        var s = 1
        while (maxOf(o.outWidth, o.outHeight) / (s * 2) >= 1024) s *= 2
        var bmp = BitmapFactory.decodeFile(f.path, BitmapFactory.Options().apply { inSampleSize = s }) ?: return null
        val big = maxOf(bmp.width, bmp.height)
        if (big > 1024) bmp = Bitmap.createScaledBitmap(bmp, bmp.width * 1024 / big, bmp.height * 1024 / big, true)
        return ByteArrayOutputStream().also { bmp.compress(Bitmap.CompressFormat.JPEG, 80, it) }.toByteArray()
    }

    /** Fragt die KI. Ergebnis: (erledigt?, Begründung). */
    fun check(key: String, model: String, task: String, jpeg: ByteArray): Pair<Boolean, String> {
        val img = "data:image/jpeg;base64," + Base64.encodeToString(jpeg, Base64.NO_WRAP)
        val body = JSONObject()
            .put("model", model)
            .put("response_format", JSONObject().put("type", "json_object"))
            .put("messages", JSONArray()
                .put(JSONObject().put("role", "system").put("content", SYSTEM))
                .put(JSONObject().put("role", "user").put("content", JSONArray()
                    .put(JSONObject().put("type", "text").put("text", "Aufgabe: $task"))
                    .put(JSONObject().put("type", "image_url").put("image_url", JSONObject().put("url", img))))))
        val c = URL("https://api.openai.com/v1/chat/completions").openConnection() as HttpURLConnection
        c.requestMethod = "POST"; c.doOutput = true
        c.connectTimeout = 15_000; c.readTimeout = 60_000
        c.setRequestProperty("Authorization", "Bearer $key")
        c.setRequestProperty("Content-Type", "application/json")
        c.outputStream.use { it.write(body.toString().toByteArray()) }
        val code = c.responseCode
        val txt = (if (code in 200..299) c.inputStream else c.errorStream)?.bufferedReader()?.use { it.readText() } ?: ""
        if (code !in 200..299) {
            val msg = runCatching { JSONObject(txt).getJSONObject("error").getString("message") }.getOrDefault(txt.take(200))
            return false to "KI-Fehler ($code): $msg"
        }
        val content = JSONObject(txt).getJSONArray("choices").getJSONObject(0).getJSONObject("message").getString("content")
        val r = JSONObject(content)
        return r.optBoolean("erledigt", false) to r.optString("grund", "")
    }
}
