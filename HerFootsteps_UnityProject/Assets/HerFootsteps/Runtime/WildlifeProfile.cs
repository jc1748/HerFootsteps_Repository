using System;
using UnityEngine;

namespace HerFootsteps
{
    [CreateAssetMenu(menuName = "Her Footsteps/Wildlife perception")]
    public sealed class WildlifeProfile : ScriptableObject
    {
        [Serializable]
        public class Band
        {
            [Range(0,100)] public float minimum;
            public float[] weights;
            public Band(float floor, params float[] values) { minimum = floor; weights = values; }
        }

        public Band[] bands = {
            new(80,67,33,0,0,0), new(60,45,35,20,0,0), new(40,25,30,30,15,0),
            new(20,10,15,30,30,15), new(0,3,7,15,35,40)
        };

        static float Valid(float weight) => float.IsFinite(weight) && weight > 0 ? weight : 0;

        void OnValidate()
        {
            foreach (var band in bands)
            {
                band.minimum = Mathf.Min(100, Valid(band.minimum));
                for (int i = 0; i < band.weights.Length; i++) band.weights[i] = Valid(band.weights[i]);
            }
        }

        // Highest matching floor wins. Normalize over only the available visual slots.
        public int Select(float percent, float sample, int count)
        {
            Band selected = null;
            foreach (var band in bands)
                if (band.minimum <= percent && (selected == null || band.minimum > selected.minimum)) selected = band;
            if (selected?.weights == null) return 0;
            var weights = selected.weights;
            int length = Mathf.Min(count, weights.Length);
            double sum = 0;
            for (int i = 0; i < length; i++) sum += Valid(weights[i]);
            double roll = Mathf.Clamp(sample, 0, .99999994f) * sum;
            for (int i = 0; i < length; i++)
            {
                roll -= Valid(weights[i]);
                if (roll < 0) return i;
            }
            return 0;
        }
    }
}
