# PR00F – show me first

Android-App von SWTD AUDIO. Sperrt das Handy, bis die eingestellten Aufgaben erledigt sind.
Optional prüft ChatGPT per Beweisfoto, ob eine Aufgabe wirklich erledigt ist. Für Kinder gibt es ein Lernquiz (Rechnen, Deutsch).

## Einrichten
1. `PR00F-x.y.z.apk` aus den Releases aufs Handy laden und installieren (Installation aus unbekannten Quellen erlauben).
2. App öffnen, PIN festlegen.
3. „Bedienungshilfen öffnen“ → PR00F Sperre einschalten.
   Ab Android 13 ist der Schalter bei selbst installierten Apps erst ausgegraut: App-Info → ⋮ → „Eingeschränkte Einstellungen zulassen“.
4. Aufgaben eintragen, optional OpenAI-API-Schlüssel und Lernquiz, „Speichern & jetzt sperren“.

Hinweis: Wer die PIN kennt, kann die Sperre jederzeit aufheben. Telefon/Notruf bleiben immer erreichbar.

## PC-Version (Windows)
1. `PR00F-PC-x.y.z.exe` aus den Releases laden und starten. Wenn Windows warnt: „Weitere Informationen“ → „Trotzdem ausführen“.
2. Beim ersten Start fragt die Windows-Firewall nach – „Private Netzwerke“ erlauben, sonst erreicht das Handy den PC nicht.
3. PIN, Aufgaben und optional OpenAI-Schlüssel eintragen. Modus wählen: ganzer PC oder nur bestimmte Programme (DAWN0, z. B. die DAW).
4. Bei der Sperre den QR-Code mit dem Handy scannen und pro Aufgabe ein Foto machen. Handy und PC müssen im selben WLAN sein.

PR00F läuft danach im Hintergrund (Schloss-Symbol neben der Uhr): Einstellungen, Jetzt sperren, Beenden – jeweils mit PIN.
