using System.Collections;
using UnityEngine;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;

namespace SunnyBackyard
{
    /// <summary>
    /// One piece of litter. The root carries the physics/collider/grab components; a child
    /// "Visual" carries only the rendered mesh so the grab collider stays stable.
    /// </summary>
    public sealed class TrashItem : MonoBehaviour
    {
        public TrashDefinition Definition { get; private set; }
        public Transform SpawnTransform { get; private set; }
        public XRGrabInteractable Grab { get; private set; }
        public Rigidbody Body { get; private set; }
        public Collider ItemCollider { get; private set; }
        public Renderer Renderer { get; private set; }
        public Material ItemMaterial { get; private set; }
        public Color BaseColor { get; private set; }

        public bool Collected { get; private set; }
        public bool IsHeld { get; private set; }
        public string LastHand { get; private set; } = "right";
        public int WrongAttempts { get; private set; }
        public void RegisterWrongAttempt() => WrongAttempts++;
        public bool IsQAStudio { get; set; }

        private Vector3 _spawnPosition;
        private Quaternion _spawnRotation = Quaternion.identity;
        private Coroutine _flashRoutine;
        private bool _visualBuilt;

        public void Setup(TrashDefinition definition, Vector3 spawnPosition, Quaternion spawnRotation)
        {
            Definition = definition;
            _spawnPosition = spawnPosition;
            _spawnRotation = spawnRotation;
            SpawnTransform = transform;

            if (Body == null)
            {
                Body = gameObject.AddComponent<Rigidbody>();
                Body.mass = 0.3f;
                Body.useGravity = true;
                Body.linearDamping = 0.08f;
                Body.angularDamping = 0.15f;
                Body.interpolation = RigidbodyInterpolation.Interpolate;
                Body.collisionDetectionMode = CollisionDetectionMode.ContinuousDynamic;
            }

            if (ItemCollider == null)
            {
                var box = gameObject.AddComponent<BoxCollider>();
                box.size = definition.Size * 1.12f;
                ItemCollider = box;
            }

            if (Grab == null)
            {
                Grab = gameObject.AddComponent<XRGrabInteractable>();
                Grab.selectMode = InteractableSelectMode.Single;
                Grab.movementType = XRBaseInteractable.MovementType.VelocityTracking;
                Grab.throwOnDetach = false;
                Grab.attachEaseInTime = 0.05f;

                var attach = new GameObject("Attach").transform;
                attach.SetParent(transform, false);
                attach.localPosition = Vector3.zero;
                attach.localRotation = Quaternion.identity;
                Grab.attachTransform = attach;

                Grab.selectEntered.AddListener(OnSelectEntered);
                            Grab.selectExited.AddListener(OnSelectExited);
            }

            BuildVisual(definition);
            ResetItem();
        }

        private void BuildVisual(TrashDefinition definition)
        {
            if (_visualBuilt) return;
            _visualBuilt = true;

            var shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) shader = Shader.Find("Standard");
            ItemMaterial = new Material(shader != null ? shader : Shader.Find("Unlit/Color"));
            ItemMaterial.SetColor("_BaseColor", definition.Color);
            ItemMaterial.SetColor("_Color", definition.Color);
            ItemMaterial.SetFloat("_Smoothness", 0.35f);
            BaseColor = definition.Color;

            var visual = new GameObject("Visual");
            visual.transform.SetParent(transform, false);

            PrimitiveType primitive = definition.Mesh switch
            {
                MeshKind.Cylinder => PrimitiveType.Cylinder,
                MeshKind.Sphere => PrimitiveType.Sphere,
                MeshKind.Cone => PrimitiveType.Cylinder,
                                _ => PrimitiveType.Cube
                            };
            var meshGo = GameObject.CreatePrimitive(primitive);
            if (meshGo.TryGetComponent<Collider>(out var ignored)) Destroy(ignored);
            meshGo.name = "Mesh";
            meshGo.transform.SetParent(visual.transform, false);
            meshGo.transform.localScale = definition.Size;
            if (definition.Mesh == MeshKind.Cone)
            {
                // A cylinder read as a cone-ish stump keeps the low-poly style without a custom mesh.
                meshGo.transform.localScale = new Vector3(definition.Size.x * 0.75f, definition.Size.y * 1.25f, definition.Size.z * 0.75f);
            }

            Renderer = meshGo.GetComponent<Renderer>();
            Renderer.material = ItemMaterial;
        }

        public void ResetItem()
        {
            WrongAttempts = 0;
            Collected = false;
            IsHeld = false;

            if (Body != null)
            {
                Body.isKinematic = false;
                Body.linearVelocity = Vector3.zero;
                Body.angularVelocity = Vector3.zero;
                Body.position = _spawnPosition;
                Body.rotation = _spawnRotation;
            }

            transform.SetPositionAndRotation(_spawnPosition, _spawnRotation);
            if (ItemCollider != null) ItemCollider.enabled = true;
            if (Grab != null) Grab.enabled = true;
            gameObject.SetActive(true);

            if (ItemMaterial != null)
            {
                ItemMaterial.SetColor("_BaseColor", BaseColor);
                ItemMaterial.SetColor("_Color", BaseColor);
            }

            if (_flashRoutine != null)
            {
                StopCoroutine(_flashRoutine);
                _flashRoutine = null;
            }
        }

        /// <summary>Called by the game when a release has been accepted.</summary>
        public void PrepareForCollection()
        {
            Collected = true;
            IsHeld = false;
            if (Grab != null) Grab.enabled = false;
            if (ItemCollider != null) ItemCollider.enabled = false;
            if (Body != null)
            {
                Body.isKinematic = true;
                Body.linearVelocity = Vector3.zero;
                Body.angularVelocity = Vector3.zero;
            }
        }

        /// <summary>QA hook: runs the same release/validation path without an XR grab.</summary>
        public void SimulateRelease()
        {
            if (Collected) return;
            SunnyBackyardGame.Instance?.OnItemReleased(this);
        }

        /// <summary>Called by the game when an item is dropped outside every bin or in a wrong bin.</summary>
        public void ApplyEject(float upwardMetersPerSecond, float sidewaysMetersPerSecond)
        {
            if (Body == null) return;
            Body.isKinematic = false;
            if (ItemCollider != null) ItemCollider.enabled = true;
            if (Grab != null) Grab.enabled = true;
            Body.linearVelocity = Vector3.up * upwardMetersPerSecond +
                                  new Vector3(Random.Range(-sidewaysMetersPerSecond, sidewaysMetersPerSecond), 0f,
                                      Random.Range(-sidewaysMetersPerSecond, sidewaysMetersPerSecond));
            Body.angularVelocity = Vector3.zero;
        }

        private void OnSelectEntered(SelectEnterEventArgs args)
        {
            IsHeld = true;
            if (args.interactorObject != null)
            {
                var hand = args.interactorObject.transform.GetComponentInParent<ControllerHand>();
                if (hand != null) SunnyBackyardGame.Instance?.OnItemGrabbed(this, hand.HandName);
            }
        }

        private void OnSelectExited(SelectExitEventArgs args)
        {
            IsHeld = false;
            var hand = args.interactorObject.transform.GetComponentInParent<ControllerHand>();
            if (hand != null) LastHand = hand.HandName;
            if (Collected) return;
            SunnyBackyardGame.Instance?.OnItemReleased(this);
        }

        public void FlashWrong()
        {
            if (ItemMaterial == null) return;
            if (_flashRoutine != null) StopCoroutine(_flashRoutine);
            _flashRoutine = StartCoroutine(FlashRoutine());
        }

        private IEnumerator FlashRoutine()
        {
            var coral = new Color(1.0f, 0.32f, 0.24f);
            ItemMaterial.SetColor("_BaseColor", coral);
            ItemMaterial.SetColor("_Color", coral);
            yield return new WaitForSecondsRealtime(0.25f);
            ItemMaterial.SetColor("_BaseColor", BaseColor);
            ItemMaterial.SetColor("_Color", BaseColor);
            _flashRoutine = null;
        }

        public override string ToString()
        {
            return $"{Definition.DisplayName} ({Definition.Id}, {Definition.Category})";
        }
    }
}