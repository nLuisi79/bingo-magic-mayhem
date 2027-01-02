# Beta QA Checklist

Last updated: 2026-07-10

Status: working QA script for Beta readiness. This is not a gameplay, economy, reward, progression, monetization, or Aura/rank lock document.

Read with:

- `LOCKED_DECISIONS.md`
- `09_OPEN_DECISIONS.md`
- `10_VERIFIED_PROJECT_STATE.md`
- `11_RANK_REWARDS_V0.1.md`
- `12_BETA_1_PRODUCTION_READINESS.md`
- `14_UGS_PRODUCTION_OWNERSHIP_MAP.md`

## Purpose

Use this checklist after each narrow implementation pass to catch routing, claim, persistence, and placeholder-state regressions before they pile up.

## Global Rules To Verify

- Daily Bonus, Daily Spin, Freebies, Realm income, Enchanted Trail, Inbox, and jackpot wheelspin remain separate loops.
- Inbox gifts/cards/messages do not auto-apply before claim/read/clear actions.
- Placeholder systems are visibly labeled as prototype, TBD, disabled, or not active.
- No rank/Aura benefit is applied to gameplay odds, jackpot odds/values, rare-card odds, ingredient drops, trade value, competitive scoring, or room/realm requirements.
- Navigation from Den features returns to Den unless a feature intentionally routes to World Map, Realm Map, Room Home, or gameplay.
- Fresh New Player reset returns the player to only Realm 1 Room 1 unlocked.

## Smoke Test

- Open the project and enter Play Mode.
- Confirm startup reaches the World Map without errors.
- Open Player's Den.
- Open and close each Den route:
  - Profile
  - Library/Grimoire
  - Bewitchment Bazaar
  - Apothecary
  - Relic Wall
  - Cabinet of Curiosities
  - Enchanted Trail
  - Coven Circle
  - Freebies
  - Friends
  - Leaders
  - Mayhem Market
  - Daily Bonus
  - Daily Spin
  - Inbox
- Confirm no modal remains layered behind the current modal after using Back to Den.

## New Player And Reset

- Use Fresh New Player.
- Confirm currencies, inventory, room progress, album state, social state, Trail claim state, and daily/social counters reset to intended prototype defaults.
- Confirm only Realm 1 Room 1 is unlocked.
- Confirm Room 1 can be entered and replayed.
- Confirm reset from Den returns to Den when opened from Den settings.

## Room And Gameplay

- Enter Realm 1 Room 1 from World Map and Realm Map.
- Confirm Room Home shows card count and mana bet controls.
- Confirm Room Home back returns to Realm Map.
- Start a standard round.
- Confirm daubs, bingos, reward preview, and round completion still function.
- Confirm final called ball countdown remains visible.
- Settings > Add Power-Ups lists all nine power-ups, including Telekinetic and Astral Projection. Check +1, +5, Play Next (it is first in the next round) and +1 of Each.
- From Add Power-Ups or Beta QA Resets, queue the Astral Projection Sigil and play 2+ cards. Numbers on more than one board glow purple. Confirm the chosen number is daubed on every board that has it and no crystals are spent.
- Confirm a square turns see-through red when it is the last one needed for a bingo, and clears once the line is finished.
- Open All Called Numbers and daub a number late, including the last ball. It must leave Missed Daubs at once, and the list after the round must only show squares that are still open.
- Play 10 four-card rounds in a standard room. Expect one or more without a bingo, no ancient card from a round, and at most one gilded card in a round. Arcane Spark and Presto should drop on one card only.
- After the countdown, confirm the cards that landed bingos are labelled, their lines light up one at a time, the other cards are dimmed, and See My Rewards opens the round summary. With no bingos the summary opens straight away.
- Confirm gameplay does not expose Den and Map buttons together in contradiction of the locked navigation model.

## Room Restoration And Realm Progress

- Complete enough progress to restore a room using test controls if needed.
- Confirm restoring Room 1 unlocks Room 2.
- After the potion celebration, confirm Continue opens the card pack and shows the card, then returns to the map.
- Confirm restored rooms remain replayable.
- Confirm final room completion unlocks the next realm's first room only.

## Jackpot Wheelspin

- Earn or grant a pending jackpot wheelspin.
- Settings > Beta QA Resets > Next Bingo Wins a Jackpot Spin, then play a regular room. The first bingo shows JACKPOT BINGO! SPIN WON, the winning card says SPIN WON! and is purple on the cards screen, and the summary and the wheel agree. No card shows jackpot progress such as 1/5. A round with no bingo wins nothing.
- Win a jackpot bingo, then close the game before the round ends. On return, Your Prizes Are Safe says how many bingos you landed and that they won the spin. Close a round before any bingo and confirm no spin appears.
- Confirm jackpot wheelspin opens as a post-round/claim moment, not setup.
- In a realm's 4th room, confirm the Magic Reserve starts drained, each blackout adds 2% with 1 or 2 cards, 3% with 4 and 5% with 6, and the amount is kept for the next game and after a restart.
- Confirm a spin is earned when the reserve fills and when 4 cards black out in one game (2 spins for all 6), and not for a single blackout otherwise.
- On room entry, confirm the reward-square and rare-find chances shown rise with more cards and with a higher bet.
- Jump to the next rank in Beta QA, then confirm the highest bet in a room went up, the perks page shows it, and the chances at the highest bet stayed the same.
- Confirm every Bingo still earns an ingredient, and that uncommon and key ingredients arrive one at a time and only now and then.
- Confirm multiple spins stack before collection.
- Confirm rewards are not granted until Collect.
- Confirm Daily Spin remains separate.
- Restore a potion, then confirm the Daily Bonus, Daily Spin mana and Mana Cauldron size and refill all went up.

## Daily Bonus

- Open Daily Bonus from Den.
- Confirm it is direct-claiming and not Inbox-routed.
- Claim once.
- Confirm claimed state persists until reset.
- Confirm Daily Bonus close returns to Den.
- Confirm Daily Bonus does not alter Daily Spin state.

## Daily Spin

- Open Daily Spin from Den.
- Confirm it is separate from Daily Bonus and jackpot wheelspin.
- Spin once.
- Confirm result is applied directly according to prototype behavior.
- Reset Daily Spin from dev settings.
- Confirm reset returns to Den when launched from Den settings.

## Inbox

- Open Inbox.
- Switch between Messages, Cards, and Gifts.
- Confirm messages can open from row click and Read/Open.
- Confirm Read marks messages read.
- Confirm Reply opens the friend message composer when applicable.
- Confirm card gifts require claim before applying.
- Confirm Claim All does not affect messages as reward grants.
- Confirm Clear All reads/clears message items only.

## Freebies

- Open Freebies.
- Confirm official social links are visible.
- Simulate social freebie redemption.
- Confirm redemption applies directly and does not route through Inbox.
- Confirm duplicate/expiry behavior remains labeled prototype until backend validation exists.

## Friends

- Open Friends.
- Confirm friend list, incoming requests, sent requests, add/search placeholder, block/report, and message actions are visible.
- Confirm Give 10 and Claim daily mana actions show current same-day capacity.
- Confirm same-day send/receive state persists after leaving and reopening Friends.
- Confirm blocked friends cannot receive mana/message actions.
- Confirm sent messages route to Inbox > Messages.
- Confirm friend mana does not grant or deduct inventory until Aura-rank limits and economy behavior are approved.

## Coven

- Open Coven Circle.
- If not joined, confirm Find/Join Coven discovery placeholder works.
- If joined, confirm member list and member popup open.
- Confirm member wish list remains ingredient-focused.
- Confirm Coven gifts route to requester Inbox for collection.
- Confirm card gifting/trading is not managed from Coven wish lists.
- Confirm Bazaar -> Coven clears Bazaar modal before opening Coven.

## Library, Grimoire, And Book Of Shadows

- Open Library/Grimoire.
- Confirm Grimoire and Book of Shadows are separate.
- Win a prize square, then close the game before the round ends. Reopen it and confirm "Your prizes are safe" lists the prizes. Repeat on the round summary before Collect, and on the jackpot wheel before Collect.
- Play until a round wins a card. Confirm the card reveal shows it and the book's count goes up by the same number, including after closing and reopening the game.
- Confirm card states are readable: missing, owned, duplicate, selected, and NEW where applicable.
- Open card gifts.
- Confirm only extra regular Grimoire duplicates are giftable in the prototype.
- Confirm incoming card gifts route to Inbox > Cards and require claim.
- Confirm Library -> Inbox clears the Library modal before opening Inbox.

## Ingredients, Apothecary, Ask For Help, And Use Wild

- Open Apothecary.
- Confirm Apothecary presents potion-only content.
- Confirm Cabinet-only items do not appear as Apothecary inventory.
- Open ingredient detail from Grimoire/potion flow.
- Confirm Ask for Help opens from ingredient detail, not as a standalone Coven hub responsibility.
- Confirm Use Wild is a card-to-card confirmation and does not have a separate inventory screen.

## Cabinet Of Curiosities

- Open Cabinet.
- Confirm playable sigils, Clairvoyance/timed boosts, Pandora Sigil, and power-up inventory live here.
- Confirm cards and Club Orbs do not live here.
- Confirm activating Clairvoyance returns to the expected flow and shows in room/game context.

## Enchanted Trail

- Open Enchanted Trail.
- Confirm free-path placeholder nodes show Collect/Claimed/Locked state.
- Claim an unlocked placeholder node.
- Confirm claimed state persists after leaving and reopening Den.
- Confirm Fresh New Player resets claimed Trail state.
- Confirm no inventory reward grant occurs.

## Oracle Alley And Madame Solange

- Open Bewitchment Bazaar.
- Confirm center area is the card/crystal swap cart placeholder.
- Confirm Oracle Alley opens Madame Solange's reading-table prototype.
- Select face-down cards.
- Confirm reveals are preview-only and do not grant rewards.
- Confirm Book of Shadows bonus is placeholder-only.
- Confirm reading cadence, costs, dust conversion, odds, and rewards remain unresolved.

## Leaderboards

- Open Leaders.
- Switch between Friends, Team/Coven, and Global tabs.
- Confirm standings are static prototype rows only.
- Confirm no rewards, scoring formula, seasons, backend sync, or competitive economy behavior is active.

## Mayhem Market

- Open Mayhem Market.
- Confirm Mana, Crystals, Card Packs, Cosmetics, Special Offers, and Restore Purchases categories are visible.
- Confirm all purchase buttons are disabled.
- Confirm no prices, grants, receipts, restore purchases, platform IAP, or monetization tuning is active.

## Profile, Aura, Rank, And Settings

- Open Player Profile.
- Confirm player name/avatar/rank/level/mana/crystals/album/room/basic stat placeholders appear.
- Confirm Rank matches the level table in `LOCKED_DECISIONS.md` in the Den, profile and rank list.
- Confirm Rank Perks (Profile) pages through all ranks, and a rank-up gift can be collected once. Settings > Beta QA Resets > Level Up Now and Jump to Next Rank show the level-up and rank-up celebrations; confirm the totals rise by the amounts shown.
- Claim the Daily Bonus seven days running (Beta QA Resets > Daily Bonus: Next Day) and confirm day 7 shows rank points earned, and that Rank Perks shows that many fewer points to the next rank.
- Confirm sound/notification/login/avatar/frame/dauber controls are placeholder-safe.
- Change avatar, frame, dauber, Sound, and Notifications selections; restart Play Mode and confirm they persist. Confirm the chosen avatar and frame show on the world map, and the chosen background shows behind the avatar, and the chosen dauber's picture marks squares in a round.
- Use Fresh New Player and confirm avatar/frame/dauber return to defaults while Sound/Notifications remain unchanged.
- Confirm Fresh New Player does not replace the stable local guest identity.
- Edit the display name, restart Play Mode, and confirm the normalized name persists.
- Confirm invalid display-name characters/lengths are rejected as local Beta validation and are not presented as final moderation rules.
- Confirm profile-settings journal payloads do not contain display-name text.
- Drop a correctly named test avatar/frame Sprite into the documented cosmetic Resources paths and confirm Profile/Avatars previews use it without changing the saved cosmetic id.
- Remove the test Sprite and confirm the placeholder rendering returns without corrupting profile state.

## Local Infrastructure

- Run the edit-mode `InfrastructureServiceTests` suite.
- Confirm durable snapshots round-trip and recover from a malformed primary file through the last-known-good backup.
- Confirm journal sequence numbers continue monotonically after reopening the journal.
- Confirm status changes append transition records rather than rewriting existing actions.
- Confirm a local guest id remains stable across facade recreation.
- Confirm local Remote Config reads typed supplied defaults and returns explicit fallbacks for missing values.
- Confirm Remote Config safety diagnostics show policy `infra_remote_config_safety_v0.1`, UGS adapters off, profile Cloud Save sync off, journal upload off, analytics upload off, diagnostics export on, risky enabled count 0, missing required key count 0, and unknown key count 0 for the default local composition.
- Confirm analytics safety diagnostics show policy `analytics_safety_v0.1`, consent blocked, live upload blocked, allowlisted infrastructure and first-pass feature analytics rows counted separately from local-only blocked rows, and Remote Config bypass blocked.
- Trigger room entry, round start, bingo claim, round completion, daily bonus claim, daily spin claim, inbox reward claim, inbox message read, and inbox bulk clear flows, then confirm they appear as allowlisted local analytics events rather than blocked local-only rows.
- Trigger round reward collect, room restore, album reward claim, social freebie redeem, ingredient help request send, friend mana send/receive, coven orb contribution, wild-card use, coven wish gifting, coven emporium purchase, and jackpot collect, then confirm they also appear as allowlisted local analytics events with safe normalized context only.
- Confirm the helper-backed analytics payload path still omits message body text, keeps social payloads free of chat/message text, and continues using reusable infrastructure schemas for room context, inbox reward shaping, and the local analytics event catalog.
- Confirm export safety diagnostics show policy `diagnostics_export_safety_v0.1`, local file export enabled, payload-free export required, external share blocked, in-app share blocked, clipboard copy blocked, and Remote Config unable to silently disable the local support export path.
- Confirm test-only risky Remote Config values are reported as blocked diagnostics and do not enable live UGS, Cloud Save upload/download, or journal upload.
- Confirm UGS packages are resolved but no live cloud calls, analytics uploads, adapter define, or gameplay-state migrations are active in this pass.
- Confirm diagnostics composition reporting shows desired versus active providers, and that any requested UGS-backed identity/analytics/profile-sync providers still fall back to local-first providers in the current build.
- Confirm profile/settings changes append local journal records and malformed profile snapshots recover through the last-known-good backup.
- Open Prototype Settings > Persistence and confirm identity is redacted, snapshot schema/health is visible, and journal counts appear.
- Open Prototype Settings > Persistence and confirm the composition section shows desired versus active providers, plus explicit local-fallback reporting when UGS-backed providers are requested in configuration.
- Confirm identity safety diagnostics show policy `identity_safety_v0.1`, provider `local_guest`, cloud auth off, account linking blocked, recovery blocked, and Remote Config bypass blocked.
- Export a safe diagnostics summary and confirm it contains no full player id, journal payload, action id, idempotency key, message content, or token.
- Confirm Prototype Settings > Persistence shows journal sync staging with live uploads off, active upload eligible 0, and sensitive/unapproved row counts separated.
- Confirm Prototype Settings > Persistence shows Profile Cloud Save Sync with live sync off, upload blocked, download blocked, adapter compiled no, and key `bmm.profile_settings.v2`.
- Confirm Profile Cloud Save Sync also shows conflict policy `profile_cloud_conflict_policy_v0.1`, local snapshots authoritative, remote overwrite blocked, automatic merge blocked, gameplay sync blocked, and five blocked approval gates.
- Confirm the disabled profile/settings Cloud Save facade does not create remote writes or reads when changing display name, avatar, frame, dauber, sound, or notification settings.
- Confirm safe diagnostics export includes journal policy counts only and still excludes payloads, action ids, idempotency keys, messages, tokens, receipts, and full player ids.
- Confirm an older supported snapshot migrates one schema step at a time and records `snapshot_migrated`.
- Confirm a snapshot newer than the client is rejected rather than silently overwritten or downgraded through its backup.
- Confirm the panel provides no journal clear/retention action while retention policy remains unresolved.
- Confirm journal retention diagnostics show policy `journal_retention_policy_v0.1`, retention/archive/compaction/delete all disabled, export redaction required, and planning-only candidate counts for archive/compaction/delete.
- Confirm Prototype Settings > Persistence shows Export Safety with local-file-only export, external share blocked, and explicit checks for payload-free contract and sensitive-row redaction warnings.
- Confirm the five approved UGS package entries resolve in Package Manager and update `packages-lock.json` before enabling the adapter define.
- Confirm Prototype Settings > Persistence shows UGS preflight with packages resolved, live calls off, and project-link/consent/Cloud Save policy still blocked.
- With `BMM_UGS_ADAPTERS` absent, confirm the local-first path still starts and profile/settings work with network unavailable.
- Do not enable the adapter define until the development environment is linked and Analytics consent behavior is verified.
- Unity EditMode `InfrastructureServiceTests` last passed 40/40 on 2026-07-10 after the final local-only analytics coverage pass. The composition-scaffold pass adds three more EditMode tests for the next Unity Test Runner pass.

## Documentation Follow-Up After Each Pass

- Update `CURRENT_PROTOTYPE_STATE.md` when behavior, scope, or persistence changes.
- Update `09_OPEN_DECISIONS.md` only when an open issue is added, changed, or resolved.
- Update `10_VERIFIED_PROJECT_STATE.md` only after a larger audit or confirmed decision shift.
- Update `12_BETA_1_PRODUCTION_READINESS.md` when readiness status changes.
- Keep archive/chat exports as reference only unless reconciled into locked/current docs.
