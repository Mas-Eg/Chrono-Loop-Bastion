using System;
using System.Collections.Generic;
using System.Reflection;

namespace UnityEngine
{
    public enum RuntimeInitializeLoadType { SubsystemRegistration }
    public enum PrimitiveType { Sphere, Cube, Cylinder }
    [AttributeUsage(AttributeTargets.Method)] public sealed class RuntimeInitializeOnLoadMethodAttribute : Attribute { public RuntimeInitializeOnLoadMethodAttribute(RuntimeInitializeLoadType t) { } }
    public sealed class SerializeFieldAttribute : Attribute { }
    [AttributeUsage(AttributeTargets.Class)] public sealed class DefaultExecutionOrderAttribute : Attribute { public DefaultExecutionOrderAttribute(int o) { } }
    public sealed class TextAreaAttribute : Attribute { public TextAreaAttribute() { } public TextAreaAttribute(int a, int b) { } }
    public sealed class HeaderAttribute : Attribute { public HeaderAttribute(string s) { } }
    public sealed class TooltipAttribute : Attribute { public TooltipAttribute(string s) { } }
    public sealed class MinAttribute : Attribute { public MinAttribute(float f) { } }
    public sealed class RangeAttribute : Attribute { public RangeAttribute(float a, float b) { } }
    public sealed class CreateAssetMenuAttribute : Attribute { public string menuName, fileName; }

    public struct Color
    {
        public float r, g, b, a;
        public Color(float r, float g, float b, float a = 1f) { this.r = r; this.g = g; this.b = b; this.a = a; }
        public static Color clear => new Color(0, 0, 0, 0);
        public static Color white => new Color(1, 1, 1, 1);
        public static Color Lerp(Color a, Color b, float t) { t = t < 0 ? 0 : (t > 1 ? 1 : t); return new Color(a.r + (b.r - a.r) * t, a.g + (b.g - a.g) * t, a.b + (b.b - a.b) * t, a.a + (b.a - a.a) * t); }
        public static Color operator *(Color c, float f) => new Color(c.r * f, c.g * f, c.b * f, c.a);
    }

    public static class Mathf
    {
        public static float Max(float a, float b) => a > b ? a : b;
        public static float Min(float a, float b) => a < b ? a : b;
        public static int Max(int a, int b) => a > b ? a : b;
        public static int Min(int a, int b) => a < b ? a : b;
        public static int Clamp(int v, int lo, int hi) => v < lo ? lo : (v > hi ? hi : v);
        public static float Clamp(float v, float lo, float hi) => v < lo ? lo : (v > hi ? hi : v);
        public static float Clamp01(float v) => Clamp(v, 0f, 1f);
        public static int FloorToInt(float f) => (int)Math.Floor(f);
        public static int RoundToInt(float f) => (int)Math.Round(f, MidpointRounding.ToEven);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Clamp01(t);
        public static int Abs(int v) => v < 0 ? -v : v;
        public static int Clamp2(int v) => v;
        public static float Abs(float v) => v < 0 ? -v : v;
        public static int CeilToInt(float f) => (int)Math.Ceiling(f);
        public static float Sin(float f) => (float)Math.Sin(f);
        public static float Cos(float f) => (float)Math.Cos(f);
        public const float PI = (float)Math.PI;
    }

    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3 zero => new Vector3(0, 0, 0);
        public static Vector3 one => new Vector3(1, 1, 1);
        public static Vector3 up => new Vector3(0, 1, 0);
        public static Vector3 operator +(Vector3 a, float f) => a;
        public float magnitude => (float)Math.Sqrt(x * x + y * y + z * z);
        public Vector3 normalized { get { float m = magnitude; return m > 1e-5f ? this * (1f / m) : zero; } }
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator *(Vector3 a, float f) => new Vector3(a.x * f, a.y * f, a.z * f);
        public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
        public static Vector3 MoveTowards(Vector3 c, Vector3 t, float d)
        { Vector3 diff = t - c; float m = diff.magnitude; return (m <= d || m == 0f) ? t : c + diff * (d / m); }
    }

    public struct Vector2Int : IEquatable<Vector2Int>
    {
        public int x, y;
        public Vector2Int(int x, int y) { this.x = x; this.y = y; }
        public static bool operator ==(Vector2Int a, Vector2Int b) => a.x == b.x && a.y == b.y;
        public static bool operator !=(Vector2Int a, Vector2Int b) => !(a == b);
        public bool Equals(Vector2Int o) => this == o;
        public override bool Equals(object o) => o is Vector2Int v && this == v;
        public override int GetHashCode() => x * 73856093 ^ y * 19349663;
        public static Vector2Int zero => new Vector2Int(0, 0);
        public static Vector2Int up => new Vector2Int(0, 1);
        public static Vector2Int down => new Vector2Int(0, -1);
        public static Vector2Int left => new Vector2Int(-1, 0);
        public static Vector2Int right => new Vector2Int(1, 0);
        public static Vector2Int operator +(Vector2Int a, Vector2Int b) => new Vector2Int(a.x + b.x, a.y + b.y);
    }
    public struct Vector2 { public float x, y; public Vector2(float x, float y) { this.x = x; this.y = y; } }

    public struct Bounds
    {
        public Vector3 min, max;
        public Vector3 size => new Vector3(max.x - min.x, max.y - min.y, max.z - min.z);
        public void Encapsulate(Bounds b)
        {
            min = new Vector3(Math.Min(min.x, b.min.x), Math.Min(min.y, b.min.y), Math.Min(min.z, b.min.z));
            max = new Vector3(Math.Max(max.x, b.max.x), Math.Max(max.y, b.max.y), Math.Max(max.z, b.max.z));
        }
    }

    public struct Quaternion
    {
        public float[] m; // 3x3 row-major; null = identity
        public static Quaternion identity => new Quaternion { m = new float[] { 1,0,0, 0,1,0, 0,0,1 } };
        public static Quaternion Euler(float x, float y, float z)
        {
            float rx = x * (float)Math.PI / 180f, ry = y * (float)Math.PI / 180f, rz = z * (float)Math.PI / 180f;
            float[] X = { 1,0,0, 0,(float)Math.Cos(rx),-(float)Math.Sin(rx), 0,(float)Math.Sin(rx),(float)Math.Cos(rx) };
            float[] Y = { (float)Math.Cos(ry),0,(float)Math.Sin(ry), 0,1,0, -(float)Math.Sin(ry),0,(float)Math.Cos(ry) };
            float[] Z = { (float)Math.Cos(rz),-(float)Math.Sin(rz),0, (float)Math.Sin(rz),(float)Math.Cos(rz),0, 0,0,1 };
            return new Quaternion { m = Mul(Y, Mul(X, Z)) };
        }
        static float[] Mul(float[] a, float[] b) { var r = new float[9]; for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) for (int k = 0; k < 3; k++) r[i*3+j] += a[i*3+k]*b[k*3+j]; return r; }
        public Vector3 Rotate(Vector3 v) { var q = m ?? identity.m; return new Vector3(q[0]*v.x+q[1]*v.y+q[2]*v.z, q[3]*v.x+q[4]*v.y+q[5]*v.z, q[6]*v.x+q[7]*v.y+q[8]*v.z); }
        public Vector3 eulerAngles => new Vector3(0,0,0);
        public static Quaternion operator *(Quaternion a, Quaternion b)
        {
            var A = a.m ?? identity.m; var B = b.m ?? identity.m; var r = new float[9];
            for (int i = 0; i < 3; i++) for (int j = 0; j < 3; j++) for (int k = 0; k < 3; k++) r[i*3+j] += A[i*3+k]*B[k*3+j];
            return new Quaternion { m = r };
        }
    }

    public class Object
    {
        private static int nextId = 1;
        private readonly int id = nextId++;
        internal bool destroyed;
        public string name = "";
        public int GetInstanceID() => id;
        public static bool operator ==(Object a, Object b)
        {
            bool an = ReferenceEquals(a, null) || a.destroyed, bn = ReferenceEquals(b, null) || b.destroyed;
            if (an || bn) return an && bn;
            return ReferenceEquals(a, b);
        }
        public static bool operator !=(Object a, Object b) => !(a == b);
        public override bool Equals(object o) => ReferenceEquals(this, o);
        public override int GetHashCode() => id;
        public static void Destroy(Object o)
        {
            if (o == null) return;
            o.destroyed = true;
            if (o is GameObject g && g.transform.parent != null) g.transform.SetParent(null, false);
        }
        public static GameObject Instantiate(GameObject prefab) { var g = new GameObject(prefab.name); return g; }
        public static GameObject Instantiate(GameObject prefab, Vector3 pos, Quaternion rot)
        {
            var g = new GameObject(prefab.name);
            foreach (var r in prefab.GetComponentsInChildren<Renderer>(true)) { var nr = g.AddComponent<Renderer>(); nr.boxMin = r.boxMin; nr.boxMax = r.boxMax; }
            foreach (var t in prefab.cloneTypes) typeof(GameObject).GetMethod("AddComponent").MakeGenericMethod(t).Invoke(g, null);
            g.transform.position = pos; g.transform.rotation = rot; return g;
        }
        public static void DestroyImmediate(Object o) { Destroy(o); }
        public static GameObject Instantiate(GameObject prefab, Transform parent)
        {
            var g = new GameObject(prefab.name);
            foreach (var r in prefab.GetComponentsInChildren<Renderer>(true)) { var nr = g.AddComponent<Renderer>(); nr.boxMin = r.boxMin; nr.boxMax = r.boxMax; }
            g.transform.SetParent(parent, false); return g;
        }
        public static T FindFirstObjectByType<T>() where T : class
        {
            foreach (var go in GameObject.All.ToArray()) { if (go.destroyed) continue; var c = go.GetComponent<T>(); if (c != null) return c; }
            return null;
        }
    }

    public class ScriptableObject : Object { public static T CreateInstance<T>() where T : ScriptableObject, new() => new T(); }
    public static class ColorUtility { public static string ToHtmlStringRGB(Color c) => ((int)(c.r*255)).ToString("X2") + ((int)(c.g*255)).ToString("X2") + ((int)(c.b*255)).ToString("X2"); }

    public class Transform : Component
    {
        public Vector3 position, localScale = Vector3.one, localPosition; public Quaternion rotation = Quaternion.identity, localRotation = Quaternion.identity;
        public Transform parent; public readonly List<Transform> children = new List<Transform>();
        public int childCount => children.Count;
        public Transform GetChild(int i) => children[i];
        public Transform Find(string n) { foreach (var c in children) if (c.gameObject.name == n && !c.gameObject.destroyed) return c; return null; }
        public void SetParent(Transform p, bool worldPositionStays = true) { if (parent != null) parent.children.Remove(this); parent = p; if (p != null) p.children.Add(this); }
        public Vector3 TransformPoint(Vector3 p) => p + position;
        public Vector3 InverseTransformPoint(Vector3 p) => p - position;
    }
    public class BoxCollider : Collider { public Vector3 size, center; }

    public class Component : Object
    {
        public GameObject gameObject; public Transform transform => gameObject.transform;
        public T GetComponent<T>() where T : class => gameObject.GetComponent<T>();
        public T[] GetComponentsInChildren<T>(bool inc) where T : class => gameObject.GetComponentsInChildren<T>(inc);
    }
    public class Behaviour : Component { public bool enabled = true; }
    public class Coroutine { }
    public class YieldInstruction { }
    public sealed class WaitForSeconds : YieldInstruction { public float seconds; public WaitForSeconds(float s) { seconds = s; } }
    public class MonoBehaviour : Behaviour
    {
        internal readonly List<CoState> routines = new List<CoState>();
        public Coroutine StartCoroutine(System.Collections.IEnumerator e) { var st = new CoState { it = e }; routines.Add(st); Scheduler.All.Add(this); st.Step(0f); return new Coroutine(); }
        public void StopCoroutine(Coroutine c) { }
        public void StopAllCoroutines() { routines.Clear(); }
    }
    internal sealed class CoState
    {
        public System.Collections.IEnumerator it; public float wait; public bool done;
        public void Step(float dt)
        {
            if (done) return;
            if (wait > 0f) { wait -= dt; if (wait > 0f) return; }
            if (!it.MoveNext()) { done = true; return; }
            wait = it.Current is WaitForSeconds w ? w.seconds : 0f;
        }
    }
    /// <summary>Test driver: advances every running coroutine by dt (frame-based, like Unity).</summary>
    public static class Scheduler
    {
        internal static readonly List<MonoBehaviour> All = new List<MonoBehaviour>();
        public static void Pump(float dt)
        {
            Time.deltaTime = dt; Time.time += dt;
            foreach (var m in All.ToArray()) { foreach (var r in m.routines.ToArray()) r.Step(dt); m.routines.RemoveAll(r => r.done); }
        }
        public static void Reset() { foreach (var m in All) m.routines.Clear(); All.Clear(); }
    }
    public class Collider : Component { }
    public class MaterialPropertyBlock { public Dictionary<string, Color> colors = new Dictionary<string, Color>(); public void SetColor(string n, Color c) { colors[n] = c; } }
    public class Renderer : Component
    {
        public Vector3 boxMin, boxMax; // mesh box in the object's local space
        public Bounds bounds
        {
            get
            {
                var t = transform; bool first = true; Bounds b = new Bounds();
                for (int i = 0; i < 8; i++)
                {
                    var c = new Vector3((i & 1) == 0 ? boxMin.x : boxMax.x, (i & 2) == 0 ? boxMin.y : boxMax.y, (i & 4) == 0 ? boxMin.z : boxMax.z);
                    var w = t.rotation.Rotate(c) + t.position;
                    var one = new Bounds { min = w, max = w };
                    if (first) { b = one; first = false; } else b.Encapsulate(one);
                }
                return b;
            }
        }
        public MaterialPropertyBlock block;
        public void GetPropertyBlock(MaterialPropertyBlock b) { }
        public void SetPropertyBlock(MaterialPropertyBlock b) { block = b; }
    }

    public class GameObject : Object
    {
        public Transform transform; public bool activeSelf = true;
        private readonly List<Component> comps = new List<Component>();
        public static readonly List<GameObject> All = new List<GameObject>();
        public readonly List<Type> cloneTypes = new List<Type>();
        public GameObject(string n = "GameObject") { All.Add(this); name = n; transform = new Transform { gameObject = this }; comps.Add(transform); }
        public void SetActive(bool v) { activeSelf = v; }
        public static GameObject CreatePrimitive(PrimitiveType t) { var g = new GameObject("Primitive"); g.AddComponent<Renderer>(); g.AddComponent<Collider>(); return g; }
        public T AddComponent<T>() where T : Component, new()
        {
            var c = new T { gameObject = this }; comps.Add(c);
            foreach (var n in new[] { "Awake", "OnEnable" }) c.GetType().GetMethod(n, BindingFlags.Instance | BindingFlags.NonPublic | BindingFlags.Public)?.Invoke(c, null);
            return c;
        }
        public T GetComponent<T>() where T : class { foreach (var c in comps) if (c is T t && !((Object)(object)c).destroyed) return t; return null; }
        public T[] GetComponentsInChildren<T>(bool inc) where T : class { var l = new List<T>(); foreach (var c in comps) if (c is T t) l.Add(t); return l.ToArray(); }
    }

    public static class Application { public static bool isPlaying = true; }
    public static class Time { public static float deltaTime = 0.02f; public static float timeScale = 1f; public static float time = 0f; public static float unscaledTime = 0f; }
    public static class Debug { public static void LogError(object m, Object c = null) { Console.WriteLine("LogError: " + m); } public static void Log(object m) { Console.WriteLine("Log: " + m); } public static void LogWarning(object m) { Console.WriteLine("Warn: " + m); } }
}
namespace ChronoLoop { public static class ModelMaterialBinder { public static void Apply(UnityEngine.GameObject g, string r) { } public static void ApplyForced(UnityEngine.GameObject g, string r) { } } }


namespace UnityEngine.Serialization { [AttributeUsage(AttributeTargets.Field)] public sealed class FormerlySerializedAsAttribute : Attribute { public FormerlySerializedAsAttribute(string n) { } } }
