using System.Collections.Generic;
using UnityEngine;

namespace MeldingPot
{
    /// <summary>Picks the random shapes for a round. Plain C#.</summary>
    public static class ShapePicker
    {
        public static List<MeldingPotSettings> Pick(IEnumerable<MeldingPotSettings> patterns, int minShapes, int maxShapes)
        {
            // Like drawing cards: take a random one out each time, so none comes up twice.
            var deck = new List<MeldingPotSettings>(patterns);
            deck.RemoveAll(pattern => pattern == null); // ignore empty slots in the Inspector

            var picked = new List<MeldingPotSettings>();
            int count = Mathf.Min(Random.Range(minShapes, maxShapes + 1), deck.Count);

            while (picked.Count < count)
            {
                int index = Random.Range(0, deck.Count);
                picked.Add(deck[index]);
                deck.RemoveAt(index);
            }

            return picked;
        }
    }
}
