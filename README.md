# کلمه — Kelimeh

A Persian word-game suite for Myket and Cafe Bazaar. Five daily puzzles over one
shared Persian language engine.

## What exists right now

The **domain engine is complete and tested** — 68 passing tests, zero warnings,
no Unity installation required to run them:

```bash
dotnet run --project Tools/DomainTests/Kelimeh.DomainTests.csproj
```

| Layer | State |
|---|---|
| Persian NLP (normalization, ZWNJ, trie, difficulty scoring) | Done, tested |
| Deterministic seeding + Jalali calendar | Done, tested, golden-valued |
| Wordle — generation, scoring, hard mode, validation | Done, tested |
| Spelling Bee — hives, pangrams, rank ladder | Done, tested |
| Connections — groups, unambiguity guarantee, one-away | Done, tested |
| Letter Boxed — chain search + side-seating solver | Done, tested |
| Mini Crossword — CSP grid fill, clues | Done, tested |
| Unity presentation layer (scenes, UI, VFX) | **Not started** |
| Myket IAP / Tapsell ads | **Not started** |
| Save, settings, notifications, analytics | **Not started** |

## Why the engine is a plain C# library

`Assets/_Project/Scripts/Domain` contains no `using UnityEngine`. Unity compiles
it through `Kelimeh.Domain.asmdef`; `Tools/DomainTests` compiles **the same
files** with `dotnet`, at `LangVersion 9.0` — the exact C# level Unity 2022.3
supports.

That buys three things:

1. Puzzle logic is tested in under a second, with no editor and no licence.
2. CI runs on a free `ubuntu-latest` runner instead of a Unity build agent.
3. Any C# 10+ syntax that Unity would reject fails the desktop build first.

## The no-server guarantee

Sanctions and cost rule out a puzzle backend, so the daily puzzle is *computed*,
not downloaded. `PuzzleSeed.ForDaily(date, game)` hashes the Jalali date into a
seed, and every generator is a pure function of that seed.

This only holds if the random stream is bit-identical everywhere.
`System.Random` changed algorithms in .NET Core and `UnityEngine.Random` makes
no cross-platform promise, so `DeterministicRandom` implements xoshiro256\*\*
over pure integer arithmetic and is pinned by a golden-value test.

**If that golden test ever fails, every player's puzzle history changes.** Treat
it as release-blocking, not as a number to update.

## Known limitations

- **The shipped lexicon is a 250-word seed**, not a corpus. It is enough to
  exercise and test every generator, and too small to ship. See `Docs/CORPUS.md`.
- **Wordle's hard tier is empty** — no seed word scores above 0.60, so Friday
  puzzles silently fall back to medium. Fixed by importing rarer words.
- **Mini Crossword cannot fill a 5×5** from the seed corpus. The solver is
  correct (tested against a fixture); the word list is the constraint.
- The Android workflow needs Unity and signing secrets before it can run.

## Layout

```
Assets/_Project/Scripts/Domain/   pure C#, no Unity types — the tested engine
Assets/_Project/StreamingAssets/  word lists shipped with the app
Tools/DomainTests/                dotnet test harness over the same sources
.github/workflows/                domain tests (runs now) + Android build
Docs/                             corpus notes and roadmap
```

---

## 🤖 Continue with a new AI — Handoff (2026-11-08)
- **What:** Kelimeh (کلمه) — Persian word-game suite for Myket/Cafe Bazaar; a complete, tested pure-C# Persian language engine (Unity front end on top).
- **Built with:** C# / .NET + Unity 2022.3 LTS. Domain logic is engine-independent.
- **Run tests (no Unity needed):** `dotnet run --project Tools/DomainTests/Kelimeh.DomainTests.csproj`. Open the Unity project via Unity Hub for the game UI.
- **Change:** `Assets/_Project/Scripts/Domain` (pure logic), `Application` (use-cases). **Do NOT touch:** `Library/`, `Temp/`, `obj/`, `Logs/` (Unity-generated), golden-valued seeding tests.

---

### Built by Nima Zare

**Nima Zare** — Full-Stack Developer & Product Builder · Shiraz, Iran · remote worldwide

- Portfolio: [nimabuild.podu.dev](https://nimabuild.podu.dev/)
- GitHub: [@nima1991zare](https://github.com/nima1991zare)
- LinkedIn: [nima-zare-dev](https://www.linkedin.com/in/nima-zare-dev/)
- Email: nima1991zare@gmail.com
