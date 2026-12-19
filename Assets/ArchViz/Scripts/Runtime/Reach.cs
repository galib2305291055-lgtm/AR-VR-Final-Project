using UnityEngine;

namespace ArchViz
{
    /// <summary>Distance check used so things only work when the player is close enough to touch them.</summary>
    public static class Reach
    {
        public static bool Near(Vector3 userPosition, Component target, float maxDistance)
        {
            if (target == null) return false;
            var col = target.GetComponentInChildren<Collider>();
            Vector3 p = col != null ? col.ClosestPoint(userPosition) : target.transform.position;
            return Vector3.Distance(userPosition, p) <= maxDistance;
        }
    }

    /// <summary>Anything the player can press / use (switch, door, lock, lamp).</summary>
    public interface IUsable
    {
        /// <summary>Try to use it from this position. Returns a short message for the player.</summary>
        string TryUse(Vector3 userPosition);
        string Prompt { get; }
    }
}
