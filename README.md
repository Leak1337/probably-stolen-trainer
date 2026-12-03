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
- Choose **Cancel** or **Trade anyway**. Longer lists span multiple pages. After the dialog closes, the trainer checks the offer again. Changes to items, quantities, prices, or container contents require fresh confirmation. Turn warnings off under **F7 → Inspection**.
- **Customer panel:** Enable wanted status and augmentation separately. The panel appears in the upper-right corner and shows the augmentation tier when applicable.
- **Item tooltips:** Switch on authenticity and quality separately. Depending on the item, tooltips can show genuine or counterfeit status, replicas, stolen goods, contraband, misrepresented durability, true purity, wine quality, freshness, condition, expiry status, actual durability, or appraisal value. Inspection settings are saved in the mod configuration.

#### Balances and inventory

- **Credits:** Add **1,000** or **10,000**. **Wild Favor:** Add **100** or **1,000**.
- **Set:** Enter a whole number from **0** to **2,147,483,647**, without separators.
- **Undo:** Reverse up to ten manual trainer changes for each currency. Later income and spending are preserved.
- **Keep current balance as minimum:** Tops up the selected currency whenever it drops below the captured balance, even with the menu closed. Turn off the minimum before setting a lower balance. Minimums and undo history reset when a save is loaded or a new game starts. Current balances are kept by the game's normal save process.
- **Items:** Search the paginated list by name or internal ID. Each search word must appear in either the name or the ID, and exact matches appear first. Item names use the game language when available. Choose an item, enter a quantity from **1 to 50**, and click **Add to inventory**. Only as many as fit will be added.

#### Shop and maintenance

- **Faction reputation:** Select a faction, then adjust by **±10** or set a value from **−200 to +200**. Reputation perks update through the game's own logic.
- **Scavenging:** At the **Dumping Grounds**, view remaining attempts and refill them to the normal allowance. This resets the injury risk tied to the attempt count; it does not remove an existing injury.
- **Maintenance:** Treat wounds, restore the durability of owned items in shop inventory, or recharge owned rechargeable power sources. The panel reports how many entries were repaired or recharged.

### Installation

1. Close the game and extract the ZIP into the `Mods` folder next to `Probably Stolen.exe`. The resulting path should be `Mods\probably_stolen_trainer\manifest.xml`, with the trainer DLL in the same folder.
2. Start the game, enable **Probably Stolen Trainer** in the main menu under **Mods**, and restart.
3. Load a save or start a new game. Press **F7** to open or close the trainer. Drag the title bar to move it or press **Shift+F7** to reset its position. The tabs and header controls stay visible while you scroll. The menu starts in English. Use **DE** to switch to German or **EN** to switch back. The trainer saves your choice.

**Uninstall:** Disable the mod, close the game, and remove `Mods\probably_stolen_trainer`. This does not undo changes already stored in your save.

### Build from source

Run this from the repository with the .NET SDK. Use the directory containing `Probably Stolen.exe`.

```powershell
dotnet build -c Release "-p:GameDirectory=D:\Path\to\Probably Stolen"
```

Copy `bin\Release\netstandard2.1\ProbablyStolenTrainer.dll` and `manifest.xml` into `Mods\probably_stolen_trainer`. The build references your local game assemblies; do not redistribute those files. [Developer modding documentation](https://github.com/dragonpan2/probably-stolen-modding)

After a game update, build against the new installation folder with `--no-incremental -warnaserror`. The build reports missing game DLLs before compilation. Incompatible trainer features can be skipped at runtime, with details in the game log. Add the new game version to `manifest.xml` after verifying compatibility.

## Deutsch

Singleplayer-Mod für **Probably Stolen – Cyberpunk Shopkeeper Sim**. **Trainer v1.7** wurde gegen **100-Rev13 (1.0.0.13)** gebaut. Im geladenen Spiel öffnet und schließt **F7** das Menü. Ziehe das Fenster an der Titelleiste oder setze seine Position mit **Umschalt+F7** zurück. Die Reiter und die Bedienelemente in der Kopfzeile bleiben beim Scrollen sichtbar. Das Menü startet auf Englisch. Mit **DE** wechselst du auf Deutsch, mit **EN** zurück auf Englisch. Der Trainer speichert deine Auswahl.

### Funktionen (DE)

- **Analyse und Handelswarnung:** Einzelkäufe, Einzelverkäufe und Sammelverkäufe werden inklusive Behälterinhalt auf unterstützte Fälschungen, Repliken, Diebesgut, Schmuggelware und verfälschte Haltbarkeit geprüft. Der Dialog nennt Ware, Stückzahl und Grund, bei längeren Listen auf mehreren Seiten. Du kannst abbrechen oder trotzdem handeln. Nach dem Schließen des Dialogs prüft der Trainer das Angebot erneut. Änderungen an Ware, Menge, Preis oder Behälterinhalt müssen erneut bestätigt werden. Die Warnung ist standardmäßig an und unter **Analyse** abschaltbar.
- **Kunden und Ware prüfen:** Fahndungsstatus und Augmentierung samt Stufe oben rechts einblenden. Bei Waren lassen sich Echtheit und wahre Qualität getrennt zuschalten. Je nach Ware siehst du unter anderem Reinheit, Weinqualität, Frische, Zustand, Ablaufstatus, Haltbarkeit und Gutachterwert. Die Mod speichert die Anzeigeoptionen.
- **Guthaben:** Credits um **1.000 / 10.000**, Wild Favor um **100 / 1.000** erhöhen oder einen Wert von **0 bis 2.147.483.647** ohne Trennzeichen setzen. Mit **Rückgängig** lassen sich bis zu zehn manuelle Trainer-Änderungen je Währung zurücknehmen. Spätere Einnahmen und Ausgaben bleiben erhalten. Ein Mindeststand füllt das Guthaben auch bei geschlossenem Menü auf. Vor einem niedrigeren Zielwert den Mindeststand ausschalten. Mindeststände und Rückgängig-Verlauf werden beim Laden oder Neustart einer Partie zurückgesetzt. Aktuelle Guthaben speichert das Spiel regulär.
- **Gegenstände:** Nach Name oder interner ID suchen. Jedes Suchwort muss im Namen oder in der ID vorkommen. Exakte Treffer stehen zuerst. Lege **1 bis 50** Exemplare ins Ladeninventar, soweit Platz ist. Verfügbare lokalisierte Namen folgen der Spielsprache.
- **Laden:** Fraktionsruf um **±10** ändern oder **−200 bis +200** setzen. Auf dem Schrottplatz die verbleibenden Suchversuche sehen und auffüllen. Das setzt das versuchsabhängige Verletzungsrisiko zurück, heilt aber keine bestehende Verletzung.
- **Wartung:** Wunden behandeln, Haltbarkeit eigener Waren im Ladeninventar wiederherstellen und eigene wiederaufladbare Energiequellen aufladen. Das Menü zeigt an, wie viele Inventareinträge repariert oder aufgeladen wurden.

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
