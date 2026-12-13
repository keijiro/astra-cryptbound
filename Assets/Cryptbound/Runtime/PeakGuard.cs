using UnityEngine;
using static System.MathF;

namespace Cryptbound {

// Tame coincident transients, e.g. a returned spell killing a whole group.
// Use a single gain for both channels to keep the apparent direction intact.
[RequireComponent(typeof(AudioListener))]
sealed class PeakGuard : MonoBehaviour
{
    void OnAudioFilterRead(float[] data, int channels)
    {
        const float knee = .7f;
        const float span = .22f;
        for (var i = 0; i < data.Length; i += channels)
        {
            var peak = 0f;
            for (var j = 0; j < channels; j++)
                peak = Max(peak, Abs(data[i+j]));
            if (peak <= knee) continue;
            var x = (peak - knee) / span;
            var gain = (knee + span * x / Sqrt(1 + x*x)) / peak;
            for (var j = 0; j < channels; j++)
                data[i+j] *= gain;
        }
    }
}

} // namespace Cryptbound
