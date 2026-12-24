# Política de firma de código

Free code signing provided by [SignPath.io](https://signpath.io), certificate by [SignPath Foundation](https://signpath.org).

## Qué se firma

`TURBiX.exe` (portable) y `TURBiX-Setup.exe` (instalador), los dos archivos que se publican en las [Releases](../../../releases) de este repositorio. No se firma nada más.

Los dos se compilan a partir del código fuente de este repositorio con un flujo de GitHub Actions ([`release.yml`](../.github/workflows/release.yml)) y solo se firman desde esa compilación. El instalador lleva dentro el `TURBiX.exe` ya firmado.

## Roles

- **Autores y revisores:** el mantenedor, [JulianR87](https://github.com/JulianR87), y quienes colaboran con pull requests que el mantenedor revisa e incorpora.
- **Quien aprueba las solicitudes de firma:** [JulianR87](https://github.com/JulianR87).
- El mantenedor usa autenticación de varios factores en GitHub y en SignPath.

## Política de privacidad

TURBiX no transfiere información a otros sistemas en red salvo que lo pida expresamente la persona que lo usa o lo instala.

De fábrica no usa Internet para nada. La única excepción es opcional y viene apagada (Ajustes › Actualizaciones): si la persona la activa, o pulsa «Buscar ahora», TURBiX le pregunta a GitHub cuál es la última versión y la lista de novedades en su idioma. No envía nada del equipo y nunca descarga ni instala nada por su cuenta. (Hay otros dos casos, avisados en pantalla: la reparación `DISM /RestoreHealth` y activar algunas características de Windows pueden hacer que *Windows mismo* descargue archivos de Windows Update.)

## Cómo avisar de un problema

Problemas de seguridad: ver [SECURITY](SECURITY.es.md). Cualquier cosa rara en una compilación firmada: abrir un [issue](../../../issues).
