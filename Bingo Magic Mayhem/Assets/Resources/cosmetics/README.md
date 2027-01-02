# Cosmetic Runtime Asset Intake

PNG sprites use these names. Filenames are stable runtime keys; replace image contents without renaming the key. `CosmeticCatalog.cs` is the full list.

```text
avatars/avatar_<name>_v001.png              512x512, transparent, trimmed, sitting on the bottom edge
backgrounds/background_<color>_stars_v001.png 512x512
frames/frame_<name>_v001.png                768x768, transparent, empty opening
daubers/marks/dauber_<name>_mark_v001.png   256x256, transparent
```

Images in this folder import as sprites automatically. `ResourcesCosmeticSpriteResolver` is the local Beta adapter only; stable ids and keys are kept so an approved Addressables adapter can replace it later.

## Current art (0.1.32)

- From the production set `profile unity ready.zip`: 15 avatars, 4 backgrounds, 6 frames and 4 daubers, plus the earlier Plain Gold frame.
- Entries without art are marked `isPlaceholder` and are not offered in the profile (Rank Frame, Moon Drop, Garden Bloom).
- Each frame lists the center and size of its round opening in `CosmeticCatalog.cs`, so the avatar fits inside it.
- A dauber has one picture, used in the profile and as the mark on the card.
