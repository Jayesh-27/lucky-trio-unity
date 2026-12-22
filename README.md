# Lucky Trio

Lucky Trio is a three-reel Unity slot game built for the Underpin Technology assignment. Match all three symbols on the centre line to earn virtual credits. The gold Midnight Premiere cabinet pairs Art Deco artwork with controls from the supplied assignment pack.

| Ready to spin | Reels in motion | Winning spin |
| --- | --- | --- |
| ![Gold cabinet at rest](Docs/Gold.png) | ![The reels spinning](Docs/GoldSpin.png) | ![A matched centre line and the win celebration](Docs/GoldWin.png) |

[Play Lucky Trio in your browser](https://lucky-trio-unity.vercel.app/)

## Winning spin

![Ten-credit spin landing on three bells, followed by fireworks, coins and a 100-credit payout](Docs/GoldWin.gif)

The recording shows a 10-credit spin awarding 100 credits when three bells land on the centre line.

## Play locally

From the repository root, run this command with Python 3 installed.

```sh
python -m http.server 8080 --bind 127.0.0.1 --directory Build/WebGL
```

Open [the local game](http://127.0.0.1:8080/) in a WebGL 2 browser. Stop the server with Ctrl+C. Unity fetches its data and WebAssembly over HTTP, so opening `index.html` directly from disk will fail. The build uses uncompressed files for compatibility with simple static servers.

| Action | Control |
| --- | --- |
| Spin | Spin button |
| Change bet | Arrows beside the bet |
| View rules and payouts | Payout board |
| Toggle fullscreen | Expand or collapse icon beside the speaker in the upper left |
| Toggle audio | Speaker button |
| Refill credits when empty | Free refill button |

## How a spin pays

Each session starts with 1,000 credits. Choose 10, 50, 100, 250 or 500 credits per spin. The stake is deducted once when a spin starts. A match adds the **full award** below after the last drum settles. Two matching symbols pay zero.

| Centre line | Multiplier | Bet 10 | Bet 50 | Bet 100 | Bet 250 | Bet 500 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Three cherries | 5× | 50 | 250 | 500 | 1,250 | 2,500 |
| Three bells | 10× | 100 | 500 | 1,000 | 2,500 | 5,000 |
| Three BAR symbols | 15× | 150 | 750 | 1,500 | 3,750 | 7,500 |
| Three sevens | 30× | 300 | 1,500 | 3,000 | 7,500 | 15,000 |

For example, a 10-credit spin with three cherries takes the balance from 1,000 to 990, then to 1,040. Unaffordable bets are skipped. When the balance falls below 10 credits, a free refill starts another session. All credits are virtual. There are no purchases, withdrawals or real-money prizes.

The brass [payout board](Assets/UI/Materials/Paytable.shader) above the machine shows three matching symbols and the award for the current stake. It updates when you change the bet and highlights the winning combination during the count-up.

Each spin has a 1 in 6 chance of matching. The game draws the full centre line before the reels move, independently of the bet, balance and prior results. Among wins, 60% are cherries, 25% bells, 10% BARs and 5% sevens. On a loss, each of the 60 nonmatching combinations has the same probability.

## Open or rebuild in Unity

1. Open the repository root in Unity **6000.6.4f1** with **Web Build Support** installed.
2. Open [Lucky Trio.unity](Assets/Scenes/Lucky%20Trio.unity) and press Play.
3. To rebuild, switch the active platform to Web in Build Profiles. Choose **Lucky Trio → Build WebGL** from the editor menu. The output is `Build/WebGL`.
4. To test, open **Window → General → Test Runner**, choose **EditMode** and run all tests.

## Design and implementation

The fullscreen toggle stays available during play and hides while a dialog is open. The WebGL canvas uses the full browser viewport. The cabinet scales uniformly with the available space, leaving margins on displays with a different aspect ratio. A curved mesh confines pointer feedback to the red Spin button inside its brass surround.

The reels launch at roughly 22 symbols per second and brake one at a time, revealing the results at 3.3, 4.9 and 6.5 seconds. The same spin result sets the final symbols and the award. A matching line starts a 5.6-second celebration with fireworks, flying coins and a credit count-up.

- [SlotSession](Assets/Scripts/Core/SlotSession.cs) owns credit transactions. A single immutable [Spin](Assets/Scripts/Core/Spin.cs) holds the three stops, stake and payout. Only the pending receipt can settle.
- [GameController](Assets/Scripts/GameController.cs) gates input during motion and reward playback. The info panel shows the payouts at the current bet.
- [ReelView](Assets/Scripts/Presentation/ReelView.cs) recycles five masked cells per reel. The stop distance is an integer number of symbol pitches. The [reel timing asset](Assets/Animations/Theatre.asset) controls acceleration, braking, stagger and rebound. Elapsed time determines position, so frame drops cannot accumulate a landing error.
- The [drum shader](Assets/UI/Materials/Drum.shader) samples along the direction of motion. [ReelGlyph](Assets/Scripts/Presentation/ReelGlyph.cs) rotates strips of artwork around the axle of each reel. A perspective projection and tangent clipping let symbols emerge around the rim, face the player and rotate out of sight. The final position stays centred on the payline.
- [PayoutBoard](Assets/Scripts/Presentation/PayoutBoard.cs) shares its multipliers with the spin receipt. [CelebrationGraphic](Assets/Scripts/Presentation/CelebrationGraphic.cs) draws sparks, stage lighting and confetti only for wins.
- [EditMode tests](Assets/Tests/Editor) cover every line at each stake, duplicate input and settlement, depleted balances, frame skips and the final sprite and alignment of the reel prefab.

## Assets and extras

The [supplied pack](Assets/Art/Underpin) provides the payout-panel close control and other UI art. The supplied reference GIF informed the cabinet layout. The gold cabinet and enamel symbols were made for this project with image generation. Extras include a bet-aware payout board, sound and mute controls, a free virtual-credit refill, and the animated celebration. The gold [Big Win sign](Assets/Art/Theatre/BigWin.png) was created with built-in image generation. The sound cues were synthesized for the project.

The project was developed with AI assistance. The supplied art is included for assignment review. No separate licence for reusing that artwork is granted here.
