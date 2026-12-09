# Checklist (Dalamud plugin for FFXIV)

A simple FFXIV in-game checklist:

- Each character has its own list.
- Each entry has a checkbox and can reset automatically:
  - **Daily**: every day at 15:00 server time (UTC).
  - **Weekly**: every Tuesday at 08:00 server time (UTC).
  - **No reset**: stays as it is.
- Resets work even if the game is closed at reset time: when you log back in, expired entries show up unchecked.

In-game command: **`/checklist`**

## Usage

- Type in the field at the top, choose the reset type and press **Add** (or Enter).
- Click the checkbox or the text to check or uncheck an entry.
- **Right-click** the text to edit it (**Edit text**), change its reset (**Reset**), move it (**Move up / Move down**) or delete it (**Delete**).
- The trash icon deletes the entry.

## Requirements (one-time setup)

1. **XIVLauncher** installed, and the game launched **at least once with Dalamud**. This creates the development files the project needs to build.
2. **.NET 10 SDK** (the SDK, not just the runtime): https://dotnet.microsoft.com/download/dotnet/10.0
3. In **VS Code**, Microsoft's **C# Dev Kit** extension (search for it in the Extensions panel, `Ctrl+Shift+X`).

## Building in VS Code

1. Open this folder in VS Code (`File > Open Folder...`).
2. Open the terminal (`Terminal > New Terminal`) and run:
   ```
   dotnet build
   ```
3. The DLL is written to:
   ```
   XivChecklist\bin\x64\Debug\XivChecklist.dll
   ```

The first build takes a little longer because it downloads the Dalamud SDK (NuGet package `Dalamud.NET.Sdk`).

## Loading the plugin in game (one-time setup)

1. In the game chat type `/xlsettings`, go to the **Experimental** tab and add the full path of the DLL to **Dev Plugin Locations**, for example:
   ```
   C:\path\to\XIV-Checklist\XivChecklist\bin\x64\Debug\XivChecklist.dll
   ```
   Save.
2. Type `/xlplugins`, go to **Dev Tools > Installed Dev Plugins** and enable **Checklist**.
3. Type `/checklist`.

When you change the code, build again. If the plugin is loaded in game, disable it first in `/xlplugins` (or close the game), because Windows locks the DLL while it is in use. Then enable it again.

## Data storage

Dalamud stores the configuration in `%AppData%\XIVLauncher\pluginConfigs\XivChecklist.json`. It contains the lists for all your characters.