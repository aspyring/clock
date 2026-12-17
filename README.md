# Coding Clock

A small Windows desktop app for tracking time spent coding. Clock in, work, write down what you did, clock out. Every session is appended to a CSV file you can open in Excel.

Built with C# and Windows Forms (.NET 8).

## Features

- **Clock In / Clock Out** with a live timer (HH:MM:SS) and today's date on screen.
- **Required description:** you can't clock out until you've written what you did.
- **Reset with confirmation:** discards the current session without saving it. A Yes/No warning appears, with "No" as the default, so a stray click or Enter won't wipe anything.
- **Survives closing the app:** the clock-in time is saved to disk, so if you close the window mid-session, the timer picks up with the correct elapsed time next time you open it.
- **Safe saving:** if the CSV can't be written (for example, it's open in Excel), you stay clocked in and nothing is lost. Close the file and clock out again.

## Output

Sessions are appended to a single running log:

```
%USERPROFILE%\Documents\CodingClock\time_log.csv
```

Example:

```csv
Date,Clock In,Clock Out,Duration (HH:MM:SS),Duration (minutes),Description
2026-12-17,14:02:11,15:31:40,01:29:29,89.5,"Built the clock in/out form and CSV export"
2026-12-17,16:10:03,16:48:27,00:38:24,38.4,"Fixed reset confirmation, wrote README"
```

Notes:

- **Date** is the date you clocked in. A session that runs past midnight is still logged under its start date, and the duration stays correct.
- **Description** is quoted, and line breaks in it are replaced with spaces, so each session stays on one row.
- The file is UTF-8 with a BOM so Excel reads it correctly.

The app also keeps a small `session.json` in the same folder while you're clocked in. It's deleted on clock out or reset.

## Requirements

- Windows 10 or later
- [.NET 8 SDK](https://dotnet.microsoft.com/download) (only needed to build; the published exe is self-contained)

## Build and run

Run from source:

```
dotnet run
```

Publish a single-file `.exe`:

```
dotnet publish -c Release -r win-x64 --self-contained -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true
```

The output path is printed at the end of the publish. The resulting exe doesn't need .NET installed.

## Usage

1. Click **Clock In**. The timer starts.
2. Work. Write what you did in the text box as you go, or at the end.
3. Click **Clock Out**. The session is saved to the CSV.
4. If you clocked in by mistake, click **Reset** and confirm to discard the session.

## Project structure

The whole app is one file, `Program.cs`:

- `MainForm` builds the UI in code (no designer files) and handles clock in, clock out and reset.
- Session state is stored as JSON so an unfinished session can be resumed.
- CSV writing is a simple append with proper quote escaping.

## Ideas for later

- Weekly and monthly totals
- Optional project or tag column
- Edit or delete past entries from inside the app
