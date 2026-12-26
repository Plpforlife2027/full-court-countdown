# Full Court Countdown

A VR basketball game in Unity 6: score 18 points in two minutes, past a skeleton
that jumps at your shots.

**[Download the game for Windows](https://github.com/Plpforlife2027/full-court-countdown/releases/latest)**, unzip it and open
`Full Court Countdown.exe`. You play with a keyboard and mouse, no headset needed.

![The same shot twice. First the skeleton jumps and blocks it. Then a pump fake makes the skeleton jump early, and the shot goes in.](docs/pump-fake.webp)

*Real gameplay at normal speed, seen from the side. A test script moves the player's hands.*

## How it works

- **Throw with your hand.** The ball is an XR Interaction Toolkit grab object, and
  it leaves your hand with the speed of your throw. By default the toolkit averages
  the last quarter second of movement, which cut a quick flick to half its speed or
  less. This game averages a tenth of a second and strengthens the throw, so shots
  reach the rim.
- **A defender you can fool** ([`DefenderAI`](Assets/Scripts/DefenderAI.cs)). The
  skeleton stays between you and the hoop, and jumps when you raise the ball or
  shoot. After a jump it needs half a second to recover, so a pump fake gives you
  an open shot.
- **Baskets are counted by two gates** ([`HoopScoring`](Assets/Scripts/HoopScoring.cs)),
  one above the rim and one in the net. The ball has to fall through both in that
  order, so a ball thrown up from below doesn't score. The rim and backboard are
  solid, and shots can bounce in.
- **Dunks.** Close to the hoop, press a button to slam the ball through the rim.
- **Two clocks.** You have 24 seconds to shoot, and a basket restarts that clock.
  A shot that is already in the air when it runs out still counts
  ([`BasketballPlay`](Assets/Scripts/BasketballPlay.cs)).
- **Animated in code** ([`DefenderBody`](Assets/Scripts/DefenderBody.cs)). A script
  bends the skeleton's joints to crouch, step sideways and jump.
- **Made in code, too.** Editor scripts build the [court](Assets/Editor/CourtBuilder.cs),
  the [skeleton](Assets/Editor/SkeletonBuilder.cs), and the
  [sounds and music](Assets/Editor/SoundBuilder.cs). To change something, edit a
  number and run the script again from the **Full Court** menu.

![The player's view: the ball drops through the net behind the skeleton, and the score changes to 2 of 18.](docs/player-view.png)

## Try it

[Download it](https://github.com/Plpforlife2027/full-court-countdown/releases/latest), or play it in Unity:

1. Open the project in **Unity 6000.3** (6.3 LTS).
2. Open `Assets/scenes/BasketballCourt 1.unity` and press Play.

| | Keyboard and mouse | Headset |
|---|---|---|
| Move | W A S D | Thumbstick |
| Look | Mouse | Your head |
| Pick up the ball | Hold the left button | Grip |
| Shoot | Face the hoop and let go | Throw it and let go |
| Pump fake | Hold the right button | Raise the ball |
| Dunk, near the hoop | E while holding the ball | B on the right controller |
| Pause and controls | Esc | |

With a mouse, the game aims for you, and about half the shots go in. With a
headset, the aim is all yours. The game picks the mode by itself when it starts
([`DesktopPlayer`](Assets/Scripts/DesktopPlayer.cs)).

To make a Windows build, use **Full Court > Build Windows Game**.
The project is also set up for Meta Quest, through OpenXR on Android.

## What I'd do next

- Tune the throw with real players in a headset. So far I've measured it only with
  test scripts.
- Make the skeleton smarter each round, so it stops falling for every fake.
- A sound when the ball hits the rim or the floor.

## Credits

I made the floor drawings with an AI image tool. The font is
[BoldPixels](https://yukipixels.itch.io/boldpixels) by Yūki, under
[CC BY-SA 4.0](https://creativecommons.org/licenses/by-sa/4.0/). Built with Unity's
[XR Interaction Toolkit](https://docs.unity3d.com/Packages/com.unity.xr.interaction.toolkit@3.3/manual/index.html)
and its samples.
