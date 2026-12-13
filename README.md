<p align="center">
  <img src="docs/images/banner.png" alt="SyHost — modded Minecraft server hub">
</p>

<p align="center">
  <b>English</b> · <a href="docs/README.tr.md">Türkçe</a> · <a href="docs/README.ja.md">日本語</a>
</p>

# SyHost

**Run a modded Minecraft server from one friendly window.**
Pick a Modrinth modpack (`.mrpack`) and SyHost builds the server for you: the right Java, the mod loader, the
server-side mods, the pack's settings and even its world. Then start it with Enter, see who is online, let your
friends join over the internet and keep backups, all on one animated terminal screen.

> Windows 10 / 11 · NeoForge · Forge · Fabric · English, Türkçe, 日本語 · Made by [**sykait**](https://github.com/sykait)

![SyHost main menu with three servers, the friend address and free memory](docs/images/screens/home-en.png)

## Contents

[Features](#features) · [Screenshots](#screenshots) · [Download](#download) · [First start](#first-start) ·
[The SyHost folder](#the-syhost-folder) · [Your first server](#your-first-server) · [The server screen](#the-server-screen) ·
[Friends over the internet](#friends-over-the-internet-playitgg) · [Java](#java) · [Backups](#backups) · [Settings](#settings) ·
[Plugins](#plugins) · [MCP server](#mcp-server) · [Updating](#updating) · [Uninstalling](#uninstalling) · [Coming from 0.5.0](#coming-from-050) ·
[Security and antivirus](#security-and-antivirus) · [FAQ](#faq) · [Building from source](#building-from-source) ·
[Project layout](#project-layout)

---

## Features

- **One file, nothing to install.** `SyHost.exe` sets itself up in a folder you choose and keeps everything there.
- **A server from a modpack in a few keys.** NeoForge, Forge and Fabric packs from [Modrinth](https://modrinth.com/modpacks).
  Java is downloaded for you when your PC doesn't have the right version.
- **Friends can join over the internet** with a free [playit.gg](https://playit.gg) address. playit only runs while SyHost is open.
- **Live status:** players, uptime, RAM and CPU, and a simple console with joins, chat and errors (F5 shows everything).
- **Performance packs** (Low / Normal / High), tuned to your PC's memory and cores the first time SyHost starts.
- **Automatic backups:** every 3 hours while the server is online, the newest 10 are kept.
- **Safe stop:** F10 → Enter warns the players, saves the world and stops the server. Even if the window gets closed
  while the server runs, the server finishes saving before it stops. Nothing keeps running after that.
- **Mini mode** in the corner of the screen (F4 or Ctrl+Alt+K), **hide and show** from anywhere (Ctrl+Alt+G), a tray icon.
- **Make it yours** (SyHost Modern, 1.3.5+): change the shortcut keys, pick an accent color (6), and set messages and sounds for server events.
- **Living background** (SyHost Modern, 1.3.9+): shooting stars (default), rain with ripples, water ripples, fire, snow or fireflies, with a density from 1 to 5.
- **Updates itself** (SyHost Modern, 1.3.0+): Automatic, Ask or Off in Settings; every download is checked by SHA-256.
- **Plugins** (E): an Official and a Community list with filters. The first official plugin is [FRS](https://github.com/veyselpavyoncuoglu/FRS), a RAM cleaner.
- **MCP server** (M): lets an AI tool such as Claude Code see and manage SyHost like you do. Off by default, this computer only.
- **Settings screen** (F9) and an **uninstaller** built in.
- **Three languages:** English, Türkçe, 日本語.

## Screenshots

![The server screen: online, three players, the friend address and the console](docs/images/screens/server-en.png)

<table>
  <tr>
    <td width="50%"><img src="docs/images/screens/wizard-en.png" alt="New server: the summary before installing"><br><sub>Adding a server: the summary before installing</sub></td>
    <td width="50%"><img src="docs/images/screens/settings-en.png" alt="The settings screen"><br><sub>Settings (F9)</sub></td>
  </tr>
  <tr>
    <td><img src="docs/images/screens/welcome-en.png" alt="First start: choosing the language"><br><sub>First start: language</sub></td>
    <td><img src="docs/images/screens/location-en.png" alt="First start: choosing where SyHost lives"><br><sub>First start: where SyHost lives</sub></td>
  </tr>
  <tr>
    <td><img src="docs/images/screens/friends-en.png" alt="Setup: connection for your friends"><br><sub>Setup: connection for your friends</sub></td>
    <td><img src="docs/images/screens/uninstall-en.png" alt="Uninstall: choose what goes"><br><sub>Uninstall: you choose what goes</sub></td>
  </tr>
</table>

---

## Download

Get it from the **[Releases page](https://github.com/sykait/SyHost/releases/latest)**:

| Edition | File | Who it's for |
| --- | --- | --- |
| **SyHost Modern (C#)** | **`SyHost-1.3.9.exe`** | **Everyone (recommended).** The new edition, written in C#. |
| SyHost Legacy (Terminal) | `SyHost-Legacy-1.3.9.exe` | The same app as the older PowerShell edition (it runs on the Windows PowerShell that comes with Windows), for people who like to read the scripts. |

SyHost Modern and SyHost Legacy look and work the same; only the version line on screen says `C#` or `Terminal`. They keep the same
files in the same folder, so you can switch later. Each one is a single file and there is nothing else to download.
The SHA-256 checksums of both are at the end of the release notes.

**You need:** 64-bit (x64) Windows 10 or 11 and an internet connection for the downloads. Modded servers like memory:
8 GB of RAM or more is recommended.

### "Windows protected your PC"

SyHost is not code-signed, so the first time you open it Windows SmartScreen may stop it. Click **More info → Run anyway**.
Your browser may also ask whether you want to keep the file. See [Security and antivirus](#security-and-antivirus) for
what SyHost does on your PC and what to do if a security program flags it.

---

## First start

Double-click the file you downloaded.

<img src="docs/images/screens/welcome-en.png" width="49%" alt="Choosing the language"> <img src="docs/images/screens/location-en.png" width="49%" alt="Choosing the folder">

1. **Language.** The language of your Windows is preselected (Turkish and Japanese Windows get their language,
   everything else English). You can change it any time later.
2. **Where SyHost lives.** SyHost recommends `C:\Users\<name>\SyHost`. With **Choose another folder...** you can pick any
   folder you can write to. If that folder already has other files in it, SyHost makes a `SyHost` folder inside it,
   unless the folder is itself named `SyHost` or already holds a SyHost: then SyHost uses that folder directly
   (the SyHost there is updated, or only opened if it is newer).
   - A folder that syncs with **OneDrive** gets a warning: server files are big and change all the time, so a folder
     outside OneDrive is recommended. Press Enter again if you really want it there.
   - Folders you can't write to (for example `Program Files`) are refused.
   - **A folder of its own:** if the file you downloaded sits alone in an empty folder (not Downloads, the Desktop,
     Documents or a temporary folder), SyHost doesn't ask and installs right there. It still asks if a shortcut on
     this PC opens another SyHost, so you can update that one instead.
   - Opened straight from inside a zip or rar file, SyHost asks where to install.
3. SyHost copies itself into that folder and opens again from there; the file you downloaded isn't needed anymore.
   (In a folder of its own SyHost doesn't copy itself: it renames the download to `SyHost.exe`.)
4. A short setup follows: **System → Java → Friends → Font → Shortcuts → Done.**
   - **System** shows your Windows, RAM and cores (it warns below 8 GB of RAM).
   - **Java**: if your PC has no Java 21, download it now (about 50 MB, into the SyHost folder only) or later,
     when you add a server.
   - **Friends**: set up the connection for your friends (see [below](#friends-over-the-internet-playitgg)) or skip it for now.
   - **Font**: if Cascadia Mono is missing, SyHost installs it for your Windows user only (no admin rights needed),
     so the logo and the animations look right.
   - **Shortcuts**: on the Desktop and in the Start menu, both optional.

If you used SyHost 0.5.0 before, an **Old data** step comes first: see [Coming from 0.5.0](#coming-from-050).
If you close SyHost in the middle, the setup shows up again the next time you open it.

## The SyHost folder

```
C:\Users\<name>\SyHost\
├── SyHost.exe      the app: the only file you need to open
├── Servers\        your servers, one folder each
├── Data\           settings, server list, playit key, logs, downloaded Java and playit
└── App\            (SyHost Legacy only) the PowerShell app
```

- **Everything stays in this folder.** Outside of it SyHost only adds the shortcuts and the font (only if it had to
  install it); after a move from 0.5.0 it also leaves a short note in the old data folder. Servers you keep in
  another folder stay where you put them.
- **Portable.** You can move or rename the folder whenever you like (close SyHost first). Open `SyHost.exe` from its
  new place once and it repairs its Desktop and Start-menu shortcuts. Servers inside the folder move with it.
  Keep it somewhere you can write to: opened from a folder like `Program Files`, SyHost only shows a warning that
  tells you to move the whole SyHost folder (with `Servers` and `Data`).
- **SyHost Legacy needs a local drive.** Windows PowerShell may refuse to run scripts from a network share, so
  keep the SyHost folder on a drive of this PC (SyHost Modern doesn't mind).
- In Explorer the folders get SyHost icons, and the `Servers` and backup folders show their names in your language.
- `Data\playit.toml` is the secret key of your playit connection. Don't share it.

## Your first server

1. Get a modpack: a [Modrinth](https://modrinth.com/modpacks) **`.mrpack`** file (or **search Modrinth right in SyHost**),
   a **CurseForge or Prism `.zip`** exported **together with its mods**, or a **ready server folder** that has a
   `mods` folder (your own server or a server pack).
2. In the main menu choose **Add a new server** (or press `+`), pick where it comes from and choose the file or folder.
   SyHost reads the Minecraft and mod loader versions itself; mods that only work on a player's PC are left out.
   (SyHost never downloads from CurseForge: export the profile with its mods.)
3. Give the server a name, then choose the world: the pack's ready-made world (if it has one), a brand new world
   (you can set the **seed, world type, difficulty, game mode and hardcore** right there), or
   **your own world** (the `level.dat` in its folder, or a `.zip`).
4. Optionally add **shader packs and resource packs** (`.zip`). They run on the players' PCs; SyHost puts them in the
   server folder (`shaderpacks`, `resourcepacks`) so you can send them to your friends from there.
5. Check the summary and press **Enter**. By installing you accept the
   [Minecraft EULA](https://aka.ms/MinecraftEULA); SyHost says so on the summary.
6. SyHost now:
   - creates the server folder (in `Servers`, unless you chose another server folder in Settings),
   - downloads the Java this pack needs if your PC doesn't have it ([more](#java)),
   - installs NeoForge or Forge with their official installer, or downloads Fabric's server launcher,
   - downloads the mods that run on the server (mods marked client-only are skipped) and checks every file
     against the checksums in the pack,
   - copies the pack's config files and, if you chose it, its world,
   - writes `server.properties` (port 25565, the max players from Settings) and, unless the pack brings its own,
     adds SyHost's icon for Minecraft's server list.
7. Press **Enter** to open the server. It is ready when the bar at the top says **SERVER ONLINE**.

A server needs only these: the **modpack** (`.mrpack`), a **world**, and the **shader and resource packs**. You don't
need to send or copy any other files; SyHost installs Java, the mod loader and the mods itself.

NeoForge, Forge and Fabric packs are supported. Quilt packs are not supported yet.

### Server profile

Press **F7** in the server screen (or **P** on a server in the main menu) to change how the server looks in
Minecraft's server list and how it plays. A live preview shows the list entry as your friends will see it.

- **Description (MOTD):** two lines in Minecraft's colors, bold and italic. Type the text; ← → pick the color,
  F5 bold, F6 italic, F8 paints the whole line. Or start from a **ready-made description**.
- **Icon:** pick any image (png, jpg); SyHost crops it from the middle to 64x64.
- **Online mode:** turn it off and friends without an original Minecraft can join too. Then anyone can join with any
  name, so turning on the **whitelist** is recommended; you can add and remove names right there.
- **Max players, difficulty, game mode, PvP, view distance.**
- **World rules:** animal, monster and villager spawning, command blocks, flying, Nether, structures, spawn protection.
  The seed and world type are shown but can't change after the world exists.
- **Close when empty:** off by default. Choose after how many minutes without players the server closes by itself and
  frees its RAM (friends can't join while it is closed; type `start`).
- **Give back idle RAM:** on by default. A quiet server hands the memory it doesn't use back to Windows.
- **Clean Java memory (SyHost Modern):** off by default. When the server's Java memory reaches the chosen percentage (70-95 %), SyHost
  tells Java to run a garbage collection, which takes back memory that looks used but is not. It needs `jcmd`, which a JDK has but
  the Java SyHost downloads (a JRE) does not; without it SyHost says so in the console. It only touches the Java of servers SyHost started.

The name in the list (for example "create") is typed by each player in their own Minecraft; a server can't change it.
Changes are saved when you leave the screen. If the server is running, SyHost asks whether to restart it now.

### Updating a modpack

Select a server in the main menu and press **U** (**G** in Turkish), or type `update` in the server screen while the
server is stopped. SyHost asks [Modrinth](https://modrinth.com/modpacks) whether the pack has a newer version for the
same Minecraft version and mod loader. You can also choose a new `.mrpack` file yourself with **D**.

- First the world, mods and settings are backed up to `yedekler\guncelleme-<date>.zip`.
- The mods and the mod loader are replaced with the new version; mods you added yourself stay.
- Config files you never changed are updated. The ones you changed are kept, and the pack's new version is put next to
  each one as `.yeni`, so you can compare them.
- Your world, `server.properties`, ops and the whitelist stay as they are.

Servers installed with SyHost 1.0 have no pack info yet: choose the new `.mrpack` with **D** once, and later updates are
found automatically.

## The server screen

At the top you see the status, the players, the active performance pack, the RAM and CPU the server uses, whether
your friends can reach it and how much memory your PC has free. The bar under it says **SERVER ONLINE** and shows
the address for your friends. The console shows what matters (joins, leaves, chat, warnings, errors and SyHost's own
messages); **F5** adds every technical log line. Type commands at the bottom.

**Warnings and errors.** The line above the console has three filters: **General**, **Warnings** and **Errors**
(all on at the start; the numbers are how many there are). **Ctrl+1 / Ctrl+2 / Ctrl+3** switch one on or off,
**F8** steps through the ready-made combinations. Known problems (a mod that failed to load, not enough RAM, a port
that is already in use...) are shown as a plain sentence with a **"What to do"** hint; the server's own line stays in F5.
Repeated warnings collapse into one line (`×3`). **Ctrl+E** opens the full details of the latest warning or error,
including the stack trace; **← →** moves between them.

### Keys

| Key | What it does |
| --- | --- |
| **↑ ↓**, **Enter** | Main menu: choose a server and open it (the server starts by itself) |
| **+** | Main menu: add a new server |
| **Del** | Main menu: remove a server from the list (its files stay on the disk) |
| **L** | Main menu: change the language |
| **F9** | Main menu: settings |
| **F1** | Server: how to use it (help) |
| **F2** | Hide the window. The server keeps running |
| **F3** | Server: choose a performance pack |
| **F4** | Server: mini mode in the corner of the screen / full size |
| **F5** | Server: simple / detailed console |
| **F7** | Server: server profile (like **P** on a server in the main menu) |
| **F8** | Server: console filter combinations (mini mode: details of the latest warning or error) |
| **Ctrl+1** · **Ctrl+2** · **Ctrl+3** | Server: show / hide General, Warnings, Errors |
| **Ctrl+E** | Server: details of the latest warning or error |
| *any of the above* | Every function key can be changed in Settings → Keys |
| **F6** | Server: pin or unpin the mini window on top of other windows (pinned by default) |
| **F10** | Main menu: quit. Server: close (see below) |
| **Ctrl+Alt+K** | Mini / full size from anywhere, even in the game (while a server is open) |
| **Ctrl+Alt+G** | Hide / show SyHost, from anywhere |
| **G** / **U** | Main menu: update the modpack of the selected server |
| **PgUp PgDn Home End** | Server: scroll the console |
| **↑ ↓**, **Tab** | Server: earlier commands, complete commands and player names |

**Closing.** F10 on the server screen asks what to do: **Enter** warns the players, saves the world, stops the
server and goes back to the main menu; **K** does the same and then quits SyHost; **Esc** cancels. If the server
does not stop within 60 seconds, SyHost stops it by force. If the window is closed some other way while the server
runs (from the taskbar, or because you sign out), SyHost still tells the server to stop, and the server finishes
saving the world by itself.

**Mini mode** (F4) is a small window in the corner of the screen with the status, the players, RAM and CPU and the
latest events. It is pinned on top of other windows, so you can see it while you play; F6 unpins it and pins it again.
You can type commands there too: up to three suggestions appear above the line, `commands` lists them page by page.
Warnings and errors are shown in full (wrapped, not cut off); the counters `▲2 ◆1` in the top strip show how many there
are, and **F8** (or **Ctrl+E**) opens the details.

<img src="docs/images/screens/mini-en.png" width="434" alt="Mini mode in the corner of the screen">

**Hide** (F2) takes SyHost off the screen while the server keeps running. Ctrl+Alt+G or the tray icon next to the
clock brings it back. The tray icon's menu can also restart the server or quit SyHost.

**If the server crashes,** SyHost starts it again after 10 seconds (Settings → Restart after a crash). After three
crashes within 10 minutes it stops trying, so you can look at the details with F5.

### Commands

Type in the server screen and press Enter. **Without a `/`** the line is a SyHost command (`stop`, `backup`, `day`…); **with a `/`** it is a Minecraft command
and goes to the server as it is (`/give @s diamond`, `/say hello`). The suggestions above the line follow the same rule: type `/` and you see Minecraft's commands, type a letter and you see SyHost's.
Like in Minecraft, suggestions appear above the line while you type:
**Tab** completes (press it again for the next suggestion), **↑ ↓** pick a suggestion. `commands` lists every command
with its description, and `help <command>` explains one.

| Command | What it does |
| --- | --- |
| `start` · `stop` · `restart` | Start, stop or restart the server |
| `pack low` · `pack normal` · `pack high` | Change the performance pack (`pack` alone opens the picker) |
| `pack custom 8 4` | Your own pack: 8 GB RAM, 4 cores (or F3 → 4, pick a line with ↑ ↓ and change it with + -) |
| `backup` | Back up the world now |
| `players` | Who is online |
| `address` · `copy` | Show the addresses / copy the friend address to the clipboard |
| `folder` | Open the server folder |
| `detail` · `simple` | Detailed or simple console |
| `mini` · `full` · `pin` · `hide` | Window modes (like F4, F6, F2) |
| `clear` | Clear the console |
| `force` | Stop a server that doesn't respond |
| `op <name>` · `unop <name>` | Make a player an admin (op) or take it back |
| `update` | Look for a new version of the modpack and install it (server stopped) |
| `optimize` · `optimize install` · `optimize undo` | Suggest RAM and speed mods (FerriteCore, ModernFix, Lithium) for this server; install them (server stopped) or take them out again. In Turkish the words are `kur` and `geri`; they work in every language |
| `commands` · `help <command>` | All commands with descriptions / explain one command |
| `profile` | Description, icon, online mode, whitelist and game settings (like F7) |
| `menu` · `exit` | Back to the main menu / quit SyHost (the server stops safely) |

**Shortcuts** send Minecraft's own commands, nothing is installed on the server. Leave out the player and they apply to
the only player online, or to everyone:

| Shortcut | What it does |
| --- | --- |
| `day` · `noon` · `night` | Set the time |
| `sun` · `rain` · `thunder` | Set the weather |
| `heal [player]` · `feed [player]` | Fill health and hunger / hunger only |
| `creative` · `survival` · `adventure` · `spectator` `[player]` | Change the game mode |
| `save` | Save the world now |
| `keepinv on` · `keepinv off` | Keep items when you die (keepInventory) |
| `tps` | Server speed (NeoForge and Forge) |

A Minecraft command needs the `/`: `/kick name`, `/say hello`, `/time set day`… Without it SyHost says the command is unknown and sends nothing to the server.
The Turkish command names (`baslat`, `durdur`, `yedek`…) work in every language.

**Performance packs** (F3) set how much RAM, how many CPU cores and which priority the server gets: **Low** while you
play a heavy game yourself, **Normal** for everyday use, **High** for huge factories and fast exploring. Cores and priority
change at once; a new RAM size needs a `restart`.

---

## Friends over the internet (playit.gg)

![Setup step: should your friends be able to join over the internet?](docs/images/screens/friends-en.png)

Most home internet connections (CGNAT) don't let your friends connect to your PC directly.
[playit.gg](https://playit.gg) solves this for free and gives you a fixed address like `some-name.joinmc.link`.

**Set it up** in the **Friends** step of the first start, or later in **Settings → Friend connection (playit)**:

1. SyHost downloads playit into its own folder (`Data\tools\playit`). If SyHost 0.5.0's playit is still in
   `Program Files`, that one is used instead.
2. playit.gg opens in your browser: create a free account or sign in, then approve this PC.
3. The playit tunnel page opens: **Add Tunnel → Minecraft Java → Continue →** region **Automatic (Free) → Create Tunnel**.
   If you use the Simple Voice Chat mod, also create a **MC: Simple Voice Chat** tunnel.
4. Paste the address(es) into SyHost. The voice chat address is written into the mod's settings for you.

**playit only runs while SyHost is open.** SyHost starts it and stops it together with itself. It isn't a Windows
service and it doesn't start with Windows.

**Inviting a friend:** type `copy` in the server screen and paste the address in Discord. Your friend opens the
**same modpack in the same version** (with the Modrinth App, Prism Launcher…), goes to **Multiplayer → Add Server**
and pastes the address.

Without playit you can join from your own PC with `localhost`, and players on your home network can join with your
PC's local IP address. If your internet connection has a public IP and you forward TCP port 25565 to your PC,
you don't need playit either.

## Java

- SyHost first looks for a Java already on your PC (Microsoft Build of OpenJDK or Eclipse Temurin in `Program Files`).
- If the right version is missing when you add a server, it downloads **Eclipse Temurin** (from Adoptium) into
  `Data\tools\java-<version>` inside the SyHost folder. It checks the download against Adoptium's SHA-256 checksum
  when that checksum is available, and `java -version` has to run before SyHost uses it.
  No installer, no admin rights, nothing outside the folder.
- Each server gets the version its Minecraft needs: 1.20.5 and newer → Java 21, 1.17 to 1.20.4 → 17, older → 8,
  Minecraft 26.x → 25.
- **Settings → Java** shows which versions SyHost can use and downloads Java 21 with Enter.

## Backups

- **Automatic** every 3 hours while a server is online (Settings → Automatic backup: 1 to 24 hours, or 0 for off).
- **Any time:** type `backup`.
- The world is saved to disk first and then zipped while you keep playing:
  `<server folder>\yedekler\world-2026-11-27_14-02-41.zip`. For servers in the SyHost folder, Explorer shows
  `yedekler` as **Backups**.
- Only the newest **10** are kept (Settings → Backups to keep).
- To restore one: stop the server, rename its `world` folder, make a new empty `world` folder and unzip the backup into it.

## Plugins

Press **E** in the main menu (SyHost Modern only). A plugin is a separate program that works next to SyHost; SyHost
downloads it, checks its SHA-256 and opens it when you ask. Nothing is loaded into SyHost and nothing starts by itself.

- The bar at the top is like the console filter: **[● Official] [● Community]** (**Ctrl+1**, **Ctrl+2**) and a tag
  (**Tab**: RAM, Mods, Backup, Network, Tool).
- **Official** plugins are chosen by the SyHost team; their address and SHA-256 are fixed in SyHost. The first one is
  [FRS](https://github.com/veyselpavyoncuoglu/FRS) by veyselpavyoncuoglu (MIT): it cleans Windows' RAM and shows where memory
  went. It asks for Windows administrator permission when it opens. It does **not** shrink a server's Java memory; use
  *Clean Java memory* in the server profile for that.
- **Community** plugins (**A**): type a GitHub repository (`owner/repo`). SyHost takes the `.exe` of its latest release
  and installs it only if GitHub lists its SHA-256. The SyHost team has not reviewed these: SyHost says so and asks first.
- **Enter** installs or opens, **U** updates, **Del** removes. Files live in `Data\plugins`.

## MCP server

Press **M** in the main menu (SyHost Modern only). The MCP server lets an AI tool (for example Claude Code) see and
manage SyHost the way you do: servers, console, settings, backups, plugins, even installing a server.

- **Off by default.** When on, it listens on `http://127.0.0.1:13380/mcp` (this computer only) and needs the token
  from the MCP screen (**T** shows it, **C** copies the connection command, **R** makes a new token).
- Tools are in three tiers: **Read** (observe), **Write** (start/stop, commands, settings, backups, install) and
  **Dangerous** (force stop, remove from the list, run a plugin, apply an update, online-mode). Read and Write
  are on, Dangerous is **off** until you turn each tool on (**Space**). The last calls are listed at the bottom of the screen.
- Connect Claude Code: `claude mcp add --transport http --scope user syhost http://127.0.0.1:13380/mcp --header "Authorization: Bearer <token>"`.
- SyHost checks the `Host` and `Origin` headers, so a web page cannot reach it. Anything you can do in the app, a tool you
  turn on can do; treat the token like a password.

## Settings

Press **F9** in the main menu. Every change is saved at once.

| Setting | What it does |
| --- | --- |
| Language | English, Türkçe or 日本語. Folder names in Explorer follow it |
| Server folder | Where new servers are installed (default: `Servers` in the SyHost folder) |
| Desktop shortcut · Start menu shortcut | On or off |
| Text size | The size of the text; the window grows or shrinks with it |
| Friend connection (playit) | Set up the connection for your friends or link it again |
| Java | The Java versions SyHost found; Enter downloads Java 21 into the SyHost folder |
| Max players | For servers you install from now on |
| Automatic backup · Backups to keep | How often (0 = off) and how many |
| Restart after a crash | On or off |
| Updates | Automatic (default), Ask or Off. Automatic downloads a new SyHost in the background and installs it the next time you open SyHost |
| Accent color | The main color of the screens: Red (default), Orange, Green, Teal, Blue or Purple. Greys and whites stay as they are |
| Keys | Change the function keys (F1, F2, F7…): press Enter on a line, then the new key (F1-F12, Ctrl+letter or Alt+letter). Del puts the default back |
| Background | The animated background of the menus: Stars (default), Rain, Water ripples, Fire, Snow, Fireflies or Off. You see it change behind the list |
| Effect density | How many stars, drops, flames... 1 (few) to 5 (many); 3 is the default |
| Server events | Message and sound when the server closes, opens, a player joins or leaves, or it crashes. All off by default |
| Open the folder | Opens the SyHost folder in Explorer |
| Uninstall SyHost | See [Uninstalling](#uninstalling) |

### Server events

Settings → **Server events**. Every event is **off** until you turn it on. Press **T** to try one.

| Event | What happens |
| --- | --- |
| When the server closes | The players get your message and a Minecraft sound, then the server stops after the wait you set (default 5 s). Works for F10 and for the `stop` and `restart` commands. Placeholders: `{sn}` seconds, `{sunucu}` server, `{oyuncular}` player count |
| When the server opens | This PC plays a Windows sound and shows a notice |
| When a player joins | The player gets a welcome message and sound (`{oyuncu}` is the name) |
| When a player leaves | The players who stay get a message |
| When the server crashes | This PC plays a Windows sound and shows a notice |

The Minecraft sound can be any sound id (`minecraft:block.note_block.bell`, `minecraft:entity.player.levelup`…); it plays at each player's own position.
Player names and sound ids are checked before they are sent to the server, so a strange name cannot add a command.

## Updating

**From 1.3.0 on, SyHost updates itself, and from 1.3.9 it does it right away.** SyHost asks GitHub for the newest release at start and
**every 5 minutes** (it uses GitHub's "not modified" answer, so this is very light). The moment a release is published it reaches everyone
who has 1.3.9 or newer within minutes; versions 1.3.0-1.3.5 look every 6 hours and only install the next time you open SyHost.
In **Settings → Updates** you choose what happens:
- *Automatic* (default): downloads and checks it, shows a small achievement-style notice (**★ New patch notes! v1.3.9**), then, when no server is
  running and nothing is being installed, closes itself and opens again with the new version after 15 seconds (**Esc** postpones it for this session).
  If a server is running, SyHost does not touch it: the notice says to stop the server, and the update installs as soon as it is stopped.
- *Ask*: only tells you; press Enter in Settings to install.
- *Off*: never looks.

Press **W** on the main menu (or **Ctrl+W** on the server screen) to read the patch notes of the new version; after an update the same
notice says **Updated!** and **W** opens the notes of the version you just got. The download is checked against the SHA-256 on the release page,
against its size and against its own version number; if anything differs nothing changes, and SyHost never goes back to an older version.
Every step is written to `Data\guncelleme.log`, so if an update does not arrive you can see why.
Versions before 1.3.0 have no updater: update them by hand once, as below.

To update by hand:

1. Download the new SyHost from the [Releases page](https://github.com/sykait/SyHost/releases/latest).
2. Close SyHost if it is open.
3. Open the new file. On the folder step choose your SyHost folder. SyHost offers the one your shortcuts open
   (**Update the SyHost on this PC**) and says "SyHost is already here; it will be updated and opened".
4. SyHost replaces `SyHost.exe` in that folder and opens it. Your servers, worlds, settings, Java and playit
   connection stay as they are.

If you choose **Update the SyHost on this PC** and that SyHost is already newer, it is only opened, not replaced.

## Uninstalling

![Uninstall: choose what goes](docs/images/screens/uninstall-en.png)

Open **Settings → Uninstall SyHost**. SyHost lists everything it (or SyHost 0.5.0) left **outside** its folder, one
line each, and you choose with **Space**:

- the Desktop and Start-menu shortcuts and, if SyHost installed it, its font for your user. These are selected.
- what SyHost 0.5.0 left on the PC: its data folder, its program folder, playit in `Program Files`, the font it put
  into Windows, and Java installed on the PC (Microsoft OpenJDK and Eclipse Temurin 8, as 0.5.0 installed them).
  None of these is selected. **Java is never selected by default**, because other programs may use it.
  Lines marked "Windows will ask for permission" need admin rights. The new SyHost still uses that playit, font
  and Java while they are there: read [Coming from 0.5.0](#coming-from-050) before you remove them.
- **the SyHost folder itself**, with your servers and worlds inside. Its line says how many servers go with it: every
  folder in `Servers` counts, also servers you removed from the list. It is not selected, and if you select it,
  SyHost asks you to press Enter a second time. When SyHost closes, it deletes everything inside the folder and then
  shows the folder in Explorer: delete what is left there (`SyHost.exe`, in SyHost Legacy also its `App`
  folder, and any file another program still had open). If the SyHost folder is a link to another place (a junction,
  or a drive mounted into a folder), this line is not offered.

**Enter** removes what is selected. The last screen only offers **Close SyHost**, so SyHost closes at the end.
If you keep the folder, SyHost shows it in Explorer at the end so you can delete it whenever you want (with nothing
selected, Enter goes straight to that screen). Servers outside the SyHost folder are never touched.

## Coming from 0.5.0

- Download the new SyHost and open it as described in [First start](#first-start). The old one-line PowerShell
  installer is not used anymore.
- SyHost 0.5.0 kept its data in `%LOCALAPPDATA%\SyHost`. The first time the new SyHost starts in its folder, it
  **copies** your settings, your server list and your playit connection into its `Data` folder, **once**.
- **The old folder is not deleted.** SyHost leaves a short note in it. You can remove it later with
  Settings → Uninstall SyHost → *Data folder of the old version*. That screen already selects the Desktop and
  Start-menu shortcuts (and SyHost's own font, if it installed one): if you only want to clean up after 0.5.0,
  unselect those lines with Space first. Enter removes what is selected, and at the end SyHost closes
  (**Close SyHost**).
- **Your servers stay where they are** (for example in `%USERPROFILE%\SyHost Sunuculari`) and keep working from there.
  New servers go into `Servers` in the SyHost folder; if you had picked your own server folder in 0.5.0, that one is
  kept (Settings → Server folder).
- **What 0.5.0 installed on the PC is still used** while it is there, so it is not just a leftover:
  - **playit** in `C:\Program Files\playit_gg`, as long as SyHost has no playit of its own in `Data\tools\playit`.
    If you remove it, link playit again in **Settings → Friend connection (playit)**; SyHost then downloads playit
    into its folder.
  - **Java** in `Program Files`. If you remove it, servers that used it don't start (SyHost says "Java 21 not found",
    for example) until SyHost has downloaded that Java into its folder: **Settings → Java** downloads Java 21, and
    adding a server downloads the Java its pack needs.
  - **the Cascadia Mono font** in `C:\Windows\Fonts`. SyHost installs its own copy for your user only during the
    setup, so if you remove this one later, the logo and the animations may not look right.
- The Shortcuts step replaces the old shortcuts with ones that open the new SyHost.
- If you later open another, separate copy of SyHost, it asks before copying the old data again (two copies sharing
  one playit connection would get in each other's way).

---

## Security and antivirus

SyHost is an ordinary program and tries to behave like one:

- Everything it needs stays in its own folder (see [The SyHost folder](#the-syhost-folder)). Opened outside a SyHost
  folder (the first start, or an update from Downloads), SyHost Legacy runs from a temporary copy in
  `%TEMP%\SyHost-Terminal-…`, which is deleted when SyHost closes. SyHost asks for admin rights only when you choose
  to remove something the old 0.5.0 setup installed for the whole PC (Settings → Uninstall SyHost): for its font the
  Windows prompt names SyHost itself, for playit and Java it is their own Windows Installer.
- It never opens a hidden PowerShell or cmd window and never passes encoded commands. It never builds code from text
  while it runs, never removes the "downloaded from the internet" mark from files and never deletes itself through a
  helper program. The programs it runs for you (your server's Java, the mod loader's installer, playit and, in
  SyHost Legacy, Windows' `taskkill` to stop a stuck installer) run without a window of their own; your server's
  console is shown on SyHost's screen. Uninstalling empties the folder while SyHost is still open; you delete the
  rest in Explorer.
- It downloads Java from Adoptium, playit from playit's GitHub releases and the mod loader from NeoForge, Forge or
  Fabric; the mod loader then gets Minecraft and its libraries from Mojang. Mods come from the addresses in the
  `.mrpack` you open (for Modrinth packs: Modrinth's CDN, GitHub or GitLab) and are kept only if they match the SHA-1
  or SHA-512 the pack lists. Java is checked against Adoptium's SHA-256 whenever Adoptium returns one. A downloaded
  playit is kept only if it matches the SHA-256 GitHub lists for it (when GitHub lists one) and Windows finds its
  signature valid. A playit that SyHost 0.5.0 installed in `Program Files` is used as it is.
- Nothing starts with Windows. playit runs only while SyHost is open. If Windows or a security program blocks playit,
  SyHost doesn't keep retrying: the console says so, and **Settings → Friend connection (playit) → Continue** tries
  again.

### Check for yourself that SyHost is clean

Nobody has to take our word for it. Every point below can be checked:

- **The source is public.** Every line of SyHost (both editions, the build scripts and the tests) is in this repository.
- **The exe is built in the open.** The files on the Releases page are built by GitHub Actions
  ([`release.yml`](.github/workflows/release.yml)) from the tagged commit, not on a private computer. The release only
  goes out if the tests pass.
- **Compare the checksum.** The release notes end with the SHA-256 of each exe. In PowerShell:
  `Get-FileHash .\SyHost-1.3.9.exe` must print the same value.
- **Scan it yourself.** Upload the exe to [VirusTotal](https://www.virustotal.com/) or paste its SHA-256 into
  [VirusTotal's search](https://www.virustotal.com/gui/home/search) to see what dozens of engines say. A few engines flag any
  unsigned, unknown program; if one does, see below.
- **VirusTotal pages for 1.3.5 (the previous release; the 1.3.9 pages are added after it is built)** (by SHA-256): [SyHost-1.3.5.exe](https://www.virustotal.com/gui/file/825254e60a3662d7085b985b349482b33c434c84e854ee702b33e7e48ca8e5bf) ·
  [SyHost-Legacy-1.3.5.exe](https://www.virustotal.com/gui/file/b2a0eb787be25367e9c455fde89e020ddb0ae18b529c9ca5b308c3c74c4a093f). VirusTotal only shows a result once someone has uploaded
  the file, so a page may say "Item not found" until it has been scanned once; upload the exe there yourself and compare the
  SHA-256 it shows with the one above.
- **Microsoft Defender is run on every release** by `tests\av\Test-Defender.ps1` (scripts and both exes), and
  `tests\av\Test-Lint.ps1` fails the build when a pattern that malware often uses (hidden shells, encoded commands, code built
  from text, removing the "downloaded from the internet" mark) appears in the code or the exes.
- **No telemetry, no accounts, no ads.** SyHost sends nothing about you anywhere. Its only connections are the downloads listed
  below, plus GitHub's release information for updates (the request carries only SyHost's version number). The optional MCP
  server listens on this computer only, is off by default and needs a token.
- **Updates and plugins are verified.** A new SyHost, and every plugin, is installed only if its SHA-256 matches the one on
  its release page; otherwise nothing changes.

SyHost is not code-signed yet, so SmartScreen may warn the first time and a security program may be extra careful with
a file it has never seen. If yours flags SyHost:

1. Check that the file is the real one: its SHA-256 must match the value at the end of the release notes
   (in PowerShell: `Get-FileHash .\SyHost-1.3.9.exe`).
2. Report it to the vendor as a false positive. For Microsoft Defender:
   [microsoft.com/wdsi/filesubmission](https://www.microsoft.com/wdsi/filesubmission) ("incorrectly detected").
3. Open an issue on GitHub so others know.

Don't turn your antivirus off or add an exclusion for SyHost.

For developers: `tests\av\Test-Lint.ps1` (runs in CI) fails when a pattern that security programs associate with
malware comes back, and `tests\av\Test-Defender.ps1` checks the scripts and both exes with the local Microsoft Defender
before a release.

## FAQ

**Do I need playit?**
No. Without it you can play on your own PC (`localhost`) and with people on your home network. You need it when
friends join over the internet and your connection is behind CGNAT, which is very common.

**Will it slow down my PC?**
SyHost itself is light. The server takes what its performance pack allows (F3): pick **Low** while you play a heavy
game, **Normal** otherwise.

**Can I run two servers at the same time?**
No, one at a time. SyHost won't start a second server while another one is running.

**Does SyHost need admin rights?**
No. Java, playit and the font all go into your own user's space. Only removing things the old 0.5.0 setup installed
for the whole PC asks for permission.

**Where are my files?**
In the SyHost folder: the servers in `Servers` (or the server folder you chose in Settings), everything else in the
`Data` folder, backups in each server's `yedekler` folder. Settings → Open the folder takes you there.

**Which modpacks work?**
Modrinth `.mrpack` packs for NeoForge, Forge and Fabric. Java 8, 17, 21 or 25 is downloaded when a pack needs it
and your PC doesn't have it.

**Which edition should I take?**
SyHost Modern, `SyHost-1.3.9.exe`. SyHost Legacy (Terminal) is the same app for people who like to read the PowerShell scripts.

**Mac or Linux?**
Windows 10 and 11 only.

---

## Building from source

You need Windows, the [.NET 10 SDK](https://dotnet.microsoft.com/download) and the Visual Studio C++ build tools
(for the single-file NativeAOT build), plus Windows PowerShell 5.1, which comes with Windows.

```powershell
build\Build.ps1                       # quick compile check (Debug)
build\Build.ps1 -Publish              # dist\SyHost.exe: SyHost Modern (C#) as one file
build\Build.ps1 -Publish -Terminal    # also dist\SyHost-Terminal.exe: SyHost Legacy (Terminal)
tests\parity\Run-Parity.ps1           # builds, then compares the two editions screen by screen
build\Render-Screens.ps1              # draws the screenshots in docs\images\screens again
```

**Two editions, one screen.** SyHost began as a PowerShell script. **SyHost Modern** (`src/SyHost`) is its C#
port, built with .NET 10 NativeAOT into a single `SyHost.exe`, and it is the reference. **SyHost Legacy**
(`legacy/src`) is the PowerShell app, brought up to the same features; its launcher exe carries the scripts inside.

**The parity test** keeps them identical. Each scenario in `tests/parity/scenarios` describes one moment of the app:
the screen, the language, the servers, the time (frozen), even keys to press. Both editions draw that moment as one
text frame, colors included (`SyHost.exe --frame` and `SyHost.ps1 -TestFrame`), and the two frames must match byte for
byte. CI runs it for every push to `main` and every pull request. The screenshots on this page are drawn from such
scenarios (`docs-*.json`) by `build\Render-Screens.ps1`.

**Texts** come in three languages. The base table is in `legacy/src/Lang.ps1` and `src/SyHost/App/Lang.Table.cs`,
kept the same by hand. The texts of the new screens are written in C# (`src/SyHost/App/Lang.Screens.cs`,
`src/SyHost/Setup/Lang.Portable.cs`, `src/SyHost/Core/Installer.cs`, `src/SyHost/Core/Tray.cs`), and
`build\Sync-Lang.ps1` copies them to `legacy/src/Lang.Screens.ps1` (`build\Sync-Lang.ps1 -Check` only checks that
the copy is up to date).

## Project layout

```
SyHost/
├── src/
│   ├── SyHost/             SyHost Modern (C#, .NET 10, NativeAOT)
│   │   ├── App/            the screens: main menu, server, new server, first start, settings, uninstall; texts
│   │   ├── Core/           Windows layer, server installer, Java, tray icon, settings files
│   │   ├── Setup/          the SyHost folder, shortcuts, font, moving old data, uninstall, folder icons
│   │   └── Assets/         app and folder icons
│   └── SyHost.Terminal/    SyHost Legacy's launcher (one exe that carries the PowerShell app)
├── legacy/                 SyHost Legacy (Windows PowerShell 5.1)
│   ├── src/                SyHost.ps1 and its parts, C# helpers, texts
│   ├── config/             default settings (both editions)
│   └── fonts/              Cascadia Mono, SyHost Craft (SIL Open Font License 1.1)
├── build/                  Build.ps1, Sync-Lang.ps1, Render-Screens.ps1, Build-Banner.ps1, Build-Icons.ps1
├── tests/parity/           Run-Parity.ps1 and the scenarios
├── docs/                   this page in Türkçe and 日本語, images, release notes
└── .github/workflows/      CI and releases
```

---

## How it was made

SyHost is designed and directed by **sykait**: the features, the flow and the look.
The code was written together with AI coding tools.

## License & credit

SyHost is **source-available**: you can view it, download it and use it personally.
**If you build something with it and share it, you must give credit:**

> This project is based on **SyHost** by **sykait** — https://github.com/sykait/SyHost

Selling it or using it commercially without written permission is not allowed. Details: [LICENSE.md](LICENSE.md).
The Cascadia Mono font is licensed under the SIL Open Font License 1.1 ([legacy/fonts/OFL.txt](legacy/fonts/OFL.txt)).
SyHost also carries a small surprise font, "SyHost Craft": [Monocraft](https://github.com/IdreesInc/Monocraft) by Idrees Hassan
with line glyphs from Cascadia Mono, also under the SIL Open Font License 1.1 ([details](legacy/fonts/OFL-SyHostCraft.txt)).

Minecraft is a trademark of Mojang Studios. SyHost is not affiliated with Mojang or Microsoft.
