# Beta Tester Readiness (5 close testers, Android)

Last updated: 2026-11-28

Status: working checklist for the first closed test. Not a gameplay/economy lock. Reads alongside
`12_BETA_1_PRODUCTION_READINESS.md` (broader Beta 1 plan, last updated 2026-07-10) and `13_BETA_QA_CHECKLIST.md`.

## Scope of this first test

- **Who:** 5 close testers, Android phones, invited directly.
- **How they install:** a sideloaded APK from Tools > Bingo Magic Mayhem > Build Android Tester APK (no Play Store listing yet).
- **Saves:** local to each phone. No accounts and no cloud. A tester who uninstalls loses progress, and that is accepted for this test.
- **Feedback:** the in-game note (tap the version label) plus the Tester Report (Settings > Tester Report > Copy Report), pasted into a message to the team.
- **Nothing is uploaded.** No analytics upload, no crash upload, no account.

## Tester build behaviour (built)

| Item | State | Where |
|---|---|---|
| Tester build flag | Built. `BMM_TESTER_BUILD` define set by the build menu; "Tester Preview" toggle in Prototype Settings shows the same thing in the editor | `Assets/Scripts/Beta/TesterBuild.cs` |
| Version label on every screen | Built. `v0.1.<build>  Tester build  \|  tap for feedback`, bottom-left | `BingoPrototype.TesterTools.cs` |
| "Coming soon" for unfinished features | Built for Bewitchment Bazaar/Oracle, Mayhem Market, Freebies, Enchanted Trail, Relic Wall and Leaders. Den tiles say "Coming soon" and open a short card | `TesterBuild.ComingSoon` |
| Error log | Built. Last 20 errors (first stack line), last 40 game event names, kept in `tester_report.txt` on the phone, capped at 256 KB | `Assets/Scripts/Beta/TesterReportLog.cs` |
| Feedback note | Built. Up to 500 characters, stamped with time and realm/room; survives app restarts | same |
| Tester Report page | Built. Shows notes/errors and has a Copy Report button (clipboard) | Prototype Settings > Tester Report |
| One-click APK | Built. Bumps the version code, builds `Builds/Android/BingoMagicMayhem-tester-0.1.<n>.apk`, debug-signed on this PC | `Assets/Editor/TesterBuildMenu.cs` |
| Reset tools | Present already. Prototype Settings is reachable from the Den settings button (Fresh New Player, Reset Rooms, Room Controls, Beta QA Resets) | `BingoPrototype.DevTools.cs` |

## Systems testers will use, by readiness

Legend: **Ready** = works end to end in the editor and is covered by tests; **Check on device** = works in the editor,
not yet seen on a real phone; **Rough** = works but prototype-level UX/values; **Hidden** = Coming soon in tester builds.

| System | Readiness | Notes |
|---|---|---|
| Bingo rounds (1/2/4/6 cards, mana bet, daubing, power-ups) | Rough / Check on device | Core loop playable. 6-card performance on a mid-range Android is the biggest unknown |
| Room entry screen and bet row | Ready / Check on device | Device-fit tests pass for 12 screen sizes |
| Realm 1 to 10 progression, room restore, unlocks | Ready | Lock rules covered by tests. Room saves use permanent IDs |
| Realm art | Waiting on art | Realms without delivered art show empty potion rings rather than placeholder blocks |
| Ingredients and potions | Rough | Pacing is test-fast (`IMPLEMENTATION_GAPS.md`). Values are Beta draft config |
| Jackpot wheelspin | Rough | Odds are draft |
| Daily Bonus / Daily Spin | Rough | Values are placeholders. Reset buttons exist for testers |
| Inbox | Rough | Prototype UI. Coven/card gifts arrive here |
| Grimoire / Library | Rough | Art placeholders |
| Book of Shadows | Rough | Purchase/access flow is a placeholder. Real-money purchases are not active |
| Player's Den, Cabinet of Curiosities, Apothecary | Rough | Placeholder layouts, but they route correctly |
| Friends, Coven | Rough | Local simulated members only. Testers will not see each other |
| Bazaar/Oracle, Mayhem Market, Freebies, Enchanted Trail, Relic Wall, Leaders | Hidden | Coming soon in tester builds |

## Still to do before sending the first APK

1. **Run one real APK on an Android phone** (yours) and play Realm 1 start to finish. Watch for: frame rate with 6 cards,
   text size, the bottom-left label overlapping anything, the keyboard covering the feedback box, back-button behaviour.
2. **Delivered realm art.** Drop it in per `REALM_HOME_WIDE_ART_SPEC.md`. Importing takes a day or two per batch.
3. **Tester welcome note.** A short message telling testers how to install, what to focus on, and how to send the report.
4. **Decide what the first test is for** (for example "is the bingo loop fun?" or "do players understand potions and
   restoring?"). It decides what is polished first.
5. **Run `13_BETA_QA_CHECKLIST.md`** once on the APK.

## Product decisions recorded as TODO(product)

- Tester package name `com.bingomagicmayhem.tester` (`TesterBuildMenu.TesterPackageName`). Keep it stable through the
  beta, because changing it means testers reinstall and lose saves. The final store package name is still open.
- Which shells are Coming soon (`TesterBuild.ComingSoon`). Move a feature out of the list to open it for testers.
- Project company name is still `DefaultCompany`, and the default app id is the Unity template's. Set both before any store listing.

## Web build (for testing in a browser)

- **Menu:** Tools > Bingo Magic Mayhem > Build Web Tester Package, or **Build Android + Web Tester Packages** to get both
  with the same version number. Headless: `-executeMethod TesterBuildMenu.BuildAllFromCommandLine`.
- **Needs Web Build Support** added to Unity 6000.6.8f1 in Unity Hub (Installs > Add modules).
- **Output:** `Builds/Web/BingoMagicMayhem-tester-<version>-web/` (index.html, Build/, TemplateData/). It is the same tester
  build: Coming soon cards, version label, feedback notes, Tester Report.
- **It must be served from a web host.** Double-clicking index.html does not work. Options: a private (restricted) itch.io
  page, GitHub Pages, or any static host. Gzip with decompression fallback is used, so no special server settings are needed.
- **Web differences** (`Assets/Scripts/Beta/WebBridge.cs`, `Assets/Plugins/WebGL/BmmWebBridge.jslib`):
  - Saves live in the browser's storage (IndexedDB). They are synced every few seconds and when the tab loses focus.
    Clearing site data, or a private window, erases progress.
  - Copy Report uses the browser clipboard. A **Save as File** button downloads the report as a fallback.
  - The browser sets the frame rate. There is no back button (Escape still closes pop-ups).
- `TODO(product)`: where the web build is hosted and who can reach it. A public link would expose unreleased art.

## Known limits of this setup

- **Debug signing.** APKs are signed with this PC's Android debug key. Building on a different PC produces APKs that won't
  install over the old ones, so testers would have to uninstall and would lose saves. Before a wider beta, create a
  project keystore and keep it backed up.
- **The build switches the editor to Android** the first time (a one-off reimport). Play mode still works as before.
- **Local saves can be edited** by a determined tester. That's acceptable for 5 close testers, but not for a public beta
  (see `12_BETA_1_PRODUCTION_READINESS.md`, Save And Account).
