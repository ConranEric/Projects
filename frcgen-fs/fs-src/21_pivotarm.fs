// =====================================================================
// FRC Pivot Arm
// Capsule-profile arm plate with pivot bearing seat, tip bore, optional
// lightening slot. Generates a flat pair of plates (left/right) laid out
// side by side on the Top plane, ready to flip and stack in assembly.
// =====================================================================

// Draws one arm plate profile (outline + bores + lightening slot) at x offset.
export function frcDrawArmProfile(sk is Sketch, prefix is string, ox is number, armLen is number, radius is number, pivotBoreD is number, tipBoreD is number, bearingOd is number)
{
    var x0 = ox;
    var x1 = ox + armLen;

    // Capsule outline: left cap arc, bottom line, right cap arc, top line
    skArc(sk, prefix ~ ".capPivot", { "start" : vector(x0, radius), "mid" : vector(x0 - radius, 0.0), "end" : vector(x0, -radius) });
    skLineSegment(sk, prefix ~ ".bottom", { "start" : vector(x0, -radius), "end" : vector(x1, -radius) });
    skArc(sk, prefix ~ ".capTip", { "start" : vector(x1, -radius), "mid" : vector(x1 + radius, 0.0), "end" : vector(x1, radius) });
    skLineSegment(sk, prefix ~ ".top", { "start" : vector(x1, radius), "end" : vector(x0, radius) });

    // Pivot: bore + bearing seat (nested loops)
    skCircle(sk, prefix ~ ".bearingSeat", { "center" : vector(x0, 0.0), "radius" : bearingOd / 2.0 });
    skCircle(sk, prefix ~ ".pivotBore", { "center" : vector(x0, 0.0), "radius" : pivotBoreD / 2.0 });

    // Tip bore
    skCircle(sk, prefix ~ ".tipBore", { "center" : vector(x1, 0.0), "radius" : tipBoreD / 2.0 });
}

annotation { "Feature Type Name" : "FRC Pivot Arm" }
export const frcPivotArm = defineFeature(function(context is Context, id is Id, definition is map)
    precondition
    {
        annotation { "Name" : "Arm length (pivot to tip centers)" }
        definition.armLength is length;

        annotation { "Name" : "Arm width" }
        definition.armWidth is length;

        annotation { "Name" : "Plate thickness" }
        definition.thickness is length;

        annotation { "Name" : "Pivot bore diameter" }
        definition.pivotBoreDia is length;

        annotation { "Name" : "Tip bore diameter" }
        definition.tipBoreDia is length;

        annotation { "Name" : "Pivot bearing" }
        definition.pivotBearing is FrcBearing;

        annotation { "Name" : "Lightening slot" }
        definition.lightenSlot is boolean;

        annotation { "Name" : "Lightening slot width" }
        definition.slotWidth is length;

        annotation { "Name" : "Generate mirrored pair" }
        definition.pair is boolean;
    }
    {
        var L = frcM(definition.armLength);
        var w = frcM(definition.armWidth);
        var pb = frcM(definition.pivotBoreDia);
        var tb = frcM(definition.tipBoreDia);
        var bearing = frcBearingSpec(definition.pivotBearing);
        var bOd = frcM(bearing.od);

        frcRequire(L > w, "Arm length must be greater than arm width.");
        frcRequire(w > bOd + 0.008, "Arm width must exceed the pivot bearing OD with material to spare.");
        frcRequire(pb < bOd, "Pivot bore must be smaller than the bearing OD.");
        frcRequire(tb > 0.001 && tb < w - 0.008, "Tip bore must be positive and leave material around it.");

        var dir = vector(0.0, 0.0, 1.0);
        var gap = 1.0 * 0.0254;
        var count = definition.pair ? 2 : 1;

        for (var i = 0; i < count; i += 1)
        {
            var ox = i * (L + w + gap);
            var sketchId = id + ("armSketch" ~ i);
            var sk = newSketch(context, sketchId, {
                "sketchPlane" : qCreatedBy(makeId("Top"), EntityType.FACE)
            });
            frcDrawArmProfile(sk, "arm", ox, L, w / 2.0, pb, tb, bOd);

            if (definition.lightenSlot)
            {
                var sw = frcM(definition.slotWidth);
                var edge = sw / 2.0 + 0.006;
                var slotLen = L - w - 2.0 * edge;
                if (slotLen > sw)
                {
                    frcSlot(sk, "slot", ox + L / 2.0, 0.0, slotLen, sw);
                }
            }

            var ext = id + ("armExt" ~ i);
            frcExtrude(context, ext, sketchId, definition.thickness, dir);

            var holeSketch = id + ("armHoles" ~ i);
            // Bores are inside the profile sketch; cut via symmetric tools.
            // Reuse the same sketch regions as cut tools:
            // extrude a copy of the sketch geometry through the plate.
            var toolSk = newSketch(context, holeSketch, {
                "sketchPlane" : qCreatedBy(makeId("Top"), EntityType.FACE)
            });
            // Only bores/slot should cut: redraw them (not the outline).
            var pfx = "cut";
            skCircle(toolSk, pfx ~ ".seat", { "center" : vector(ox, 0.0), "radius" : bOd / 2.0 });
            skCircle(toolSk, pfx ~ ".piv", { "center" : vector(ox, 0.0), "radius" : pb / 2.0 });
            skCircle(toolSk, pfx ~ ".tip", { "center" : vector(ox + L, 0.0), "radius" : tb / 2.0 });
            if (definition.lightenSlot)
            {
                var sw2 = frcM(definition.slotWidth);
                var edge2 = sw2 / 2.0 + 0.006;
                var slotLen2 = L - w - 2.0 * edge2;
                if (slotLen2 > sw2)
                {
                    frcSlot(toolSk, pfx ~ ".slot", ox + L / 2.0, 0.0, slotLen2, sw2);
                }
            }

            var toolExt = id + ("armToolExt" ~ i);
            frcExtrudeThrough(context, toolExt, holeSketch, definition.thickness + 0.04 * meter, dir);

            var targetQ = qCreatedBy(ext, EntityType.BODY);
            var toolQ = qCreatedBy(toolExt, EntityType.BODY);
            frcSubtract(context, id + ("armCut" ~ i), targetQ, toolQ);
            var plateName = "arm_plate_b";
            if (i == 0) { plateName = "arm_plate_a"; }
            frcName(context, ext, plateName);
        }
    });
