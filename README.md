# Probably Stolen Trainer

[Deutsch](#deutsch) · [English](#english)

**[Direktdownload / Direct download (ZIP)](https://github.com/Leak1337/probably-stolen-trainer/releases/latest/download/Probably-Stolen-Trainer.zip)** · [Alle Versionen / All releases](https://github.com/Leak1337/probably-stolen-trainer/releases)

## Deutsch

Ein Live-Mod für **Probably Stolen – Cyberpunk Shopkeeper Sim**, gebaut gegen Version **100-Rev13**.

### Installation

1. Entpacke das ZIP aus dem Direktdownload in den Ordner `Mods` neben `Probably Stolen.exe`. Die Datei `manifest.xml` liegt danach in `Mods\probably_stolen_trainer`.
2. Aktiviere **Probably Stolen Trainer** im Hauptmenü unter **Mods** und starte das Spiel neu.
3. Lade einen Spielstand oder starte ein neues Spiel. Drücke **F7**, um das Menü zu öffnen oder zu schließen. Mit **DE / EN** wechselst du die Menüsprache. Der Trainer speichert die Auswahl in seiner Mod-Konfiguration. Standardmäßig nutzt er bei deutscher Systemsprache Deutsch, sonst Englisch.

### Funktionen

- **Credits** um 1.000 oder 10.000 und **Wild Favor** um 100 oder 1.000 erhöhen.
- **Guthaben setzen.** Gib eine ganze Zahl von 0 bis 2.147.483.647 ohne Tausendertrennzeichen ein und klicke **Setzen**.
- **Guthabenänderungen rückgängig machen.** Mit dem jeweiligen Knopf neben **Setzen** kannst du bis zu zehn manuelle Trainer-Änderungen pro Währung Schritt für Schritt rückgängig machen. Spätere Einnahmen und Ausgaben bleiben erhalten. Beim Laden eines Spielstands oder Starten eines neuen Spiels wird der Verlauf geleert.
- **Mindeststand halten.** Aktiviere die Option bei der gewünschten Währung. Fällt das Guthaben unter den Stand bei Aktivierung, füllt der Trainer es bis zu diesem Wert auf. Der Mindeststand bleibt bei geschlossenem Trainer-Menü aktiv und wird beim Laden eines Spielstands oder Starten eines neuen Spiels zurückgesetzt. Schalte ihn aus, bevor du einen niedrigeren Wert setzt.
- **Gegenstände hinzufügen.** Öffne den Reiter **Gegenstände** und suche nach Name oder ID. Bei mehreren Suchwörtern muss jedes Wort im Namen oder in der ID vorkommen. Exakte Treffer stehen zuerst. Wähle einen Treffer und gib eine Menge von 1 bis 50 ein. **Ins Inventar** fügt so viele Einheiten hinzu, wie im Ladeninventar Platz haben. Die Liste verwendet die Spielsprache, sofern ein lokalisierter Name verfügbar ist.
- **Personen und Ware analysieren.** Unter **F7 → Analyse** schaltest du jede Anzeige einzeln ein. Die Kundenanzeige oben rechts zeigt Fahndungsstatus und Augmentierung samt Stufe. Fahre mit der Maus über Ware, um unterstützte Fälschungen, Repliken, Diebesgut, Schmuggelware und verfälschte Haltbarkeit zu erkennen. Je nach Ware zeigt der Tooltip die tatsächliche Reinheit, Frische, Qualität, Haltbarkeit oder den Gutachterwert. Das Spiel speichert die gewählten Anzeigeoptionen in der Mod-Konfiguration.
- **Handelswarnung.** Bei regulären Einzelkäufen, Einzelverkäufen und Sammelverkäufen nennt ein zusätzlicher Dialog riskante Ware, die Stückzahl und die Gründe. Er prüft auch den Inhalt von Behältern im Angebot. Wähle **Abbrechen** oder **Trotzdem handeln**. Haben sich Ware, Menge oder Preis geändert, bestätige das aktuelle Angebot erneut. Die Warnung ist standardmäßig aktiv und lässt sich unter **F7 → Analyse** abschalten.
- **Fraktionsruf bearbeiten.** Unter **F7 → Laden** wählst du eine Fraktion und änderst ihren Ruf um 10 Punkte oder setzt einen Wert zwischen −200 und +200. Das Spiel aktualisiert die Rufvorteile über seine eigene Rufberechnung.
- **Suchversuche auffüllen.** Öffne **F7 → Laden** auf dem Schrottplatz. Die Schaltfläche füllt die üblichen Suchversuche auf und setzt das von der Versuchsanzahl abhängige Verletzungsrisiko zurück. Eine aktuelle Verletzung wirkt weiter.
- **Wartung.** Öffne **F7 → Wartung**, um Verletzungen zu behandeln, die Haltbarkeit eigener Gegenstände im Ladeninventar wiederherzustellen oder eigene wiederaufladbare Energiequellen aufzufüllen.
- Das F7-Menü bleibt bei Auflösungswechseln im sichtbaren Bereich. Ziehe es an der Titelleiste oder setze seine Position mit **Umschalt+F7** zurück. Bei wenig Platz lässt sich der Inhalt scrollen.

Das Spiel übernimmt die aktuellen Guthaben beim regulären Speichern. Zum Entfernen deaktiviere den Mod und lösche bei geschlossenem Spiel den Ordner `Mods\probably_stolen_trainer`.

### Kompilieren

Führe den Befehl im Quellcodeordner mit dem .NET SDK aus und ersetze den Beispielpfad durch den Ordner mit `Probably Stolen.exe`.

```powershell
dotnet build -c Release -p:GameDirectory='D:\Pfad\zu\Probably Stolen'
```

Kopiere `bin\Release\netstandard2.1\ProbablyStolenTrainer.dll` und `manifest.xml` in `Mods\probably_stolen_trainer`.

Prüfe nach einem Spielupdate den Build gegen den Ordner der neuen Spielversion mit `--no-incremental -warnaserror`. Fehlende Spiel-DLLs werden vor dem Kompilieren gemeldet. Die Handelswarnung überspringt Hooks mit abweichender Methodensignatur und schreibt einen Hinweis ins Spielprotokoll. Trage eine neue Spielversion erst nach der Kompatibilitätsprüfung in `manifest.xml` ein.

[Modding-Dokumentation der Entwickler](https://github.com/dragonpan2/probably-stolen-modding)

## English

A live mod for **Probably Stolen – Cyberpunk Shopkeeper Sim**, built against version **100-Rev13**.

### Installation

1. Extract the direct-download ZIP into the `Mods` folder next to `Probably Stolen.exe`. The `manifest.xml` file should then be in `Mods\probably_stolen_trainer`.
2. Enable **Probably Stolen Trainer** under **Mods** in the main menu and restart the game.
3. Load a save or start a new game. Press **F7** to open or close the menu. Use **DE / EN** to switch languages. The trainer saves your choice in its mod configuration. It defaults to German on German systems and English everywhere else.

### Features

- Add **1,000 or 10,000 credits** and **100 or 1,000 Wild Favor**.
- **Set a balance.** Enter a whole number from 0 to 2,147,483,647 without thousands separators and click **Set**.
- **Undo balance changes.** Use the button next to **Set** to reverse up to ten manual trainer changes per currency, one at a time. Later earnings and spending are preserved. The history clears when you load a save or start a new game.
- **Keep a minimum balance.** Turn on the option for either currency. Whenever the balance drops below the amount it had when enabled, the trainer tops it up to that amount. The minimum stays active while the trainer menu is closed and resets when you load a save or start a new game. Turn it off before setting a lower balance.
- **Add items.** Open the **Items** tab and search by name or ID. For searches with several words, each word must appear in either the name or the ID. Exact matches appear first. Select a result and enter a quantity from 1 to 50. **Add to inventory** adds as many units as will fit in the shop inventory. The list uses the game's language where localized names are available.
- **Inspect people and goods.** Open **F7 → Inspection** to enable each display separately. The customer panel in the top right shows wanted status and augmentation tier. Hover over an item to reveal supported counterfeits, replicas, stolen goods, contraband, and misrepresented durability. Depending on the item, the tooltip shows true purity, freshness, quality, durability, or appraisal value. The game saves the display options in the mod configuration.
- **Trade warning.** For regular single purchases, single sales, and bulk sales, an extra confirmation lists risky goods, their quantities, and the reasons. It also checks the contents of containers in the deal. Choose **Cancel** or **Trade anyway**. If the items, quantity, or price changed, confirm the current offer again. This warning is on by default and can be disabled under **F7 → Inspection**.
- **Edit faction reputation.** In **F7 → Shop**, select a faction and adjust its reputation by 10 points or set a value from −200 to +200. The game updates reputation perks through its own reputation logic.
- **Refill scavenging attempts.** Open **F7 → Shop** while at the Dumping Grounds. The button restores the usual number of attempts and resets the injury risk tied to the attempt count. Any current injury still applies.
- **Maintenance.** Open **F7 → Maintenance** to treat wounds, restore durability on owned items in the shop inventory, or refill owned rechargeable power sources.
- The F7 menu stays in view when the resolution changes. Drag the title bar to move it, or press **Shift+F7** to reset its position. Scroll the contents when space is limited.

The game's regular save process keeps your current balances. To remove the mod, disable it, close the game, and delete `Mods\probably_stolen_trainer`.

### Build

Run this command in the source directory using the .NET SDK. Replace the example path with the folder containing `Probably Stolen.exe`.

```powershell
dotnet build -c Release -p:GameDirectory='D:\Path\to\Probably Stolen'
```

Copy `bin\Release\netstandard2.1\ProbablyStolenTrainer.dll` and `manifest.xml` to `Mods\probably_stolen_trainer`.

After a game update, build against the new game's installation folder with `--no-incremental -warnaserror`. The build reports missing game DLLs before compilation. Trade warnings skip hooks whose method signatures have changed and write a message to the game log. Add the new game version to `manifest.xml` after verifying compatibility.

[Developer modding documentation](https://github.com/dragonpan2/probably-stolen-modding)

## Lizenz und Herkunft / License and attribution

**Original-Repository / Original project:** [Leak1337/probably-stolen-trainer](https://github.com/Leak1337/probably-stolen-trainer).

Der eigene, nicht separat gekennzeichnete Projektcode auf diesem Stand steht unter [GPL-3.0-only](LICENSE). Bei Weitergabe gelten die Quellcodepflichten der GPL. Gemäß § 7(b) muss der Herkunftshinweis mit dem Link zum Original-Repository aus [NOTICE](NOTICE) bei übernommenem geschütztem Code erhalten bleiben, auch in Ausschnitten. Die reine private Nutzung löst keine Pflicht zur Offenlegung aus. Für bereits unter [Apache 2.0](LICENSE-APACHE-2.0) bereitgestellte Fassungen bleiben die damaligen Rechte bestehen. Fremdmaterial und ausdrücklich anders lizenzierte Dateien behalten ihre eigenen Bedingungen. Das Spiel und seine Dateien werden dadurch nicht lizenziert.

The project's original code at this revision is licensed under [GPL-3.0-only](LICENSE), except where separate terms are stated. Distribution is subject to the GPL's corresponding source requirements. Under section 7(b), preserve the original repository URL in the attribution notice in [NOTICE](NOTICE) when distributing covered code, including copyrightable excerpts. Private use does not require disclosure. Earlier copies made available under [Apache 2.0](LICENSE-APACHE-2.0) retain their existing terms. Third-party material and files expressly licensed separately retain their own terms. This does not license the game or its files.
