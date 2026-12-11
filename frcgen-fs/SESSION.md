# frcgen-fs — SESSION HANDOFF (saved 2026-08-23)

Complete resume document. Read top to bottom, then continue at **RESUME HERE**.

---

## 1. PROJECT GOAL

Build `frcgen-fs`: a parametric FRC mechanism CAD generator whose output is a
**single self-contained Onshape FeatureScript file** (`dist/frcgen.fs`).

Hard user constraints (decided in conversation, in order):
1. Generator-first; Onshape integration was deferred, then re-decided as
   **FeatureScript-native** output.
2. **NO outside server/machine connections** — no Onshape REST API calls,
   no network at build or runtime. User pastes the `.fs` file into a Feature
   Studio manually once; Onshape then regenerates locally from dialogs.
3. Must integrate **pre-made open-source projects** (recalc, frc-fire-control,
   YAMG/YAMS, FrcCatalyst — all MIT, credited in NOTICE.md).
4. **NO KrayonCAD** — geometry must be detailed/production-style, not concept
   blocks.
5. At least 7 mechanisms: elevator, shooter, intake, indexer, pivot/arm,
   turret, + more → we committed to 8 features total.

Approved architecture decisions:
- Zero-dependency Node.js toolchain (no npm installs; node:test for tests).
- TypeScript dropped in favor of plain ESM JavaScript scripts (offline guarantee).
- Single combined `frcgen.fs` (user approved "combined" recommendation).
- Parametric = each mechanism is ONE custom feature with a parameter dialog;
  regeneration math lives IN FeatureScript (not precomputed numbers).
- Geometry strategy (safety-first, offline = cannot test against real Onshape):
  - Only default planes (Top/Front/Right) for sketches.
  - Only high-confidence stdlib APIs: newSketch, skLineSegment/skCircle/skArc,
    skSolve (implicit via newSketch usage), opExtrude (BLIND/SYMMETRIC),
    opTransform + translation(), opBoolean UNION/SUBTRACT, setProperty(PART_NAME),
    qSketchRegion/qCreatedBy/makeId, regenError.
  - Holes pattern: extrude hole-tool cylinders SYMMETRIC through part, then
    SUBTRACT (avoids nested-region ambiguity).
  - Offsets: create at origin, then `frcMove` (opTransform + translation(vector)).
  - Nested loops (annulus) OK: outer+inner circle regions both extruded as cut
    tools → ring cut + core cut = bearing seat through (v1 simplification).
- FS version pinned to **2892** (config const; README documents bumping).
- Id concatenation: `id + ("name" ~ i)` (`+` for Id+string, `~` for strings/numbers).
- No ternaries / no visibleIf / no UIHint / no mate connectors in v1 (risk).

## 2. REPO LAYOUT & STATUS

Root: `/Users/jenniferconran/code/frcgen-fs`

| File | Status |
|---|---|
| package.json | ✅ done (scripts: build/test/clean; type: module; engines >=18) |
| LICENSE (MIT), NOTICE.md (attribution table + disclaimer), .gitignore | ✅ |
| data/motors.json | ✅ neo, neo550, kraken_x60, kraken_x44, falcon500, cim (boltCircleIn, boltCount, clearanceDiaIn, pilotDiaIn, faceWidthIn, stallTorqueNm, freeSpeedRpm, weightLb) |
| data/bearings.json | ✅ fr8, r8, bearing_1616, bearing_1621, bearing_163110, bearing_1719 (boreIn/odIn/widthIn) |
| data/tubing.json | ✅ sq_1x1_16 … sq_2x2_8 (widthIn/heightIn/wallIn) |
| data/fasteners.json | ✅ m3, sae_8_32, sae_10_32, sae_1_4_20, m5 (clearanceDiaIn/headDiaIn/headHeightIn) |
| fs-src/00_header.fs.template | ✅ placeholders: {{FSC_VERSION}} {{BUILD_VERSION}} {{BUILD_DATE}} {{FEATURE_COUNT}} {{FEATURE_LIST}} |
| fs-src/05_utils.fs | ✅ FRC_PI, frcRad, frcM, frcIn, frcPolar, frcRect, frcSlot, frcBoltCircle, frcLightenGrid, frcRequire, frcExtrude(BLIND), frcExtrudeThrough(SYMMETRIC), frcMove(opTransform), frcUnion, frcSubtract, frcName |
| fs-src/10_cots.fs.template | ✅ placeholders {{COTS_MOTORS}} {{COTS_BEARINGS}} {{COTS_TUBING}} {{COTS_FASTENERS}} |
| fs-src/20_gearbox.fs | ✅ `frcGearboxPlate` complete (+ firstMotorX helper hoisted above feature). Motors row on Top plane, bolt patterns+pilots, output bearing seat+shaft bore (nested-circle cuts), corner fasteners, optional lightening between motors, subtract-through. Part name: gearbox_plate |
| fs-src/21_pivotarm.fs | ✅ `frcPivotArm` + module fn frcDrawArmProfile. Capsule outline pair flat on Top plane (arm_plate_a/b via loop i=0..count-1), pivot bearing seat+bore, tip bore, optional lightening slot, cut-tools redrawn separately. Patched: ids use `id + ("..." ~ i)`; ternary replaced by if/else |
| fs-src/22_elevator.fs | ⏳ NEXT — aborted mid-write when session saved |
| fs-src/23_shooter.fs … 27_climber.fs | ❌ not started (designs below) |
| scripts/lib/config.js, inject.js, assemble.js; scripts/build.mjs | ❌ not started (specs below) |
| test/data.test.mjs, test/build.test.mjs | ❌ not started (specs below) |
| README.md | ❌ not started (outline below) |

## 3. REMAINING FEATURE DESIGNS (worked out — implement as written)

Common: sketch coords are meters (use frcM(length)); parts created at origin
then moved with frcMove; holes via separate tool sketches + frcSubtract;
validate inputs with frcRequire; name every part with frcName.

### 22_elevator.fs — `FRC Elevator`
Params: stages int(1..3), stroke length, stageOverlap length, tube FrcTubeStock,
basePlateThk, carriageThk, drumDia, drumLen, motor FrcMotor, motorPlateThk,
carriageLighten boolean, lightenDia length.
Derived: per-stage tube w_i/h_i shrink by 1mm nesting gap per stage index
(telescoping look): stage i rect w=tube.width−2·i·0.001 etc., ALL centered origin.
Each stage: OWN sketch (outer rect + inner rect = hollow box section) →
frcExtrude UP len=stroke/stages+stageOverlap → frcMove dz=basePlateThk →
name elevator_stage{i+1}. Base plate rect (tubeW+3in square) z 0..baseThk.
Carriage: rect slightly larger than innermost tube, extrude carriageThk,
frcMove dz=baseThk+len_innermost, name elevator_carriage (optional lighten grid).
Drum: circle dia drumDia at x=+(tubeW/2+drumDia/2+0.75in) extruded UP drumLen
(name elevator_drum). Motor plate: Right-plane sketch rect + frcMotorSpec bolt
circle/pilot centered (y≈drumX mapped? NOTE Right-plane: sx→global Y, sy→global Z;
draw pattern at (0, zh) zh≈drumLen*0.6), extrude along X motorPlateThk,
frcMove dx=drumX, name elevator_motor_plate. Validate stroke>0, stages>=1,
overlap>1in, tube wall>0. NO rigging visual (documented limitation).

### 23_shooter.fs — `FRC Shooter`
Params: wheelDia, wheelThk, wheelCount int(1..2), wheelGap, wheelBore,
hubBolt FrcFastener, hubBoltCount int(4..6), hubBC length, motor FrcMotor,
backplateThk, backplatePad, hoodArc boolean, hoodClearance, hoodSpan deg,
hoodThk, ballDia (validation only).
Right-plane (sx→global Y, sy→global Z; extrusions run ±X):
Backplate sketch drawn FIRST as its own region set: big rect centered
(0, −backplateDrop) where backplateDrop≈wheelR*0.8, plus bearing seat circle at
(0,0) [bearing od], plus motor bolt circle+pilot at (0, −zMot), zMot=wheelR+
faceWidth/2+pad; extend rect height to cover. Extrude +X backplateThk →
shooter_backplate.
Wheels: wheel sketch annulus (outer R, bore) + hub BC bolt circles +
ring of lightening holes at mid radius; extrude +X wheelThk; move dx=
backplateThk+0.75in (wheel1); second copy move dx += wheelThk+wheelGap (wheel2).
Names shooter_wheel_1/2.
Axle: circle axleDia=bore*0.95?? use bearing bore dia; extrude BLIND long
(total span + 2×0.5in protrusion), frcMove dx=−protrusion; union into backplate
+ wheels (they overlap) → single merged body ok, or leave union call:
frcUnion(backplate+wheels+axle). Name retained via first part.
Hood: if hoodArc: annular sector sketch centered (0,0): inner R=wheelR+
hoodClearance, outer R=innerR+wheelR*0.35, angles 30°..30°+hoodSpan (loop:
inner arc a0→a1 via skArc start/mid/end computed with frcPolar, line out,
outer arc back, line in); extrude hoodThk +X, move dx=wheel stack end face;
separate part shooter_hood.
Validation: wheelGap≥ballDia*0.9 when count=2; wheelDia>hubBC; etc.

### 24_intake.fs — `FRC Intake`
Params: rollerDia, rollerLen, sidePlateThk, forkHeight, axleDia, bearing,
wheelRow enum(FrcWheelRow NONE/COMPLIANT), compWheelDia, compWheelCount int,
compWheelWidth, slapdown boolean, slapdownLen, slapdownAngle deg, slapdownThk.
Roller axis along X. Roller: Right-plane circle extrude rollerLen, move dx=−L/2.
Axle similar smaller, longer, unioned later.
Side plates: module fn frcIntakeSidePlate(sk,prefix,pw,ph,bearingOd,axleDia,
slotLen,slotDia) draws rect centered (0, −forkHeight/2 + 0.3*R?) top edge near
axle: center (0, −forkHeight/2), size (pw=rollerDia+2in, ph=forkHeight), bearing
seat+bore circles at (0,0), two mounting slots bottom. Two sketches → extrude
thk → move dx=+(L/2) and dx=−(L/2+thk) → intake_plate_right/left.
Compliant wheels: circle compDia extrude compWidth; copies moved along X spread
pitch=(L−compWidth)/(n−1) centered; UNION each into roller → lumpy compliant
roller look (intentional).
Slapdown bars: Front-plane rotated-rect helper inline (corner math with
cos/sin about origin, bar from axle forward-down at −slapdownAngle); two
sketches; extrude slapdownThk along Y; moves dy=±(rollerDia/2+slapdownThk);
parts intake_slapdown_a/b (float by design).

### 25_indexer.fs — `FRC Indexer`
Horizontal wheel conveyor along X. Params: pieceDia, wheelDia, wheelWidth,
wheelCount int(2..12), wheelPitch, railOffset, railThk, railHeight, axleDia,
topStrip boolean, stripThk, motor FrcMotor, mountPlate boolean, mountPlateThk.
Wheels: one Right-sketch circle; per i: extrude → move dx=(i−(n−1)/2)*pitch →
name indexer_wheel_{i}. Axle through all +2in, union into wheels.
Rails: ONE sketch containing TWO rects at cy=±railOffset (size railThk×
railHeight, centered z≈−wheelDia/4) → extrude len trackLen=wheelPitch*
(wheelCount−1)+4in → move dx=−trackLen/2 → qCreatedBy names both bodies
"indexer_rails".
Top strip (optional): Front-plane rect len×stripThk at z=+(pieceDia*0.55);
extrude dy=(2*railOffset−railThk), move dy=−that/2 → indexer_top_strip.
Motor mount plate (optional): Right-plane small rect + motor pattern at end
(x beyond last wheel): extrude thk, move dx=trackLen/2+gap → indexer_motor_plate.

### 26_turret.fs — `FRC Turret`
Top-plane rings. Params: baseRingOD, raceID, baseThk, topRingOD, topRingID,
topThk, ballGap, hardstopSpan deg, cableCut boolean, cableArc deg, motorPlate
boolean, motor FrcMotor, motorPlateSize, motorPlateThk.
turret_base: annulus (baseRingOD/raceID) extrude baseThk.
turret_top: annulus (topRingOD/topRingID) extrude topThk, move dz=baseThk+ballGap.
Hardstop slot: sector-cut sketch on Top: annular sector mid-radius between
angles 180°±hardstopSpan/2, width ~0.25in (inner R=raceID/2−0.003, outer R=
raceID/2+0.003 relative? use absolute: IR=raceID/2−0.0032, OR=raceID/2+0.0032);
extrude SYMMETRIC through base; subtract from base. If cableCut add second
sector opposite side spanning cableArc. Sector drawer: reuse pattern from
hood (write local helper frcSector(sk,prefix,cx,cy,r0,r1,a0Deg,a1Deg)).
Motor plate: Front-plane rect standing tangent outside top ring: center
(cx=ringOD/2+motorPlateSize/2−0.01, cz=baseThk+ballGap+topThk/2+plateSize/2);
motor bolt pattern at lower third; extrude thk; move none needed (drawn in
place via Front sx→global X ✓); name turret_motor_plate.

### 27_climber.fs — `FRC Climber`
Winch drum axis along X (reuse intake skeleton). Params: drumDia, drumLen,
flangeDia, flangeThk, frameSpacing (=drumLen+clearance param), framePlateThk,
frameHeight, axleDia, bearing, ratchetTeeth int(8..24), ratchetDia, pawl
boolean, strapSlot boolean, strapSlotW/H.
Drum: Right-circle extrude drumLen, move dx=−L/2.
Flanges ×2: disc flangeDia×flangeThk copies at dx=±(L/2+flangeThk/2); union
with drum. Ratchet disc: ratchetDia×flangeThk at dx=+(L/2+flangeThk*1.5+ratchet gap)
union. Pawl (optional): small Front-plane block near ratchet top → climber_pawl.
Frame plates: shared drawer fn (like intake) rect frameHeight tall, bearing
seat at (0,0), slots at bottom; extrude framePlateThk; moves dx=±frameSpacing/2
(right plate [fs/2, fs/2+t]: extrude [0,t] then move +(fs/2); left: move −(fs/2+t)).
Strap slot (optional): Right-plane frcSlot horizontal (strapSlotW×strapSlotH)
centered (0, +drumDia/4)? cut THROUGH drum via symmetric extrude + subtract.
Axle through frames+drum union.

## 4. BUILD PIPELINE SPECS (not yet written)

`scripts/lib/config.js`: export const FS_VERSION="2892"; ROOT=path resolve
(repo root = ../../ from lib dir using import.meta.url); dirs: FS_SRC, DATA, DIST.

`scripts/lib/inject.js`: renderCots(dataDirs) → { COTS_MOTORS, COTS_BEARINGS,
COTS_TUBING, COTS_FASTENERS }. Per category config:
- enumName/dataConst/lookupFn: FrcMotor/FRC_MOTOR_DATA/frcMotorSpec;
  FrcBearing/FRC_BEARING_DATA/frcBearingSpec; FrcTubeStock/FRC_TUBING_DATA/
  frcTubeStockSpec; FrcFastener/FRC_FASTENER_DATA/frcFastenerSpec.
- unit field maps (JSON key → [fsField, unit]): motors: boltCircleIn→[boltCircle,inch],
  clearanceDiaIn→[clearanceDia,inch], pilotDiaIn→[pilotDia,inch], faceWidthIn→
  [faceWidth,inch]; plain passthrough: displayName(string), boltCount,
  stallTorqueNm, freeSpeedRpm, weightLb, vendor. bearings/tubing/fasteners:
  *In→same-name-minus-In × inch.
- Enum member: key.toUpperCase().replace(/[^A-Z0-9]/g,'_'); prepend "X" if starts
  with digit (none currently). annotation Name = displayName.
- Emit per category: enum block, data map (quoted keys, `"field" : expr`),
  lookup fn with if/else-if chain ending else{throw regenError(...)}.
- JSON string escaping: JSON.stringify for string values.

`scripts/lib/assemble.js`: assemble({version}) reads fs-src sorted by filename:
- *.fs.template: replace {{KEY}} from vars map; special-case 10_cots gets the
  four COTS_* values injected too.
- concat with "\n\n// ═══════...\n" separators (plain ASCII ==== safer).
- lint(output): assert startsWith("FeatureScript "), exactly one import line,
  balanced {} () [] counts, no remaining "{{", count of 'Feature Type Name'
  === expected count (pass in, default 8), every `export const frc` unique.
Return {code, stats}.

`scripts/build.mjs`: orchestrates; writes dist/frcgen.fs; prints byte count +
feature list extracted via regex /Feature Type Name" : "([^"]+)"/g. Exit 1 on
lint failure. Also --quiet flag optional (skip).

## 5. TEST SPECS (node:test, zero deps)

test/data.test.mjs: load JSON files; assert required fields present & positive;
bearings bore<od; tubing wall<min(w,h); fastener clearance<headDia? (head>clear);
motors boltCount 2..8; displayName non-empty.
test/build.test.mjs: run assemble twice → identical output (determinism);
output contains "FeatureScript 2892;" and 'import(path : "onshape/std/geometry.fs",
version : "2892.0")'; contains 8 occurrences of Feature Type Name; contains all
expected feature type names (list them); balanced braces; contains
"FRC_MOTOR_DATA" and '"kraken_x60"'; no "{{" leftovers; utils functions present
(frcMove, frcSubtract...). Snapshot-ish: hash equals across runs only (no fixed
golden file to avoid churn).

## 6. README OUTLINE (last step)

What it is; 100%-offline statement; quickstart (npm run build → open Onshape
doc → Insert Feature Studio → paste dist/frcgen.fs → save → Part Studio toolbar
→ Automatic? Custom features appear under "Custom" → add e.g. FRC Elevator);
feature table with params; editing data/*.json + rebuild; FS version bump note
(edit config.js if Onshape flags version); current limitations (through-bores vs
pockets, no rigging visuals, plates-as-flat-pairs, no BOM export yet); roadmap
(API exporter path A, pockets, mate connectors); attribution pointer NOTICE.md;
MIT license.

## 7. VERIFICATION LOOP AFTER BUILD

1. `cd ~/code/frcgen-fs && npm run build` → expect success + 8 features listed.
2. `npm test` → all green.
3. Eyeball dist/frcgen.fs head (header) and spot-check generated COTS section
   (enum members NEO550/KRAKEN_X60 etc., quantities like `2.165 * inch`).
4. Grep for common FS syntax slips: stray `?.`, `!==`, `const ` inside bodies is
   fine? NO — FS uses `var`; grep for `\bconst\b` should ONLY hit top-level
   consts (FRC_PI, data maps) not locals. Fix any local const→var.
5. Report to user with paste instructions.

Known risk points to double-check while writing remaining features:
- `translation()` builtin existence (90% sure) — isolated inside frcMove only.
- BoundingType.SYMMETRIC spelling — used in frcExtrudeThrough only.
- PropertyType.PART_NAME — frcName only.
- Keep every feature body free of `const`/`let`.

## RESUME HERE

Next action: write `fs-src/22_elevator.fs` per §3 spec, then 23–27, then §4
scripts, §5 tests, README, then run verification loop §7. Update this file's
status table as files land.
