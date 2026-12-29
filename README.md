# Seedsort

A puzzle game about search trees, drawn like an old herbarium. Every seed has a number. Smaller goes left, bigger goes right, and you guide each one down the roots to the right spot.

[**Download for Windows**](https://github.com/cxnieto/Seedsort/releases/latest): unzip it and open the game, there is nothing to install.

![Keeping a tree straight](Docs/balance.jpg)

It started as a BST visualizer I made for my data structures class. I liked watching the tree grow, so I turned it into a game.

## What is in it

- 60 plates in 8 chapters: planting, finding, climbing, pruning, walks, balanced trees (AVL), heaps, red and black trees and tries
- The Grove: task after task against the clock, with three leaves to lose
- A plate of the day, the same for everybody
- A free garden to plant what you like and see the height and the four walks change
- A greenhouse with a plant for every chapter. They grow with the flowers you press
- 30 trophies, English and Spanish, mouse, keyboard and gamepad

| | |
|---|---|
| ![The greenhouse](Docs/greenhouse.jpg) | ![A finished plate](Docs/prune.jpg) |

Every wrong answer tells you why it was wrong.

## Controls

| | Keyboard | Mouse | Gamepad |
|---|---|---|---|
| Smaller (left) | A or ← | Left tag | D-pad or stick left |
| Here | S, ↓ or Space | Middle tag | A |
| Bigger (right) | D or → | Right tag | D-pad or stick right |
| Other answers | 1 to 4 | Its tag, or the seed | Stick and A |
| Pause | Esc | Pause | Start |

## How it is made

Unity 6000.3.15f1 (URP). Open `Assets/Seedsort/Scenes/Game.unity` and press Play.

The trees and the lessons are plain C# in `Scripts/Core`. A plate is one line of text in its chapter's asset, like `bst 50 30 70 | plant 40 | prune 30`, and the tests solve all 60 and check that the tree is still a good one at the end.

Fonts are IM Fell English, Courier Prime and Caveat (OFL). See `CREDITS.txt`.
