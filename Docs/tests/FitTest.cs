using System;
using System.Reflection;
using UnityEngine;
using ChronoLoop;

public static class FitTest
{
    static int fails;
    static void Check(bool ok, string w) { Console.WriteLine((ok ? "PASS " : "FAIL ") + w); if (!ok) fails++; }
    static bool Near(float a, float b, float e = 0.01f) => Math.Abs(a - b) <= e;

    static GameObject Model(Vector3 min, Vector3 max) { var g = new GameObject("m"); var r = g.AddComponent<Renderer>(); r.boxMin = min; r.boxMax = max; return g; }
    static void Reset() => typeof(ModelFit).GetMethod("ResetStatics", BindingFlags.Static | BindingFlags.NonPublic).Invoke(null, null);

    // Applies the same transform the game would: rotation correction on a child placed at a cell.
    static Bounds Placed(GameObject model, float cellSize)
    {
        var inst = new GameObject("i"); var r = inst.AddComponent<Renderer>();
        var src = model.GetComponent<Renderer>(); r.boxMin = src.boxMin; r.boxMax = src.boxMax;
        ModelFit.Apply(inst.transform, cellSize);
        // scale is applied by Unity through the hierarchy; emulate it on the box
        float sc = inst.transform.localScale.x;
        r.boxMin = new Vector3(r.boxMin.x * sc, r.boxMin.y * sc, r.boxMin.z * sc);
        r.boxMax = new Vector3(r.boxMax.x * sc, r.boxMax.y * sc, r.boxMax.z * sc);
        inst.transform.rotation = inst.transform.localRotation;
        return r.bounds;
    }

    public static int Main()
    {
        // (name, tile box, tower box) for three possible importer axis conventions
        var cases = new[]
        {
            new { name = "glTFast Z-flip (thin axis -Z)", tile = new[] { -1f,-1f,-0.175f, 1f,1f,0f },  tower = new[] { -0.91f,-0.91f,-4.54f, 0.91f,0.91f,0f } },
            new { name = "raw Z-up (thin axis +Z)",       tile = new[] { -1f,-1f,0f, 1f,1f,0.175f },   tower = new[] { -0.91f,-0.91f,0f, 0.91f,0.91f,4.54f } },
            new { name = "already Y-up",                  tile = new[] { -1f,0f,-1f, 1f,0.175f,1f },   tower = new[] { -0.91f,0f,-0.91f, 0.91f,4.54f,0.91f } },
        };
        foreach (var c in cases)
        {
            Reset();
            var tile = Model(new Vector3(c.tile[0], c.tile[1], c.tile[2]), new Vector3(c.tile[3], c.tile[4], c.tile[5]));
            var tower = Model(new Vector3(c.tower[0], c.tower[1], c.tower[2]), new Vector3(c.tower[3], c.tower[4], c.tower[5]));
            ModelFit.Calibrate(tile);
            Check(ModelFit.IsCalibrated, c.name + ": calibrated");
            var tb = Placed(tile, 1f);
            Check(Near(tb.size.x, 1f) && Near(tb.size.z, 1f) && Near(tb.size.y, 0.0875f) && Near(tb.min.y, 0f),
                c.name + ": tile lies flat, 1x1 cell, bottom at 0 (size " + tb.size.x + "," + tb.size.y + "," + tb.size.z + " minY " + tb.min.y + ")");
            var wb = Placed(tower, 1f);
            Check(Near(wb.min.y, 0f) && Near(wb.size.y, 2.27f, 0.02f) && Near(wb.size.x, 0.91f, 0.02f),
                c.name + ": tower stands upright, 2.27 tall (min " + wb.min.y + ", h " + wb.size.y + ")");
        }
        Check(Near(ModelFit.SurfaceHeight(1f), 0.0875f), "surface height at cellSize 1");
        Check(Near(ModelFit.SurfaceHeight(2f), 0.175f), "surface height at cellSize 2");
        Console.WriteLine(fails == 0 ? "ALL PASSED" : fails + " FAILED");
        return fails;
    }
}
