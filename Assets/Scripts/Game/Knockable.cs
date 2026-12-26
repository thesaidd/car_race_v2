using GeceHatti.Core;
using UnityEngine;

namespace GeceHatti
{
    /// <summary>Street furniture that a car can run over: a trigger until it is hit, then a loose rigidbody, and back in place once nobody is near.</summary>
    [RequireComponent(typeof(Rigidbody), typeof(Collider))]
    public sealed class Knockable : MonoBehaviour
    {
        private Rigidbody _body; private Collider _collider, _hit; private Vector3 _pos; private Quaternion _rot; private float _down;

        private void Awake() { _body = GetComponent<Rigidbody>(); _collider = GetComponent<Collider>(); _pos = transform.position; _rot = transform.rotation; Stand(); enabled = false; }
        private void Stand()
        {
            // Without this the same car would pass through the prop from now on. A disabled collider has already lost the exception.
            if (_hit != null && _hit.enabled && _hit.gameObject.activeInHierarchy) Physics.IgnoreCollision(_collider, _hit, false); _hit = null;
            _body.isKinematic = true; _collider.isTrigger = true; transform.SetPositionAndRotation(_pos, _rot);
        }

        private void OnTriggerEnter(Collider other)
        {
            var car = other.attachedRigidbody; if (enabled || car == null || car.linearVelocity.sqrMagnitude < 4f) return; enabled = true; _down = 0f; Vector3 v = car.linearVelocity;
            _body.isKinematic = false; _collider.isTrigger = false; _hit = other; Physics.IgnoreCollision(_collider, _hit); _body.linearVelocity = v * 0.9f + Vector3.up * Mathf.Min(4f, v.magnitude * 0.18f); _body.angularVelocity = Vector3.Cross(Vector3.up, v) * 0.3f;
            car.AddForce(-v.normalized * Mathf.Min(_body.mass * v.magnitude, car.mass * 0.6f), ForceMode.Impulse); AudioHub.At("impact_light", transform.position, Mathf.Clamp01(v.magnitude / 25f)); EffectsHub.Sparks(transform.position + Vector3.up * 0.4f, Vector3.up, v * 0.3f, 4);
        }

        private void Update()
        {
            _down += Time.deltaTime; if (_down < 15f) return; _down = 13f; var cam = Camera.main; if (cam != null && (cam.transform.position - _pos).sqrMagnitude < 120f * 120f) return; Stand(); enabled = false;
        }
    }
}
