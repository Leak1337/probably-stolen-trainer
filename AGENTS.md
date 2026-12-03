# Publishing / Veröffentlichung

## English

- English is the trainer's default language. Put English first in documentation, error messages, and release notes. Keep the German translation up to date whenever user-facing text changes.
- Keep the bilingual direct download in `README.md`. After every push to `main`, verify that the link downloads the installable ZIP.
- Group trainer changes into the next release. Bump `ModVersion` in `manifest.xml` when preparing a release. Keep verification to the minimum targeted headless checks against the supported game version.
- Build the installable ZIP for the release. After pushing the release changes, publish a GitHub release with a version tag, bilingual release notes, and the `Probably-Stolen-Trainer.zip` asset. Mark it as the latest release.
- The ZIP contains `probably_stolen_trainer/manifest.xml` and `probably_stolen_trainer/ProbablyStolenTrainer.dll`. For documentation-only changes, verify the existing download.

## Deutsch

- Englisch ist die Standardsprache des Trainers und steht in Dokumentation, Fehlermeldungen und Release-Notizen zuerst. Pflege für neue oder geänderte nutzerseitige Texte auch die deutsche Übersetzung.
- Erhalte den zweisprachigen Direktdownload in `README.md`. Prüfe nach jedem Push auf `main`, dass der Link das installierbare ZIP lädt.
- Bündele Trainer-Änderungen für das nächste Release. Erhöhe `ModVersion` in `manifest.xml` erst, wenn ein Release ansteht. Prüfe Änderungen mit möglichst wenigen gezielten Headless-Checks gegen die unterstützte Spielversion.
- Baue für das Release das installierbare ZIP. Veröffentliche nach dem Release-Push ein GitHub-Release mit Versions-Tag, zweisprachigen Release-Notizen und dem Anhang `Probably-Stolen-Trainer.zip`. Markiere das Release als neuestes.
- Das ZIP enthält `probably_stolen_trainer/manifest.xml` und `probably_stolen_trainer/ProbablyStolenTrainer.dll`. Bei reinen Dokumentationsänderungen genügt die Prüfung des vorhandenen Downloads.
