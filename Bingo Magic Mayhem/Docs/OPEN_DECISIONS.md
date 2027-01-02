# Open Decisions

Last updated: 2026-07-07

These items are not fully locked. Ask the user before hard-coding or broadly implementing them.

## Economy and Progression

- Final mana economy scale.
- Final crystal economy scale.
- Final XP curve and level rewards. Direction set by the product owner (2026-12-31): the first levels go quickly, then each takes longer. Benchmark: about 6 years of daily play to reach Level 417. Draft: 2,000 XP plus 370 for each level already finished (`PlayerLevels` in `economy_tuning.json`), assuming 15 rounds (about an hour) a day at about 1,000 XP each. A level then takes 2 to 3 games at the start, about 1.3 days at 50 and about 10 days at 417. The first 40 rounds each day pay full XP and later rounds pay half (approved by the product owner 2026-12-31, numbers tunable), so someone playing 8 to 10 hours a day would reach 417 in about a year. Changing the curve keeps every player's level.
- Level-up prize amounts. Draft: 100 mana plus 10 per level, 5 crystals plus 1 per 30 levels, and 1 power-up plus 1 per 200 levels.
- Rank points: built for level-ups and daily streak milestones (rules in `LOCKED_DECISIONS.md`). Still to decide: final amounts (drafts in `economy_tuning.json`: 100 per level-up as a Novice up to 1,000 as Sorcerer Supreme; streaks 50 to 1,000 and purchases 10 per dollar, both growing with rank). Not built: purchase points (there is no store yet) and a sending streak for sending the daily maximum of cards day after day (product owner: "possibly").
- Whether the rank bonus (2% to 50%) should also boost the Mana Cauldron and level-up prizes. It now boosts Daily Bonus mana, Daily Spin mana and album rewards.
- Final promotion of `11_RANK_REWARDS_V0.1.md` from working draft to locked rank reward data.
- Final rank-up chest power-up quantities, Clairvoyance durations, star frequency, cosmetic unlocks, card gift/trade eligibility, rounding rules, and implementation timing.
- Final jackpot odds by card count and bet size. Draft (`JackpotBingos`): each bingo in a standard room has a 4% chance to win one spin, at most one a round, and after 55, 28, 16 or 10 plays without a spin (1, 2, 4 or 6 cards) the next bingo is a sure win. A full-round simulation gives one spin in about 33 to 42 plays with 1 card, 17 to 22 with 2, 9 to 10 with 4 and 5 to 6 with 6 (up to 3 power-ups a round); with power-ups all round it is about 25, 13, 6 and 4. A 5/5 card still earns its own spin, about 1 in 1,000 to 3,000 four-card rounds.
- Final ball counts in standard rooms. Draft (`StandardRounds`): 35, 37, 39 or 41 with 1, 2, 4 or 6 cards, up to 2 more by bet, and 2 fewer for each free daub per card, never under 24. This is a middle setting: 0.1.40 (34 to 48 balls) felt too generous and 0.1.41 to 0.1.43 (33 to 36, 3 fewer, never under 20) won too little. Simulated with 4 cards and 5% missed daubs: no bingo in about 15 to 20% of rounds without power-ups, 8 to 10% with 3 and 3% with power-ups all round.
- Where ancient cards come from besides finishing a realm (10 realms in the launch). Each Grimoire potion set has 3 ancient cards, so a 90-day album cannot be finished from realms alone.
- Final room jackpot pot minimums beyond early rooms.
- Final jackpot pot contribution rates.
- Blackout meter name and amounts. Drafts: "Magic Reserve", "Power of Four" and "Total Eclipse" (names in `BlackoutReserve.cs`); a blackout adds 2% with 1 card, 3% with 4 and 5% with 6 (suggested by the product owner; 2% with 2 cards is a guess), 6 blackouts in one game earn 2 spins, and 72 balls are called (`BlackoutReserve` in `economy_tuning.json`). Each 4th room keeps its own meter, because each has its own pot.
- Final ingredient pacing so rooms take weeks rather than minutes. Draft in `IngredientPace`: 10 to 20 games for each first-realm room so a new player restores the realm in a few days, then 100 for the second realm's first room and 200 more for each room after it, up to 2,500 (4 cards, lowest bet; the highest bet is 4 times faster).
- How much bets and card counts raise reward-square and rare-find chances (draft in `RewardChances`).
- Final drop rates for cards, crystals, power-ups, Pandora, club orbs, and ingredients.
- Final mana cauldron capacity/refill scaling. Draft: each potion adds 20 capacity and 20 an hour, times its realm number.

## Daily Bonus and Streaks

- Exact reward values for each day in the 7-day Daily Bonus loop.
- Exact contents of Day 7 Daily Bonus Chest.
- Exact streak milestone chest contents at 7, 14, 30, 60, 100, 180, and 365 days.
- Whether Streak Save cost resets monthly, seasonally, or never.
- Whether Streak Save should ever be earned as a rare item/perk instead of only a crystal recovery.
- Final missed-day grace rules.

## Daily Spin / Bonus Spin

- Daily Spin reward values.
- Daily Spin cadence.
- Whether Daily Spin uses tickets, timers, ads, or a free daily claim.
- Relationship between Daily Spin, Bonus Spin, and any future monetized spin.
- Whether Daily Spin rewards include only currencies/power-ups or also cards/chests.

## Freebies

- Final list of official channels.
- Actual deep-link format.
- Server/backend validation rules.
- Whether redeemed freebies should go directly to inventory or use Inbox receipts.
- Final freebie reward pools and cooldowns.
- Freebie fraud/duplicate prevention.

## Enchanted Reward Trail

- Trail duration.
- Free path reward values.
- Premium path reward values.
- Trail point sources.
- Trail task list.
- Premium unlock price.
- Grand reward contents.
- Whether trail rewards include exclusive cosmetics/titles.

## Inbox and Messaging

- Final Inbox tabs and categories.
- Message expiration durations by message type.
- Which systems route through Inbox versus direct inventory collection.
- Whether Daily Bonus chest contents should create Inbox gifts or open immediately.
- Claim-all behavior for mixed reward types.
- Notification badge rules.

## Realms and Rooms

- Final progression across hundreds of realms.
- Exact unlock rules for special rooms in later realms.
- How often special rooms appear.
- Full list of Realm 2+ gameplay types.
- Whether 6 cards should pay back less. A simulation at the lowest bet puts Bingo mana at about 54% of the entry cost with 6 cards in standard rooms, 42% with 4, 34% with 2 and 27% with 1 without power-ups, and at the highest bet about 177%, 152%, 122% and 103% with power-ups all round (they cost crystals).
- Whether album reward mana should also grow with potions. It is fixed today.
- Whether higher realms increase max bet, room pool, ingredient requirements, XP rewards, or jackpot pot floors.
- How realm restoration affects cauldron, rewards, and unlocks.

## Ingredients and Potions

- Final rarity labels and exact rarity weights.
- Final ingredient counts for every room after spreadsheet tuning.
- How special-room ingredient odds differ from standard rooms.
- Whether potion restoration rewards should include cards, chests, power-ups, cosmetics, or currencies.
- Final Brew Again reward. Draft: 25% of the room's restore mana (`RoomProgression.BrewAgainManaFraction` in `economy_tuning.json`) plus the cards every potion gives (LOCKED).

## Wild Daubs (idea recorded 2026-12-29)

Captured from the product owner. A first playable version was built 2026-12-29 at their request. The draft rules below are not final.

The idea:

- Regular wild daub: when the power-up cycles in, the player gets a few seconds to choose a number present on their board. That number is daubed for free.
- Elevated wild daub: a purchase-only upgrade. The player chooses one number and it is daubed on every board they are playing, not just one.
- It has to feel fair.

Draft rules as built (values in `economy_tuning.json`, `PowerUps`):

- The pick is its own power-up, Telekinetic Sigil, separate from the Wild Sigil. The product owner decided on 2026-12-29 that the drop-and-daub Wild Sigil stays as a standard power-up and the pick is the rare one.
- Using the Telekinetic Sigil from the bank opens the pick at once.
- The player has 8 seconds (`WildDaubPickSeconds`). Ball calls continue, because calls are shared in multiplayer.
- Only uncalled numbers can be chosen. If a number is called during the pick, tapping it is a normal daub and the wild is kept.
- If time runs out, or the round ends first, the game picks a random uncalled number (confirmed by the product owner 2026-12-30). The sigil is never lost.
- The Astral Projection Sigil replaced the 25-crystal All Boards upgrade on 2027-01-02. It uses the same 8-second pick, and a timeout also daubs every board that has the picked number.
- An owned Astral Projection Sigil takes one turn in each bank refill, with 2+ cards. It is never offered for crystals. Only the tester tools can give one until packages exist.
- A chosen square holding a dropped sigil triggers that sigil.
- The Telekinetic Sigil is offered about once every 15 bank refills (`WildDaubOfferChance`), with 2+ cards. It never comes from Pandora or power-up bundles. It has a draft board-reward chance equal to the Wild Sigil's. With none in stock it costs 10 crystals, like any power-up.

Still to decide:

- How players earn the Telekinetic Sigil. The name is one of two the product owner suggested; they have not confirmed it yet. Transmutation Sigil is left free for a future power-up.
- Whether the Wild Sigil, now standard, should also appear with 1 card. It still needs 2+.
- Final pick time.
- Final name for the Astral Projection Sigil (the product owner said "maybe").
- Which purchased packages hold it, how many, and the price.
- Whether it needs a limit per round, so that it feels fair.
## Album / Cards

- Exact Grimoire completion rewards after spreadsheet updates.
- Exact Book of Shadows completion rewards after spreadsheet updates.
- What buying the Book of Shadows adds, now that its cards are won either way. Draft: its page and full-book rewards can only be claimed once it is purchased.
- Per-potion reward values.
- How much Stardust a card's stars are worth when turned in at the Bewitchment Bazaar. The product owner plans this and set the amounts aside for later (2027-01-02); not built.
- What duplicate Book of Shadows cards do. Nothing yet: they are counted, and cleared at the season reset.
- Whether duplicate cards have uses before full Grimoire completion.
- Joker Wild card rules.
- What later seasons contain. For now every season reuses the current sets (product owner, 2026-12-30).
- Whether Book of Shadows must be bought again each season. For now it stays unlocked.
- Whether completed potions with an unclaimed reward should pay out by themselves at season end. For now they do.
- Card pack rarities. Packs hold 5 cards (LOCKED); draft: all 5 are regular cards.
- Card gifting/trading limits, eligibility, cooldowns, recipient model, and restrictions.
- Whether special cards/purchased systems are represented in the same Library UI.

## Covens

- Full role/permission list for High Priestess/High Priest and officers.
- Coven creation cost and requirements.
- Join approval settings.
- Weekly team challenge rules.
- Coven standings scoring.
- Coven emporium inventory and prices.
- Club orb uses.
- Club card item sharing rules.
- Chat moderation/tools.
- Member stats shown in profile.
- Gift/request limits per day and per teammate.

## Bazaar / Shops / Purchases

- Bewitchment Bazaar catalog.
- Purchase currencies.
- Power-up bundle pricing.
- Crystal pricing.
- Book of Shadows purchase price/rules.
- Cosmetic pricing.
- Special event offers.
- Purchase confirmation Inbox behavior.

## Oracle Alley and Madame Solange

- Oracle Alley timing and cadence.
- Whether Oracle Alley opens by album season day, recurring event windows, live ops scheduling, or player-specific triggers.
- Whether Oracle Dust is earned, purchased, granted, or event-limited.
- Oracle Dust pricing and sinks.
- Exact Oracle reading reward table and odds.
- Whether readings can produce hints, wild assets, card packs, lesser rewards, no reward, or other outcomes.
- Whether Book of Shadows ownership grants bonus readings, better odds, bonus reveal information, or bonus access.
- Limits that prevent players from brute-forcing rare, gilded, ancient, or wild assets.
- Final Madame Solange presentation, copy tone, and visual treatment.

## Player Profile and Account

- Final profile fields.
- Profile settings.
- Single sign-on/account binding.
- Device/cloud save behavior.
- Privacy settings.
- Support/contact options.
- Player avatar/companion/cosmetics.

## Tutorial and Onboarding

- First-session flow.
- When to introduce card count, mana bet, daubing, power-ups, ingredients, wheelspin, Den, Library, and Coven.
- Starting balance final values.
- Whether Realm 1 Room 1 is tutorial-gated.

## Visual Fidelity

- Which mockups are layout references versus final art targets.
- When to import real UI assets.
- Card/frame/ingredient art pipeline.
- Final icon set for currencies, sigils, rewards, and badges.
- Accessibility/readability standards for mobile/landscape.
