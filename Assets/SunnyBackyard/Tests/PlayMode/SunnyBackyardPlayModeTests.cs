using System.Collections;
using System.Collections.Generic;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit;
using UnityEngine.XR.Interaction.Toolkit.Interactables;
using Unity.XR.CoreUtils;

namespace SunnyBackyard.Tests
{
    /// <summary>
    /// Runtime smoke test: loads the additive Sunny Backyard scene, waits for the generated
    /// 15 items / 3 bins, then runs the built-in QA scenario (wrong bins, outside drop,
    /// full correct run, 93.3% checkpoint, reset, replay) and fails on any QA assertion.
    /// </summary>
    public class SunnyBackyardPlayModeTests
    {
        private const string ScenePath = "Assets/SunnyBackyard/Scenes/SunnyBackyard.unity";

        [UnityTest]
        public IEnumerator BinsAndSpawnsAreBalanced()
        {
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);

            var game = Object.FindFirstObjectByType<SunnyBackyardGame>();
            Assert.IsNotNull(game, "SunnyBackyardGame component missing from the scene.");
            var deadline = Time.realtimeSinceStartup + 20f;
            while (game != null && !game.IsReady && Time.realtimeSinceStartup < deadline)
                yield return null;

            Assert.IsTrue(game.IsReady, "Sunny Backyard did not generate the yard.");

            var origin = Object.FindFirstObjectByType<XROrigin>();
            Assert.IsNotNull(origin, "XR Origin missing; locomotion providers need it.");
            Assert.IsNotNull(origin.GetComponent<LocomotionSystem>(), "LocomotionSystem missing.");
            Assert.IsNotNull(origin.GetComponent<ActionBasedContinuousMoveProvider>(), "Smooth move provider missing.");
            Assert.IsNotNull(origin.GetComponent<ActionBasedSnapTurnProvider>(), "Snap turn provider missing.");

            var bins = Object.FindObjectsByType<TrashBin>(FindObjectsSortMode.None);
            Assert.AreEqual(3, bins.Length, "Expected exactly three bins.");
            Assert.AreEqual(3, bins.Select(b => b.Category).Distinct().Count(), "Expected one bin per category.");
            foreach (var category in new[] { TrashCategory.Recycle, TrashCategory.Compost, TrashCategory.Landfill })
                Assert.AreEqual(1, bins.Count(b => b.Category == category), $"Expected one {category} bin.");
            Assert.IsTrue(bins.All(b => b.Color != Color.clear), "A bin has no color.");

            var items = Object.FindObjectsByType<TrashItem>(FindObjectsSortMode.None);
            Assert.AreEqual(15, items.Length, "Expected exactly 15 spawn items.");
            foreach (var item in items)
                foreach (var bin in bins)
                    Assert.Greater(Vector3.Distance(item.transform.position, bin.DropTransform.position), 0.75f,
                        $"{item.Definition.Id} spawns inside the {bin.Label} drop volume.");
        }

        [UnityTest]
        public IEnumerator SpawnLayoutMeetsHardRules()
        {
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);

            var game = Object.FindFirstObjectByType<SunnyBackyardGame>();
            Assert.IsNotNull(game, "SunnyBackyardGame component missing from the scene.");
            var deadline = Time.realtimeSinceStartup + 20f;
            while (game != null && !game.IsReady && Time.realtimeSinceStartup < deadline)
                yield return null;

            Assert.IsTrue(game.IsReady, "Sunny Backyard layout failed hard validation (spacing, bin clearance, or walkway).");

            var items = Object.FindObjectsByType<TrashItem>(FindObjectsSortMode.None);
            var bins = Object.FindObjectsByType<TrashBin>(FindObjectsSortMode.None);
            var violations = new List<string>();

            for (var i = 0; i < items.Length; i++)
            {
                for (var j = i + 1; j < items.Length; j++)
                {
                    var distance = Vector3.Distance(items[i].transform.position, items[j].transform.position);
                    if (distance < 0.8f - 1e-4f)
                        violations.Add($"{items[i].Definition.Id}/{items[j].Definition.Id}={distance:F2} m");
                }

                foreach (var bin in bins)
                {
                    var distance = Vector3.Distance(items[i].transform.position, bin.DropTransform.position);
                    if (distance < 1.0f - 1e-4f)
                        violations.Add($"{items[i].Definition.Id}->{bin.Label}={distance:F2} m");
                }

                var inWalkway = Mathf.Abs(items[i].transform.position.x) < 0.9f &&
                                items[i].transform.position.z > -0.5f &&
                                items[i].transform.position.z < 2.6f;
                if (inWalkway)
                    violations.Add($"{items[i].Definition.Id} in walkway");
            }

            Assert.AreEqual(0, violations.Count,
                $"Spawn layout violations (min pair 0.80 m, min bin 1.00 m, walkway clear): {string.Join("; ", violations)}");
        }

        [UnityTest]
        public IEnumerator QaCenterButtonIsForwardFacingAndUnobstructed()
        {
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);

            var game = Object.FindFirstObjectByType<SunnyBackyardGame>();
            Assert.IsNotNull(game, "SunnyBackyardGame component missing from the scene.");
            var deadline = Time.realtimeSinceStartup + 20f;
            while (game != null && !game.IsReady && Time.realtimeSinceStartup < deadline)
                yield return null;

            Assert.IsTrue(game.IsReady, "Sunny Backyard did not generate the yard.");
            yield return new WaitForSecondsRealtime(1.2f); // let StartupRoutine recentre to the head

            var head = Camera.main != null ? Camera.main.transform : null;
            Assert.IsNotNull(head, "Main camera/head is missing; cannot verify QA button height.");

            var button = Object.FindObjectsByType<WorldButton3D>(FindObjectsSortMode.None)
                .FirstOrDefault(b => b.gameObject.name == "Button_QA_Auto_Center");
            Assert.IsNotNull(button, "QA center button Button_QA_Auto_Center is missing.");
            Assert.IsNotNull(button.GetComponent<XRSimpleInteractable>(), "QA center button is not ray-interactable.");

            var flatForward = new Vector3(head.forward.x, 0f, head.forward.z).normalized;
            var expected = head.position + flatForward * 1.8f;
            Assert.AreEqual(expected, button.transform.position, "QA center button position relative to head", 0.1f);
            Assert.AreEqual(head.position.y, button.transform.position.y, "QA center button height relative to head", 0.01f);
            var expectedRotation = Quaternion.LookRotation(-flatForward, Vector3.up);
            Assert.Less(Quaternion.Angle(button.transform.rotation, expectedRotation), 1f,
                "QA center button is not facing the head.");

            Assert.IsTrue(Physics.Raycast(head.position, flatForward, out var hit, 3f, Physics.DefaultRaycastLayers, QueryTriggerInteraction.Collide),
                "No collider hit on the head-height center ray.");
            Assert.AreEqual(button.gameObject, hit.collider.gameObject,
                $"Head-height center ray hit {hit.collider.gameObject.name} instead of the QA center button.");
        }

        [UnityTest]
        public IEnumerator QaScenarioCompletesWithNoFailures()
        {
            yield return SceneManager.LoadSceneAsync(ScenePath, LoadSceneMode.Single);

            var game = Object.FindFirstObjectByType<SunnyBackyardGame>();
            Assert.IsNotNull(game, "SunnyBackyardGame component missing from the scene.");

            var deadline = Time.realtimeSinceStartup + 20f;
            while (game != null && !game.IsReady && Time.realtimeSinceStartup < deadline)
                yield return null;

            Assert.IsNotNull(game, "SunnyBackyardGame was destroyed while loading.");
            Assert.IsTrue(game.IsReady, $"Sunny Backyard did not generate 15 items and 3 bins (items={game.TotalItems}).");

            game.StartQaScenario();
            var qaDeadline = Time.realtimeSinceStartup + 45f;
            while (game.QaRunning && Time.realtimeSinceStartup < qaDeadline)
                yield return null;

            Assert.IsFalse(game.QaRunning, "QA scenario did not finish within 45 seconds.");
            Assert.AreEqual(0, game.QaFailures, $"QA scenario failed with {game.QaFailures} failure(s).");
            Assert.IsTrue(game.IsComplete, "QA scenario should end on a completed replay.");
        }
    }
}