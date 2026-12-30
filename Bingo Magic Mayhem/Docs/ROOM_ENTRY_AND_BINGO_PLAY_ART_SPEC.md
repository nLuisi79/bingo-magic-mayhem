# Room Entry and Bingo Play Art Spec

Status: **draft for approval** (2026-12-26). The style and room entry placements marked LOCKED come from `07_UI_VISUAL_DIRECTION.md`. New sizes and file names here are PROPOSED. The game does not load any of these new files yet; the code comes after the layout is approved.

Goal: one finished path in Sunpetal Conservatory, from the realm map to room entry to bingo play. Round end follows and reuses the same kit. Later realms then need only a background pair, potions and ingredients.

## 1. How to deliver

- **Sending images in chat is fine.** Caption each one with its name from this spec. Cutting, resizing, naming and importing happen on the game side.
- **Transparent PNG is best.** Otherwise use one flat background colour that appears nowhere in the piece.
- **Sheets are welcome** for icons, balls and daub marks. Leave clear space between items, with nothing overlapping.
- **No words or numbers in the art.** The game draws all names, prices, counts and bingo numbers.
- **No baked-in shadows on a floor or panel.** A soft shadow that belongs to the object is fine.

Sizes below are pixels to deliver. The stage is 1600 x 900 units; small pieces are 2 px per unit, backgrounds 1.2 px per unit.

**"Stretchy" pieces** are cut into nine parts so one image fits many sizes. Corners stay as painted and the middle stretches. Keep ornament inside the stated corner size, and keep the edges and middle plain.

### Style

- Bright, polished storybook look for a casual mobile game, with rounded shapes and clean silhouettes.
- Cream parchment, warm gold bevelled borders, deep purple banners, green action buttons, and lavender, magenta and teal magic.
- Avoid dark gothic, casino styling, photorealism, grey stone and tiny busy detail.
- LOCKED style anchor: the approved **Blossomveil Promenade** room entry image. It is not in this project folder, so please send it before batch 1 is painted.

## 2. Already done: reuse, do not repaint

| Need | Existing art |
|---|---|
| Mana, crystal and power-up counters, plus button | World map `profile inventory` set |
| Four Sunpetal potions, with empty silhouettes | `realm_home/sunpetal/ui/potions/` |
| Clairvoyance eye | `Resources/Clairvoyance.png` |
| Left and right arrows | `realm_home/shared/nav-left`, `nav-right` |

## 3. Batch 1: shared kit (7 images)

Used on both screens, then again in round end, Profile, Den and Bazaar. Folder: `Assets/Resources/prototype/ui/shared_kit/`.

| File | Pixels | Stretchy corner | Notes |
|---|---|---|---|
| `kit-panel-parchment.png` | 512 x 512 | 96 | Cream centre, thin gold border. Dark text sits on it. |
| `kit-panel-purple.png` | 512 x 512 | 96 | Deep purple centre, gold border. White and gold text sits on it. |
| `kit-button-green.png` | 512 x 128 | 56 sides, 40 top and bottom | Main action: Play, Restore, Collect |
| `kit-button-purple.png` | 512 x 128 | same | Secondary action: Back, plus, minus |
| `kit-button-grey.png` | 512 x 128 | same | Unavailable. Same shape, clearly inactive. |
| `kit-select-glow.png` | 512 x 512 | 96 | Gold glow outline with an empty centre |
| `kit-badge.png` | 256 x 96 | 40 sides, 32 top and bottom | Small purple and gold tag |

## 4. Batch 2: room entry

Folder: `Assets/Resources/prototype/ui/room_entry/`. Ingredients go in `Assets/Resources/prototype/ui/ingredients/sunpetal/`.

### Layout

Positions are from the screen centre, in stage units. **The placement is LOCKED; the exact sizes and coordinates are PROPOSED.**

| Region | Size | Centre | Change from today |
|---|---|---|---|
| Back button, top left | 112 x 64 | -720, 405 | Moves clear of the title |
| Counters, top right | 3 at about 220 x 60 | 250, 480, 710 at y 405 | Kept, uses finished art |
| Title card, top left to centre | 1100 x 140 | -230, 285 | **Potion goes on its left side** |
| Jackpot wheel, top right | 330 x 150 | 615, 285 | Large pot amount |
| Ingredient strip, full width | 1540 x 130 | 0, 130 | **Icons with counts replace the text list** |
| Restore button and reward | right end of the strip | | Mana and card pack; never a chest |
| "Pick Cards to Play" | 1180 x 50 | 0, 30 | |
| Four card tiles: 1, 2, 4, 6 | 330 x 285 each | -570, -190, 190, 570 at y -155 | Adds a picture |
| Card view toggle, bottom left | 240 x 78 | -660, -380 | **New** |
| Mana bet, bottom centre | 700 x 78 | 0, -380 | Kept |
| Active power-ups, bottom right | 240 x 78 | 660, -380 | **New; Clairvoyance moves here** |

### Art (11 images)

| File | Pixels | Notes |
|---|---|---|
| `sunpetal-room-entry-bg-wide.png` | 2640 x 1620 | Soft conservatory interior. Panels cover most of it, so keep it calm and low contrast. Everything important stays in the centre 1920 x 1080. One picture serves all four rooms. |
| `room-entry-title-plate.png` | 1024 x 280 | Purple and gold banner. Stretchy: 160 sides, 80 top and bottom. Left 280 px stays plain for the potion. |
| `room-entry-ingredient-ring.png` | 256 x 256 | Round gold frame with an empty centre |
| `room-entry-cards-1.png`, `-2`, `-4`, `-6` | 520 x 240 each | A fan of 1, 2, 4 or 6 small bingo cards. Plain squares, no numbers. Exact count matters. |
| `room-entry-jackpot-wheel.png` | 512 x 512 | Whimsical magic wheel; not a casino wheel. No text. |
| `icon-card-pack.png` | 256 x 256 | Sealed magical card pack |
| `icon-mode-standard.png` | 128 x 128 | A line of five daubed squares |
| `icon-mode-blackout.png` | 128 x 128 | A fully daubed card |

### Sunpetal ingredients (20 icons, 256 x 256 each)

One sheet of five per room is ideal. Each icon must be recognisable at 80 px and must not look like jewellery. Names come from the generated realm catalogue, which mirrors the Google Sheet.

| Room | Ingredients |
|---|---|
| Gilded Azalea Arboretum | Gilded Azalea Petals, Sunwarm Dewdrops, Honeyglow Pollen, Amberroot Shavings, **Golden Heartseed** |
| Thorn-Tangled Terrace | Velvet Thorn Tips, Terrace Moss Tufts, Rosegold Sap Drops, Thornheart Bud, **Bramblelace Fibers** |
| Pollenspire Fountain | Spire Pollen Grains, Fountain Dewdrops, Nectarflow Ribbons, Lilygold Filaments, **Pollen Dust** |
| Solstice Bloom Glasshouse | Sunlit Glass Slivers, Golden Hour Motes, Prismvine Twine, Dawnmirror Fragments, **Golden Stamen** |

Bold marks each room's key ingredient, which can look a little more special. File name: the ingredient in lowercase with hyphens, such as `gilded-azalea-petals.png`.

These pairs need clearly different shapes:

- Sunwarm Dewdrops and Fountain Dewdrops
- Honeyglow Pollen, Spire Pollen Grains and Pollen Dust
- Sunlit Glass Slivers and Dawnmirror Fragments

## 5. Batch 3: bingo play

Folder: `Assets/Resources/prototype/ui/bingo_play/`. Daub marks use the existing cosmetics folders.

### Layout first: the squares are too small

| Cards | Square today | Card today | Square PROPOSED | Card PROPOSED |
|---|---|---|---|---|
| 1 | 103 | 561 x 647 | no change | no change |
| 2 | 85 | 471 x 557 | no change | no change |
| 4 | 46 | 264 x 336 | **62** | 344 x 386 |
| 6 | 44 | 254 x 326 | **62** | 344 x 386 |

On a typical phone, today's six-card square is about 20 dp, a very small tap target. The proposal makes it about 28 dp. That is still below the usual 48 dp guidance, but it is close to the limit for showing six full cards at once.

To make the room:

- Centre area grows from 1010 x 720 to 1060 x 790.
- Header slims from 94 to 80 high, and the status line moves into it.
- Each card's header and footer shrink from 90 to 60 in total.
- Side rails share the remaining 540 width.

Two fixes belong in the same pass: called balls take the colour of their letter (today it depends on their place in the queue), and the left rail text that can overlap in multiplayer gets its own space.

### Art (32 images)

| File | Pixels | Notes |
|---|---|---|
| `sunpetal-bingo-bg-wide.png` | 2640 x 1620 | A quieter, softly blurred version of the room entry scene. Lowest contrast behind the cards. |
| `bingo-card-frame.png` | 512 x 512 | Stretchy, corner 48. Visible border at most 16 px, because it shrinks around six cards. |
| `bingo-header-tile.png` | 128 x 96 | White to light grey only; the game tints it for each letter. |
| `bingo-cell-open.png` | 128 x 128 | Nearly flat cream. Dark numbers must read instantly. |
| `bingo-cell-winning.png` | 128 x 128 | Bright gold |
| `bingo-cell-free.png` | 128 x 128 | Small star or moon emblem, leaving room for the word FREE |
| `bingo-cell-alert.png` | 160 x 160 | Clairvoyance glow around a square, with an empty centre |
| `bingo-ball-b.png`, `-i`, `-n`, `-g`, `-o` | 256 x 256 each | Glossy ball with a plain white centre disc for the number |
| `bingo-win-burst.png` | 1024 x 1024 | Star and sparkle burst with a clear middle |
| `bingo-powerup-ring.png` | 320 x 320 | Round button frame. The game draws the charge progress. |
| `icon-card-regular.png`, `-gilded`, `-ancient` | 128 x 128 each | Tiny reward shown in a square's corner; use silhouette and colour only. |

Letter colours, matching the current game:

| B | I | N | G | O |
|---|---|---|---|---|
| Red `#C71F1A` | Orange `#F08A0F` | Green `#2EA31F` | Blue `#0D59C7` | Purple `#801FBD` |

**Power-up icons** (8, at 256 x 256), named `powerup-<name>.png`. They appear on the power-up button and inside squares, so each needs its own silhouette. The motifs are suggestions.

| Power-up | What it does now | Suggested motif |
|---|---|---|
| Single Sigil | Marks 1 square per card | One rune |
| Multi Sigil | Marks 2 squares per card | Linked runes |
| Arcane Spark | Drops on a square; spreads when daubed | Branching lightning |
| Fortune Sigil | Doubles winnings | Two crossed clovers |
| Wild Sigil | Drops on a square; when daubed, the player taps any open square | Prismatic star |
| Telekinetic Sigil (rare) | Timed pick: open numbers glow and the player taps one | Prismatic dauber or wand with a star tip |
| Presto Sigil | Counts as an extra bingo | Top hat with a star |
| Pandora Sigil | Drops a mystery box | Glowing box |

**Daubers** (4 marks and 4 icons, at 512 x 512). The names and paths already exist in the game.

| Dauber | Mark: `cosmetics/daubers/marks/` | Icon: `cosmetics/daubers/icons/` |
|---|---|---|
| Classic Star | `dauber_classic_star_mark_v001.png` | `dauber_classic_star_icon_v001.png` |
| Moon Drop | `dauber_moon_drop_mark_v001.png` | `dauber_moon_drop_icon_v001.png` |
| Crystal Spark | `dauber_crystal_spark_mark_v001.png` | `dauber_crystal_spark_icon_v001.png` |
| Garden Bloom | `dauber_garden_bloom_mark_v001.png` | `dauber_garden_bloom_icon_v001.png` |

A mark fills about 85% of a square and replaces the number. All four must look clearly "done" from a distance, against both cream and gold squares.

## 6. Totals and order

| Batch | Images |
|---|---|
| 1. Shared kit | 7 |
| 2. Room entry, plus 20 ingredients | 31 |
| 3. Bingo play | 32 |
| **Total** | **70** |

Suggested order:

1. Approve the two layouts. They can be built with today's plain boxes, before any painting.
2. Paint the shared kit. It changes the look of both screens at once.
3. Paint the room entry background, title plate, card fans and the first room's five ingredients.
4. Paint the card frame, squares, balls and Classic Star mark.
5. Paint everything else.

Art can arrive in any order. Each piece should fall back to today's plain version until its file exists.

## 7. Check before a piece is final

- Numbers and icons are readable with six cards on a real phone.
- Daubed, open, winning and alerted squares are distinguishable without relying on colour alone.
- Panels stretch cleanly at the smallest and largest sizes used.
- Nothing important is hidden on 21:9 phones or 4:3 tablets.

## 8. Open decisions

- `TODO(product)`: what the **card view toggle** switches between. Its place is LOCKED but its behaviour is not defined. Until then, reserve the space and do not show a dead button.
- `TODO(product)`: approve the larger four-card and six-card squares.
- `TODO(product)`: the Beta plan lists 3 daubers, but the game has 4. If one waits, two images drop from batch 3.
- `TODO(product)`: Club Orbs can appear as a square reward today, but the docs place them in Coven systems and leave their uses open. No icon is requested until that is settled.
- `TODO(product)`: ingredient rarity is not in the Google Sheet yet, so no rarity frames are requested.
