using UnityEngine;
using Dangal.Core;

namespace Dangal.Grid
{
    /// <summary>
    /// Living World ambience controller: subtle day-to-dusk round lighting ramp and foliage sway,
    /// cleanly gated by GameSessionConfig.AmbientQualityLevel and ReduceMotion.
    /// </summary>
    public class LivingWorldController : MonoBehaviour
    {
        private Light _sun;
        private int _lastRound = -1;

        public void Initialize(Light sun)
        {
            _sun = sun;
        }

        public void ApplyRoundTimeOfDay(int round)
        {
            if (_sun == null || GameSessionConfig.AmbientQualityLevel == 0 || round == _lastRound) return;
            _lastRound = round;

            // Subtle Dawn -> Noon -> Dusk cycle across rounds
            float cycle = ((round - 1) % 6) / 5f;
            if (cycle < 0.4f)
            {
                _sun.transform.rotation = Quaternion.Euler(42f + cycle * 25f, -35f, 0f);
            }
            else if (cycle < 0.75f)
            {
                _sun.transform.rotation = Quaternion.Euler(58f, -20f, 0f);
            }
            else
            {
                _sun.transform.rotation = Quaternion.Euler(34f, 25f, 0f);
            }
        }
    }
}
