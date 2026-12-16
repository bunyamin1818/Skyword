# Gameplay and economy checks · 2.1.1

## Reproduce

Open the project in Unity 6000.6.11f1. Outside Play mode, run **Skyword → Tests → Run gameplay and economy checks**. For an automated run, close this project in the Editor first and invoke the installed Unity executable from the repository root.

```powershell
$editor = "C:\Program Files\Unity\Hub\Editor\6000.6.11f1\Editor\Unity.exe"
& $editor -batchmode -quit -projectPath $PWD.Path -executeMethod Skyword.Editor.BuildGame.RunChecks -logFile "$PWD/skyword-checks.log"
```

Look for `PASS Skyword gameplay and economy` in the Editor log. [LevelChecks](../Assets/Skyword/Editor/LevelChecks.cs) and [BalanceChecks](../Assets/Skyword/Editor/BalanceChecks.cs) run against isolated save objects. [Selected output](test-results.txt) also includes the separate Windows input check.

## Board checks

The suite covers 155 level IDs with 12 board seeds per language. It checks each mask, target reachability, adjacency, unique tile IDs, order of surviving tiles, replacement counts and letter identity after refill. The 3,720 boards took 31,130 simulated moves and spawned 177,719 new tiles. Other cases cover tutorial routes, companion effects, timed events, saved construction and egg progress.

In a separate Windows run, a pointer drag on level 41 consumed one move. After the refill, each settled view matched its current model tile and destination. The screenshots in the README come from that session. The animation is a separate capture of the same move on another board, so special tiles and score differ. The editor demo is a seeded profile. Individual board layouts can vary.

## Campaign simulation

Each run plays levels 1–100. An error consumes a move and resets the streak. Otherwise the simulation follows a legal hint path. It retries failed levels, opens earned star chests, reloads every ten levels and excludes shop purchases, quest claims and building upgrades. The model uses a fixed seed and has knowledge of valid routes. It measures progression under this policy, not human win rates or retention.

| Dictionary | Error probability | Attempts | Stars / 300 | Three-star clears | Gold | Diamonds |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| TR | 0% | 100 | 300 | 100 | 26,005 | 352 |
| TR | 20% | 100 | 296 | 96 | 25,795 | 352 |
| TR | 40% | 100 | 252 | 70 | 24,745 | 325 |
| EN | 0% | 100 | 300 | 100 | 25,745 | 352 |
| EN | 20% | 100 | 295 | 95 | 25,540 | 352 |
| EN | 40% | 101 | 264 | 75 | 24,790 | 325 |

The original second lap reused first-lap objectives. In the baseline simulation the album stayed at 93 distinct entries between levels 50 and 100. The new objective bank raised it to 193 in both languages. Each new objective has an offline glossary entry. Level 101 onward reuses this bank with rotating partners.

## Spending and replay incentives

First clears award the full base payout. Replays pay a quarter of base gold, rounded down, plus 25 gold per improved star and the existing dock bonus. Only score improvements in stars add to the star chest. A three-pack costs 750 gold for a hammer, 900 for a glove, 1,050 for a shuffle or 1,200 for a rocket.

A separate affordability test rotates through those four packs from level 10. It includes starting gold and victory income only. The test verifies every debit and independently checks insufficient funds, locked tools and exact-price purchases.

| Stars on every clear | Gold available over 100 levels | Packs bought | Gold remaining |
| --- | ---: | ---: | ---: |
| 1 | 14,200 | 14 | 850 |
| 2 | 16,700 | 17 | 350 |
| 3 | 19,200 | 19 | 900 |

## Egg odds

Each draw below starts with the five chest species missing and zero shells. That isolates the base probability. In a real save, shells accumulate and collected species leave the pool.

| Chest | Configured | Eggs in 20,000 draws | Observed |
| --- | ---: | ---: | ---: |
| Star | 0.5% | 93 | 0.465% |
| Bronze | 2% | 386 | 1.93% |
| Silver | 5% | 970 | 4.85% |
| Gold | 10% | 1,961 | 9.805% |

The suite separately enumerates all 32 subsets of missing species and every weighted draw in each subset. It checks the 100-shell guarantee, collection completion, no duplicate eggs and the one-time island gift.

## Ranking checks

The suite compares early and delayed clears across eight levels, including a delayed finish with a million points. It checks tied scores, persistence and migration from saves without move counts. In the Windows input check, level 41 took five moves. The victory panel and leaderboard both showed 18,810. The leaderboard displayed five moves in both languages.

## Limits

The previous local snapshot can recover a missing or malformed current save. Both live in PlayerPrefs on the same device. Clearing app data removes both. The checks do not measure real-device frame times, battery use or player comprehension. The next playtest should measure time to find the first unassisted word, failed attempts by level and unused booster inventory.
