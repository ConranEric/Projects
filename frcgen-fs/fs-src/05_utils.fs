// =====================================================================
// Shared helpers used by all frcgen features.
// Sketch coordinates are plain numbers in meters (Onshape convention).
// =====================================================================

const FRC_PI = 3.14159265358979323846;

// Degrees (ValueWithUnits or number) -> radians (plain number)
export function frcRad(a) returns number
{
    var deg = a;
    if (a is ValueWithUnits)
    {
        deg = a / degree;
    }
    return deg * FRC_PI / 180.0;
}

// Length quantity -> meters (plain number, sketch space)
export function frcM(v is ValueWithUnits) returns number
{
    return v / meter;
}

// Inches number -> length quantity (dialog-facing sugar)
export function frcIn(v is number) returns ValueWithUnits
{
    return v * inch;
}

// Point on a circle in sketch space
export function frcPolar(center is Vector, radius is number, angleDeg is number) returns Vector
{
    var a = angleDeg * FRC_PI / 180.0;
    return center + vector(radius * cos(a), radius * sin(a));
}

// Closed rectangle loop on a sketch (4 connected lines)
export function frcRect(sketch is Sketch, prefix is string, cx is number, cy is number, w is number, h is number)
{
    var x0 = cx - w / 2.0;
    var x1 = cx + w / 2.0;
    var y0 = cy - h / 2.0;
    var y1 = cy + h / 2.0;
    skLineSegment(sketch, prefix ~ ".bottom", { "start" : vector(x0, y0), "end" : vector(x1, y0) });
    skLineSegment(sketch, prefix ~ ".right", { "start" : vector(x1, y0), "end" : vector(x1, y1) });
    skLineSegment(sketch, prefix ~ ".top", { "start" : vector(x1, y1), "end" : vector(x0, y1) });
    skLineSegment(sketch, prefix ~ ".left", { "start" : vector(x0, y1), "end" : vector(x0, y0) });
}

// Rounded-end slot (obround) closed loop: overall length includes caps.
export function frcSlot(sketch is Sketch, prefix is string, cx is number, cy is number, length is number, dia is number)
{
    var r = dia / 2.0;
    var half = length / 2.0 - r;
    var ax = cx - half;
    var bx = cx + half;
    skArc(sketch, prefix ~ ".capL", { "start" : vector(ax, cy - r), "mid" : vector(ax - r, cy), "end" : vector(ax, cy + r) });
    skLineSegment(sketch, prefix ~ ".top", { "start" : vector(ax, cy + r), "end" : vector(bx, cy + r) });
    skArc(sketch, prefix ~ ".capR", { "start" : vector(bx, cy + r), "mid" : vector(bx + r, cy), "end" : vector(bx, cy - r) });
    skLineSegment(sketch, prefix ~ ".bottom", { "start" : vector(bx, cy - r), "end" : vector(ax, cy - r) });
}

// Bolt-circle pattern of clearance holes
export function frcBoltCircle(sketch is Sketch, prefix is string, center is Vector, boltCircleDia is number, count is number, holeDia is number, phaseDeg is number)
{
    var step = 360.0 / count;
    for (var i = 0; i < count; i += 1)
    {
        var p = frcPolar(center, boltCircleDia / 2.0, phaseDeg + i * step);
        skCircle(sketch, prefix ~ "." ~ i, { "center" : p, "radius" : holeDia / 2.0 });
    }
}

// Grid of lightening holes inside [x0,x1]x[y0,y1], inset by one radius+edge margin
export function frcLightenGrid(sketch is Sketch, prefix is string, x0 is number, y0 is number, x1 is number, y1 is number, pitch is number, dia is number)
{
    var r = dia / 2.0;
    var margin = r + 0.25 * 0.0254; // 10mm-ish edge distance
    var nx = floor((x1 - x0 - 2.0 * margin) / pitch) + 1;
    var ny = floor((y1 - y0 - 2.0 * margin) / pitch) + 1;
    if (nx < 1 || ny < 1)
    {
        return;
    }
    var spanX = (nx - 1) * pitch;
    var spanY = (ny - 1) * pitch;
    var startX = (x0 + x1) / 2.0 - spanX / 2.0;
    var startY = (y0 + y1) / 2.0 - spanY / 2.0;
    for (var ix = 0; ix < nx; ix += 1)
    {
        for (var iy = 0; iy < ny; iy += 1)
        {
            skCircle(sketch, prefix ~ "." ~ ix ~ "_" ~ iy, { "center" : vector(startX + ix * pitch, startY + iy * pitch), "radius" : r });
        }
    }
}

// Regeneration-time assertion with a user-facing message
export function frcRequire(cond is boolean, message is string)
{
    if (!cond)
    {
        throw regenError(message);
    }
}

// Blind extrude of all sketch regions along a direction
export function frcExtrude(context is Context, id is Id, sketchId is Id, depth is ValueWithUnits, direction is Vector)
{
    opExtrude(context, id, {
        "entities" : qSketchRegion(sketchId),
        "direction" : direction,
        "endBound" : BoundingType.BLIND,
        "depth" : depth
    });
}

// Symmetric extrude about the sketch plane (for through-hole tool cylinders)
export function frcExtrudeThrough(context is Context, id is Id, sketchId is Id, totalDepth is ValueWithUnits, direction is Vector)
{
    opExtrude(context, id, {
        "entities" : qSketchRegion(sketchId),
        "direction" : direction,
        "endBound" : BoundingType.SYMMETRIC,
        "depth" : totalDepth
    });
}

// Translate bodies created by a query
export function frcMove(context is Context, id is Id, bodies is Query, dx is number, dy is number, dz is number)
{
    if (abs(dx) < 1e-9 && abs(dy) < 1e-9 && abs(dz) < 1e-9)
    {
        return;
    }
    opTransform(context, id, {
        "entities" : bodies,
        "transform" : translation(vector(dx, dy, dz))
    });
}

// Union tools into targets
export function frcUnion(context is Context, id is Id, targets is Query, tools is Query)
{
    opBoolean(context, id, {
        "targets" : targets,
        "tools" : tools,
        "booleanType" : BooleanOperationType.UNION
    });
}

// Subtract tools from targets
export function frcSubtract(context is Context, id is Id, targets is Query, tools is Query)
{
    opBoolean(context, id, {
        "targets" : targets,
        "tools" : tools,
        "booleanType" : BooleanOperationType.SUBTRACT
    });
}

// Name the body created by feature id
export function frcName(context is Context, creatorId is Id, name is string)
{
    setProperty(context, {
        "entities" : qCreatedBy(creatorId, EntityType.BODY),
        "propertyType" : PropertyType.PART_NAME,
        "value" : name
    });
}
