# Seedsort

A small puzzle game about growing roots in order. Each seed carries a number: smaller goes left, bigger goes right, and it has to find its own spot in the tree.

Started as a binary search tree visualizer I made for a data structures class. I liked watching the tree grow, so I turned it into a game.

- **Plant**: insert the seed where it belongs
- **Find**: search for a value, or prove it isn't there
- **Prune**: cut a root out. If it has two branches, find the successor first
- **Endless Grove**: random tasks against the clock, three leaves

Controls: A / D or arrows to go left or right, S or Space for "here". Gamepad works too.

Built with Unity 6 (6000.3.15f1, URP). Open the project, run **Seedsort > Build Scene**, then press Play. The tree logic lives in `Assets/Seedsort/Scripts/Core` and has EditMode tests.
