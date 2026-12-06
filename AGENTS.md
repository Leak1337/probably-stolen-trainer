# Publishing / Veröffentlichung

## English

- English is the trainer's default language. Put English first in documentation, error messages, and release notes. Keep the German translation up to date whenever user-facing text changes.
- Keep the bilingual direct download in `README.md`. After every push to `main`, verify that the link downloads the installable ZIP.
- Group trainer changes into the next release. Bump `ModVersion` in `manifest.xml` when preparing a release. Keep verification to the minimum targeted headless checks against the supported game version.
- Build the installable ZIP for the release. After pushing the release changes, publish a GitHub release with a version tag, bilingual release notes, and the `Probably-Stolen-Trainer.zip` asset. Mark it as the latest release.
- Package `manifest.xml`, `ProbablyStolenTrainer.dll`, `LICENSE`, and `NOTICE` inside `probably_stolen_trainer/` in every new installable ZIP. Copy `LICENSE` and `NOTICE` from the exact source revision being released. Before publishing, verify that the ZIP contains all four files and that `NOTICE` includes the original repository URL. For documentation-only changes, verify the existing download without rebuilding or replacing it.

## Deutsch

- Englisch ist die Standardsprache des Trainers und steht in Dokumentation, Fehlermeldungen und Release-Notizen zuerst. Pflege für neue oder geänderte nutzerseitige Texte auch die deutsche Übersetzung.
- Erhalte den zweisprachigen Direktdownload in `README.md`. Prüfe nach jedem Push auf `main`, dass der Link das installierbare ZIP lädt.
- Bündele Trainer-Änderungen für das nächste Release. Erhöhe `ModVersion` in `manifest.xml` erst, wenn ein Release ansteht. Prüfe Änderungen mit möglichst wenigen gezielten Headless-Checks gegen die unterstützte Spielversion.
- Baue für das Release das installierbare ZIP. Veröffentliche nach dem Release-Push ein GitHub-Release mit Versions-Tag, zweisprachigen Release-Notizen und dem Anhang `Probably-Stolen-Trainer.zip`. Markiere das Release als neuestes.
- Packe `manifest.xml`, `ProbablyStolenTrainer.dll`, `LICENSE` und `NOTICE` bei jedem neuen installierbaren ZIP in den Ordner `probably_stolen_trainer/`. Übernimm `LICENSE` und `NOTICE` aus genau dem Quellcode-Stand, der veröffentlicht wird. Prüfe vor der Veröffentlichung, dass das ZIP alle vier Dateien enthält und `NOTICE` auf das ursprüngliche Repository verlinkt. Bei reinen Dokumentationsänderungen prüfe den vorhandenen Download, ohne das ZIP neu zu bauen oder zu ersetzen.
