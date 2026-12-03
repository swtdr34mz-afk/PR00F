package audio.swtd.pfl1cht

import kotlin.random.Random

class Question(val prompt: String, val big: String, val answers: List<String>, val correct: String)

object Quiz {
    private val words = listOf(
        Triple("🐶", "Hund", "der"), Triple("🐱", "Katze", "die"), Triple("🏠", "Haus", "das"),
        Triple("🚗", "Auto", "das"), Triple("☀️", "Sonne", "die"), Triple("🌙", "Mond", "der"),
        Triple("🍎", "Apfel", "der"), Triple("🍌", "Banane", "die"), Triple("🌳", "Baum", "der"),
        Triple("🌸", "Blume", "die"), Triple("🐟", "Fisch", "der"), Triple("🐦", "Vogel", "der"),
        Triple("📖", "Buch", "das"), Triple("⚽", "Ball", "der"), Triple("🚲", "Fahrrad", "das"),
        Triple("🥛", "Milch", "die"), Triple("🍞", "Brot", "das"), Triple("🦒", "Giraffe", "die"),
        Triple("🐘", "Elefant", "der"), Triple("🐭", "Maus", "die"), Triple("🐴", "Pferd", "das"),
        Triple("🐷", "Schwein", "das"), Triple("🐄", "Kuh", "die"), Triple("🦩", "Flamingo", "der"),
        Triple("🏝️", "Insel", "die"), Triple("🚢", "Schiff", "das"), Triple("✈️", "Flugzeug", "das"),
        Triple("🎈", "Ballon", "der"), Triple("🍓", "Erdbeere", "die"), Triple("🥕", "Karotte", "die"),
        Triple("⭐", "Stern", "der"), Triple("❄️", "Schnee", "der"), Triple("🛏️", "Bett", "das"),
        Triple("🚪", "Tür", "die"), Triple("🔑", "Schlüssel", "der"), Triple("🧦", "Socke", "die"),
        Triple("🎁", "Geschenk", "das"), Triple("🐸", "Frosch", "der"), Triple("🦋", "Schmetterling", "der"),
        Triple("🍪", "Keks", "der"), Triple("🧸", "Teddy", "der"), Triple("🌈", "Regenbogen", "der"),
    )

    fun next(type: String, max: Int): Question {
        val kind = when (type) {
            "math" -> "math"
            "words" -> listOf("article", "word").random()
            else -> listOf("math", "article", "word").random()
        }
        return when (kind) {
            "math" -> math(max)
            "article" -> words.random().let { Question("Welcher Artikel?", "${it.first}\n${it.second}", listOf("der", "die", "das"), it.third) }
            else -> {
                val w = words.random()
                val others = words.filter { it != w }.shuffled().take(2).map { it.second }
                Question("Was ist das?", w.first, (others + w.second).shuffled(), w.second)
            }
        }
    }

    private fun math(max: Int): Question {
        val plus = Random.nextBoolean()
        val a: Int; val b: Int; val r: Int
        if (plus) { a = Random.nextInt(0, max + 1); b = Random.nextInt(0, max - a + 1); r = a + b }
        else { a = Random.nextInt(1, max + 1); b = Random.nextInt(0, a + 1); r = a - b }
        val opts = mutableSetOf(r)
        while (opts.size < 4) opts.add((r + Random.nextInt(-5, 6)).coerceIn(0, max))
        return Question("Rechne!", if (plus) "$a + $b" else "$a − $b", opts.map { "$it" }.shuffled(), "$r")
    }
}
