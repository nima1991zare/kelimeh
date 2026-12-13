# The word list is the product

Every generator is bounded by the corpus, not by its algorithm. All five solvers
are implemented and tested; three of them are currently starved of data.

## Measured on the shipped seed list (250 entries)

Run `dotnet run --project Tools/DomainTests/Kelimeh.DomainTests.csproj` — the
coverage report prints before the tests.

| Game | Readiness | Blocker |
|---|---|---|
| Wordle | 85 easy / 38 medium / **0 hard** answers | No tier-4/5 words |
| Spelling Bee | 14 hives | Few 7-distinct-letter words |
| Connections | 20 usable tags | Fine for now |
| Letter Boxed | 141 squares | Fine for now |
| Mini Crossword | **cannot fill any 5×5** | Too few 3–5 letter words |

## What each game needs

**Wordle** — 2,000+ five-letter words with honest frequency tiers. The hard
band needs words at tier 4–5; the seed list tops out at tier 4 and mostly sits
at 1–2, so `DifficultyTier.Hard` matches nothing and the generator falls back.

**Mini Crossword** — density matters more than size. A 5×5 with blocked corners
needs six interlocking five-letter words; the CSP finds them only when the pool
is large enough that a partly-filled slot still has candidates. Budget ~3,000
words of length 3–5. Verified: no 3×3 double word square exists in 102 Persian
three-letter words, so dense squares need `allowRepeatedAnswers`.

**Spelling Bee** — long, letter-diverse words. Every hive is derived from a
pangram, so the hive count is bounded by words with exactly seven distinct
letters.

**Connections** — needs *tags*, not words. A tag is usable at four members, and
a word tagged into two categories on one board is rejected as ambiguous, so
generous tagging with narrow categories beats broad ones.

## Importing a real corpus

The TSV format is `surface <TAB> frequencyTier <TAB> comma,tags`, parsed by
`LexiconParser`. Malformed rows are collected and reported rather than thrown,
so one bad line cannot brick the app at boot.

Rules for merging:

1. **Curated entries win.** `InMemoryLexicon` keeps the first spelling it sees;
   load `fa-core.tsv` before any imported file so hand-checked tiers survive.
2. **Derive tiers from frequency, not by hand.** Rank the corpus by occurrence
   count and cut into five quintiles.
3. **Normalize on the way in.** `LexiconEntry` folds Arabic variants already,
   but duplicates that differ only by ZWNJ collapse to one entry — expect the
   imported count to shrink.
4. **Filter proper nouns** except where a tag wants them (CITY, POET).

Candidate sources: the Persian Wikipedia dump for frequency, and any
permissively-licensed Persian word list for coverage. Check the licence before
shipping a list inside the APK.

## Guard rail

`Tools/LevelValidator` (menu: *Kelimeh → Validate All Levels*) is the intended
home for a pre-release check that every game can generate ten years of dailies
against the *current* corpus. The domain suite already does this for Wordle,
Spelling Bee and Connections; extend it as the corpus grows.
