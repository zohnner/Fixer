// ============================================================
// Extensions.cs
// Utilities/Extensions.cs
//
// Extension methods used throughout the codebase.
// Keeps common operations readable and DRY.
// ============================================================

using UnityEngine;

namespace Fixer.Utilities
{
    public static class Extensions
    {
        // ── Transform ─────────────────────────────────────────
        public static void SetX(this Transform t, float x) =>
            t.position = new Vector3(x, t.position.y, t.position.z);

        public static void SetY(this Transform t, float y) =>
            t.position = new Vector3(t.position.x, y, t.position.z);

        public static void SetZ(this Transform t, float z) =>
            t.position = new Vector3(t.position.x, t.position.y, z);

        // ── Float ─────────────────────────────────────────────
        public static bool IsApproximately(this float a, float b, float tolerance = 0.01f) =>
            Mathf.Abs(a - b) < tolerance;

        public static float Remap(this float value, float inMin, float inMax, float outMin, float outMax) =>
            outMin + (value - inMin) / (inMax - inMin) * (outMax - outMin);

        // ── Vector3 ───────────────────────────────────────────
        public static Vector3 WithY(this Vector3 v, float y) =>
            new Vector3(v.x, y, v.z);

        public static float DistanceTo(this Vector3 from, Vector3 to) =>
            Vector3.Distance(from, to);

        // ── String ────────────────────────────────────────────
        public static bool IsNullOrEmpty(this string s) =>
            string.IsNullOrEmpty(s);

        // ── Color ─────────────────────────────────────────────
        public static Color WithAlpha(this Color c, float alpha) =>
            new Color(c.r, c.g, c.b, alpha);

        // ── GameObject ────────────────────────────────────────
        public static T GetOrAddComponent<T>(this GameObject go) where T : Component
        {
            T component = go.GetComponent<T>();
            return component != null ? component : go.AddComponent<T>();
        }
    }
}
