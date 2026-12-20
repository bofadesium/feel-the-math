using System.Collections;
using System.Collections.Generic;
using UnityEngine;

namespace SunnyBackyard
{
    /// <summary>
    /// A bin with a generous trigger volume above the opening. Acceptance is custom: the
    /// category must match and the item must be inside the drop volume (or have overlapped it
    /// for at least 0.15 s). No socket auto-accept is used.
    /// </summary>
    public sealed class TrashBin : MonoBehaviour
    {
        public TrashCategory Category { get; set; }
        public string Label { get; set; }
        public Color Color { get; set; }

        public BoxCollider DropVolume { get; private set; }
        public Transform DropTransform { get; private set; }

        private readonly Dictionary<TrashItem, float> _overlapSeconds = new();
        private Renderer[] _renderers;
        private Material[] _materials;
        private Color[] _originalColors;
        private Coroutine _flashRoutine;

        private void Awake()
        {
            _renderers = GetComponentsInChildren<Renderer>(true);
            _materials = new Material[_renderers.Length];
            _originalColors = new Color[_renderers.Length];
            for (var i = 0; i < _renderers.Length; i++)
            {
                _materials[i] = _renderers[i].material;
                _originalColors[i] = _materials[i].HasProperty("_BaseColor")
                    ? _materials[i].GetColor("_BaseColor")
                    : _materials[i].color;
            }

            if (DropVolume == null)
            {
                var go = new GameObject("DropVolume");
                go.transform.SetParent(transform, false);
                go.transform.localPosition = new Vector3(0f, 1.35f, 0f);
                DropVolume = go.AddComponent<BoxCollider>();
                DropVolume.isTrigger = true;
                DropVolume.size = new Vector3(1.6f, 0.7f, 1.6f);
            }
            DropTransform = DropVolume.transform;
        }

        public bool IsInsideDrop(TrashItem item)
        {
            if (item == null || item.Body == null || DropVolume == null) return false;
            var local = DropVolume.transform.InverseTransformPoint(item.Body.position);
            var half = DropVolume.size * 0.5f;
            return Mathf.Abs(local.x) <= half.x &&
                   Mathf.Abs(local.y) <= half.y &&
                   Mathf.Abs(local.z) <= half.z;
        }

        public float OverlapSeconds(TrashItem item)
        {
            return item != null && _overlapSeconds.TryGetValue(item, out var seconds) ? seconds : 0f;
        }

        public bool Accepts(TrashItem item)
        {
            return item != null && item.Definition.Category == Category;
        }

        public void Flash(Color color, float duration)
        {
            if (_flashRoutine != null) StopCoroutine(_flashRoutine);
            _flashRoutine = StartCoroutine(FlashRoutine(color, duration));
        }

        private IEnumerator FlashRoutine(Color color, float duration)
        {
            for (var i = 0; i < _materials.Length; i++)
            {
                if (_materials[i] == null) continue;
                if (_materials[i].HasProperty("_BaseColor")) _materials[i].SetColor("_BaseColor", color);
                _materials[i].color = color;
            }

            yield return new WaitForSeconds(duration);

            for (var i = 0; i < _materials.Length; i++)
            {
                if (_materials[i] == null) continue;
                if (_materials[i].HasProperty("_BaseColor")) _materials[i].SetColor("_BaseColor", _originalColors[i]);
                _materials[i].color = _originalColors[i];
            }
            _flashRoutine = null;
        }

        private void OnTriggerEnter(Collider other)
        {
            if (other.GetComponentInParent<TrashItem>() is TrashItem item)
                _overlapSeconds[item] = 0f;
        }

        private void OnTriggerStay(Collider other)
        {
            if (other.GetComponentInParent<TrashItem>() is TrashItem item)
                _overlapSeconds[item] = OverlapSeconds(item) + Time.fixedDeltaTime;
        }

        private void OnTriggerExit(Collider other)
        {
            if (other.GetComponentInParent<TrashItem>() is TrashItem item)
                _overlapSeconds.Remove(item);
        }

        public void ClearOverlaps()
        {
            _overlapSeconds.Clear();
        }

        public void ResetVisual()
        {
            if (_flashRoutine != null)
            {
                StopCoroutine(_flashRoutine);
                _flashRoutine = null;
            }
            for (var i = 0; i < _materials.Length; i++)
            {
                if (_materials[i] == null) continue;
                if (_materials[i].HasProperty("_BaseColor")) _materials[i].SetColor("_BaseColor", _originalColors[i]);
                _materials[i].color = _originalColors[i];
            }
        }
    }
}