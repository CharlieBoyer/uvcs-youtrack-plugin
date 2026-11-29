# UVCS YouTrack Plugin

[![Release](https://img.shields.io/github/v/release/CharlieBoyer/uvcs-youtrack-plugin?include_prereleases&display_name=tag&label=release)](https://github.com/CharlieBoyer/uvcs-youtrack-plugin/releases)
![.NET Standard](https://img.shields.io/badge/.NET%20Standard-2.0-blue)
![UVCS validated](https://img.shields.io/badge/UVCS-11.0.16.10694%20validated-success)

A custom **issue-tracker extension for Unity Version Control (UVCS, formerly Plastic SCM)** that links your branches to **JetBrains YouTrack** issues: create branches from tickets, see the ticket state directly in the branch explorer, and post check-in comments back to YouTrack.

> Forked from the original Plastic SCM YouTrack plugin by Diego H. Bustamante (EVS), modernized for current UVCS clients.

## Contents

- [Features](#features)
- [Requirements](#requirements)
- [Install from a release build](#install-from-a-release-build)
  - [Updating an existing installation](#updating-an-existing-installation)
  - [Uninstalling](#uninstalling)
- [Build from source](#build-from-source)
- [Using the plugin in UVCS](#using-the-plugin-in-uvcs)
- [Settings reference](#settings-reference)
- [Troubleshooting](#troubleshooting)
- [Project layout](#project-layout)
- [Links](#links)

## Features

- **Branch-to-issue mapping** — the last segment of a branch name is matched against a configurable prefix (default `yt_`) to find its YouTrack issue.
- **Create branches from tickets** — pick a pending YouTrack issue in the create-branch dialog; the issue is assigned to you and transitioned according to your workflow rules.
- **Branch explorer integration** — linked branches show the ticket title, state and owner; one click opens the issue in YouTrack.
- **Check-in comments** — check-ins are posted as comments on every linked ticket, with an optional changeset link through the UVCS WebGUI.
- **Username translation** — map your UVCS login to your YouTrack login so "my tasks" filtering works even when the two differ.
- **Local caching** — fetched issues are cached for 90 seconds to keep the branch explorer fast.

## Requirements

| What | Details |
|---|---|
| OS | Windows (the extension is loaded by the UVCS desktop client) |
| UVCS client | Validated against **UVCS 11.0.16.10694** (the .NET 7 client). Default install path: `C:\Program Files\PlasticSCM5\client` |
| YouTrack | Any YouTrack Cloud or Standalone instance reachable over HTTP(S) |
| Token | A YouTrack **permanent token** with the **YouTrack** scope (the *YouTrack Administration* scope is **not** required), full value including the `perm:` prefix |
| Rights | Administrator rights on the machine (the extension is installed into the UVCS client folder under `Program Files`) |

## Install from a release build

Prebuilt packages are published on the GitHub [releases page](https://github.com/CharlieBoyer/uvcs-youtrack-plugin/releases). Each release ships a single `uvcs-youtrack-plugin.zip` containing the ready-to-install extension files (latest at the time of writing: **v2.2-alpha**).

### 1. Download

Download the latest `uvcs-youtrack-plugin.zip` from the [releases page](https://github.com/CharlieBoyer/uvcs-youtrack-plugin/releases) and extract it anywhere.

### 2. Copy the files into the UVCS client

1. **Close UVCS completely** (including the tray icon) so no extension DLL stays locked.
2. Copy **all** extracted files into the extension folder inside the UVCS client directory:

   ```text
   C:\Program Files\PlasticSCM5\client\extensions\youtrack\
   ```

   Create the folder if it does not exist. If UVCS is installed elsewhere, use `<your UVCS client dir>\extensions\youtrack\` instead.

   > [!IMPORTANT]
   > Copy the **whole** package, not just the DLL. The loader entry is `youtrackextension.dll`, but it must sit next to its `youtrackextension.deps.json` and the runtime dependency DLLs — copying the DLL alone will not load.

3. If Windows marked the downloaded files as blocked, unblock them:

   ```powershell
   Get-ChildItem "C:\Program Files\PlasticSCM5\client\extensions\youtrack" -Recurse | Unblock-File
   ```

### 3. Register the extension

Open `customextensions.conf` in the UVCS client directory:

```text
C:\Program Files\PlasticSCM5\client\customextensions.conf
```

and add one line (keep any existing lines untouched):

```text
YouTrack=extensions/youtrack/youtrackextension.dll
```

The path is relative to the client directory and uses forward slashes. UVCS discovers custom extensions through this file.

### 4. Start UVCS and configure YouTrack

1. Start UVCS.
2. Open **Preferences → Issue tracking**, add/select the **YouTrack** tracker.
3. Fill in at least **Host** and **Auth Token** (see the [settings reference](#settings-reference)) and press **Test connection** — it should report success.
4. Set **User ID** to your YouTrack login so that "my tasks" can be filtered for you.

### Updating an existing installation

1. Download the new release zip and **close UVCS**.
2. Optional but recommended: rename the old `extensions\youtrack` folder to `youtrack.bak`.
3. Copy all files from the new zip into `extensions\youtrack\`, overwriting everything.
4. `customextensions.conf` needs no change — the entry stays the same.
5. Start UVCS and run **Test connection** again.

> [!TIP]
> The extension is compiled against the issue-tracker API of a specific UVCS client version. If you upgraded UVCS and the extension misbehaves, install a release built for that client version — or [build from source](#build-from-source) against your own client.

### Uninstalling

1. Close UVCS.
2. Remove the `YouTrack=...` line from `customextensions.conf`.
3. Delete the `extensions\youtrack` folder.
4. Start UVCS.

## Build from source

Use this if you want to modify the plugin, target a different UVCS client version, or simply prefer not to use prebuilt binaries.

### Prerequisites

| Requirement | Notes |
|---|---|
| Windows 10/11 | The extension is loaded by the Windows UVCS desktop client |
| .NET SDK (6.0 or newer, 8.0 recommended) | Check with `dotnet --version`. The plugin targets `netstandard2.0` |
| PowerShell available on `PATH` | The post-publish step runs `AddIssueTrackerInterfaceToDeps.ps1` |
| UVCS client installed | Its `issuetrackerinterface.dll` is referenced from `$(UVCSClientDirectory)`, which defaults to `%ProgramFiles%\PlasticSCM5\client`. If the DLL is not found there, the build falls back to the reference copy in `lib\pscm\` |
| .NET Framework 4.8 targeting pack | Only needed to build the **test** project (`net48`) — e.g. via Visual Studio Build Tools. You can skip it by building only the plugin project |
| NuGet.org access | Package versions are pinned centrally in `src/Directory.Packages.props` |

### Build and publish

```powershell
git clone https://github.com/CharlieBoyer/uvcs-youtrack-plugin.git
cd uvcs-youtrack-plugin

# restore and build the whole solution (plugin + tests)
dotnet build src\EVS.PlasticExtensions.YouTrackPlugin.sln -c Release

# publish the extension package
dotnet publish src\EVS.PlasticExtensions.YouTrackPlugin\EVS.PlasticExtensions.YouTrackPlugin.csproj -c Release -o publish\youtrack
```

To compile against a UVCS client installed in a non-default location:

```powershell
dotnet publish src\EVS.PlasticExtensions.YouTrackPlugin\EVS.PlasticExtensions.YouTrackPlugin.csproj -c Release -o publish\youtrack -p:UVCSClientDirectory="C:\Path\To\UVCS\client"
```

### What the publish produces

`publish\youtrack` contains the complete extension package: `youtrackextension.dll`, `youtrackextension.deps.json`, `youtrackextension.runtimeconfig.json` and the runtime dependencies (Newtonsoft.Json, log4net, YouTrackSharp, utils, …).

A post-publish target (`AddIssueTrackerInterfaceToPublishedDeps`) injects `issuetrackerinterface` into `youtrackextension.deps.json` **without copying the DLL** — that assembly is provided by the UVCS client at runtime. If PowerShell is unavailable, publish fails at this step.

> [!TIP]
> The `Debug-Plastic` configuration builds straight into `bin\Debug-Plastic\` — handy to copy over an existing install while debugging.

### Running the tests

```powershell
dotnet test src\EVS.PlasticExtensions.YouTrackPlugin.sln -c Release
```

Most tests are unit tests. `ConnectionTests.YTSharp_VerifyTicketAccess` is marked `[Ignore]` and must be run manually with real credentials in `src/EVS.PlasticExtensions.Tests/App.config`.

### Install your own build

Once published, install it exactly like a release package: copy **all** of `publish\youtrack` into `<UVCS client dir>\extensions\youtrack\` and make sure `customextensions.conf` contains the `YouTrack=extensions/youtrack/youtrackextension.dll` line (see [Install from a release build](#install-from-a-release-build)).

## Using the plugin in UVCS

> The images below are **placeholders** (`docs/images/*.svg`) — replace them with real screenshots.

### Configure the issue tracker

<!-- Placeholder image: docs/images/uvcs-issue-tracker-settings.svg -->
![UVCS issue tracker settings](docs/images/uvcs-issue-tracker-settings.svg)

In UVCS, open **Preferences → Issue tracking**, add the **YouTrack** tracker, then set **Host** and **Auth Token** and use **Test connection** to validate them.

<!-- Placeholder image: docs/images/youtrack-permanent-token.svg -->
![Creating a YouTrack permanent token](docs/images/youtrack-permanent-token.svg)

Create the token from your YouTrack profile (permanent tokens) with the **YouTrack** scope only, and paste the full value **including the `perm:` prefix** into **Auth Token**.

### How branches map to issues

The plugin takes the **last segment** of the branch name (after the final `/`). If it starts with the configured **Branch Name Prefix** (default `yt_`, case-insensitive), the remainder is the YouTrack issue ID:

| Branch name | Prefix `yt_` | Prefix empty |
|---|---|---|
| `feature/yt_SOR-123` | resolves to issue `SOR-123` | probed as issue `yt_SOR-123` (usually not found) |
| `feature/SOR-123` | no task | resolves to issue `SOR-123` |
| `main` | no task | probed as issue `main` (not found) |

> [!NOTE]
> With an empty prefix, *every* branch is probed as an issue ID — branches that are not valid YouTrack issues simply show no task.

### Branch explorer

<!-- Placeholder image: docs/images/uvcs-branch-explorer-task-column.svg -->
![Branch explorer task column](docs/images/uvcs-branch-explorer-task-column.svg)

In the branch explorer, branches linked to a task show the ticket in the task column:

- **Title** — the issue summary plus a `[State]` suffix (unless the state is listed in *Issue states considered closed*), e.g. `Fix login crash [In Progress]`
- **Status** — the YouTrack state
- **Owner** — the issue assignee's YouTrack login (raw, not translated through *Username Mapping*)

Opening the task opens `<Host>/issue/<ID>` in your browser. Fetched issues are cached for 90 seconds.

### Create a branch from a ticket

<!-- Placeholder image: docs/images/uvcs-create-branch-from-task.svg -->
![Create branch from task](docs/images/uvcs-create-branch-from-task.svg)

When creating a branch, the extension lists pending issues using **Create branch issue query** (up to 500 results). Without *Display pending tasks from all users*, the query is prepended with `{<Assignee field name>}: <your YouTrack login>` so only your tasks are listed (the login comes from **User ID**, translated through **Username Mapping** if needed). Creating the branch from a ticket then:

1. **assigns** the issue to you (`for <user>`, with the comment `Assigned by PlasticSCM to user '<user>'.`), and
2. **applies the workflow transition** configured for the issue's current state in **Create branch transitions**, adding the comment `*PSCM - BRANCH CREATED*`.

Name the new branch with your prefix (e.g. `feature/yt_SOR-123`) so the link is picked up automatically.

### Check-in comments

<!-- Placeholder image: docs/images/youtrack-checkin-comment.svg -->
![Check-in comment posted to YouTrack](docs/images/youtrack-checkin-comment.svg)

If **Add checkin comments to ticket(s)** is enabled, every check-in linked to task branches posts a comment to each linked issue:

````markdown
<your check-in comment>

---
[*PSCM - CODE COMMIT #42*](https://uvcs.example.com/repositories/MyRepo/changesets/42)
````

The changeset hyperlink is only included when **Plastic WebGUI Root URL** is configured; otherwise the `*PSCM - CODE COMMIT #42*` line is posted as plain text.

## Settings reference

All settings live in UVCS under **Preferences → Issue tracking → YouTrack**. Settings marked **global** apply to every repository; **User ID** and **Auth Token** are stored per repository/profile.

| Setting | Kind | Scope | Default | Description |
|---|---|---|---|---|
| **Host** | host | global | `http://issues.domain.com` (placeholder) | YouTrack base URL, e.g. `https://<your-instance>.youtrack.cloud`. Use `https:` — SSL is derived from the scheme. Required in practice. |
| **Auth Token** | password | per repo | *(empty)* | YouTrack **permanent token** with the **YouTrack** scope, pasted in full **including the `perm:` prefix**. |
| **User ID** | user | per repo | *(empty)* | Your YouTrack login; used to filter "my tasks" — a `{<Assignee field name>}: <login>` filter is prepended to the create-branch query. Map it through **Username Mapping** if your UVCS login differs. |
| **Branch Name Prefix** | branch prefix | global | `yt_` | Prefix of branch names linked to tickets. Clear it to use the bare issue ID as the last branch segment (e.g. `feature/SOR-123`). |
| **Plastic WebGUI Root URL** | text | global | *(empty)* | Base URL of the UVCS WebGUI (e.g. `https://uvcs.example.com`), used to hyperlink changesets in YouTrack comments. Optional. |
| **Username Mapping** | text | global | *(empty)* | `uvcsUser:ytUser;...` pairs, used **only** to translate the current UVCS user into their YouTrack login when filtering "my tasks". Email-style user ids fall back to their local part. The assignee column always shows raw YouTrack logins, so each team member only needs to map themselves. Leave empty when UVCS and YouTrack logins are identical. |
| **Assignee field name** | text | global | `Assignees` | Name of the issue field holding the assignee, **as returned by the YouTrack API**. The API exposes custom fields under their display name, which is localized on non-English instances — set the localized name (check *Project settings → Fields*, or `GET /api/admin/projects/<KEY>`). `Assignee` is used as an automatic fallback. Used both to read the assignee column and to build the "my tasks" filter, so display and filtering stay consistent; if neither matches, ticket owners are not shown and per-user filtering returns nothing. |
| **Email domain** | text | global | *(empty → legacy fallback `company.com`)* | Domain used to build assignee e-mail addresses (`<login>@<domain>`). Set it to your users' mail domain. |
| **Show issues state in branch title** | boolean | global | `true` | Appends `[State]` to the branch/task title; states listed in *Issue states considered closed* are skipped. |
| **Add checkin comments to ticket(s)** | boolean | global | `true` | Posts a comment to every linked ticket on check-in. |
| **Issue states considered closed** | text | global | `Completed` | Comma-separated list of states that are **not** appended to the branch title. |
| **Create branch issue query** | text | global | `#unresolved order by: updated desc` | YouTrack search query listing pending tasks in the create-branch dialog (max 500 results). Add `project: <KEY>` to scope it. |
| **Create branch transitions** | text | global | `Submitted:Plan;Planned:Start Work;Incomplete:Start Work` | `State:command` pairs applied when a branch is created from a ticket. Commands are YouTrack workflow commands and may contain spaces. |

Syntax notes:

- **Username Mapping** and **Create branch transitions** use `;`-separated `key:value` pairs. Everything after the first `:` is the value, so entries like `Planned:Start Work` work as-is.
- The working mode used by UVCS is **task on branch** (`ExtensionWorkingMode.TaskOnBranch`).

## Troubleshooting

- **"Test connection" fails** — check that **Host** includes the scheme (`https://…`), that the token has the **YouTrack** scope and the full `perm:` prefix is pasted, and that the instance is reachable from this machine. The UVCS client writes details to its logs under the `extensions` logger.
- **The YouTrack tracker does not appear in UVCS** — the extension is not registered or not fully copied: verify the `YouTrack=extensions/youtrack/youtrackextension.dll` line in `customextensions.conf`, that **all** package files are present in `extensions\youtrack\`, and that UVCS was restarted afterwards.
- **Branches show no task** — the last branch segment must start with **Branch Name Prefix** (default `yt_`), and the remainder must be an existing issue ID.
- **Assignee shows as unassigned/empty, or "my tasks" is empty without *Display pending tasks from all users*** — set **Assignee field name** to the field's API display name (localized on non-English instances; `Assignee` is the automatic fallback), and map your own login through **Username Mapping** if it differs from your YouTrack login.
- **No changeset link in YouTrack comments** — set **Plastic WebGUI Root URL**.
- **Windows blocked the extension files** — run `Unblock-File` on the extension folder (see install step 2).
- **Extension errors after a UVCS upgrade** — rebuild from source against the new client (`-p:UVCSClientDirectory=...`) or use a release built for it.

## Project layout

```text
src/
├── EVS.PlasticExtensions.YouTrackPlugin/   the extension (netstandard2.0, assembly name: youtrackextension.dll)
│   ├── YouTrackExtension.cs                IPlasticIssueTrackerExtension implementation
│   ├── YouTrackExtensionFactory.cs         entry point registered in customextensions.conf
│   ├── Core/                               configuration facade + UVCS↔YouTrack translation service
│   └── Infrastructure/                     YouTrack service (YouTrackSharp) + bearer-token connection
├── EVS.PlasticExtensions.Tests/            NUnit test suite (net48)
└── Directory.Packages.props                central NuGet version pinning
lib/pscm/                                   UVCS client reference assemblies (build fallback)
docs/images/                                placeholder screenshots referenced in this README
```

## Links

- [Releases (prebuilt install packages)](https://github.com/CharlieBoyer/uvcs-youtrack-plugin/releases)
- [UVCS task and issue tracking integrations](https://docs.unity.com/en-us/unity-version-control/vcs-plugins/issue-tracking/issue-tracking)
- [UVCS plugins / custom extensions](https://docs.unity.com/en-us/unity-version-control/vcs-plugins/vcs-plugins)
- [UVCS client configuration files](https://docs.unity.com/en-us/unity-version-control/config-files/client-configuration)
- [YouTrack REST API](https://www.jetbrains.com/help/youtrack/devportal/youtrack-rest-api.html)
