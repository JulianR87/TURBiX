# Changes

This file is shown inside TURBiX, on the “What's new” page. Each version has its own section
with the changes that matter, kept short. Each version starts with
`## X.Y.Z` (no date) and each change is a bullet `- **Title.** Short description.`

## 1.3.2

- **Windows features, explained and reversible.** “Apps” has a new tab for turning off old components or ones you don't use (SMB 1.0, PowerShell 2.0, XPS printer, Fax and Scan, WordPad…) and turning on the ones some programs ask for, like .NET Framework 3.5. Everything can be turned back on. For some of them, Windows downloads the files from Windows Update.
- **Services from other programs.** “Windows startup” also shows the services your programs installed that start on their own. Turning one off sets it to “Manual”, with a backup in “Restore”. Security and driver services are locked. In manual, a service doesn't always start when it's needed: if a program fails, turn it back on.
- **Disk usage per process.** The “Processes” tab has a column with how much each program reads and writes per second, and you can sort by it.
- **Save the list of your programs.** In “Installed programs”, the “Save list” button creates a table for Excel or a text checklist with your programs and Microsoft Store apps, handy before reinstalling Windows.

## 1.3.1

- **Measure each component on its own.** In “Windows index”, every component has a “Measure” button that repeats only that test and leaves the other scores alone. The full assessment is still there.
- **Gaming graphics now get a score.** Windows stopped running that test, so TURBiX now does it with Direct3D 11. The score is a guide, on TURBiX's own scale, and doesn't count in the Windows base score.

## 1.3.0

- **New “Windows index” section.** It brings back the rating Windows 7 used to show: a score from 1.0 to 9.9 for the processor, memory, graphics and disk, and a base score set by the slowest component. The scores come from the tool included in Windows, and you can run the assessment again whenever you like. The gaming score appears as “Not measured” because Windows no longer runs that test.

## 1.2.10

- **Code signing policy.** TURBiX applied to the SignPath Foundation for free code signing of the published files. Until it is approved they stay unsigned, which is why Windows shows the SmartScreen notice. The policy is in the repository and on the website.

## 1.2.9

- **The new-version notice shows the full list of changes.** Every change appears in full, with its title and description, and a long list scrolls inside the notice.

## 1.2.8

- **New-version notice (optional).** If you turn it on in Settings › Updates, TURBiX checks GitHub when it opens and, if a newer version exists, tells you what it brings, in your language. It is off by default: it is the only thing in TURBiX that would use the internet, it sends nothing from your PC and it never downloads or installs anything by itself. There is also a “Check now” button.

## 1.2.7

- **New “Benchmark” section.** Measures the processor (one core and all of them), memory, disk speed, graphics and Windows itself: memory in use, processes, services and how long it takes to open a program. Save a measurement as the reference before optimizing and, when you measure again, you'll see how much each value changed. These are TURBiX's own tests: they don't use external programs or the Internet, and the disk test deletes its temporary file when it finishes.

## 1.2.6

- **Full quick optimization.** Besides privacy and cleanup, it now applies the recommended gaming and Windows settings. On Home you choose which parts to include, and before it starts you see the list of what will be done.
- **Turbo mode.** Uses the “High performance” power plan only while you're gaming or doing heavy work, and goes back to the previous plan when you turn it off or close TURBiX. You'll find it under Performance › Gaming, on Home and on the icon next to the clock, and it can turn on by itself when it detects a full-screen game.
- **Disk space.** New tab under Cleanup that measures how much each folder takes up, so you can see where the space went. It only reads: it doesn't delete or move anything.
- **Refreshed Home.** Shows live processor and memory usage, and how many recommended performance settings are already active. The sidebar is now organized in three groups.
- **Old logs.** Activity logs older than 90 days are deleted automatically. Backups are left alone.

## 1.2.5

- **Figures for Windows 11 too.** The README and the website now show what was measured on Windows 11 with the full optimization: idle memory dropped 22%, processes 14% and services 7%. They are still approximate figures from a virtual environment.

## 1.2.4

- **Testing and performance figures.** The README and the website now explain that every version is tried on clean virtual machines with few resources, and show what was measured with the full optimization: idle memory dropped 31%. These are approximate figures from a virtual environment.

## 1.2.3

- **Network tested on Windows 11.** Traffic by program, connections and blocks in the “Network” section were also checked on Windows 11.

## 1.2.2

- **Notice when uninstalling.** If TURBiX has network blocks in Windows Firewall, the uninstaller says so: they stay active until you remove them from the “Blocks” tab.

## 1.2.1

- **New “Network” section.** Shows which programs use the network and how much they download and upload, the open connections (which you can close) and the ports waiting for connections from outside. From there you can block a program, an address or a port with Windows Firewall and undo it any time in the “Blocks” tab. It measures traffic only while the section is open and doesn't use the internet.

## 1.2.0

- **New project website.** TURBiX now has its own page, in six languages: https://julianr87.github.io/TURBiX/
- **Cleaner texts.** The punctuation of help texts, warnings and messages was tidied up in all six languages.

## 1.1.10

- **Silent install.** `TURBiX-Setup.exe --silent` installs without showing any window and `--uninstall --silent` uninstalls without asking. Useful for setting up several PCs and for package managers.
- **Fixes after testing on Windows 10 and 11.** Opening the window while TURBiX was already running next to the clock showed an “Unexpected error” message, it no longer does. On small screens the window no longer goes off the top. Windows notifications now show the name TURBiX.

## 1.1.9

- **New name: TURBiX.** The program, the installer, the shortcuts and the documentation are now written TURBiX. The files are now called `TURBiX.exe` and `TURBiX-Setup.exe`, your settings and backups stay where they were.

## 1.1.8

- **Documentation in six languages.** The project page can now be read in the same languages as TURBiX, with more detail on each feature. The program works the same as 1.1.7.

## 1.1.7

- **Installer.** Besides the usual `TURBiX.exe`, there is now a `TURBiX-Setup.exe` that installs it to Program Files, creates the Start menu shortcut (and a desktop one, if you want) and adds it to the Windows apps list.
- **Uninstaller.** TURBiX is removed from Settings › Apps, like any other program. Uninstalling doesn't undo the changes made to Windows (that's what “Restore” is for) and keeps your backups.
- **Fixes.** In Settings, “Same as Windows” now really shows the Windows language. The activity log moves to a new file each day even if TURBiX stays open. The icon's menu no longer lets you start a task or exit while a question is waiting for an answer. In “Windows Registry”, the same entry no longer shows up twice.
## 1.1.6

- **New Settings page.** In the sidebar, “Appearance” is now “Settings”. It has the theme, the language (which you can now pick yourself), starting with Windows, automatic memory cleanup, the data folder and a button to put everything back to how it came.
- **Icon next to the clock.** While TURBiX is open, its icon shows in the notification area. Double-click opens the window, right-click lets you free up RAM, clean temporary files or exit. You can hide it in Settings.
- **The X no longer closes TURBiX.** Closing the window hides it and TURBiX keeps running next to the clock (you can change this in Settings). To close it completely, use “Exit TURBiX” in the icon's menu, which asks you to confirm. At Windows startup, TURBiX now goes straight to the clock without opening the window.

## 1.1.5

- **Windows notifications.** The freed-memory notice now arrives as a Windows notification, with TURBiX's name and icon, instead of showing up inside the app.
- **Open TURBiX when Windows starts.** New option under Performance › Windows startup (and in Memory). TURBiX opens minimized when you sign in, so the automatic memory cleanup always works. Because it needs administrator rights, it uses a Task Scheduler task called “TURBiX”, which is deleted when you turn the option off.

## 1.1.4

- **Notice after freeing memory.** When you clean up RAM, a notice shows how much was freed and how much is now available. If the automatic cleanup runs while TURBiX is minimized, it arrives as a Windows notification, you can turn it off under Automatic cleanup.

## 1.1.3

- **Checked on Windows 11.** Everything was tested again on a fresh Windows 11: applying the settings, restarting and undoing them from Restore. Fixed a backup name that could show up untranslated.
- **Small screens.** In Processes, long names are now shortened with “…” instead of being cut off, and the links on Home no longer get cut in narrow windows.

## 1.1.2

- **What's new in your language.** With Windows in Spanish, this page appeared in English. It now follows the same language as the rest of TURBiX.

## 1.1.1

- **TURBiX in your language.** The app now uses the language Windows is set to: Spanish, English, Portuguese, French, German or Russian. With any other language it shows in English.
- **Grouped processes.** A new tab in Performance lists every running process, like Task Manager does, but with the processes each program started tucked underneath it. It shows CPU, memory and threads, tells you which service runs inside each “Service Host” and lets you end a task. Processes Windows needs are locked.
- **The log remembers past sessions.** The Activity log now also shows what TURBiX did in earlier sessions, grouped by day.
- **Readable names in dark mode.** In “Installed programs” the names showed up black on the dark background.

## 1.1.0

- **New Apps section.** Removes the apps Windows installs on its own (Candy Crush, Solitaire with ads, Clipchamp, News, TikTok and other promotions) in one click. Only known apps that are safe to remove are listed, never the Store, Xbox or parts of Windows. If you miss one later, you can reinstall it for free from Microsoft Store.
- **Uninstall programs.** A list of installed programs with their size, a search box and a button that opens each program's own uninstaller.
- **More Windows tweaks.** Taskbar and Start (the Meet Now, Chat, Cortana and Task View buttons, search as an icon, left-aligned taskbar, recent files, and the Edge shortcut that comes back after every update), optional services almost nobody uses (Fax, retail demo mode, offline maps, print spooler, indexing…) and turning off hibernation, which frees up several GB. You can undo all of it from “Restore”.
- **Backups no longer overwrite each other.** If two groups of tweaks were applied in the same second (for example, performance and Windows tweaks), the backup of the first one was lost and it couldn't be undone from “Restore”. Now each session gets its own file.
- **Tested on Windows 11 too.** Correct names in Windows startup (Cortana showed up as a code) and text that no longer gets cut off in Restore, Repair and the Home screen.
- **Windows.old cleanup.** Deletes the previous Windows installation and the leftovers from big updates, which usually take up 10 to 30 GB, using Windows' own Disk Cleanup.

## 1.0.10

- **Thoroughly tested on a fresh Windows install.** Every tweak, the cleanup, memory and Windows startup were applied, checked again after a restart and then undone. Everything stuck, and undoing it put the PC back exactly as it was.

## 1.0.9

- **More careful registry repair.** On a fresh Windows install it flagged some .NET entries as broken, even though Windows ships them that way. Now it never touches anything that belongs to the Windows folder, and it no longer shows duplicate entries.
- **Game Mode detected correctly.** Windows has it on by default, but TURBiX showed it as “Not applied”.
- **Processor in Health.** Counts cores correctly on PCs with more than one processor and shows the full model name.
- **Clearer messages.** If the restore point can't be created, the activity log now says why instead of staying blank.

## 1.0.8

- **Correct icons on Windows 10.** The RAM icon didn't exist on Windows 10 and showed up as an empty box. It now looks right on every version.
- **What's new without dates.** The history shows only the version number.

## 1.0.7

- **New Health section.** Shows the condition of each component: drives (health, wear, temperature and hours in use), battery, RAM, processor, graphics card and its driver, devices with problems, and blue screens or unexpected shutdowns in the last month. Each warning tells you what to do.
- **Repair the Windows registry.** In Fixes › Windows registry: finds entries that point to programs that no longer exist (broken startup items, “ghost” programs in the uninstall list, leftovers from deleted programs) and removes them, saving a backup first that you can restore.

## 1.0.6

- **PC checkup.** The Home screen checks the most common reasons a PC is slow (a hard drive that is mechanical or failing, low disk space, little memory, too many startup programs, days without a restart) and tells you what to do about each one.
- **New Fixes › Repair section.** The repairs Microsoft support recommends, one button each: Windows files (SFC), Windows image (DISM), check disk, reset network, unstick the printer and restart Explorer.
- **Fixes › Windows tweaks.** Gets rid of Windows 11 annoyances: classic context menu, visible file extensions, search highlights, account notifications in Start, “End task” on the taskbar, Fast Startup and more.
- **Safer cleanup.** Attachments opened from Outlook and folders pinned to Quick access are no longer touched, and the cleaner never follows links into other folders.
- **More reliable backups and undo.** The original value is saved before every change. If an undo partly fails, TURBiX tells you and lets you try again.
- **Clearer messages.** TURBiX tells you if the restore point couldn't be created, and if it was opened with an administrator account other than yours.
- **Keyboard use.** You can see where the focus is when moving with Tab, and the “?” help opens with Enter.

## 1.0.5

- **New Performance section.** Three tools to help the PC start faster, keep memory free and run games better.
- **Windows startup.** Lists the programs that open by themselves when the PC turns on and lets you turn them off with a switch, without uninstalling anything.
- **RAM.** Shows live usage and which programs use the most. One button frees memory right away, and automatic cleanup repeats it every 5, 10, 15, 30 or 60 minutes.
- **Games.** 13 tweaks that stop Windows from holding games back: background recording, power saving, mouse acceleration, background apps and more. You can undo all of them from “Restore”.

## 1.0.4

- **Full history.** “What's new” shows every version again, without skipping any.

## 1.0.3

- **Installed version in sight.** The top of “What's new” shows which version of TURBiX you're using.

## 1.0.2

- **Clearer status in the sidebar.** Where it used to say “offline”, it now says “Doesn't use the internet”, so it doesn't look like a problem with your connection. The card has its own “?” that explains each item.
- **Cleaner look.** The “?” next to the theme picker is gone, since it's self-explanatory.

## 1.0.1

- **Light, dark or system mode.** New “Appearance” picker in the sidebar. With “System”, TURBiX follows the Windows mode and switches by itself when you change it in Settings.
- **What's new section.** A new page, before “About TURBiX”, with the important changes in each version.

## 1.0.0

- **First version.** A single executable for Windows 10 (1607 or later) and Windows 11, with nothing to install and no dependencies.
- **Privacy and telemetry.** 23 tweaks in 5 groups, with “Recommended” and “Maximum” profiles and the current status of each one.
- **Cleanup.** 20 categories of temporary files and cache, with a read-only scan first, before anything is deleted.
- **Everything can be undone.** Automatic backup of every changed value, undo by session and an optional restore point.
- **Help on every option.** A “?” button briefly explains what each tweak does.
- **Activity log.** Everything TURBiX does is written down on screen and in C:\ProgramData\TURBiX\Logs.
