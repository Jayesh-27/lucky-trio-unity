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
| Toggle test mode | Test Mode or Normal Play in the payout panel, or click the red test badge to exit | T while idle |
| Close payouts | Close button | I or Escape |
| Guaranteed test spin | Spin to Win | W in test mode |
| Toggle browser fullscreen | Expand icon beside the cabinet selector | F to toggle, Esc to exit |
| Change cabinet | Classic or Theatre button | Tab |
| Toggle audio | Speaker button | M |
| Refill when empty | Free refill button | Enter |

## How a spin pays

Each session starts with 1,000 credits. Choose 10, 50, 100, 250 or 500 credits per spin. The stake is deducted once when a spin starts. A match adds the **full award** below after the last drum settles. Two matching symbols pay zero. The partially visible rows on Classic are decorative.

| Centre line | Multiplier | Bet 10 | Bet 50 | Bet 100 | Bet 250 | Bet 500 |
| --- | ---: | ---: | ---: | ---: | ---: | ---: |
| Three cherries | 5× | 50 | 250 | 500 | 1,250 | 2,500 |
| Three bells | 10× | 100 | 500 | 1,000 | 2,500 | 5,000 |
| Three BAR symbols | 15× | 150 | 750 | 1,500 | 3,750 | 7,500 |
| Three sevens | 30× | 300 | 1,500 | 3,000 | 7,500 | 15,000 |

For example, a 10-credit spin with three cherries takes the balance from 1,000 to 990, then to 1,040. See the [cherry celebration](Docs/Cherries.png) in Preview Win. Unaffordable bets are skipped. At zero, a free refill starts another session. All credits are virtual. There are no purchases, withdrawals or real-money prizes.

The brass [payout board](Assets/UI/Materials/Paytable.shader) above the machine shows three matching symbols and the award for the current stake. It updates when you switch the bet or cabinet and highlights the winning combination during the count-up.

### Normal play and testing

- **Normal play** gives each spin a 1 in 6 chance of a match. The draw is independent of the bet, balance and previous results. A run of losses is possible.
- **[Test mode](http://127.0.0.1:8080/?test=1)** runs a repeating sequence of two losses and one win. The red badge counts down to the next match. Use **Spin to Win** for an immediate guaranteed match at the current bet without advancing that countdown. Both actions use the separate test wallet. In the editor, development builds and localhost previews, the button is visible from the start. Clicking it first activates the test wallet and its bet. Normal hosted play hides the button until you enter test mode. Toggle with T to switch between two independent balances and bets. Reloading starts fresh.
- **Preview Win** always shows three cherries. It restores the previous line and message without charging a stake or awarding credits.

Both modes draw a complete line before the drums start. Among wins, 60% are cherries, 25% bells, 10% BARs and 5% sevens. Each of the 60 nonmatching combinations is equally likely on a loss. Normal play averages about 1.42 times the stake in gross awards. Only the testing session accepts forced wins.

## Open or rebuild in Unity

1. Open the repository root in Unity **6000.6.4f1** with **Web Build Support** installed.
2. Open [Lucky Trio.unity](Assets/Scenes/Lucky%20Trio.unity) and press Play.
3. To rebuild, switch the active platform to Web in Build Profiles. Choose **Lucky Trio → Build WebGL** from the editor menu. The output is `Build/WebGL`.
4. To test, open **Window → General → Test Runner**, choose **EditMode** and run all tests.

## Design and implementation

The fullscreen icon hides in fullscreen and while a dialog is open. The WebGL canvas uses the full browser viewport. The cabinet scales uniformly with the available space, leaving margins on displays with a different aspect ratio. A curved mesh confines pointer feedback to the red Spin button inside its brass surround.

The centre line stays readable through the spin. Theatre launches immediately at about 16 symbols per second. Each drum brakes over 1.12 seconds, with the three stops at 2.60, 3.95 and 5.30 seconds. Classic keeps its short pullback and 0.70-second gap between stops. Each cabinet has its own rolling sound. When three symbols match, each drum pulses in turn. A 5.6-second fanfare accompanies four lighting patterns, moving spotlights, fireworks and two waves of coins. The amount counts up during the middle of the sequence and locks on the final chord.

- [SlotSession](Assets/Scripts/Core/SlotSession.cs) owns credit transactions. A single immutable [Spin](Assets/Scripts/Core/Spin.cs) holds the three stops, stake and payout. Only the pending receipt can settle.
- [GameController](Assets/Scripts/GameController.cs) gates input during motion and reward playback. Changing cabinets preserves the displayed line and the session.
- [ReelView](Assets/Scripts/Presentation/ReelView.cs) recycles five masked cells per reel. The stop distance is an integer number of symbol pitches. The [Theatre](Assets/Animations/Theatre.asset) and [Classic](Assets/Animations/Mechanical.asset) timing assets control acceleration, braking, stagger and rebound. Elapsed time determines position, so frame drops cannot accumulate a landing error.
- The [drum shader](Assets/UI/Materials/Drum.shader) samples along the direction of motion. [ReelGlyph](Assets/Scripts/Presentation/ReelGlyph.cs) rotates strips of artwork around the axle of each reel. A perspective projection and tangent clipping let symbols emerge around the rim, face the player and rotate out of sight. Classic retains the supplied pixel art. The theatre adds a glass reflection and softens magnified edges. A moving highlight crosses each winning symbol.
- [PayoutBoard](Assets/Scripts/Presentation/PayoutBoard.cs) uses the current reel sprites and the same multipliers as the spin receipt. [CelebrationGraphic](Assets/Scripts/Presentation/CelebrationGraphic.cs) places a clean pair of rendered lights over the painted spots and animates dust from each aperture along its widening cone. It dims the painted marquee bulbs in sequence and draws win effects in a separate mesh. The [lighting shader](Assets/UI/Materials/Footlights.shader) shapes the halos and streaks. The celebration mesh and sign switch off between wins.
- [EditMode tests](Assets/Tests/Editor) cover every line at each stake, duplicate input and settlement, depleted balances, frame skips and the final sprite and alignment of both sets of reel prefabs.

## Assets and extras

The [supplied pack](Assets/Art/Underpin) provides the four reel symbols, Classic cabinet and lever, gradient backdrop, counter panels and controls. The reference GIF informed Classic's stacked reel layout and stake options. Midnight Premiere adds an AI-generated Art Deco cabinet and high-resolution enamel versions of the four symbols. The payout panel follows the active cabinet artwork. The [Theatre sprites](Assets/Art/Theatre/Symbols) were created with built-in image generation. The prompts described each symbol as a straight-on Art Deco theatre pin in glossy lacquer and polished brass, with warm lighting and a transparent background. Additional features include a live paytable, keyboard controls, mute, a free virtual refill, marquee lights, pooled reward coins and original synthesized sound cues.

The lighting design takes cues from [Konami Concerto's event-specific side lights](https://www.konamigaming.com/home/2015/09/29/konami-debuts-its-new-concerto-video-slot-machine) and the [IGT PeakSlant49 lighting and sound system](https://arktykgamingrep.com/pdf/IGT/IGT-PeakSlant49.pdf). The [Big Win sign](Assets/Art/Theatre/BigWin.png) was created with built-in image generation from a prompt for raised champagne-gold lettering on a ruby enamel plaque with brass fan wings, emerald ornaments and a transparent background.

The project was developed with AI assistance. The supplied art is included for assignment review. No separate licence for reusing that artwork is granted here.
