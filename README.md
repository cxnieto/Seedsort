# Seedsort

A puzzle game about binary search trees, drawn like an old herbarium. Every seed has a number. Smaller goes left, bigger goes right, and you guide each one down the roots to the right spot.

![Pruning the root](Docs/prune.jpg)

Each plate in the herbarium is a level:

- **Plant**: insert the seed where it belongs
- **Find**: search for a value, or reach the empty spot that proves it isn't there
- **Climb**: find the smallest, the biggest, or the next value after one
- **Prune**: cut a node out. If it has two branches, its successor takes its place

**Endless Grove** mixes everything against the clock. Three mistakes and the grove rests.

It started as a BST visualizer I made for my data structures class. I liked watching the tree grow, so I turned it into a game.

| | |
|---|---|
| ![Menu](Docs/menu.jpg) | ![The herbarium](Docs/herbarium.jpg) |

## Controls

| | Keyboard | Mouse | Gamepad |
|---|---|---|---|
| Smaller (left) | A or ← | Click the left tag | D-pad or stick left |
| Here | S, ↓ or Space | Click the middle tag | A |
| Bigger (right) | D or → | Click the right tag | D-pad or stick right |
| Pause | Esc | | Start |

## Run it

Unity 6000.3.15f1, URP. Open `Assets/Seedsort/Scenes/Herbarium.unity` and press Play.

`Seedsort > Build Scene` puts the scene together again and `Seedsort > Build Windows` makes the build. The tree and the levels live in `Scripts/Core` and have tests.
