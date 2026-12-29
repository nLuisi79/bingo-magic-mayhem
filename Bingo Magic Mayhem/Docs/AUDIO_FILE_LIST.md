# Audio File List

Every sound below already plays in the game as a simple generated chime. To replace one, add a file with the same name; no code change is needed. Music is silent until its file exists.

- Format: WAV or OGG for effects, OGG for music.
- Style: bright, magical and storybook. Not casino-like (AGENTS.md).
- Lengths are suggestions, except `wheel_spin`, which should match the spin.

## Effects: `Assets/Resources/audio/sfx/`

| File name | When it plays | Length |
|---|---|---|
| `button_tap` | Any button | under 0.1 s |
| `portal` | Loading between places | 0.6 s |
| `ball_called` | A new number is called | 0.4 s |
| `daub` | A correct daub | 0.2 s |
| `wrong_daub` | Tapping a number that has not been called | 0.3 s |
| `free_daub` | A power-up daubs squares | 0.5 s |
| `power_up_ready` | The power-up is charged | 0.4 s |
| `power_up_used` | The power-up is released | 0.5 s |
| `sigil_triggered` | Daubing a square that holds a dropped sigil | 0.5 s |
| `bingo` | A bingo | 1 s |
| `jackpot` | A card reaches the jackpot | 1.5 s |
| `countdown_tick` | Each second of the round-end countdown | 0.1 s |
| `round_complete` | The round summary opens | 1 s |
| `reward_collect` | Collecting rewards or cauldron mana | 0.5 s |
| `card_reveal` | New cards are shown | 0.7 s |
| `wheel_spin` | A wheel spins | 1.3 s |
| `wheel_win` | A wheel stops on a prize | 0.9 s |
| `room_restored` | A room's potion is restored | 1.6 s |

## Music: `Assets/Resources/audio/music/`

Loops need to repeat without a gap or click.

| File name | Where it plays | Length |
|---|---|---|
| `map` | Every screen except the bingo round | 1-2 min loop |
| `bingo` | During a bingo round | 1-2 min loop |

TODO(product): whether numbers are also spoken aloud, and whether each realm gets its own music.