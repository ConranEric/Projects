# Notices & Attributions

frcgen-fs is MIT-licensed original code. Its parameter schemas and sizing math
were informed by the following open-source projects and public resources. We
thank their authors and maintainers.

## Integrated / ported concepts (MIT licensed)

| Project | What was used |
| --- | --- |
| [tervay/recalc](https://github.com/tervay/recalc) (MIT) | Mechanical design calculator conventions: linear mechanism (elevator), arm, shooter, gearing and belt calculations. Sizing formulas adapted into FeatureScript validation warnings. |
| [eeveemara/frc-fire-control](https://github.com/eeveemara/frc-fire-control) (MIT) | Shooter ballistics concepts (exit speed, slip factor, RPM/distance relationships) used for shooter parameter guidance. |
| [Yet-Another-Software-Suite/YAMG](https://github.com/Yet-Another-Software-Suite/yamg) (MIT) | Mechanism parameter taxonomy (elevator / arm / pivot) and motor/controller spec table structure. |
| [Yet-Another-Software-Suite/YAMS](https://github.com/Yet-Another-Software-Suite/YAMS) (MIT) | Mechanism configuration field conventions (mass, length, gearing, limits). |
| [TomAs-1226/FrcCatalyst](https://github.com/TomAs-1226/FrcCatalyst) (MIT) | Mechanism taxonomy breadth (linear, rotational, flywheel, roller, winch, pneumatic) informing our generator coverage. |

## Reference documentation

- [FRCDesign.org](https://frcdesign.org) learning course and mechanism examples
  (elevator rigging guides, intake/pivot design writeups) used as design
  references. Content belongs to its authors.
- Vendor public datasheets (REV Robotics, CTRE, Andymark, VEX Pro) for COTS
  component dimensions collected in `data/*.json`.

## Accuracy disclaimer

COTS dimension tables in `data/` are compiled from public datasheets and
community knowledge. They are provided for CAD convenience only. ALWAYS verify
critical dimensions against the manufacturer datasheet before machining.
