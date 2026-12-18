# Minions Art grass for Rotate Carve

The runtime sources here come from [Minions Art’s Grass System for Built-in RP](https://www.patreon.com/posts/grass-system-urp-83683483), archive `GrassBaseSystemBIRP2026.zip` (SHA-256 `4860543b7c1282d736e5b3192eb40e4714743e761dded973493210f15d9a0c19`). The original compute and renderer credits are retained in the files.

- `GrassComputeScript` uses the package's fast list for the fixed viewport. Rotate Carve dispatches after the mask update, with a camera-specific indirect draw and per-material tints. The original culling helper, interactor and settings type accompany the runtime.
- `GrassBlades.compute` maps the board to the package’s Y-up coordinates. Across the campaign the default preset draws eight two-segment blades per point (24 triangles). The sweep leaves 42% of each stem. The finishing bar trims the same stems to 6.5 board units. Both cuts sample the same motif at each root. Editor prototypes keep the preset's five three-segment blades, half-height first cut and separate final stubble.
- `GrassPalette.cginc` shares the gusts, cut-edge shadows, lighting and lawn colours between the compute and mesh paths.
- `GrassSurface.shader` uses the package's triangle layout and height gradient in an unlit BIRP pass that also runs on Metal.
- Edit `Resources/RotateCarveGrass.asset` before entering Play Mode to tune blade size limits, wind, density per point and tints. The board supplies the points at runtime, so the optional editor painter, terrain capture and VR variants are omitted.

Devices without compute shaders or indirect argument buffers use the shared mesh in `GrassField`.
