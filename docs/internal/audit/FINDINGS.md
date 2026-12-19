# APRS-Command — Findings Ledger

Every audit and test session, newest first, and what happened to each finding.
(KE4CON Engineering Standard — `standards/QA.md` and `standards/AUDIT-TRAIL.md`, §2.)

Status: ☑ fixed (name the regression test) · ◐ partial · ☐ open · ⏸ won't-fix (give the reason).

## Adoption audit — KE4CON Engineering Standard v1.5.0 (2026-12-19)

Reviewed 7259281080 against Engineering-Standards 6dca62e482 (Full). Confirmed the Claude import, version workflow, Git attributes, ignore file and change log. The applicable standard documents matched upstream. This review covers repository setup. Product behavior remains unverified.

- ☐ Principles and audit trail. Record an independent source, relevant decision and observed result for the scenario below.
- ☐ Documentation. Verify the guide rebuild and drift check or document the equivalent process. No docs/build_all.py was found. Check recovery steps against the current guide.
- ☐ QA and workflow. Confirm all three platform jobs on this revision.
- ☐ Distribution. Verify release evidence for applicable targets, including signing where required. Record any inapplicable gates with reasons.
- ☐ .NET. Check framework and package pins, cancellation and UI dispatch against STACK-DOTNET.md for applicable code.
- ☐ P17. Disconnect the TNC while composing a message. Recover the draft and confirm reconnecting cannot transmit it automatically. Record first use, repeat use and recovery by supported platform, including elapsed time, errors, prompts and help needed.

## Audit hooks — fill in once, keep current

| Hook | This project |
|---|---|
| **Languages / stack** | C# / .NET 10, Avalonia 11.3.7 desktop, Mapsui maps, SQLite (Microsoft.Data.Sqlite) |
| **Build command** | `dotnet build CrossPlatformAprs.sln -c Release -warnaserror` |
| **Test command** | `dotnet test tests/Aprs.Tests/Aprs.Tests.csproj -c Release` (1,496 tests, 2026-12-12) |
| **Coverage command** | not set up yet |
| **Static analysis / lint** | .NET analyzers in the build (warnings are errors in CI) |
| **Run / launch the app** | `dotnet run --project src/Aprs.Desktop` |
| **Input-parsing surfaces** (fuzz targets, M3) | APRS packet parser (`Aprs.Core`), KISS/AGWPE framing (`Aprs.Transport`); harness in `tests/Aprs.FuzzHarness` |
| **Reference oracle** (M2) | |
| **Concurrency hot spots** (M5) | |
| **Security-sensitive surfaces** (M6) | local REST/WebSocket API (`AprsCommand.Api`), APRS-IS passcode |
| **Real-world side effects** (P8) | transmitting on RF (TNC/KISS), APRS-IS uploads |
| **Canonical spec / docs to check against** (M9) | |
| **Known-latent list** | see CLAUDE.md "Unverified on hardware" |

---

## Candidates for the standard

Lessons from this project that may belong in the KE4CON Engineering Standard for every project
(ADOPTION.md, "How the standard grows"). One line each: the rule or method, the evidence, and why it is
general. Mark ☑ with the standard's version once promoted.

- ☐ <rule or method> — evidence: <session / incident> — general because: <reason>.

---

## Sessions

### 2026-12-14 — Engineering Standard 1.4.1 (PR #181)

Compared the 1.3.2 copy at `0c64423` with the shared standard. Checked the 12 generated files against `sync_standard.py` output from Engineering-Standards commit `5cca288`. This check covers the standards files only. Application behavior was outside its scope.

### YYYY-MM-DD — <Method(s), e.g. M1 Multi-Lens + M3 Fuzz> (<who / where / which hardware>)
Scope: <what was covered — and any cap on it>.
- ☑ <finding> — fixed in PR #N. Test: <TestClass.TestName>.
- ☐ <finding> — open: <why deferred>.

---

## Sessions

### 2026-12-13 — CalTopo forwarder removed (owner's decision)
Scope: every CalTopo reference in code, tests, settings and documents. Not covered: the archived guides in
`docs/archive/` (kept as they were).
- ☑ A CalTopo/SARTopo live position forwarder sat in APRS Command with no decision record, no user manual
  entry and no screen to enable it (only a hand-edited settings file could); the owner's intent is that
  CalTopo work lives in FieldCommand IMS. — Removed `CalTopoForwardingService`, `CalTopoSettings`, its
  start-up wiring, the `calTopo` settings section and its 18 tests; PRIVACY.md, SECURITY.md, the bug-hunting
  playbook and the Programming Guide updated. Decision recorded in CLAUDE.md. Test:
  `AppSettingsStoreTests.Load_FileFromBeforeCalTopoWasRemoved_LoadsAndKeepsEverythingElse` (an old settings
  file with a `calTopo` section loads, keeps every other setting, and loses the section on the next save).

### 2026-12-12 — Pass 2 step 1: CI, zero warnings, packages, test isolation (M0 build + M8 flake hunt)
Scope: build with warnings as errors, package vulnerability audit, the full test suite run repeatedly on
Linux. Not covered: Windows/macOS runs before CI, the docs pipeline, the Help menu, screenshots, the
fuzz harness, the release workflow.
- ☑ CI built on Linux only and allowed warnings. — `.github/workflows/ci.yml`: Windows, macOS and Linux,
  warnings as errors, every test. The build already had 0 warnings; `dotnet list package --vulnerable`
  found nothing.
- ☑ **Tests sent real position reports to caltopo.com** (call sign KE4CON, a made-up map) — the forwarder
  built its own `HttpClient`, so every enabled-forwarding test POSTed to the live service (P8), and the
  count the tests checked dropped whenever the POST failed. — `CalTopoForwardingService` takes an
  `HttpMessageHandler`; the tests use a fake. Test: `OnPacketParsed_ValidPosition_PostsTheReportThroughTheGivenHandler`.
- ☑ Position reports formatted with the computer's own number settings: on a comma-decimal system CalTopo
  would get `lat=41,500000`. — `FormattableString.Invariant`. Test:
  `OnPacketParsed_CommaDecimalCulture_StillSendsDotDecimals` (failed before the fix, passes after).
- ☑ **Closing the program could lose the last stations heard:** `SqliteStationDatabase` saved in fire-and-
  forget tasks and `Dispose` closed the database without waiting, so a save still queued was dropped. Its
  test hid this with a 400 ms sleep and failed about one run in four. — Saves go through a queue, oldest
  first; each is taken off the queue and run under the database lock (one save per lock, so closing can step
  in between); `Dispose` runs whatever is still queued itself, for at most 2 seconds so a flood of packets
  can't hang the exit, then closes. (A first try that waited for the background tasks still lost saves under
  load; a second that held the lock for the whole queue made closing take 32–56 s in the flood test.) Test:
  `Dispose_RightAfterAPacket_StillSavesTheStation` (25 repetitions); the sleep is gone;
  `ConcurrentProcessPacketAndDispose_DoesNotThrow` still passes, in 3 s.
- ☑ No test of the loaded native SQLite version (STACK-DOTNET, CVE-2025-6965). — `NativeSqliteVersionTests`.
- ⏸ **Avalonia 11.3.7; the standard says Avalonia 12** (STACK-DOTNET, DECIDED). — Not open: already decided
  as **P1** in `APRS-Command_Decisions_Log.md` (upgrade deliberately on its own branch with a manual UI pass,
  not urgent); this entry wrongly called it open and was corrected 2026-12-13. Use `Mapsui.Avalonia12` 5.2.0
  or later (stable SkiaSharp).
- ☐ `Microsoft.Data.Sqlite` 9.0.0 and `System.IO.Ports` 9.0.0 while the rest of the stack is .NET 10. No
  known vulnerability; open: move to 10.x in a later package PR.
- ⏸ CalTopo send failures are swallowed with no record (P6: never swallow silently). — Moot: CalTopo
  forwarding was removed on 2026-12-13 (owner's decision, PR #179).
- ☐ `global.json` asks for SDK 10.0.203 or newer; checked here with 10.0.116 (the newest available on this
  machine) by building from outside the repository. CI uses the real version.

### 2026-12-12 — Registered under the standard 1.2.2 (Pass 1; tier: Full, provisional)
Registration only: `standards/`, the CLAUDE.md import, this ledger, the changelog and the version check. Not covered: everything else.
- ☐ Adoption audit (Pass 2): compare the project with each document in `standards/`, fill in the audit hooks above, record each gap here.

## 2026-12-19 | P17 operator review pending

Check a first use, repeat use and disconnected recovery on each supported platform. No operator results claimed by this documentation update.
