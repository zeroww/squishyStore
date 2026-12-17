using UnityEngine;

namespace SqueezeDemo
{
    /// <summary>
    /// 直接捏压用的原型软体：以鼠标射线命中点为中心的局部凹陷 + 轻微整体压缩 + 松手回弹。
    /// 先让玩家能明确地"捏到"物体，后续再替换为 PBD / 弹簧晶格软体。
    /// </summary>
    public class SqueezeBody : MonoBehaviour
    {
        private MeshFilter _meshFilter;
        private Mesh _mesh;
        private Vector3[] _baseVertices;
        private Vector3[] _baseNormals;
        private Vector3[] _workVertices;
        private Vector3 _baseScale;

        private float _pressureTarget;
        private float _pressure;
        private float _indentTarget;
        private float _indent;
        private float _lastIndent = -1f;
        private float _wobble;
        private float _wobbleVelocity;

        private Vector3 _indentCenter = new Vector3(0f, 0.5f, 0f);
        private Vector3 _lastContact;

        public void Initialize()
        {
            _meshFilter = GetComponent<MeshFilter>();
            if (_meshFilter == null)
            {
                Debug.LogError("SqueezeBody 需要 MeshFilter。");
                return;
            }

            _mesh = _meshFilter.mesh;
            _baseVertices = _mesh.vertices;
            _baseNormals = _mesh.normals;
            _workVertices = new Vector3[_baseVertices.Length];
            _baseScale = transform.localScale;
            _lastContact = _indentCenter;
        }

        public void SetPressure(float pressure01)
        {
            _pressureTarget = Mathf.Clamp01(pressure01);
        }

        public void SetContactLocal(Vector3 localContact)
        {
            _indentCenter = localContact;
        }

        public void TriggerWobble(float strength)
        {
            _wobbleVelocity += strength;
        }

        public void ResetVisual()
        {
            _pressureTarget = 0f;
            _pressure = 0f;
            _indentTarget = 0f;
            _indent = 0f;
            _wobble = 0f;
            _wobbleVelocity = 0f;
            _indentCenter = new Vector3(0f, 0.5f, 0f);
            transform.localScale = _baseScale;
            _lastIndent = -1f;
            _lastContact = _indentCenter;
            ApplyMesh();
        }

        private void Update()
        {
            var dt = Time.deltaTime;
            _pressure = Mathf.MoveTowards(_pressure, _pressureTarget, dt * 6f);
            _indentTarget = _pressure * 0.55f;
            _indent = Mathf.MoveTowards(_indent, _indentTarget, dt * 9f);

            _wobbleVelocity += (-_wobble * 140f - _wobbleVelocity * 9f) * dt;
            _wobble += _wobbleVelocity * dt;

            // 不再依赖整体缩放制造"捏"的错觉，只保留少量体积压缩
            var squashY = 1f - 0.14f * _pressure;
            var bulge = 1f + 0.08f * _pressure;
            transform.localScale = Vector3.Scale(
                _baseScale,
                new Vector3(bulge + _wobble * 0.18f, squashY + _wobble, bulge + _wobble * 0.18f));

            var contactChanged = (_indentCenter - _lastContact).sqrMagnitude > 0.0000005f;
            if (contactChanged || Mathf.Abs(_indent - _lastIndent) > 0.0005f)
            {
                ApplyMesh();
                _lastIndent = _indent;
                _lastContact = _indentCenter;
            }
        }

        private void ApplyMesh()
        {
            if (_baseVertices == null || _baseVertices.Length == 0) return;

            var amount = _indent * 0.36f;
            const float radius = 0.42f;
            var radiusSquared = radius * radius;

            for (var i = 0; i < _baseVertices.Length; i++)
            {
                var baseVertex = _baseVertices[i];
                var normal = _baseNormals[i];
                var delta = baseVertex - _indentCenter;
                var falloff = Mathf.Exp(-delta.sqrMagnitude / radiusSquared);
                _workVertices[i] = baseVertex - normal * (amount * falloff);
            }

            _mesh.vertices = _workVertices;
            _mesh.RecalculateNormals();
        }
    }
}
