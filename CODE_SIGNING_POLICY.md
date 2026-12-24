# Code signing policy

Free code signing provided by [SignPath.io](https://signpath.io), certificate by [SignPath Foundation](https://signpath.org).

## What is signed

`TURBiX.exe` (portable) and `TURBiX-Setup.exe` (installer), the two files published in the [Releases](../../releases) of this repository. Nothing else is signed.

Both are built from the source code in this repository by a GitHub Actions workflow ([`release.yml`](.github/workflows/release.yml)) and signed only from that build. The installer carries the signed `TURBiX.exe` inside.

## Roles

- **Committers and reviewers:** the maintainer, [JulianR87](https://github.com/JulianR87), and contributors whose pull requests the maintainer reviews and merges.
- **Approvers of signing requests:** [JulianR87](https://github.com/JulianR87).
- The maintainer uses multi-factor authentication on GitHub and on SignPath.

## Privacy policy

TURBiX does not transfer any information to other networked systems unless specifically requested by the user or the person installing or operating it.

Out of the box it does not use the Internet at all. The only exception is optional and off by default (Settings › Updates): if the user turns it on, or presses “Check now”, TURBiX asks GitHub for the latest release and for the list of changes in the user's language. It sends nothing from the PC and never downloads or installs anything by itself. (Two more cases are announced on screen: the `DISM /RestoreHealth` repair and turning on some Windows features can make *Windows itself* download files from Windows Update.)

## Reporting a problem

Security issues: see [SECURITY.md](SECURITY.md). Anything about a signed build that looks wrong: open an [issue](../../issues).
