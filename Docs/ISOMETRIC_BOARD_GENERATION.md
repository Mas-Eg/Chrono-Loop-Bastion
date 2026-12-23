# Isometric board generation (feature branch)

This branch improves the runtime board visuals without changing the gameplay grid topology or the main branch.

## Changes

- Imported ground and road models are fitted to a shallow, consistent cell slab.
- Decorative models are scaled by their horizontal footprint and maximum height, then grounded at the cell plane.
- The Citadel uses the same fit-and-ground routine with a larger footprint.
- The generated MVP scene uses a balanced orthographic isometric camera (45-degree yaw, 35.264-degree pitch) and derives zoom from board dimensions.
- Cell coordinates, Manhattan adjacency, road pathfinding, and gameplay systems remain unchanged.

## Unity validation

1. Open the project in Unity 6.3 LTS and wait for script compilation.
2. Run **Chrono-Loop → Build MVP Test Scene**.
3. Open `Assets/ChronoLoop/Scenes/ChronoLoop_MVP.unity` and enter Play Mode.
4. Verify that ground tiles form a continuous surface, road tiles connect edge-to-edge, and the Citadel rests on the final cell.
5. Check the full board at the Game view's target aspect ratio. Confirm that tree/rock/tower models do not intersect neighboring cells.
6. Build a route from spawn to Citadel and verify that the route and enemy path still use the same grid coordinates.

The GitHub-side change can be reviewed independently, but Unity import, GLB renderer bounds, lighting, and final visual acceptance must be checked in the Unity Editor.
