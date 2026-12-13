# Roadmap

## The sequencing argument

The spec asks for five games at launch. Five polished games is roughly a year of
work, and Myket's ranking rewards **update cadence** — a live app that ships
something every few weeks outranks a big silent launch.

So: ship Wordle alone, then add one game per update. Each addition is a store
event, a push notification, and a fresh reason to reinstall. The architecture
already supports all five; only the release order changes.

## Now — corpus (blocks everything)

Nothing below matters until the word list is real. See `Docs/CORPUS.md`.
Target: 3,000+ words with frequency tiers and tags.

## Phase 1 — ship Wordle

- [ ] Import corpus; confirm the hard tier is non-empty
- [ ] Boot scene: load lexicon from StreamingAssets, build indices off the main thread
- [ ] Wordle scene: 5×6 grid, Persian keyboard, RTL layout
- [ ] Tile flip, row-shake on rejection, win confetti
- [ ] Save: streak, history, daily completion (AES over `persistentDataPath`)
- [ ] Share card: emoji grid + Jalali date
- [ ] Myket IAP: Pro subscription, ad removal
- [ ] Tapsell: interstitial after 3 completions, rewarded hint
- [ ] Store listing, icon, screenshots, privacy policy

## Phase 2..5 — one game per update

Connections → Spelling Bee → Letter Boxed → Mini Crossword. Crossword is last:
it needs the densest corpus and an authored clue file.

## Cross-cutting, once Phase 1 ships

- Settings, notifications (daily 00:00, streak 20:00), analytics
- Addressables for per-game VFX packs
- Themes as non-consumable IAP (Nowruz, Yalda)

## Deliberately deferred

- **fastText embeddings for Connections.** Tag-based grouping already produces
  unambiguous boards. Embeddings add a large binary and a licence question for a
  quality gain the tags mostly cover. Revisit when categories feel repetitive.
- **Prayer-time notifications.** Correct times need a location permission and a
  calculation-method setting; a wrong time is worse than none.
- **Cloud save.** Local save plus a manual export covers device loss for v1.
