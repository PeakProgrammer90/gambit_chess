using UnityEngine;

namespace GambitDefense.Hub
{
    /// <summary>Something in a room the player can walk up to and use.</summary>
    public abstract class HubPlace : MonoBehaviour
    {
        /// <summary>Where the player has to stand, more or less.</summary>
        public abstract Vector3 Position { get; }

        /// <summary>The player has just come near.</summary>
        public virtual void Approach()
        {
        }

        /// <summary>Who is talking, or empty when nobody is.</summary>
        public abstract string Speaker { get; }

        public abstract string Line { get; }

        /// <summary>What the key does here, or empty when it does nothing.</summary>
        public abstract string Action { get; }
    }
}
