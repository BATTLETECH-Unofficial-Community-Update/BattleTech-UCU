# Mech Painter: Creating Paint Jobs

UCU adds per-'Mech painting in the Mech Bay (**Mech Painter**) alongside company heraldry and stores each 'Mech's chosen paint job and colors in your career/campaign save (`CompanyStats`). Paint jobs are standard ModTek mods read by the bundled **`MechPaintProof`** mod, so mod authors can ship new paint schemes and color palettes without writing Harmony patches or touching game assets.

## How Paint Jobs Work

Paint jobs use two ModTek manifest resource types registered by `MechPaintProof`:

- **`UcuMechPaintScheme`** (`ucu.mech-paint-scheme/2`): a standalone paint job with an id, display name, default sRGB `[0, 1]` colors for Primary / Secondary / Tertiary, optional chassis targets (`BodyMask`, optional `BareBodyMask`, per-part `Parts`), optional `AutoApply`, and optional `Families`. Leaving `Targets` empty (`[]`) defines a palette-only preset (three colors) that users can apply to any 'Mech pattern.
- **`UcuMechPaintLibrary`** (`ucu.mech-paint-library/1`): a bundle of palette entries and optional masks, optionally marked `"Fallback": true`, used when importing larger skin libraries (for example, MW5-Style paint packs).
- **`UcuMechPaintTransfer`** (`ucu.mech-paint-transfer/1`): optional UV-transfer index and packed maps for transferring a paint mask onto chassis variants at runtime.

### HBS Mask Channel Layout

HBS BattleTech paint masks map RGB channels differently than many generic PBR tools:

| Channel | Game slot | Shader property |
|---|---|---|
| **Blue** | Primary | `_PaintColor1` |
| **Green** | Secondary | `_PaintColor2` |
| **Red** | Tertiary | `_PaintColor3` |

When hand-authoring a mask PNG:
- `BareBodyMask` / `BareMask` (optional) controls paint coverage on bare/metal areas that HBS leaves unpainted by default, giving players a per-'Mech toggle in Mech Painter.
- `Colors` is a 3x3 array `[[r, g, b], [r, g, b], [r, g, b]]` in **sRGB `[0.0, 1.0]`** for `[Primary, Secondary, Tertiary]` (converted cleanly in game and matched to hex inputs in the UI).

### PNG and JSON Limits

`MechPaintProof` enforces these limits when loading a pack:
- Descriptor JSON: max **1 MiB** (`1048576` bytes) for `ucu.mech-paint-scheme/2`, max **16 MiB** (`16777216` bytes) for `ucu.mech-paint-library/1`.
- Mask PNGs: `.png` files located beside the descriptor inside the mod folder (never path-traversal outside it), max **16 MiB**, valid PNG `IHDR`, dimensions **`1..4096`** x **`1..4096`**, loaded as `RGBA32` linear textures with mipmaps and repeat wrap mode.

---

## Anatomy of a Paint Job Mod

A standalone paint job mod lives in `<UCU install>/Mods/MechPaint-<id>/`:

```text
MechPaint-example/
  mod.json
  scheme.json
  atlas-body.png          (optional, only if supplying custom masks)
  atlas-body-bare.png     (optional bare-metal coverage mask)
```

### `mod.json`

Every paint mod declares a dependency on `MechPaintProof` and lists its descriptor in `Manifest`:

```json
{
  "Name": "MechPaint-atlas-marik",
  "Enabled": true,
  "Version": "1.0.0",
  "Description": "Custom paint job for BattleTech Mech Painter.",
  "DependsOn": ["MechPaintProof"],
  "Manifest": [
    {
      "Type": "UcuMechPaintScheme",
      "Id": "atlas-marik",
      "Path": "scheme.json"
    }
  ]
}
```

### `scheme.json` (`ucu.mech-paint-scheme/2`)

#### Palette-only preset (works on any 'Mech)

```json
{
  "Schema": "ucu.mech-paint-scheme/2",
  "Id": "marik-militia-palette",
  "Name": "Marik Militia",
  "Colors": [
    [0.290196, 0.133333, 0.701961],
    [0.752941, 0.164706, 0.145098],
    [0.180392, 0.321569, 0.886275]
  ],
  "AutoApply": false,
  "Targets": []
}
```

#### Chassis-targeted paint scheme with custom masks

```json
{
  "Schema": "ucu.mech-paint-scheme/2",
  "Id": "atlas-marik",
  "Name": "Atlas Marik",
  "Colors": [
    [0.290196, 0.133333, 0.701961],
    [0.752941, 0.164706, 0.145098],
    [0.180392, 0.321569, 0.886275]
  ],
  "AutoApply": false,
  "Families": ["atlas"],
  "Targets": [
    {
      "Prefab": "chrPrfMech_atlasBase-001",
      "StockMask": "chrPrfMech_atlasBase-001_camo_03",
      "BodyMask": "atlas-body.png",
      "BareBodyMask": "atlas-body-bare.png",
      "Parts": [
        {
          "Prefab": "chrPrfWeap_atlas_righttorso_lrm20_mh1",
          "Renderer": "geo_lrm20_mh1",
          "Material": "mat_atlas_weapons",
          "MaterialIndex": 0,
          "Mask": "atlas-weapons.png"
        }
      ]
    }
  ]
}
```

Field notes:
- `Target.Prefab`: matches `mech.prefabOverride` or `ChassisDef.PrefabIdentifier`.
- `Target.StockMask`: matches a texture name in `customization.paintPatterns` so the scheme pairs cleanly with a stock pattern fallback.
- `Target.Parts`: optional array for weapon/hardpoint renderers. Each `Part` requires `Prefab` and at least one of `Renderer` or `Mesh`, plus `MaterialIndex >= 0` and `Mask` (and optional `BareMask`).
- `Families`: optional chassis family names. `MechPaintProof` derives normalized family tokens from `ChassisDef.PrefabBase` and `Description.Name` (appending `IIC` when `VariantName` contains `IIC`), maps classic Inner Sphere/Clan reporting names (e.g. `madcat` -> `timberwolf`, `vulture` -> `maddog`, `kraken` -> `bane`, `dasher` -> `firemoth`), and consults `MechPainter/target-map.json` `aliases` when present.

---

## Importing or Transferring MW5-Style Paint Schemes (`MechPainterPrep`)

UCU ships `MechPainterPrep.exe` in `<UCU install>/ModSupport/MechPainterPrep/` to inspect HBS chassis geometry, bake MW5-Style `_SKN.json` textures onto HBS UV layouts, import palette libraries, and build runtime UV-transfer packs.

### 1. Scan chassis geometry and build the target map

```powershell
& "<UCU install>\ModSupport\MechPainterPrep\MechPainterPrep.exe" `
  --game "<UCU install>" `
  --mods "<UCU install>\Mods" `
  --inspect-geometry
```

You can also pass `--mw5-pak "<MW5 install>\MW5Mercs\Content\Paks"` and `--cue4parse "<path>\CUE4Parse-Extractor.exe"` to cross-reference MW5-Style assets and cache results under `MechPainter/cache`.

### 2. Import a single MW5-Style skin (`import-paint`)

Bake a skin directly from extracted MW5-Style `_SKN.json` data (or straight from a `.pak`) using UV bindings:

```powershell
& "<UCU install>\ModSupport\MechPainterPrep\MechPainterPrep.exe" import-paint `
  --skin "<path>\Atlas_SKN.json" `
  --id "atlas-marik" `
  --name "Atlas Marik" `
  --colors "#4A22B3" "#C02A25" "#2E52E2" `
  --bindings "<path>\bindings.json" `
  --output "<UCU install>\Mods\MechPaint-atlas-marik"
```

Pass `--skin-pak "<path>\mod.pak" --cue4parse "<path>\CUE4Parse-Extractor.exe" --skin-pattern "*SKN*"` instead of `--skin` to extract directly from a pak, or `--palette-only` instead of `--bindings` to emit a palette-only mod without baked masks. Pass `--auto-apply` if the scheme should apply automatically on matching chassis.

### 3. Import a library (`import-library`) or build UV transfers (`build-transfer` / `pack-transfer`)

- `import-library`: converts a multi-skin MW5-Style library JSON/pak into a `ucu.mech-paint-library/1` pack.
- `build-transfer` and `pack-transfer`: precompute UV transfer layouts (`ucu.mech-paint-transfer/1`) from HBS chassis meshes so mask textures can be remapped across variants.

### macOS (`mech-painter-prep.sh`)

On macOS, UCU stages `ModSupport/MechPainterPrep/mech-painter-prep.sh` (and automatically installs `MechPaintProof` and the bundled paint packs into `BattleTech.app/Contents/Resources/Mods/` when mod support is turned on):

```bash
bash "<UCU install>/ModSupport/MechPainterPrep/mech-painter-prep.sh" \
  --game "<UCU install>" \
  --mods "<UCU install>/BattleTech.app/Contents/Resources/Mods" \
  --inspect-geometry
```

The wrapper runs standard-library commands (`--after-link`, `import-paint`, `import-library`) directly with `python3`, and automatically creates a private virtualenv under `~/Library/Caches/BattleTechUCU/mech-painter-prep-venv` when `build-transfer`, `pack-transfer`, `compose`, or `--inspect-geometry` need `UnityPy`, `Pillow`, `numpy`, and `scipy`. Direct `.pak` extraction on macOS requires pre-exported `_SKN.json`/texture files or a macOS-compatible extractor.

---

## Installing, Testing, and Distributing

1. Place your finished `MechPaint-<id>` folder inside `<UCU install>/Mods/` on Windows, or `<UCU install>/BattleTech.app/Contents/Resources/Mods/` on macOS, alongside `MechPaintProof`.
2. Launch UCU and verify ModTek loads `MechPaint-<id>` cleanly without warnings or missing-dependency errors.
3. Open a campaign/career save, enter the **Mech Bay**, open **Mech Painter** on a matching 'Mech, select your paint job, test the Primary / Secondary / Tertiary color selectors (or hex inputs) and bare-metal toggle, and verify the paint persists after saving and reloading.
4. **Distribution note:** If you create packs from third-party or MW5 mod assets, keep raw extracted game/mod files local and only distribute textures and configs you are licensed or permitted to share.
