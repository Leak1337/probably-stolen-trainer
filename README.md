# Probably Stolen Trainer

![Probably Stolen Trainer](docs/banner.svg)

<div align="center">

[![Download Probably Stolen Trainer v2.0](https://img.shields.io/badge/DOWNLOAD-v2.0%20ZIP-61E7BE?style=for-the-badge&labelColor=111923)](https://github.com/Leak1337/probably-stolen-trainer/releases/latest/download/Probably-Stolen-Trainer.zip)

[**Direct download (ZIP) · Trainer herunterladen**](https://github.com/Leak1337/probably-stolen-trainer/releases/latest/download/Probably-Stolen-Trainer.zip) · [v2.0 release notes / Änderungen](https://github.com/Leak1337/probably-stolen-trainer/releases/tag/v2.0) · [Nexus Mods](https://www.nexusmods.com/probablystolen/mods/1760)

[English](#english) · [Deutsch](#deutsch) · [Installation](#installation--updates) · [Features](#features) · [Development](#development) · [License](#license-and-attribution--lizenz-und-herkunft)

</div>

| | Details |
| --- | --- |
| Trainer version | **2.0** |
| Supported game | **Probably Stolen 1.0.2.2 (102-Rev2)** |
| Platform / mode | Windows · single-player |
| Open menu | <kbd>F7</kbd> in a loaded game |
| Languages | English (default) · Deutsch |
| Installation | Native in-game mod · no separate trainer executable |

## English

### What it does

Probably Stolen Trainer is an in-game management and inspection panel for your cyberpunk shop. Search for goods and previews, replenish stock, service workshop machines, adjust currencies or reputation, and check a trade before you commit to it. You can use the checks and stock reports without changing your money or applying any cheats.

The trainer uses the game's own item catalog and inventory APIs. **Trade warnings are enabled by default**, while inspection overlays can be enabled individually. Inventory and balance changes are explicit actions; everything runs in the game rather than an external application.

### New in v2.0

- **Shop posters:** find the new catalog group straight from <kbd>F6</kbd>.
- Item names and previews stay together when switching between English and German; the catalog follows the trainer language independently of the game's language.
- Opening the catalog or owned stock from Find clears old filters.
- The panel blocks clicks on the shop behind it, and Classic mode has wider balance fields.
- While the game saves, the trainer window hides and automatic minimum-balance adjustments pause.

### Features

| Area | Available features |
| --- | --- |
| **Balances — currencies** | **Credits editor** · **Wild Favor editor** · set, add or subtract amounts |
| **Balances — advanced controls** | **Automatic minimum balances** · four saved amounts per currency · undo up to ten recorded manual changes |
| **Items — catalog** | Search by name or internal ID · item image previews · copy item ID · category filters |
| **Items — categories** | Ammo crafting · guns and mods · 3D printing and modules · recycling and tools · shop posters |
| **Items — spawner** | **Add to inventory** · quantities of 1–50 · **Top up to target** · full material packs (20 units per new pack) |
| **Items — inventory tools** | In-stock items filter (including owned contents of containers) · largest stock first · refresh stock count · recent additions |
| **Items — favorites** | Favorite items · saved quantities · **batch restock preview** · choose which favorites to refill · confirm up to 50 units |
| **Inspection — trade warnings** | **Single-purchase warnings** · **single-sale warnings** · **bulk-sale warnings** · nested container checks · cancel or trade anyway · separate buy/sell toggles |
| **Inspection — risk detection** | Counterfeits · replicas · stolen goods · contraband · false durability readings |
| **Inspection — customers** | Wanted status · augmentation tier |
| **Inspection — item tooltips** | Authenticity · true quality · durability · purity · appraisal value · IDs · stack sizes · workshop charge and yield details |
| **Inspection — lottery details** | Ticket luck · matching lottery numbers · claimable prizes |
| **Shop — reputation** | Faction overview · reputation editor (−200 to +200) · trainer-change history and undo |
| **Shop — Dumping Grounds** | Restore one attempt · restore all attempts · remaining-attempt target · show injury risk |
| **Shop — lottery** | Check open/redeemable tickets · preview Gambler's Coin luck boost · apply to eligible tickets · preview payout · redeem largest or eligible batch · larger scratch brush |
| **Maintenance — health** | **Treat wounds** |
| **Maintenance — inventory service** | Service report · restore durability · recharge power sources · combined service · all owned goods or scope to one selected item ID |
| **Maintenance — stock analysis** | Inspect supported risks · filter report by risk or name/ID · copy report · open item in the catalog |
| **Maintenance — Junker workshop** | Refill ammo components · add one charge per module programmer · maximize ammo press speed and efficiency |
| **Interface & accessibility** | Modern and Classic layouts · English and German · draggable menu and position reset · bilingual tool finder · pinned tools · session activity log |

Detailed usage instructions, limits and compatibility notes for these features are provided in the [feature reference](#detailed-feature-reference) below.

<a name="get-started"></a>

### Installation & updates

1. Close the game and back up your important saves.
2. Download [Probably-Stolen-Trainer.zip](https://github.com/Leak1337/probably-stolen-trainer/releases/latest/download/Probably-Stolen-Trainer.zip) from GitHub or choose **Manual Download** on [Nexus Mods](https://www.nexusmods.com/probablystolen/mods/1760).
3. Extract the archive into the `Mods` directory next to `Probably Stolen.exe`. For an update, replace the existing files in `Mods\probably_stolen_trainer`.
4. Start the game, enable **Probably Stolen Trainer** in **Mods** on the main menu, then restart.
5. Start or load a save and press <kbd>F7</kbd>. English is the default; select **DE** to switch to German.

Your folder should look like this:

```text
Probably Stolen/
├── Probably Stolen.exe
└── Mods/
    └── probably_stolen_trainer/
        ├── manifest.xml
        ├── ProbablyStolenTrainer.dll
        ├── LICENSE
        └── NOTICE
```

The manifest and DLL must be directly inside the mod ID folder; avoid an extra nested `probably_stolen_trainer` directory. Keep the license and attribution notice alongside them. No developer-mode switch is needed for normal use.

**Uninstall:** disable the mod, close the game and remove `Mods\probably_stolen_trainer`. Changes already written to your game save are not reverted by removal.

<a name="shortcuts"></a>

### Keyboard shortcuts

| Key | Action |
| --- | --- |
| <kbd>F7</kbd> | Open or close the trainer in-game. |
| <kbd>Shift</kbd> + <kbd>F7</kbd> | Open the trainer at its default position. |
| <kbd>F6</kbd> | Search for tools in English or German and pin favorites in the open menu. |
| <kbd>Ctrl</kbd> + <kbd>H</kbd> | View, copy or clear the session log in the open menu. |

Drag the title bar to move the window. **Modern** and **Classic** provide the same tools. The selected layout and language persist.

### Screenshots

See the in-game screenshots on the [Nexus Mods listing](https://www.nexusmods.com/probablystolen/mods/1760). The header artwork above is a project banner, not a gameplay screenshot.

<a name="tools"></a>
<a name="workshop-and-stock-tools"></a>

### Detailed feature reference

<details>
<summary><strong>Balances — currencies, minimums, presets and undo</strong></summary>

- Set, add and subtract **Credits** and **Wild Favor** separately.
- Enter whole numbers from 0 to 2,147,483,647 without thousands separators. Large increases are capped at the integer limit.
- Save up to four frequently used amounts per currency; apply or recall a preset without retyping the value.
- Set an optional minimum balance that remains active with the trainer window closed. It pauses during a save.
- Undo up to ten recorded manual trainer changes. Loading a new save or starting a new game clears session history and minimums.
- Saved preset amounts persist in the mod configuration; minimums are not stored across gameplay sessions.

</details>

<details>
<summary><strong>Items — live catalog, pictures, shop inventory and favorites</strong></summary>

- Search by localized item name or internal ID; inspect an available standard-item preview and copy its ID. Item variants can look different from the standard preview.
- Browse **Ammo crafting**, **Guns and mods**, **3D printing and modules**, **Recycling and tools**, and **Shop posters** with the category arrows. Click the category name to return to all items. The categories filter the game's catalog; they do not register or unhide unavailable items.
- **In-stock items only** reads your owned stock, including owned items inside containers. Sort by highest quantity and refresh the stock snapshot if it changes.
- **Add** puts the selected number of units into your inventory, if space permits. The normal quantity range is 1–50.
- **Top up** adds only what is missing: if there are 3 in stock and the target is 10, it adds up to 7, not another 10.
- Enable **Full packs** for supported material packs to place 20 units in each new pack. Favorite restocking uses regular packs.
- Save item favorites and quantities. Open **Restock favorites → Preview restock**, include or exclude individual items, and confirm the batch. Each batch plans up to 50 units and rechecks the stock before adding them.
- Use the recent-additions list to recall an item and amount, inspect the selected stock for risks, or open Maintenance scoped to that item.

</details>

<details>
<summary><strong>Inspection — trade warnings, customer data and item tooltips</strong></summary>

**Trade warnings** cover supported single purchases, single sales and bulk sales, including container contents. They flag counterfeits, replicas, stolen goods, contraband and false durability readings.

When a risky trade is detected, choose **Cancel** or **Trade anyway**. Changing the items, quantities, prices or container contents invalidates the previously confirmed offer; the trainer requires fresh confirmation. The global warning toggle and separate purchase/sale options are under **Inspection**.

Optional overlays and tooltips include:

- Wanted status and augmentation level for the current customer.
- Authenticity, supported risk indicators, actual quality, true durability or purity, and appraisal value where available.
- Catalog IDs, stack sizes, workshop charges, upgrades and machine yield.
- Lottery ticket luck, matching numbers and claimable prizes.

Enable or disable the overlays as a group without changing the trade-warning setting. If a game API is incompatible, the affected overlay or warning can report that it is unavailable. These checks are aids, not a guarantee that every item variant or other mod's changes will be recognized.

</details>

<details>
<summary><strong>Shop — faction reputation, scavenging and lottery</strong></summary>

- Set a faction's reputation to a whole-number value from **−200 to +200**. Open the faction overview and undo recorded trainer reputation changes without undoing unrelated changes made by the game.
- At the **Dumping Grounds**, restore one or all scavenging attempts or refill to a chosen remaining-attempt target, up to the game's current maximum. Inspect injury risk. Injury can prevent scavenging and refill controls may be unavailable away from the grounds.
- Once the lottery is unlocked in the current save, inspect owned tickets and see open or redeemable entries for the draw.
- Preview the Gambler's Coin luck boost before applying it to eligible tickets. If the draw or inventory changes, recalculate the preview.
- Preview up to ten eligible prizes that fit the current balance, then redeem the largest or claim the previewed eligible batch. The trainer checks the inventory and winnings before paying out.
- The optional larger scratch brush doubles the brush size independently of the lottery payout tools.

</details>

<details>
<summary><strong>Maintenance — health, stock reports and Junker workshop</strong></summary>

- Treat existing wounds from the Health section.
- Inspect owned stock for repair and recharge needs; refresh the report after changes. Service the whole owned inventory or only a selected item ID.
- Restore durability and recharge power sources separately or use one combined service action.
- Inspect shop inventory for supported quality and authenticity risks, filter by risk category or name/ID and copy the matching report. Select a result to inspect it in the catalog.
- In **Junker workshop**, refill ammo components, add one charge per module programmer, or maximize ammo press speed and efficiency without consuming materials.

Workshop operations affect **all eligible items you own in the shop** by default. To restrict them, select an item in **Items** and enable **Only service the selected item** in **Maintenance**; this scopes the action to the selected catalog ID, not necessarily one physical item.

</details>

### Compatibility & troubleshooting

Supported game version is the one declared in [manifest.xml](manifest.xml): **1.0.2.2**. A different game build may change API signatures. A working menu alone does not establish that every hook is compatible.

<details>
<summary><strong>Menu not appearing or a feature not working?</strong></summary>

| Symptom | What to check |
| --- | --- |
| Mod absent from the game menu | Confirm the manifest and DLL are directly in `Mods\probably_stolen_trainer`, and the correct game version is installed. |
| F7 does nothing | Ensure the mod is enabled, restart the game, and load a save. Try Shift+F7 if the window was moved off-screen. |
| A tab or warning says the API is incompatible | Inspect the game log; the affected component can mark itself unavailable if references or runtime signatures change. Check both single-trade and bulk-trade warning status separately. |
| Item names or catalog search look wrong | Switch the trainer language, reopen the catalog from Find, and clear the category, stock or favorites filters. Refresh the owned-stock snapshot. |
| An item cannot be added | Check that the selected item is currently spawnable and there is room in your inventory. Top-up only adds missing stock. |
| Minimum balances seem inactive | Minimums are game-session values; set them again after loading a save and wait until an active save operation ends. |

The trainer logs messages with the prefix `Probably Stolen Trainer:`. Copy the session log with Ctrl+H when reporting an issue, and include relevant lines from the game's log.

</details>

## Development

<details>
<summary><strong>Build from source, test and package a local copy</strong></summary>

The trainer is a C# Unity mod targeting **.NET Standard 2.1** using the game's native mod API and Harmony. It has no separate launcher. The source references your locally installed game's managed assemblies; those game files are not included in the repository or release.

**Requirements**

- .NET SDK with support for `netstandard2.1`.
- Local installation of the supported game version, **1.0.2.2**.
- The game's `Probably Stolen_Data\Managed` folder. The project automatically validates the game directory and required DLLs.

**Build**

Open a terminal from the repository root:

```powershell
dotnet build -c Release --no-incremental -warnaserror "-p:GameDirectory=D:\Path\to\Probably Stolen"
```

The output is `bin\Release\netstandard2.1\ProbablyStolenTrainer.dll`. Copy the DLL, `manifest.xml`, `LICENSE` and `NOTICE` into `Mods\probably_stolen_trainer` for local testing, then restart the game.

| Source | Purpose |
| --- | --- |
| [ProbablyStolenTrainer.csproj](ProbablyStolenTrainer.csproj) | Framework and local build dependencies. |
| [manifest.xml](manifest.xml) | Mod metadata and supported game version. |
| [TrainerMod.cs](TrainerMod.cs), `TrainerPanel.*.cs` | Main entry point and trainer panels. |
| [InspectionOptions.cs](InspectionOptions.cs), [TradeWarnings.cs](TradeWarnings.cs) | Inspection and trade-warning features. |

**Validate a local change**

Use a disposable game save. Confirm that the mod loads and the menu opens, then test the affected feature and both available languages. For UI changes, check both Classic and Modern layouts. For trade warnings, check clean offers, cancellation and re-confirmation of a changed risky offer.

There is no standalone automated test suite committed to this source revision; the steps above are recommended checks, not results from a new build.

To make a local installable ZIP, package the four files shown in [Installation](#installation--updates) under one top-level `probably_stolen_trainer/` directory. Keep the matching license and notice from the source revision. Do not include game DLLs or saves.

For mod API usage, see the game's [modding documentation](https://github.com/dragonpan2/probably-stolen-modding).

</details>

### Contributing & support

Report reproducible issues in [GitHub Issues](https://github.com/Leak1337/probably-stolen-trainer/issues). Include the **full game version**, trainer version, language and layout, what you clicked, expected vs. actual behavior, and relevant log lines. Remove private data before sharing a log; use a test save for destructive gameplay actions.

Suggestions and source contributions are welcome. Keep English first, maintain the German translation, keep changes focused, and preserve the license/notice requirements below.

---

## Deutsch

**Trainer v2.0 unterstützt Probably Stolen 1.0.2.2 (102-Rev2).** Verwalte im Einzelspielermodus deinen Ladenbestand, prüfe riskante Angebote und verbessere deine Ausrüstung.

### Neu in v2.0

- Drücke **F6** und suche nach **Ladenposter**. Beim Öffnen des Katalogs oder des eigenen Bestands über die Suche werden alte Filter zurückgesetzt.
- Beim Wechsel zwischen **EN** und **DE** bleibt die Vorschau beim ausgewählten Artikel. Der Katalog folgt unabhängig vom Spiel der Trainersprache.
- Das Menü fängt Klicks auf den Laden dahinter ab. In der klassischen Ansicht haben Beträge mehr Platz.
- Beim Speichern wird das Menü ausgeblendet und die Anpassung des Mindestguthabens pausiert.

### Schnellstart

1. Schließe das Spiel und lade die Trainer-ZIP von [GitHub](https://github.com/Leak1337/probably-stolen-trainer/releases/latest/download/Probably-Stolen-Trainer.zip) oder [Nexus Mods](https://www.nexusmods.com/probablystolen/mods/1760) herunter.
2. Entpacke die ZIP in den Ordner `Mods` neben `Probably Stolen.exe`. Bei einem Update ersetzt du die alten Dateien in `Mods\probably_stolen_trainer`.
3. Starte das Spiel, aktiviere **Probably Stolen Trainer** im Hauptmenü unter **Mods** und starte das Spiel neu.
4. Lade einen Spielstand oder starte eine neue Partie. Öffne den Trainer mit <kbd>F7</kbd> und wechsle mit **DE** von Englisch auf Deutsch.

> **Das Menü fehlt?** Prüfe, ob `manifest.xml` und `ProbablyStolenTrainer.dll` direkt in `Mods\probably_stolen_trainer` liegen. Das Spiel braucht nur diese beiden Dateien. Lass `LICENSE` und `NOTICE` im selben Ordner.

### Werkstatt und Lagerbestand

| Wo | Was du ausprobieren kannst |
| --- | --- |
| **Gegenstände** | Blättere mit den Pfeilen durch Munition, Waffen und Mods, 3D-Druck und Module sowie Recycling und Werkzeuge. Ein Klick auf den Kategorienamen zeigt wieder alle Kategorien. |
| **Gegenstände → Volle Pakete** | Beim Hinzufügen oder Auffüllen enthält jedes neue Materialpaket 20 Einheiten. Die Sammelfunktion für Favoriten verwendet weiterhin normale Pakete. |
| **Wartung → Junker-Werkstatt** | Fülle Munitionskomponenten auf, gib jedem Modulprogrammierer eine Ladung oder maximiere Tempo und Effizienz der Munitionspressen ohne Materialverbrauch. |
| **Analyse → Item-IDs** | Bewege den Mauszeiger über die Ausrüstung, um Ladungen, Ausbaustufen oder Maschinenausbeute zu sehen. |

Die Werkstatt bearbeitet **alle passenden eigenen Artikel im Laden**. Für eine einzelne Item-ID wählst du den Artikel unter **Gegenstände** aus und aktivierst unter **Wartung** die Option **Nur ausgewählten Gegenstand warten**.

### Tastenkürzel

| Tastenkürzel | Funktion |
| --- | --- |
| <kbd>F7</kbd> | Trainer öffnen oder schließen |
| <kbd>Umschalt</kbd> + <kbd>F7</kbd> | Trainer an der Standardposition öffnen |
| <kbd>F6</kbd> | Im offenen Menü auf Deutsch oder Englisch nach Werkzeugen suchen und Favoriten anheften |
| <kbd>Strg</kbd> + <kbd>H</kbd> | Im offenen Menü das Sitzungsprotokoll ansehen, kopieren oder leeren |

Ziehe das Fenster an der Titelleiste. **Modern** und **Klassik** bieten dieselben Werkzeuge. Der Trainer speichert Ansicht und Sprache.

### Funktionen

| Reiter | Was du hier machen kannst |
| --- | --- |
| **Guthaben** | Credits und Wild Favor setzen, addieren oder abziehen. Pro Währung vier Beträge speichern, einen Mindeststand festlegen oder bis zu zehn Änderungen rückgängig machen. |
| **Gegenstände** | Nach Name oder ID suchen, verfügbare Bilder ansehen, IDs kopieren und nach Favoriten oder Bestand filtern. 1–50 Stück hinzufügen oder bis zum Zielbestand auffüllen. |
| **Analyse** | Handelsrisiken, Fahndungsstatus und Augmentierungsstufe prüfen. Echtheit, Qualität, Gutachterwert, IDs, Stapelgrößen und Losdetails in Tooltips anzeigen. |
| **Laden** | Fraktionsruf von −200 bis +200 einstellen, Änderungen rückgängig machen, Suchversuche am Schrottplatz auffüllen und Lotterielose verwalten. |
| **Wartung** | Wunden behandeln, Ware reparieren und Energiequellen aufladen. Wartungsbedarf je Artikel prüfen oder den Risikobericht filtern und kopieren. |

<details>
<summary><strong>So funktionieren Handelswarnungen</strong></summary>

Warnungen sind für Einzelkäufe, Einzelverkäufe und Sammelverkäufe standardmäßig aktiv. Der Trainer prüft auch den Inhalt von Behältern. Er meldet Fälschungen, Repliken, Diebesgut, Schmuggelware und falsche Haltbarkeitsangaben.

Wähle **Abbrechen** oder **Trotzdem handeln**. Ändern sich Ware, Menge, Preis oder Behälterinhalt, musst du das Angebot erneut bestätigen. Unter **Analyse** kannst du Warnungen für Käufe und Verkäufe getrennt ein- und ausschalten.

</details>

<details>
<summary><strong>Favoriten auffüllen und Guthaben verwalten</strong></summary>

- **Hinzufügen** legt die angegebene Menge ins Inventar, soweit Platz ist. **Auffüllen** ergänzt nur die fehlende Menge. Bei 3 Stück im Laden und einem Ziel von 10 kommen bis zu 7 dazu.
- Speichere einen Artikel als Favoriten und hinterlege die Menge. Öffne **Favoriten gesammelt auffüllen → Vorschau berechnen**, wähle die Artikel aus und bestätige. Pro Vorgang kommen höchstens 50 Stück dazu. Der Trainer prüft den Bestand vor dem Auffüllen erneut.
- Gib das Guthaben als ganze Zahl von 0 bis 2.147.483.647 ohne Trennzeichen ein. Ein Mindeststand gilt auch bei geschlossenem Menü. Beim Laden oder Starten einer Partie werden Mindeststände und Verlauf zurückgesetzt.

</details>

<details>
<summary><strong>Lotterie und Rubbellose</strong></summary>

Sobald die Lotterie freigeschaltet ist, zählt der Trainer unter **Laden** offene und einlösbare Lose. Du kannst den Glücksbonus der Spielermünze vorab prüfen und auf geeignete Lose anwenden. Die Vorschau zeigt bis zu zehn Gewinne, die ins Guthaben passen. Löse den höchsten Gewinn oder alle geeigneten Lose der Vorschau ein. Der größere Rubbelpinsel verdoppelt die Pinselgröße.

</details>

**Deinstallation** · Deaktiviere die Mod, schließe das Spiel und entferne `Mods\probably_stolen_trainer`. Bereits gespeicherte Änderungen bleiben erhalten.

### Entwicklung

Die englische Sektion [Development](#development) enthält die Build-Voraussetzungen, den Build-Befehl, Hinweise zum lokalen Test und die Struktur des ZIP-Pakets. Die .NET-SDK-Installation und eine lokale Spielinstallation der unterstützten Version werden benötigt. Setze `GameDirectory` auf das Verzeichnis mit `Probably Stolen.exe`. Kopiere nach dem Release-Build die DLL aus `bin\Release\netstandard2.1` sowie Manifest und Lizenzhinweise in den Mod-Ordner.

```powershell
dotnet build -c Release --no-incremental -warnaserror "-p:GameDirectory=D:\Path\to\Probably Stolen"
```

[Modding-Dokumentation](https://github.com/dragonpan2/probably-stolen-modding) · [Fehler melden](https://github.com/Leak1337/probably-stolen-trainer/issues)

<a name="files--dateien"></a>

## License and attribution / Lizenz und Herkunft

**Original project / Original-Repository:** [Leak1337/probably-stolen-trainer](https://github.com/Leak1337/probably-stolen-trainer).

The project's original code at this revision is licensed under [GPL-3.0-only](LICENSE), except where separate terms are stated. Distribution is subject to the GPL's corresponding source requirements. Under section 7(b), preserve the original repository URL in the attribution notice in [NOTICE](NOTICE) when distributing covered code, including copyrightable excerpts. Private use does not require disclosure. Earlier copies made available under [Apache 2.0](LICENSE-APACHE-2.0) retain their existing terms. Third-party material and files expressly licensed separately retain their own terms. This does not license the game or its files.

Der eigene, nicht separat gekennzeichnete Projektcode auf diesem Stand steht unter [GPL-3.0-only](LICENSE). Bei Weitergabe gelten die Quellcodepflichten der GPL. Gemäß § 7(b) muss der Herkunftshinweis mit dem Link zum Original-Repository aus [NOTICE](NOTICE) bei übernommenem geschütztem Code erhalten bleiben, auch in Ausschnitten. Die reine private Nutzung löst keine Pflicht zur Offenlegung aus. Für bereits unter [Apache 2.0](LICENSE-APACHE-2.0) bereitgestellte Fassungen bleiben die damaligen Rechte bestehen. Fremdmaterial und ausdrücklich anders lizenzierte Dateien behalten ihre eigenen Bedingungen. Das Spiel und seine Dateien werden dadurch nicht lizenziert.
