using UnityEngine;

namespace Maeda
{
    /// <summary>A small shake (that did nothing) or a bump (something landed).</summary>
    public sealed class Wobble : MonoBehaviour
    {
        Vector3 _base;
        float _t = -1f, _pop = -1f;
        Vector3 _scale;
        public void Kick() { if (_t < 0f) _base = transform.localPosition; _t = 0.28f; }
        public void Pop() { if (_pop < 0f) _scale = transform.localScale; _pop = 0.18f; }
        void Update()
        {
            if (_t >= 0f)
            {
                _t -= Time.unscaledDeltaTime;
                transform.localPosition = _t > 0f ? _base + new Vector3(Mathf.Sin(_t * 70f) * 0.035f * (_t / 0.28f), 0f, 0f) : _base;
                if (_t <= 0f) _t = -1f;
            }
            if (_pop >= 0f)
            {
                _pop -= Time.unscaledDeltaTime;
                float k = _pop > 0f ? 1f + 0.08f * Mathf.Sin((1f - _pop / 0.18f) * Mathf.PI) : 1f;
                transform.localScale = _scale * k;
                if (_pop <= 0f) _pop = -1f;
            }
        }
    }
}
