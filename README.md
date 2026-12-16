# Skyword

**A word puzzle about finding your next move on a board that keeps changing.**

In Skyword, you trace words across a floating island of letters. Each word clears tiles, the letters above tumble down, and new ones fall into place. You can see both target words from the start. The tricky part is that finding the first one can change the path to the second.

I built Skyword in **Unity 6 and C#** for portrait play in **English and Turkish**. My main design question was how to make a good word feel useful beyond the points it earns. The answer connects the puzzle to a companion you can hatch, an island you can build, and a reason to replay a level in fewer moves.

## One move, three decisions

| Find a path | Watch the board change | Choose the next word |
| :---: | :---: | :---: |
| <img src="docs/screens/board.png" width="250" alt="Level 41 starts with 17 moves and two target words"> | <img src="docs/screens/play.gif" width="250" alt="A player traces SKYWARD and new tiles fall into place"> | <img src="docs/screens/refill.png" width="250" alt="After SKYWARD, CLOUD remains and the relay offers a bonus for D"> |
| Start at the center **S**, then move up through **K** and **Y**. Drag or tap neighboring letters, including diagonals, to spell **SKYWARD**. | Watch the letters fall into the gaps. Even on a diamond-shaped board, the refill leaves a path for **CLOUD**. | Go straight for **CLOUD** or start a word with **D** for 100 extra points and more wind power. The bonus costs a move. Would you take it? |

*Captured in the Windows build. The clip shows a separate run of level 41, so the special tiles and score differ from the screenshots.*

## Where the words go

| The journey | Sky Island | The market |
| :---: | :---: | :---: |
| <img src="docs/screens/map.png" width="250" alt="An airship at level 41 with a star chest ready to open"> | <img src="docs/screens/harbor.png" width="250" alt="Cotton's egg above seven buildings and an airship dock upgrade"> | <img src="docs/screens/market.png" width="250" alt="Four tool bundles and three chest tiers with prices and rewards"> |
| The airship marks your current level. Collecting 15 stars unlocks a chest, so improving an earlier score can help pay for your next attempt. | Cotton's egg needs 14 distinct words. Repeating the same word in one language only counts once. Each of the six companions brings a different ability to the board. | Gold buys specific tools. Diamonds open chests. Players can inspect the odds before spending, and eggs already collected leave the prize pool. |

The island gives players a choice about what to improve. In the middle screenshot, upgrading the airship dock raises the bonus gold earned from each win from **20 to 30**. Construction continues while the game is closed.

There is also a quieter way to track progress. The **word album** saves discoveries with short definitions. English and Turkish have separate collections, so switching languages keeps both intact.

## Why finishing early matters

An early scoring problem was that a player could leave the last target untouched and keep collecting points. That made it tempting to delay a win.

I gave each unused move a **10% bonus** and capped the points eligible for ranking at the three-star goal. On level 41, two players can reach the same 8,550-point goal and finish with very different scores.

| Moves used | Moves left | Final score |
| ---: | ---: | ---: |
| 5 | 12 | **18,810** |
| 12 | 5 | **12,825** |

That changes the decision after **SKYWARD**. A relay can help you reach three stars. Once you have them, finishing quickly earns the better rank. The leaderboard stores personal bests locally and labels its three computer opponents.

<p align="center">
  <img src="docs/screens/ranking.png" width="265" alt="Nova tops the level 41 leaderboard with 18,810 points in five moves"><br>
  <em>Nova clears level 41 in five moves. The 12 moves left turn a three-star score of 8,550 into 18,810 points.</em>
</p>

## What I built and tested

**Keeping the board playable.** A random refill can strand a target on opposite sides of a narrow board. The [board logic](Assets/Skyword/Scripts/Board/BoardLogic.cs) checks paths as letters settle and can reposition letters to restore a route. The [puzzle screen](Assets/Skyword/Scripts/Screens/PuzzleScreen.cs) tracks each tile through the fall so the letter you touch matches the one you see.

**Giving later levels fresh vocabulary.** A simulation showed that the first 50 levels and the next 50 produced the same 93 album entries. I added 100 new targets per language for levels 51–100 and changed how later levels pair words. The same test finished with **193 distinct entries** in each language.

**Testing the edge cases.** The recorded checks covered **3,720 boards and 31,130 simulated moves** across both languages. They checked that targets stayed reachable, letters kept their identity after a refill, and saved progress survived a reload. These are automated results. They do not measure how difficult players find the game.

[Simulation methods](docs/verification.md) · [Test results](docs/test-results.txt) · [Asset credits and usage notes](docs/assets.md)

<details>
<summary><strong>Run the project in Unity</strong></summary>

1. Open the repository root in Unity **6000.6.11f1** and load [Main.unity](Assets/Skyword/Scenes/Main.unity).
2. Set the Game view to a portrait ratio such as 9:18 and press Play.
3. To jump to the screens shown above, stop Play mode and choose **Skyword → Review → Play with English demo save**. The temporary profile starts at level 41 and leaves the regular save untouched.
4. To run the simulations outside Play mode, select **Skyword → Tests → Run gameplay and economy checks**.

Use **Skyword → Build Windows** for a desktop build. The game runs offline with local saves. Optional dictionary links require internet access. The prototype has no payment or cloud service, and mobile hardware performance has yet to be measured.

</details>
