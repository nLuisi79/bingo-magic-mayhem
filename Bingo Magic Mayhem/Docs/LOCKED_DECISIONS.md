# Locked Decisions

Last updated: 2026-07-07

These decisions should not be contradicted without explicit user approval.

## Development Direction

- Unity is the chosen implementation/prototype engine.
- Cocos work is useful context, but active forward development is in Unity.
- Prototype visuals can stay rough; rules, systems, and flow integrity matter more right now.

## Core Game Identity

- Bingo Magic Mayhem is a magical bingo adventure, not a casino product.
- The player is restoring realms/rooms by collecting ingredients and completing potions.
- Bingo gameplay, album collection, covens, daily systems, and reward loops are connected through the player's profile.

## Navigation Model

- Player's Den is the account/home hub.
- World Map is the zoomed-out all-realm view.
- Realm Map is the room selection view for one realm.
- Room Home is where the player chooses card count and mana bet.
- Gameplay is the active bingo round.
- Desired navigation:
  - World Map: enter an unlocked realm or return to Den.
  - Realm Map: enter an unlocked room or return to World Map.
  - Room Home/Game: back only, not Den and Map buttons together.

## Realm and Room Progression

- A fully reset new player should start with only Realm 1 Room 1 unlocked.
- Completing/restoring a room unlocks the next room in that realm.
- Completing the final room in a realm unlocks the first room of the next realm.
- The first room of every realm is not globally unlocked from the start.
- A room that has already been restored can be entered again.
- Room 4 of Realm 1 is currently the special blackout room.
- Standard rooms and special rooms are the only broad room categories for now.

## Standard Bingo Rules

- Standard rooms use standard bingo patterns: horizontal, vertical, diagonal.
- Standard rounds do not end after the first bingo.
- Standard rounds do not end just because a jackpot state is reached.
- Rounds can end from room bingo pool exhaustion, ball limit, room objective, or all active human cards reaching max reward state.
- A square that is the last one needed for a bingo is tinted see-through red, whether or not its number has been called (product owner, 2027-01-02). In Blackout rooms only the last open square of the card is tinted.
- A bingo/blackout should not be credited until the needed square has actually been daubed.
- Final called ball should include a visible countdown so the user has a chance to daub it.

## Blackout Rules

- Blackout is special-room gameplay, not a standard room rule.
- A blackout should require the user to daub the required final square; the system should not assume it from called numbers alone.
- Blackout card count should not be forced to 4 cards. Four cards was an example, not a locked requirement.

## Jackpot Wheelspin

- Jackpot wheelspin is a post-round reward moment, not a gameplay setup screen.
- In standard rooms, a card reaching 5/5 bingos earns exactly one jackpot wheelspin.
- In standard rooms any bingo can also win one spin by chance, so daily players see a jackpot about every 8 to 11 plays with 4 cards, 5 to 6 with 6, 15 to 25 with 2 and 31 to 60 with 1 (product owner, 2027-01-02, roughly). No meter: that stays special to the 4th room. Only a bingo the player lands can win; nothing is won while the app is closed or offline. Amounts are drafts in `JackpotBingos`.
- In a realm's 4th (blackout) room, spins come from the player's own magic meter (product owner, 2027-01-02). The player arrives drained, so it starts empty, and only their own blackouts fill it. Every time it fills they earn a spin, 4 blackouts in one game earn a spin as well, and a blackout adds more the more cards are in play. Amounts and names are in `OPEN_DECISIONS.md`.
- Multiple earned spins are spun one at a time, then collected once.
- Wheelspin rewards stack before collection.
- Wheel is mana-only for now.
- The wheel's center button says SPIN while spins remain and COLLECT after all spins are complete.
- Standard wheel results do not reset the room jackpot pot.
- Jackpot, Epic, and Legendary wheel outcomes reset that room's pot to its minimum.
- Room pot values scale the whole wheel.
- For Gilded Azalea Arboretum, the minimum pot is 250 Mana.

## Power-Up System

- During gameplay, players do not choose specific power-ups from inventory.
- The system selects a random eligible power-up into the bank.
- Bank charge cadence:
  - 1 card: ready after 1 valid daub.
  - 2 cards: ready after 2 valid daubs.
  - 4 cards: ready after 4 valid daubs.
  - 6 cards: ready after 6 valid daubs.
- Auto starts off for new players and is remembered after toggled.
- Auto on: bank fires when charged.
- Auto off: bank waits for player tap when charged.
- If selected power-up stock is 0, prototype purchase cost is 10 crystals.
- Telekinetic Sigil (the timed pick) must be extremely rare, roughly once every 10-20 rounds, and only appears for 2+ card play. Wild Sigil is a standard power-up (decided 2026-12-29; the rarity rule used to be on the Wild Sigil).
- Free daubs from power-ups never land on a number that has already been called, so they are not wasted on a square the player can daub themselves (decided 2026-12-29).

## Power-Up Definitions

- Single Sigil: one random square on each active card.
- Multi Sigil: two random squares on each active card.
- Arcane Spark: drops on one card and must be daubed (one card is a draft, 2027-01-02); later should feel like lightning across active cards.
- Fortune Sigil: drops and must be daubed; applies x2 winnings to active cards.
- Wild Sigil: standard; drops and must be daubed; the player then taps any one open square.
- Telekinetic Sigil: rare; a timed pick of any uncalled number. The draft rules are in OPEN_DECISIONS.md, Wild Daubs.
- Astral Projection Sigil (working name): the same timed pick, daubed on every board that has the number. It is its own sigil, not an upgrade, and only comes from purchased packages (product owner, 2027-01-02).
- Presto Sigil: drops on one card and must be daubed (one card is a draft, 2027-01-02); counts that cell as an extra bingo without changing other squares.
- Pandora Sigil is the only chest-style gameplay sigil.
- Board-earned Pandora Sigil goes to inventory for later.
- Inventory-loaded Pandora Sigil opens during gameplay and grants random gameplay power-ups.

## Clairvoyance

- Clairvoyance is earned, purchased, or granted. It is not standard play.
- Clairvoyance is represented by a crystal ball.
- Clairvoyance can be awarded in timed increments such as 15, 30, or 60 minutes.
- When active, it should show in the room/game side rail with remaining time.
- After a called ball, matching unmarked numbers flash after a delay.
- Flashing should affect number text, not the whole cell background.
- Flashing continues until the player daubs the number or the round ends.
- Clairvoyance-assisted daubs should award less XP than unaided daubs.

## Ingredients and Potion Restoration

- Ingredients are room-specific.
- Ingredients are primarily earned through realm gameplay, not generic login rewards.
- A card must earn at least one bingo to award ingredients.
- Base ingredient model: 1 bingo = 1 ingredient.
- Bet multipliers:
  - Past 50% of possible bet: 2x.
  - Past 75% of possible bet: 3x.
  - Highest bet: 4x.
  - For uncommon, rare and key ingredients the multiplier raises the drop chance instead of the amount (same average, one at a time). Draft approach, 2027-01-02.
- Bets and card counts raise the chance of every win: ingredients, regular cards, gilded cards, power-ups and the rest (product owner, 2027-01-02). Amounts are drafts in `economy_tuning.json` (`RewardChances`, `IngredientPace`).
- Ingredient progression should take weeks in real gameplay, not minutes.
- No ingredient count should fall below 3 in tuned data.
- Rooms should have 5-7 ingredient types.
- Standard rooms should mostly have common ingredients, with some uncommon and 1-2 rare/key ingredients.
- Special rooms should have fewer common ingredients and more uncommon/key ingredients.
- A card pack is 5 cards (product owner, 2027-01-02). Single cards are only won in games, by daubing their square; every other source gives packs, plus the gilded and ancient cards below.
- Some rounds end without a bingo, even with 4 cards, but it must stay enjoyable: a middle ground between 0.1.40 and 0.1.41, where most rounds win something (product owner, 2027-01-02). The ball counts are drafts in `StandardRounds`.
- A round never gives an ancient card, and a gilded card from a round is rare (product owner, 2027-01-02). At most one gilded square is placed per round (draft).
- Every potion made, first restore or Brew Again, gives a card pack and a gilded card. Finishing a whole realm gives a card pack and an ancient card on top, once per realm (product owner, 2027-01-02).
- A prize that was won never disappears because the app closed, the connection dropped or Collect was not pressed (product owner, 2027-01-02). It is saved as it is won and added at the next launch.
- Restored rooms keep giving ingredients. Each new full set can be brewed again (Brew Again) for a reward smaller than the first restore; the room stays restored and nothing new unlocks. Approved 2026-12-29.

## Player Starting State

- A new player should not begin with ingredients.
- A new player should begin with enough mana, crystals, and starter power-ups to start playing.
- Crystals should start around 50.

## Player's Den and Inventory Routing

- Player's Den is the account hub.
- Cabinet of Curiosities stores gameplay sigils, timed boosts, and Pandora Sigil.
- Cards belong in Library/Grimoire, not Cabinet.
- Club orbs belong in Covens, not Cabinet.
- Top-right power-up count should remain a general count of all power-ups.
- Clairvoyance remaining time belongs in room/game context, not as the global top-right power-up count.

## Library, Grimoire, and Book of Shadows

- Grimoire is a free collection album.
- Grimoire is a 90-day game-wide event, not an individual user timer.
- Grimoire includes regular, gilded, and ancient cards according to spreadsheet/star-system data.
- Book of Shadows is premium/purchased.
- Book of Shadows contains only regular cards.
- Book of Shadows cards come from the same pot as the Grimoire's regular cards, whether or not the book is purchased (product owner, 2027-01-02).
- Book of Shadows has three 30-day sets inside the same 90-day Grimoire event.
- Timers for Grimoire and Book of Shadows begin simultaneously.
- When the 90 days end, a new season starts right away. Until new sets exist, it reuses the current sets and both books start empty.
- Potion completions reward mana, crystals, and power-ups.
- Full album completion rewards much larger mana, crystals, and power-ups.
- Every card draw is truly random, so duplicates can turn up from the start (product owner, 2027-01-02). Missing cards get no priority.
- Grimoire duplicate cards convert into Joker Wild cards at completion/reset.
- Card wins should reveal what card was added.
- Newly won cards should be marked NEW in the album until viewed.
- Card gifting and card trading belong in the Library/Grimoire collection area, not the Coven member-profile wish list.
- Library/Grimoire is where players should manage missing regular cards, duplicate regular cards, eligible card gifts, and eventual card trades.
- Sent card gifts can still use Inbox as the recipient's delivery/claim layer.

## Coven Rules

- Cards do not display as inventory inside Coven.
- Club orbs belong to Coven systems.
- Covens cap at 50 members.
- Coven leadership/admin roles include High Priestess or High Priest.
- Coven admin area needs accept/deny for join requests.
- Member profile can be a popup.
- Wish lists are only visible to covenmates.
- Wish list items are selected by the requesting player.
- Coven wish lists are for ingredient help.
- Ingredient Ask for Help can launch from ingredient detail, but the help/request model is Coven/social.
- Request limits:
  - Ingredient requests: up to 10 total requested quantity across selected realm ingredients.
  - Example: Sunwarm Dewdrops x5 uses 5 of 10, leaving up to 5 more total quantity across other ingredient requests.
  - Choosing ingredient quantity matters more than the number of visible ingredient slots.
- Wish list refreshes every 48 hours.
- Fulfilled items leave empty slots until reset.
- Fulfilled ingredient quantities reduce or empty the visible wish list until the 48-hour refresh.
- Fulfilled gifts go to the requester's Inbox for collection.
- Club card item sharing is a separate instant-sharing system to define later.

## Daily Bonus, Streaks, Freebies, and Inbox

- Daily Bonus is a 7-day loop.
- Day 7 is a Daily Bonus Chest.
- The true streak is a separate long-running track.
- True streak milestones include 7, 14, 30, 60, 100, 180, and 365 days.
- Streak Save:
  - First save is free.
  - Future saves cost crystals.
  - Prototype cost ladder: 50, 100, 200, 300+.
  - Streak Save should be explicit, not hidden/automatic.
- Daily Bonus, Daily Spin, Freebies, Realm income, and Enchanted Trail are separate reward loops.
- Daily Spin is not the jackpot wheelspin.
- Freebies are social/deep-link rewards, not Daily Bonus claims.
- Freebie links should expire after about two weeks.

## Bazaar, Oracle Alley, and Madame Solange

- Bewitchment Bazaar is the preferred marketplace hub name and should not be replaced without user approval.
- Oracle Alley is the preferred limited-time Oracle/tarot subset inside or near Bewitchment Bazaar.
- Madame Solange Lumiere is the preferred Oracle/tarot NPC or event host.
- Madame Solange's role is Oracle Alley readings/events, not general quest guidance, Daily Bonus guidance, Coven prompts, or album coaching.
- Oracle readings should be chance-based and should not guarantee constant high-value rewards.
- Oracle Alley should preserve scarcity around rare cards, gilded cards, ancient cards, wild assets, and special assets.
- Oracle Alley should not become permanently open with unlimited rare access unless explicitly approved.

## Player Ranks

Rank comes from rank points (product owner, 2027-01-02). This replaces both the Aura Strength score, which was never defined, and the 2026-12-31 rule that Level alone sets Rank. The product owner's level table still holds: level-ups alone reach each rank at the level shown, and other points only get a player there sooner.

- XP fills Level. Level-ups, daily streak milestones and purchases earn rank points. Rank points set Rank.
- The points earned grow with rank.
- Purchases count fully, with no cap: a player who buys more plays more. This replaces the rule that players cannot buy a rank.
- Every level takes more than one typical game, and one game never raises a player by more than one level. The first levels are the quickest, and each level takes longer than the last.
- The top ranks are meant to take many years.
- Ranks are separate from realm difficulty.

| Level | Rank | Bonus |
|---|---|---:|
| 1-19 | Novice | 0% |
| 20-49 | Apprentice | 2% |
| 50-89 | Spellbinder | 4% |
| 90-139 | Mage | 5% |
| 140-199 | Thaumaturge | 10% |
| 200-274 | Mystic | 12% |
| 275-349 | Enchanter | 15% |
| 350-424 | Wizard | 20% |
| 425-499 | Spellmaster | 25% |
| 500-624 | Archmage | 30% |
| 625-774 | Grand Archmage | 35% |
| 775-949 | Paragon | 40% |
| 950-999 | Ascendant | 45% |
| 1000+ | Sorcerer Supreme | 50% |

The table lives in `PlayerRanks` in `economy_tuning.json`. Point amounts are drafts: `PointsPerLevel` there, and streak and purchase amounts in `RankPoints`. The bonus boosts Daily Bonus mana, Daily Spin mana and album rewards (mana and crystals). It will also apply to Enchanted Trail rewards and purchases once those exist.

## Rank Benefit Principles

- Rank progression rewards long-term growth through four benefit lanes:
  - Identity: avatars, frames, daubs, badges, and titles.
  - Daily Comfort: small capped boosts to safe daily/account rewards.
  - Social Help Capacity: more ingredient help capacity and later card gift/trade capacity.
  - Rank-Up Chest: a one-time celebration reward when entering a new rank band.
- Every level-up and rank-up gets its own celebration: the new level in large numbers, the prize, and one Collect button (product owner, 2027-01-01, from a reference game). The prize is mana, crystals and power-ups, with no card pack; a rank-up adds the rank gift. Amounts are drafts in `PlayerLevels` in `economy_tuning.json`.
- Perks requested by the product owner (2027-01-01): new avatars and frames, a one-time rank-up gift of mana, power-ups and crystals, daily mana, bigger daily spin and trail rewards, more friend mana a day, more card gifts a day, bigger album rewards, and extra on purchases. Amounts are drafts in `11_RANK_REWARDS_V0.1.md`.
- Rank benefits should stay readable and limited; not every rank needs to touch every system.
- Mana rewards and the cost of playing grow together (product owner, 2027-01-02; amounts are drafts). Each restored potion, counted as its realm number, raises Daily Bonus mana, Daily Spin mana, level-up mana, and the Mana Cauldron's size and refill. Restore mana rises evenly by realm, like bets.
- Rank raises the highest bet per card (product owner, 2027-01-02; amounts are drafts). Chances follow the bet's share of the player's own range and the jackpot pot counts only what the first rank could bet, so a higher rank is never luckier.
- Rank must not improve core gameplay odds, jackpot odds, jackpot values, rare-card odds, ingredient drop odds, trade value, Coven/event competitive scoring, or room/realm progression requirements.
- Exact percentages, counts, chest contents, and unlocks remain tunable and should not be hard-coded without approval.

## Reference Resources

- **Current source of truth (as of 2026-11-18):** BMM Potions Google Sheet `https://docs.google.com/spreadsheets/d/1DqMJ5OEEApMTrUETyeDbowfqiDpLdRBxOoGN6uavi-4/edit` — realm order, room names, potions, ingredients and amounts. `RealmContentCatalog.cs` mirrors it; rarities are not in the sheet yet.
- Older tuned potion/ingredient spreadsheet (superseded by the sheet above): `BMM Potions Tuned v1.xlsx`
- Older Google Sheets version from prior upload: `https://docs.google.com/spreadsheets/d/1oyHHRWvOl4P3XL8JFm-cmj2_-TCeTvGRRHQVwUpBfAY/edit`
- Daily rewards notes/resource: `daily.docx`
- Comprehensive handoff reference: `C:\Users\nLuis\OneDrive\Desktop\nLuisi Laptop\Bingo Magic Mayhem\Bingo_Magic_Mayhem_Comprehensive_Project_Handoff-jun26.md`
- Project docs GitHub repo: `https://github.com/nLuisi79/bingo-magic-mayhem`
- Mockups and visual references live in the user's `OneDrive/Desktop/nLuisi Laptop/Bingo Magic Mayhem` folder and were used as visual direction, not exact implementation requirements unless explicitly stated.
