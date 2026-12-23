using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

namespace HerFootsteps
{
    [RequireComponent(typeof(Text))]
    public sealed class EvidenceCounter : MonoBehaviour
    {
        readonly HashSet<string> required = new();
        readonly HashSet<string> found = new();
        ClueDiscovery[] clues;
        public int Total => required.Count;
        public int Found => found.Count;

        void OnEnable()
        {
            required.Clear();
            found.Clear();
            clues = FindObjectsByType<ClueDiscovery>();
            foreach (var clue in clues)
            {
                if (!clue.Required || clue.gameObject.scene != gameObject.scene || string.IsNullOrWhiteSpace(clue.ClueId)) continue;
                required.Add(clue.ClueId);
                if (clue.IsDiscovered) found.Add(clue.ClueId);
                clue.Discovered += Discovered;
            }
            Refresh();
        }

        void OnDisable()
        {
            foreach (var clue in clues)
                if (clue) clue.Discovered -= Discovered;
        }

        void Discovered(ClueDiscovery clue, PlayerComposure player)
        {
            if (found.Add(clue.ClueId)) Refresh();
        }

        void Refresh() => GetComponent<Text>().text = $"Evidence Found   {Found}/{Total}";
    }
}
