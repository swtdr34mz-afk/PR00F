package audio.swtd.pfl1cht

import android.content.ContentProvider
import android.content.ContentValues
import android.database.Cursor
import android.net.Uri
import android.os.ParcelFileDescriptor
import java.io.File

/** Gibt der Kamera-App eine Datei, in die sie das Beweisfoto schreibt. */
class PhotoProvider : ContentProvider() {
    companion object {
        val URI: Uri = Uri.parse("content://audio.swtd.pfl1cht.photo/proof.jpg")
        fun file(dir: File) = File(dir, "proof.jpg")
    }
    override fun onCreate() = true
    override fun openFile(uri: Uri, mode: String): ParcelFileDescriptor =
        ParcelFileDescriptor.open(file(context!!.cacheDir), ParcelFileDescriptor.parseMode(mode))
    override fun getType(uri: Uri) = "image/jpeg"
    override fun query(u: Uri, p: Array<out String>?, s: String?, a: Array<out String>?, o: String?): Cursor? = null
    override fun insert(u: Uri, v: ContentValues?): Uri? = null
    override fun update(u: Uri, v: ContentValues?, s: String?, a: Array<out String>?) = 0
    override fun delete(u: Uri, s: String?, a: Array<out String>?) = 0
}
