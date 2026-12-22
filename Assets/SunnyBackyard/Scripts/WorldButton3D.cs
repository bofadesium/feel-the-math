using System;
using UnityEngine;
using UnityEngine.Events;
using UnityEngine.UI;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace SunnyBackyard
{
    /// <summary>
    /// A world-space 3D button that can be selected by a direct or ray XR interactor. It uses a
    /// trigger collider and XRSimpleInteractable, so it does not need a screen-space UI module.
    /// </summary>
    public sealed class WorldButton3D : MonoBehaviour
    {
        public string Label = "Button";
        public Color NormalColor = new Color(0.32f, 0.62f, 0.42f);
        public Color HoverColor = new Color(0.45f, 0.78f, 0.52f);
        public UnityAction OnClick;

        private XRSimpleInteractable _interactable;
        private Renderer _renderer;
        private Material _material;
        private Color _baseColor;
        private bool _Hovered;

        private void Awake()
        {
            if (!TryGetComponent<BoxCollider>(out var box))
                box = gameObject.AddComponent<BoxCollider>();
            box.isTrigger = true;

            _interactable = GetComponent<XRSimpleInteractable>();
            if (_interactable == null) _interactable = gameObject.AddComponent<XRSimpleInteractable>();
            _interactable.selectMode = InteractableSelectMode.Single;
            _interactable.selectEntered.AddListener(OnSelectEntered);
            _interactable.selectExited.AddListener(OnSelectExited);

            if (!TryGetComponent<Renderer>(out _renderer))
                _renderer = GetComponentInChildren<Renderer>();
            if (_renderer != null)
            {
                _material = _renderer.material;
                _baseColor = NormalColor;
                ApplyColor(_baseColor);
            }

            BuildLabel();
        }

        private void BuildLabel()
        {
            var canvasGo = new GameObject("LabelCanvas");
            canvasGo.transform.SetParent(transform, false);
            canvasGo.transform.localPosition = new Vector3(0f, 0f, 0.07f);
            canvasGo.transform.localRotation = Quaternion.identity;

            var canvas = canvasGo.AddComponent<Canvas>();
            canvas.renderMode = RenderMode.WorldSpace;
            canvas.scaleFactor = 1f;

            var rect = canvasGo.transform as RectTransform;
            rect.sizeDelta = new Vector2(500f, 160f);
            rect.localScale = new Vector3(0.001f, 0.001f, 1f);

            var text = canvasGo.AddComponent<Text>();
            text.text = Label;
            text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
            text.fontSize = 44;
            text.color = Color.white;
            text.alignment = TextAnchor.MiddleCenter;
            text.horizontalOverflow = HorizontalWrapMode.Overflow;
            text.verticalOverflow = VerticalWrapMode.Overflow;
            text.rectTransform.anchorMin = Vector2.zero;
            text.rectTransform.anchorMax = Vector2.one;
            text.rectTransform.offsetMin = Vector2.zero;
            text.rectTransform.offsetMax = Vector2.zero;
        }

        private void OnSelectEntered(SelectEnterEventArgs args)
        {
            _Hovered = true;
            if (_material != null) ApplyColor(HoverColor);
            Debug.Log($"[UI] button={Label} selectEnter interactor={args.interactorObject?.GetType().Name ?? "unknown"}");
        }

        private void OnSelectExited(SelectExitEventArgs args)
        {
            _Hovered = false;
            if (_material != null) ApplyColor(_baseColor);
            OnClick?.Invoke();
            Debug.Log($"[UI] button={Label} selectExit interactor={args.interactorObject?.GetType().Name ?? "unknown"} clicked");
        }

        private void ApplyColor(Color color)
        {
            if (_material == null) return;
            if (_material.HasProperty("_BaseColor")) _material.SetColor("_BaseColor", color);
            _material.color = color;
        }

        private void OnDisable()
        {
            if (_interactable != null)
            {
                _interactable.selectEntered.RemoveListener(OnSelectEntered);
                _interactable.selectExited.RemoveListener(OnSelectExited);
            }
        }
    }
}