using UnityEngine;

namespace ArchViz
{
    /// <summary>Finds a free standing spot on a floor (no furniture or walls in the way).</summary>
    public static class SpawnUtil
    {
        public static bool IsFree(Vector3 feet, float radius = 0.32f)
        {
            if (!Physics.Raycast(feet + Vector3.up * 1.5f, Vector3.down, out var hit, 3f, ~0, QueryTriggerInteraction.Ignore))
                return false;
            if (!hit.collider.name.EndsWith("_Floor") && !hit.collider.name.StartsWith("Rug")) return false;
            var f = new Vector3(feet.x, hit.point.y, feet.z);
            return !Physics.CheckCapsule(f + Vector3.up * (radius + 0.08f), f + Vector3.up * 1.7f, radius, ~0, QueryTriggerInteraction.Ignore);
        }

        /// <summary>True when a person could walk 'distance' metres from 'feet' in 'dir' without bumping into anything.</summary>
        public static bool PathClear(Vector3 feet, Vector3 dir, float distance, float radius = 0.3f)
        {
            dir.y = 0f;
            if (dir.sqrMagnitude < 0.0001f) return true;
            dir.Normalize();
            var p1 = feet + Vector3.up * (radius + 0.12f);
            var p2 = feet + Vector3.up * 1.6f;
            return !Physics.CapsuleCast(p1, p2, radius, dir, distance, ~0, QueryTriggerInteraction.Ignore);
        }

        /// <summary>A horizontal direction with a clear walking path, or Vector3.zero.</summary>
        public static Vector3 ClearDirection(Vector3 feet, float distance, Vector3 preferred)
        {
            preferred.y = 0f;
            if (preferred.sqrMagnitude > 0.0001f && PathClear(feet, preferred, distance)) return preferred.normalized;
            for (int i = 0; i < 16; i++)
            {
                float a = i * Mathf.PI * 2f / 16f;
                var d = new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a));
                if (PathClear(feet, d, distance)) return d;
            }
            return Vector3.zero;
        }

        /// <summary>
        /// Nearest free spot to 'near'. When 'clearAhead' is given, the spot must also have
        /// 'aheadDistance' metres of free floor in that direction (so the player can walk forward).
        /// </summary>
        public static Vector3 FindFreeSpot(Vector3 near, float minRadius = 0f, float maxRadius = 3f,
                                           Vector3 clearAhead = default, float aheadDistance = 0f)
        {
            bool Ok(Vector3 p) => IsFree(p) && (aheadDistance <= 0f || PathClear(p, clearAhead, aheadDistance));
            if (minRadius <= 0f && Ok(near)) return near;
            for (float r = Mathf.Max(0.25f, minRadius); r <= maxRadius; r += 0.25f)
                for (int i = 0; i < 24; i++)
                {
                    float a = i * Mathf.PI * 2f / 24f;
                    var p = near + new Vector3(Mathf.Cos(a), 0f, Mathf.Sin(a)) * r;
                    if (Ok(p)) return p;
                }
            return near;
        }
    }
}
