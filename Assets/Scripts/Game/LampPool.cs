using UnityEngine;

namespace GeceHatti
{
    /// <summary>
    /// The city has hundreds of street lamps. Only the ones nearest to the camera get a real light; the closest of those cast shadows.
    /// Lights move between lamps, so nothing is allocated while driving.
    /// </summary>
    public sealed class LampPool : MonoBehaviour
    {
        [System.Serializable] public struct Lamp { public Vector3 pos; public Vector3 dir; public Color color; public float candela, angle, range; }

        public Lamp[] lamps = System.Array.Empty<Lamp>();
        private Light[] _lights = System.Array.Empty<Light>(); private int[] _owner = System.Array.Empty<int>(); private int[] _pick; private float[] _score; private bool[] _keep; private int _shadowed; private float _timer; private Transform _view;

        public void Configure(int count, int shadowed)
        {
            foreach (var l in _lights) if (l != null) Destroy(l.gameObject);
            count = Mathf.Min(count, lamps.Length); _lights = new Light[count]; _owner = new int[count]; _pick = new int[count]; _score = new float[count]; _keep = new bool[count]; _shadowed = shadowed; _timer = 0f;
            for (int i = 0; i < count; i++) { _lights[i] = LightKit.Spot(transform, "Lamp " + i, Vector3.zero, Quaternion.identity, 120f, 0.5f, 26f, 0f, Color.white, i < shadowed); _lights[i].enabled = false; _owner[i] = -1; }
        }

        private void LateUpdate()
        {
            if (_view == null) { var c = Camera.main; if (c == null) return; _view = c.transform; }
            for (int i = 0; i < _lights.Length; i++) if (_owner[i] >= 0) { float want = lamps[_owner[i]].candela; _lights[i].intensity = Mathf.MoveTowards(_lights[i].intensity, want, want * Time.deltaTime * 3f); }
            _timer -= Time.deltaTime; if (_timer > 0f || _lights.Length == 0) return; _timer = 0.2f; Pick();
        }

        private void Pick()
        {
            Vector3 eye = _view.position + _view.forward * 22f; int n = 0;
            for (int i = 0; i < lamps.Length; i++)
            {
                float d = (lamps[i].pos - eye).sqrMagnitude; if (d > 160f * 160f) continue; if (lamps[i].candela < 700f) d *= 2.5f; // sign glow yields to street lamps
                if (n == _pick.Length && d >= _score[n - 1]) continue;
                int k = n < _pick.Length ? n++ : n - 1; while (k > 0 && _score[k - 1] > d) { _score[k] = _score[k - 1]; _pick[k] = _pick[k - 1]; k--; } _score[k] = d; _pick[k] = i;
            }
            // Keep lights that already sit on a chosen lamp; hand the rest to new lamps.
            for (int i = 0; i < _lights.Length; i++) { _keep[i] = false; for (int k = 0; k < n; k++) if (_pick[k] == _owner[i] && _owner[i] >= 0) { _keep[i] = true; _pick[k] = -1; break; } }
            int free = 0;
            for (int k = 0; k < n; k++)
            {
                if (_pick[k] < 0) continue; while (free < _lights.Length && _keep[free]) free++; if (free == _lights.Length) break;
                var lamp = lamps[_pick[k]]; var l = _lights[free]; _keep[free] = true; _owner[free] = _pick[k]; l.transform.SetPositionAndRotation(lamp.pos, Quaternion.LookRotation(lamp.dir, Mathf.Abs(lamp.dir.y) > 0.9f ? Vector3.forward : Vector3.up)); l.color = lamp.color; l.spotAngle = lamp.angle; l.innerSpotAngle = lamp.angle * 0.45f; l.range = lamp.range; l.intensity = 0f; l.enabled = true;
            }
            for (int i = 0; i < _lights.Length; i++) if (!_keep[i]) { _lights[i].enabled = false; _owner[i] = -1; }
        }
    }
}
