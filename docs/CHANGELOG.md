# APRS-Command — Change Log

A running list of changes, newest first, so you can see at a glance what was done and when. Each entry
notes the pull request (PR) it landed in, so it can always be traced back in the git history.
(KE4CON Engineering Standard — `standards/AUDIT-TRAIL.md`, §1.)

---

## 2026-12-19 — Engineering foundation

- Align Codex and Claude with the Full tier. Record review gaps and the proposed recovery exercise in the findings ledger. No runtime changes.

## 2026-12-19 — Emergency operations

- Sync KE4CON 1.5.0 and share P17 between Claude and Codex. Operator trials remain open.

## 2026-12-14

- **Engineering Standard 1.4.1 (PR #181).** Updated the shared rules from 1.3.2. Before proposing a change, check prior decisions, corrections and commitments. Explain what changed and keep the approved choice until the owner agrees to a replacement.

## 2026-12-13

### CalTopo forwarding removed (PR #179)

- APRS Command no longer contains a CalTopo / SARTopo position forwarder. It had no screen to turn it on, so
  no one could have been using it without editing the settings file by hand, and CalTopo work belongs in
  FieldCommand IMS (which imports CalTopo and SARTopo maps for its tactical map). A settings file from an
  earlier version still loads normally; its old CalTopo section is simply dropped.

---

## 2026-12-12

### Automatic checks on three systems, and three bugs fixed (PR #178)

- **Closing APRS Command no longer loses the last stations heard.** Station positions are saved in the
  background; until now, closing the program right after a packet arrived could drop that save. Closing now
  finishes every save still waiting first.
- **The automatic tests no longer contact CalTopo.** The tests for CalTopo forwarding were sending real
  position reports to caltopo.com; they now use a stand-in, so nothing leaves the computer when tests run.
- **CalTopo positions are always sent with a decimal point**, even on a computer set to a language that
  writes decimals with a comma (where CalTopo would have received unreadable positions).
- Every proposed change is now built and tested on Windows, macOS and Linux, and any compiler warning
  stops it. A new test checks that the database engine (SQLite) is a version without a known security problem.
- The engineering standard copy is updated to 1.3.2.

### Adopted the KE4CON Engineering Standard 1.2.2 — registration (Pass 1)

This project now follows the KE4CON Engineering Standard: a copy is in `standards/`, CLAUDE.md imports its one-page summary, and a weekly check warns when the copy falls behind. Nothing in the project's code or documents changed. The adoption audit (comparing the project with every part of the standard and fixing the gaps) follows in later pull requests; its findings go in `docs/internal/audit/FINDINGS.md`.

---

## History before the changelog

To be summarized during the adoption audit from the git history and the project's own notes.
