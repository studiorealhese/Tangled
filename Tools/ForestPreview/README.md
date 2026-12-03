# Forest preview (browser)

Renders `Assets/Tangled/Layouts/Forest_01_Layout.json` with three.js using the same camera angle,
axis conversions, models, ground texture, haze and light shafts as `ForestSceneBuilder`.
It is a composition/camera check, not the Unity render (lighting and post-processing are approximated).

```
cd Tools/ForestPreview
npm install
mkdir -p tex && npm run setup            # generates ground/cookie/haze textures
ln -s ../../Assets/Tangled/Models models
ln -s ../../Assets/Tangled/Layouts layouts
npm run shot                             # writes forest_16x9.png, forest_4x3.png, forest_16x9_bounds.png
```
