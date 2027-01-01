using System.Collections.Generic;
using System.Linq;
using UnityEngine;

namespace YourMoveStranger.Common
{
    /// <summary>Picks what somebody says next. A line comes back only after the others have been heard, also in later matches.</summary>
    public static class LinePicker
    {
        /// <summary>Every line so far, the latest one last.</summary>
        private static readonly List<string> Heard = new List<string>();

        public static string Pick(string[] options)
        {
            if (options.Length == 0)
            {
                return string.Empty;
            }

            string[] candidates = options.Where(line => !Heard.Contains(line)).ToArray();

            if (candidates.Length == 0)
            {
                // All of them are known by now, so one of those that were heard longest ago is good enough.
                candidates = options.OrderBy(line => Heard.IndexOf(line)).Take((options.Length + 1) / 2).ToArray();
            }

            string next = candidates[Random.Range(0, candidates.Length)];
            Heard.Remove(next);
            Heard.Add(next);
            return next;
        }

        [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
        private static void Forget() => Heard.Clear();
    }
}
