# Probably Stolen Trainer

An in-game single-player mod for **Probably Stolen – Cyberpunk Shopkeeper Sim**. Get a warning before accepting a risky trade, inspect customers and goods, and manage shop inventory, balances, and faction reputation from one menu.

**[Download the trainer (ZIP) / Trainer herunterladen (ZIP)](https://github.com/Leak1337/probably-stolen-trainer/releases/latest/download/Probably-Stolen-Trainer.zip)** · [All releases / Alle Versionen](https://github.com/Leak1337/probably-stolen-trainer/releases) · [Deutsch](#deutsch)

## English

**Game compatibility:** The current release, **v1.7**, was built for **100-Rev13 (1.0.0.13)**. The [Junker update](https://store.steampowered.com/news/app/4348910/view/676265139769446361) is live, but v1.7 has not been verified on it.

See the [v1.7 release notes](https://github.com/Leak1337/probably-stolen-trainer/releases/tag/v1.7) for what is in the download. The feature guide below describes the current source, including unreleased changes. See [Build from source](#build-from-source).

Press **F7** after loading a save. **Modern** and **Classic** share the same tools and settings. Use **Ctrl+K** to find and pin tools, **Ctrl+H** to open or copy recent trainer messages, or **Shift+F7** to reset the window position.

### Features

| Tab | What it does |
| --- | --- |
| **Inspection** | Check trade risks, customer status, item authenticity, quality, and lottery tags. |
| **Balances** | Set, save, adjust, or undo amounts for Credits and Wild Favor. |
| **Items** | Preview items, add stock, find goods already in the shop, and restock favorites. |
| **Shop** | Manage faction reputation, scavenging attempts, and lottery tickets. |
| **Maintenance** | Treat wounds, review repair and recharge needs, and filter shop stock risks. |

#### Trade warnings and inspection

- **Trade warnings are on by default.** Regular single purchases, single sales, and bulk sales are checked, including items inside containers. The warning lists each flagged item, its quantity, and the reason: supported counterfeits, replicas, stolen goods, contraband, or misrepresented durability.
- Choose **Cancel** or **Trade anyway**. Longer lists span multiple pages. After the dialog closes, the trainer checks the offer again. Changes to items, quantities, prices, or container contents require fresh confirmation. Under **F7 → Inspection**, control warnings for purchases and sales separately or turn them all off.
- **Customer panel:** Enable wanted status and augmentation separately. The panel appears in the upper-right corner and shows the augmentation tier when applicable.
- **Item tooltips** can show authenticity, quality, appraisal value, item IDs, stack sizes, and lottery details. Turn on lottery details to see saved luck, matching numbers, and claimable prizes. The mod saves these settings.
- **Quick settings:** Show or hide all customer and tooltip overlays together.

#### Balances and inventory

- **Credits:** Add **1,000** or **10,000**. **Wild Favor:** Add **100** or **1,000**.
- Enter a whole number without separators and choose **Set**. Open **More balance options** to add or subtract the entered amount, or save up to four positive amounts per currency. The resulting balance must be between **0** and **2,147,483,647**.
- **Undo** reverses the latest manual trainer change. Use **Show change history** to see and undo up to ten recorded changes together for each currency. Later income and spending are preserved.
- **Keep current balance as minimum:** Tops up the selected currency whenever it drops below the captured balance, even with the menu closed. Turn off the minimum before setting a lower balance. Minimums and undo history reset when a save is loaded or a new game starts. The game saves current balances normally.
- **Items** can be searched by name or ID and filtered by favorites, owned stock, or both. Sort available stock by quantity or refresh it after changes in the game. Select a result to see its ID, an image when available, and live stock for that item.
- **Add or top up** using a quantity from **1 to 50**. Save a quantity for an item or revisit the last five distinct additions with their actual quantities. **Restock favorites** previews up to **50 units** per batch. Choose which favorites to fill to their saved quantities.

#### Shop and maintenance

- **Faction reputation** has an overview of all factions. Adjust the selected faction by **±10** or set a value from **−200 to +200**. Open its history to see the last ten trainer changes and undo one or all recorded changes.
- **Scavenging** at the **Dumping Grounds** shows current and maximum attempts. Restore one attempt, the full allowance, or a target amount. You can also check the game's current minor and major injury roll chances.
- **Lottery** tools count open and redeemable tickets. Preview the Gambler's Coin luck boost or up to ten prize payouts. Apply the boost to eligible previewed tickets, or claim the largest previewed prize or the eligible batch. The larger scratch brush is optional.
- **Maintenance** treats wounds, repairs owned items, and recharges rechargeable power sources. The service report groups repair and recharge needs by item and lets you service one item type. Open scoped maintenance directly from the selected item in the catalog.
- **Shop stock risks** lists affected goods, including owned goods in containers. Filter by risk or search by name or ID, open a result in the catalog, or copy all matching results.

### Installation

1. Close the game and extract the ZIP into the `Mods` folder next to `Probably Stolen.exe`. The resulting path should be `Mods\probably_stolen_trainer\manifest.xml`, with the trainer DLL in the same folder.
2. Start the game, enable **Probably Stolen Trainer** in the main menu under **Mods**, and restart.
3. Load a save or start a new game. Press **F7** to open or close the trainer. Choose **Classic** for the compact menu or **Modern** to switch back. Both layouts share the same tools and settings. Use the tabs across the top or choose **Find** (**Ctrl+K**) to jump to a tool. Drag the title bar to move the window or press **Shift+F7** to reset its position. The trainer saves the layout and language you choose.

**Uninstall:** Disable the mod, close the game, and remove `Mods\probably_stolen_trainer`. This does not undo changes already stored in your save.

### Build from source

Run this from the repository with the .NET SDK. Use the directory containing `Probably Stolen.exe`.

```powershell
dotnet build -c Release --no-incremental -warnaserror "-p:GameDirectory=D:\Path\to\Probably Stolen"
```

Copy `bin\Release\netstandard2.1\ProbablyStolenTrainer.dll` and `manifest.xml` into `Mods\probably_stolen_trainer`. The build references your local game assemblies; do not redistribute those files. [Developer modding documentation](https://github.com/dragonpan2/probably-stolen-modding)

After a game update, run this build against the new installation folder. A clean build checks the trainer's references against that installation. In-game, lottery tools, the larger scratch brush, and lottery tooltip details each have their own compatibility check. When a check fails, both menu layouts show which feature is unavailable. Add the new game version to `manifest.xml` after verifying compatibility.

## Deutsch

Singleplayer-Mod für **Probably Stolen – Cyberpunk Shopkeeper Sim**. **Spielkompatibilität:** Die aktuelle Veröffentlichung **v1.7** wurde für **100-Rev13 (1.0.0.13)** gebaut. Das [Junker-Update](https://store.steampowered.com/news/app/4348910/view/676265139769446361) ist verfügbar, aber v1.7 wurde darauf noch nicht geprüft.

Was im Download steckt, steht in den [Release-Notizen zu v1.7](https://github.com/Leak1337/probably-stolen-trainer/releases/tag/v1.7). Die folgende Übersicht beschreibt den aktuellen Quellcode einschließlich unveröffentlichter Änderungen. Siehe [Build aus dem Quellcode](#build-from-source).

Im geladenen Spiel öffnet und schließt **F7** das Menü. **Modern** und **Klassik** teilen sich Funktionen und Einstellungen. Mit **Strg+K** findest und heftest du Werkzeuge an. Mit **Strg+H** öffnest du die letzten Trainer-Meldungen und kannst sie kopieren. **Umschalt+F7** setzt die Fensterposition zurück.

### Funktionen (DE)

- **Analyse und Handelswarnung:** Einzelkäufe, Einzelverkäufe und Sammelverkäufe werden inklusive Behälterinhalt auf unterstützte Fälschungen, Repliken, Diebesgut, Schmuggelware und verfälschte Haltbarkeit geprüft. Der Dialog nennt Ware, Stückzahl und Grund, bei längeren Listen auf mehreren Seiten. Nach dem Schließen prüft der Trainer das Angebot erneut. Änderungen an Ware, Menge, Preis oder Behälterinhalt müssen erneut bestätigt werden. Unter **Analyse** lassen sich Warnungen für Käufe und Verkäufe getrennt einstellen oder ganz abschalten.
- **Kunden und Ware prüfen.** Blende Fahndungsstatus und Augmentierungsstufe oben rechts ein. Je nach Ware zeigen Tooltips Echtheit, Qualität, Gutachterwert, Item-ID und Stapelmenge. Lotterie-Tooltips zeigen gespeichertes Glück, Treffer und einlösbare Gewinne. Die Schnelleinstellungen schalten alle Anzeigen gemeinsam ein oder aus. Der Trainer speichert die Auswahl.
- **Guthaben.** Credits um **1.000 / 10.000**, Wild Favor um **100 / 1.000** erhöhen. Eigene Beträge kannst du setzen, addieren, abziehen oder bis zu vier je Währung speichern. Das Ergebnis muss zwischen **0 und 2.147.483.647** liegen. Im Verlauf kannst du die letzte oder bis zu zehn aufgezeichnete Änderungen zusammen rückgängig machen. Spätere Einnahmen und Ausgaben bleiben erhalten. Ein Mindeststand füllt das Guthaben auch bei geschlossenem Menü auf. Mindeststände und Verlauf werden beim Laden oder Starten einer Partie zurückgesetzt.
- **Gegenstände und Bestand.** Suche nach Name oder ID und filtere nach Favoriten, vorhandenem Bestand oder beidem. Sortiere nach Stückzahl oder aktualisiere den Bestand. Die Auswahl zeigt die Item-ID, ein Bild, sofern vorhanden, und die aktuelle Menge im Laden.
- **Hinzufügen und auffüllen.** Wähle eine Menge von **1 bis 50** oder speichere sie für einen Artikel. Die letzten fünf unterschiedlichen hinzugefügten Artikel lassen sich mit der tatsächlich hinzugefügten Menge erneut auswählen. Die Favoriten-Vorschau plant bis zu **50 Stück** pro Vorgang ein. Wähle die Favoriten, die auf ihre gespeicherte Menge aufgefüllt werden sollen.
- **Fraktionsruf.** Sieh alle Fraktionen im Überblick. Ändere den ausgewählten Ruf um **±10** oder setze einen Wert von **−200 bis +200**. Der Verlauf zeigt die letzten zehn Trainer-Änderungen je Fraktion. Du kannst die letzte oder alle aufgezeichneten Änderungen rückgängig machen.
- **Schrottplatz.** Sieh die übrigen und maximalen Suchversuche. Fülle einen Versuch auf, alle oder bis zu einem Zielwert. Du kannst die aktuellen Chancen für leichte und schwere Verletzungswürfe abrufen.
- **Lotterie und Rubbellose.** Zähle offene und einlösbare Lose. Prüfe in der Vorschau den Glücksbonus der Spielermünze oder bis zu zehn Gewinnauszahlungen. Gib den Bonus an geeignete Lose aus der Vorschau oder löse den höchsten eingeplanten Gewinn beziehungsweise die geeigneten Lose gesammelt ein. Der größere Rubbelpinsel ist optional.
- **Wartung.** Behandle Wunden, repariere eigene Ware oder lade wiederaufladbare Energiequellen. Der Wartungsbericht gruppiert den Bedarf je Artikel. Du kannst eine Artikelart daraus direkt warten oder die Wartung mit einer Auswahl im Katalog öffnen.
- **Risiken im Ladenbestand.** Prüfe betroffene Ware einschließlich eigener Ware in Behältern. Filtere nach Risiko oder suche nach Name und ID. Du kannst einen Treffer im Katalog öffnen oder alle passenden Ergebnisse kopieren.

### Installation (DE)

1. Spiel schließen. ZIP in den Ordner `Mods` neben `Probably Stolen.exe` entpacken. `manifest.xml` und die Trainer-DLL gehören direkt nach `Mods\probably_stolen_trainer`.
2. Im Hauptmenü unter **Mods** den Trainer einschalten und das Spiel neu starten.
3. Spielstand laden oder eine neue Partie starten und **F7** drücken.

Zum Entfernen die Mod deaktivieren, das Spiel schließen und `Mods\probably_stolen_trainer` löschen. Bereits gespeicherte Änderungen werden dadurch nicht rückgängig gemacht. Der [Build-Befehl](#build-from-source) steht oben.

Führe diesen Build nach einem Spielupdate mit dem neuen Spielordner aus. Der vollständige Build prüft die Referenzen des Trainers gegen diese Installation. Im Spiel werden die Lotterie-Werkzeuge, der größere Rubbelpinsel und die Lotterie-Tooltips jeweils einzeln auf Kompatibilität geprüft. Schlägt eine Prüfung fehl, zeigen beide Menüs an, welche Funktion nicht verfügbar ist. Trage die neue Spielversion nach der Kompatibilitätsprüfung in `manifest.xml` ein.

## License and attribution / Lizenz und Herkunft

**Original project / Original-Repository:** [Leak1337/probably-stolen-trainer](https://github.com/Leak1337/probably-stolen-trainer).

The project's original code at this revision is licensed under [GPL-3.0-only](LICENSE), except where separate terms are stated. Distribution is subject to the GPL's corresponding source requirements. Under section 7(b), preserve the original repository URL in the attribution notice in [NOTICE](NOTICE) when distributing covered code, including copyrightable excerpts. Private use does not require disclosure. Earlier copies made available under [Apache 2.0](LICENSE-APACHE-2.0) retain their existing terms. Third-party material and files expressly licensed separately retain their own terms. This does not license the game or its files.

Der eigene, nicht separat gekennzeichnete Projektcode auf diesem Stand steht unter [GPL-3.0-only](LICENSE). Bei Weitergabe gelten die Quellcodepflichten der GPL. Gemäß § 7(b) muss der Herkunftshinweis mit dem Link zum Original-Repository aus [NOTICE](NOTICE) bei übernommenem geschütztem Code erhalten bleiben, auch in Ausschnitten. Die reine private Nutzung löst keine Pflicht zur Offenlegung aus. Für bereits unter [Apache 2.0](LICENSE-APACHE-2.0) bereitgestellte Fassungen bleiben die damaligen Rechte bestehen. Fremdmaterial und ausdrücklich anders lizenzierte Dateien behalten ihre eigenen Bedingungen. Das Spiel und seine Dateien werden dadurch nicht lizenziert.
