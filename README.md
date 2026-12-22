# Lucky Trio

A three-reel Unity game for the Underpin Technology assignment. Match all three centre symbols to win virtual credits. Switch between the Midnight Premiere theatre and Underpin's original Classic machine at any time between spins. Both share the same balance and paytable.

| Midnight Premiere | Classic |
| --- | --- |
| ![Theatre cabinet in the WebGL player](Docs/Theatre.png) | ![Original Classic cabinet with lever](Docs/Classic.png) |

## Play the included WebGL build

From the repository root, run this command with Python 3 installed.

```sh
python -m http.server 8080 --bind 127.0.0.1 --directory Build/WebGL
```

Open [the local game](http://127.0.0.1:8080/) in a WebGL 2 browser. Stop the server with Ctrl+C. Unity fetches its data and WebAssembly over HTTP, so opening `index.html` directly from disk will fail. The build uses uncompressed files for compatibility with simple static servers.

| Action | Pointer | Keyboard |
| --- | --- | --- |
| Spin | Spin button or Classic lever | Space or Enter |
| Change bet | Left and right arrows beside the bet | Left and right arrows |
| View payouts | Information button | I |
| Preview a win | Preview Win in the payout panel | |
| Close payouts | Close button | I or Escape |
| Change cabinet | Classic or Theatre button | Tab |
| Toggle audio | Speaker button | M |
| Refill when empty | Free refill button | Enter |

## How a spin pays

Each session starts with 1,000 credits. Choose 10, 50 or 100 credits per spin. The stake is deducted once when a spin starts. A match adds the **full award** below after the last drum settles. Two matching symbols pay zero. The partially visible rows on Classic are decorative.

| Centre line | Multiplier | Bet 10 | Bet 50 | Bet 100 |
| --- | ---: | ---: | ---: | ---: |
| Three cherries | 5× | 50 | 250 | 500 |
| Three bells | 10× | 100 | 500 | 1,000 |
| Three BAR symbols | 15× | 150 | 750 | 1,500 |
| Three sevens | 30× | 300 | 1,500 | 3,000 |

For example, a 10-credit spin with three cherries takes the balance from 1,000 to 990, then to 1,040. See the [cherry celebration](Docs/Cherries.png) in Preview Win. Unaffordable bets are skipped. At zero, a free refill starts another session. All credits are virtual. There are no purchases, withdrawals or real-money prizes.

Each reel independently draws from the same 24-stop virtual strip with 10 cherries, 5 bells, 5 sevens and 4 BAR symbols. The probability of a three-symbol match is about 9.5% per spin. Preview Win plays a demonstration with three cherries, then returns to the previous result and balance.

## Open or rebuild in Unity

1. Open the repository root in Unity **6000.6.4f1** with **Web Build Support** installed.
2. Open [Lucky Trio.unity](Assets/Scenes/Lucky%20Trio.unity) and press Play.
3. To rebuild, switch the active platform to Web in Build Profiles. Choose **Lucky Trio → Build WebGL** from the editor menu. The output is `Build/WebGL`.
4. To test, open **Window → General → Test Runner**, choose **EditMode** and run all tests.

## Design and implementation

The centre line stays readable through the spin. The drums pull back, accelerate, run at speed and brake in sequence. Stops are 0.7 seconds apart with synchronized sound. On a win, a highlight crosses the three symbols in order, followed by coins and a credit count-up.

- [SlotSession](Assets/Scripts/Core/SlotSession.cs) owns credit transactions. A single immutable [Spin](Assets/Scripts/Core/Spin.cs) holds the three stops, stake and payout. Only the pending receipt can settle.
- [GameController](Assets/Scripts/GameController.cs) gates input during motion and reward playback. Changing cabinets preserves the displayed line and the session.
- [ReelView](Assets/Scripts/Presentation/ReelView.cs) recycles five masked cells per reel. The stop distance is an integer number of symbol pitches. The [timing asset](Assets/Animations/Mechanical.asset) controls acceleration, braking, stagger and rebound. Elapsed time determines position, so frame drops cannot accumulate a landing error.
- The [drum shader](Assets/UI/Materials/Drum.shader) samples along the direction of motion. Classic retains crisp pixel art. The theatre adds a glass reflection and softens magnified edges. A moving highlight crosses each winning symbol.
- [EditMode tests](Assets/Tests/Editor) cover every line at each stake, duplicate input and settlement, depleted balances, frame skips and the final sprite and alignment of both sets of reel prefabs.

## Assets and extras

The [supplied pack](Assets/Art/Underpin) provides the four reel symbols, Classic cabinet and lever, gradient backdrop, counter panels and controls. The reference GIF informed Classic's stacked reel layout and stake options. Midnight Premiere adds an AI-generated Art Deco cabinet and high-resolution enamel versions of the four symbols. The payout panel follows the active cabinet artwork. The [Theatre sprites](Assets/Art/Theatre/Symbols) were created with built-in image generation. The prompts described each symbol as a straight-on Art Deco theatre pin in glossy lacquer and polished brass, with warm lighting and a transparent background. Additional features include a live paytable, keyboard controls, mute, a free virtual refill, marquee lights, pooled reward coins and original synthesized sound cues.

The project was developed with AI assistance. The supplied art is included for assignment review. No separate licence for reusing that artwork is granted here.
