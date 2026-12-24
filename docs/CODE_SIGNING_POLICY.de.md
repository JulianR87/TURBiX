# Richtlinie zur Code-Signierung

Free code signing provided by [SignPath.io](https://signpath.io), certificate by [SignPath Foundation](https://signpath.org).

## Was signiert wird

`TURBiX.exe` (portabel) und `TURBiX-Setup.exe` (Installationsprogramm), die beiden Dateien, die in den [Releases](../../../releases) dieses Repositorys veröffentlicht werden. Sonst wird nichts signiert.

Beide werden aus dem Quellcode dieses Repositorys von einem GitHub-Actions-Workflow ([`release.yml`](../.github/workflows/release.yml)) gebaut und nur aus diesem Build signiert. Das Installationsprogramm enthält die bereits signierte `TURBiX.exe`.

## Rollen

- **Autoren und Prüfer:** der Maintainer [JulianR87](https://github.com/JulianR87) sowie Mitwirkende, deren Pull Requests er prüft und übernimmt.
- **Freigabe der Signieranfragen:** [JulianR87](https://github.com/JulianR87).
- Der Maintainer nutzt Multi-Faktor-Authentifizierung bei GitHub und SignPath.

## Datenschutz

TURBiX überträgt keine Informationen an andere vernetzte Systeme, es sei denn, die Person, die es nutzt oder installiert, verlangt es ausdrücklich.

Ab Werk nutzt es das Internet gar nicht. Die einzige Ausnahme ist optional und standardmäßig aus (Einstellungen › Updates): Schaltet die Person sie ein oder drückt „Jetzt suchen“, fragt TURBiX GitHub nach der neuesten Version und der Liste der Neuerungen in ihrer Sprache. Es sendet nichts vom PC und lädt oder installiert nie etwas von selbst. (Zwei weitere Fälle werden auf dem Bildschirm angekündigt: Bei der Reparatur `DISM /RestoreHealth` und beim Einschalten mancher Windows-Features kann *Windows selbst* Dateien von Windows Update laden.)

## Ein Problem melden

Sicherheitsprobleme: siehe [SECURITY](SECURITY.de.md). Alles Auffällige an einem signierten Build: ein [Issue](../../../issues) eröffnen.
