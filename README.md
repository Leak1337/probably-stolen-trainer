# Probably Stolen Trainer

An in-game single-player mod for **Probably Stolen – Cyberpunk Shopkeeper Sim**. Get a warning before accepting a risky trade, inspect customers and goods, and manage shop inventory, balances, and faction reputation from one menu.

**[Download the trainer (ZIP) / Trainer herunterladen (ZIP)](https://github.com/Leak1337/probably-stolen-trainer/releases/latest/download/Probably-Stolen-Trainer.zip)** · [All releases / Alle Versionen](https://github.com/Leak1337/probably-stolen-trainer/releases) · [Deutsch](#deutsch)

## English

**Trainer v1.7** was built against **100-Rev13 (1.0.0.13)**. Press **F7** in a loaded game to open or close the menu.

### Features

| Tab | What it does |
| --- | --- |
| **Inspection** | Warns before risky purchases and sales. Optional overlays show customer status, item authenticity, and true item condition or value. |
| **Balances** | Add, set, undo, or maintain a minimum for Credits and Wild Favor. |
| **Items** | Search by name or ID and add 1–50 of an item to shop inventory, space permitting. |
| **Shop** | View or edit faction reputation and refill scavenging attempts at the Dumping Grounds. |
| **Maintenance** | Treat wounds, repair owned items, and recharge owned rechargeable power sources. |

#### Trade warnings and inspection

- **Trade warnings are on by default.** Regular single purchases, single sales, and bulk sales are checked, including items inside containers. The warning lists each flagged item, its quantity, and the reason: supported counterfeits, replicas, stolen goods, contraband, or misrepresented durability.
- Choose **Cancel** or **Trade anyway**. Longer lists span multiple pages. After the dialog closes, the trainer checks the offer again. Changes to items, quantities, prices, or container contents require fresh confirmation. Under **F7 → Inspection**, control warnings for purchases and sales separately or turn them all off.
- **Customer panel:** Enable wanted status and augmentation separately. The panel appears in the upper-right corner and shows the augmentation tier when applicable.
- **Item tooltips:** Switch on authenticity and quality separately. Depending on the item, tooltips can show genuine or counterfeit status, replicas, stolen goods, contraband, misrepresented durability, true purity, wine quality, freshness, condition, expiry status, actual durability, or appraisal value. Inspection settings are saved in the mod configuration.
- **Quick settings:** Show or hide all customer and tooltip overlays together.

#### Balances and inventory

- **Credits:** Add **1,000** or **10,000**. **Wild Favor:** Add **100** or **1,000**.
- Enter a whole number without separators and choose **Set**. Open **More balance options** to add it, subtract it, or use it as the minimum. The resulting balance must be between **0** and **2,147,483,647**.
- **Undo:** Reverse up to ten manual trainer changes for each currency. Later income and spending are preserved.
- **Minimum balance:** Keep the current balance or enter a custom minimum. The trainer tops up the selected currency whenever it drops below that amount, even with the menu closed. Turn off the minimum before setting a lower balance. Minimums and undo history reset when a save is loaded or a new game starts. The game saves current balances normally.
- **Items:** Search by name or ID, or filter to your saved favorites. Exact matches appear first. Press **Enter** in the search field to select the first visible result. Check the item name and ID, then set the quantity with **− / +**, a preset, or a number from **1 to 50**. The add button shows the requested quantity, and the result shows how many fit.
- **Top up stock:** Check how many units of the selected item you own in the shop, including those in containers. **Top up to** uses the entered quantity as a target and adds only the missing units that fit.

#### Shop and maintenance

- **Faction reputation:** Adjust by **±10**, set a value from **−200 to +200**, or undo the last manual reputation change for the selected faction. Reputation perks update through the game's own logic.
- **Scavenging:** At the **Dumping Grounds**, view remaining attempts and restore one attempt or refill the full allowance. Refilling lowers the injury risk tied to the attempt count. Existing injuries are handled in **Maintenance**.
- **Maintenance:** Treat wounds, repair owned items, or recharge owned rechargeable power sources. **Service shop inventory** repairs and recharges in one pass and reports both counts.

### Installation

1. Close the game and extract the ZIP into the `Mods` folder next to `Probably Stolen.exe`. The resulting path should be `Mods\probably_stolen_trainer\manifest.xml`, with the trainer DLL in the same folder.
2. Start the game, enable **Probably Stolen Trainer** in the main menu under **Mods**, and restart.
3. Load a save or start a new game. Press **F7** to open or close the trainer. Choose **Classic** for the compact menu or **Modern** to switch back. Both layouts share the same tools and settings. Use the tabs across the top or choose **Find** (**Ctrl+K**) to jump to a tool. Drag the title bar to move the window or press **Shift+F7** to reset its position. The trainer saves the layout and language you choose.

**Uninstall:** Disable the mod, close the game, and remove `Mods\probably_stolen_trainer`. This does not undo changes already stored in your save.

### Build from source

Run this from the repository with the .NET SDK. Use the directory containing `Probably Stolen.exe`.

```powershell
dotnet build -c Release "-p:GameDirectory=D:\Path\to\Probably Stolen"
```

Copy `bin\Release\netstandard2.1\ProbablyStolenTrainer.dll` and `manifest.xml` into `Mods\probably_stolen_trainer`. The build references your local game assemblies; do not redistribute those files. [Developer modding documentation](https://github.com/dragonpan2/probably-stolen-modding)

After a game update, build against the new installation folder with `--no-incremental -warnaserror`. The build reports missing game DLLs before compilation. Incompatible trainer features can be skipped at runtime, with details in the game log. Add the new game version to `manifest.xml` after verifying compatibility.

## Deutsch

Singleplayer-Mod für **Probably Stolen – Cyberpunk Shopkeeper Sim**. **Trainer v1.7** wurde gegen **100-Rev13 (1.0.0.13)** gebaut. Im geladenen Spiel öffnet und schließt **F7** das Menü. Mit **Klassik** wechselst du zum kompakten Menü und mit **Modern** zurück. Beide Ansichten verwenden dieselben Funktionen und Einstellungen. Nutze die Reiter oben oder öffne **Suchen** mit **Strg+K**, um direkt zu einem Werkzeug zu springen. Ziehe das Fenster an der Titelleiste oder setze seine Position mit **Umschalt+F7** zurück. Der Trainer speichert die gewählte Ansicht und Sprache.

### Funktionen (DE)

- **Analyse und Handelswarnung:** Einzelkäufe, Einzelverkäufe und Sammelverkäufe werden inklusive Behälterinhalt auf unterstützte Fälschungen, Repliken, Diebesgut, Schmuggelware und verfälschte Haltbarkeit geprüft. Der Dialog nennt Ware, Stückzahl und Grund, bei längeren Listen auf mehreren Seiten. Nach dem Schließen prüft der Trainer das Angebot erneut. Änderungen an Ware, Menge, Preis oder Behälterinhalt müssen erneut bestätigt werden. Unter **Analyse** lassen sich Warnungen für Käufe und Verkäufe getrennt einstellen oder ganz abschalten.
- **Kunden und Ware prüfen:** Blende Fahndungsstatus und Augmentierung samt Stufe oben rechts ein. Bei Waren lassen sich Echtheit und wahre Qualität getrennt zuschalten. Je nach Ware siehst du unter anderem Reinheit, Weinqualität, Frische, Zustand, Ablaufstatus, Haltbarkeit und Gutachterwert. Die Schnelleinstellungen schalten alle Anzeigen gemeinsam ein oder aus. Der Trainer speichert die Auswahl.
- **Guthaben:** Credits um **1.000 / 10.000**, Wild Favor um **100 / 1.000** erhöhen. Eigene Beträge kannst du setzen, addieren oder abziehen. Unter **Weitere Guthabenoptionen** kannst du den eingegebenen Betrag als Mindeststand verwenden. Das Guthaben muss zwischen **0 und 2.147.483.647** liegen. Mit **Rückgängig** lassen sich bis zu zehn manuelle Änderungen je Währung zurücknehmen. Spätere Einnahmen und Ausgaben bleiben erhalten. Ein Mindeststand füllt das Guthaben auch bei geschlossenem Menü auf. Vor einem niedrigeren Zielwert den Mindeststand ausschalten. Mindeststände und Rückgängig-Verlauf werden beim Laden oder Neustart einer Partie zurückgesetzt. Aktuelle Guthaben speichert das Spiel regulär.
- **Gegenstände:** Nach Name oder interner ID suchen oder nach gespeicherten Favoriten filtern. Exakte Treffer stehen zuerst. Mit **Enter** im Suchfeld wählst du den ersten sichtbaren Treffer. Prüfe Name und ID und wähle die Menge mit **− / +**, einer Voreinstellung oder einer Zahl von **1 bis 50**. Die Schaltfläche zeigt die gewünschte Menge, die Rückmeldung die tatsächlich hinzugefügte Anzahl.
- **Bestand auffüllen:** Der Trainer zählt deine Exemplare des ausgewählten Gegenstands im Laden, auch in Behältern. Mit **Auf … auffüllen** verwendest du die eingegebene Menge als Ziel. Der Trainer fügt nur die fehlenden Exemplare hinzu, für die Platz ist.
- **Laden:** Fraktionsruf um **±10** ändern, **−200 bis +200** setzen oder die letzte manuelle Rufänderung je Fraktion rückgängig machen. Auf dem Schrottplatz kannst du einen Suchversuch oder alle auffüllen. Auffüllen senkt das versuchsabhängige Verletzungsrisiko. Bestehende Verletzungen kannst du unter **Wartung** behandeln.
- **Wartung:** Wunden behandeln, Haltbarkeit eigener Waren im Ladeninventar wiederherstellen und eigene wiederaufladbare Energiequellen aufladen. **Ladeninventar warten** repariert und lädt in einem Durchgang und zeigt beide Anzahlen.

### Installation (DE)

1. Spiel schließen. ZIP in den Ordner `Mods` neben `Probably Stolen.exe` entpacken. `manifest.xml` und die Trainer-DLL gehören direkt nach `Mods\probably_stolen_trainer`.
2. Im Hauptmenü unter **Mods** den Trainer einschalten und das Spiel neu starten.
3. Spielstand laden oder eine neue Partie starten und **F7** drücken.

Zum Entfernen die Mod deaktivieren, das Spiel schließen und `Mods\probably_stolen_trainer` löschen. Bereits gespeicherte Änderungen werden dadurch nicht rückgängig gemacht. Der [Build-Befehl](#build-from-source) steht oben.

Prüfe nach einem Spielupdate den Build gegen den neuen Spielordner mit `--no-incremental -warnaserror`. Fehlende Spiel-DLLs werden vor dem Kompilieren gemeldet. Der Trainer kann inkompatible Funktionen zur Laufzeit überspringen und meldet Details im Spielprotokoll. Trage die neue Spielversion nach der Kompatibilitätsprüfung in `manifest.xml` ein.

## License and attribution / Lizenz und Herkunft

**Original project / Original-Repository:** [Leak1337/probably-stolen-trainer](https://github.com/Leak1337/probably-stolen-trainer).

The project's original code at this revision is licensed under [GPL-3.0-only](LICENSE), except where separate terms are stated. Distribution is subject to the GPL's corresponding source requirements. Under section 7(b), preserve the original repository URL in the attribution notice in [NOTICE](NOTICE) when distributing covered code, including copyrightable excerpts. Private use does not require disclosure. Earlier copies made available under [Apache 2.0](LICENSE-APACHE-2.0) retain their existing terms. Third-party material and files expressly licensed separately retain their own terms. This does not license the game or its files.

Der eigene, nicht separat gekennzeichnete Projektcode auf diesem Stand steht unter [GPL-3.0-only](LICENSE). Bei Weitergabe gelten die Quellcodepflichten der GPL. Gemäß § 7(b) muss der Herkunftshinweis mit dem Link zum Original-Repository aus [NOTICE](NOTICE) bei übernommenem geschütztem Code erhalten bleiben, auch in Ausschnitten. Die reine private Nutzung löst keine Pflicht zur Offenlegung aus. Für bereits unter [Apache 2.0](LICENSE-APACHE-2.0) bereitgestellte Fassungen bleiben die damaligen Rechte bestehen. Fremdmaterial und ausdrücklich anders lizenzierte Dateien behalten ihre eigenen Bedingungen. Das Spiel und seine Dateien werden dadurch nicht lizenziert.
