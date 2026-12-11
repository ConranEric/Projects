// =====================================================================
// FRC Gearbox Plate
// Parametric motor-mount plate: N motors side by side, pilot bores,
// bolt patterns, output bearing seat + shaft bore, corner fasteners,
// optional inter-motor lightening holes. Single machined plate part.
// =====================================================================

// X coordinate of motor #0 (motors are laid out symmetric about the origin)
function firstMotorX(spacing is number, count is number) returns number
{
    return -(count - 1) * spacing / 2.0;
}

annotation { "Feature Type Name" : "FRC Gearbox Plate" }
export const frcGearboxPlate = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Motor" }
        definition.motor is FrcMotor;

        annotation { "Name" : "Motor count", "Min" : 1, "Max" : 4 }
        definition.motorCount is integer;

        annotation { "Name" : "Motor spacing (center to center)" }
        definition.motorSpacing is length;

        annotation { "Name" : "Plate thickness" }
        definition.thickness is length;

        annotation { "Name" : "Output shaft bore diameter" }
        definition.shaftDia is length;

        annotation { "Name" : "Output bearing" }
        definition.outputBearing is FrcBearing;

        annotation { "Name" : "Corner fastener" }
        definition.cornerBolt is FrcFastener;

        annotation { "Name" : "Lightening holes between motors" }
        definition.lighten is boolean;

        annotation { "Name" : "Lightening hole diameter" }
        definition.lightenDia is length;
    }
    {
        frcRequire(definition.motorCount >= 1 && definition.motorCount <= 4,
            "Motor count must be between 1 and 4.");
        frcRequire(frcM(definition.thickness) > 0.001, "Plate thickness must be positive.");
        frcRequire(frcM(definition.shaftDia) > 0.001, "Shaft bore must be positive.");

        var spec = frcMotorSpec(definition.motor);
        var bearing = frcBearingSpec(definition.outputBearing);
        var bolt = frcFastenerSpec(definition.cornerBolt);

        var bc = frcM(spec.boltCircle);
        var clearD = frcM(spec.clearanceDia);
        var pilotD = frcM(spec.pilotDia);
        var spacing = frcM(definition.motorSpacing);
        var margin = 0.5 * 0.0254; // 19.7 mm edge margin

        // ---- plate outline ----
        var w = (definition.motorCount - 1) * spacing + bc + 2.0 * margin;
        var h = max(bc, pilotD) + 2.0 * margin;
        var minH = frcM(1.5 * inch);
        if (h < minH) { h = minH; }

        // Output seat sits at the left end of the plate
        var outX = -w / 2.0 + margin + frcM(bearing.od) / 2.0;
        var bearingOd = frcM(bearing.od);
        frcRequire(outX + bearingOd / 2.0 < firstMotorX(spacing, definition.motorCount) - bc / 2.0 - 0.005,
            "Plate is too crowded: increase motor spacing so the output bearing clears the first motor pattern.");
        frcRequire(frcM(definition.shaftDia) < bearingOd,
            "Shaft bore must be smaller than the output bearing OD.");

        var sketchId = id + "plateSketch";
        var sk = newSketch(context, sketchId, {
            "sketchPlane" : qCreatedBy(makeId("Top"), EntityType.FACE)
        });
        frcRect(sk, "outline", 0.0, 0.0, w, h);

        // ---- hole tool sketch ----
        var holesId = id + "holeSketch";
        var hk = newSketch(context, holesId, {
            "sketchPlane" : qCreatedBy(makeId("Top"), EntityType.FACE)
        });

        // Per-motor bolt pattern + pilot
        for (var i = 0; i < definition.motorCount; i += 1)
        {
            var cx = firstMotorX(spacing, definition.motorCount) + i * spacing;
            frcBoltCircle(hk, "motor." ~ i, vector(cx, 0.0), bc, spec.boltCount, clearD, 45.0);
            skCircle(hk, "pilot." ~ i, { "center" : vector(cx, 0.0), "radius" : pilotD / 2.0 });
        }

        // Output bearing seat + shaft bore (nested loops -> ring + core cuts)
        skCircle(hk, "bearingSeat", { "center" : vector(outX, 0.0), "radius" : bearingOd / 2.0 });
        skCircle(hk, "shaftBore", { "center" : vector(outX, 0.0), "radius" : frcM(definition.shaftDia) / 2.0 });

        // Corner fastener clearances
        var inset = 0.3 * 0.0254 + frcM(bolt.clearanceDia) / 2.0;
        var corners = {
                vector(-w / 2.0 + inset, -h / 2.0 + inset),
                vector(-w / 2.0 + inset, h / 2.0 - inset),
                vector(w / 2.0 - inset, -h / 2.0 + inset),
                vector(w / 2.0 - inset, h / 2.0 - inset)
        };
        for (var ci = 0; ci < size(corners); ci += 1)
        {
            skCircle(hk, "corner." ~ ci, { "center" : corners[ci], "radius" : frcM(bolt.clearanceDia) / 2.0 });
        }

        // Optional lightening holes at midpoints between adjacent motors
        if (definition.lighten && definition.motorCount >= 2)
        {
            var maxR = (spacing - bc) / 2.0 - 0.004;
            var r = min(frcM(definition.lightenDia) / 2.0, maxR);
            if (r > 0.002)
            {
                for (var mi = 0; mi < definition.motorCount - 1; mi += 1)
                {
                    var mx = firstMotorX(spacing, definition.motorCount) + (mi + 0.5) * spacing;
                    skCircle(hk, "lighten." ~ mi, { "center" : vector(mx, 0.0), "radius" : r });
                }
            }
        }

        // ---- build ----
        var plateExt = id + "plateExt";
        frcExtrude(context, plateExt, sketchId, definition.thickness, vector(0.0, 0.0, 1.0));
        frcName(context, plateExt, "gearbox_plate");

        var holeExt = id + "holeExt";
        var over = 0.02;
        frcExtrudeThrough(context, holeExt, holesId, definition.thickness + 2.0 * over * meter, vector(0.0, 0.0, 1.0));

        frcSubtract(context, id + "cut", qCreatedBy(plateExt, EntityType.BODY), qCreatedBy(holeExt, EntityType.BODY));
    });
