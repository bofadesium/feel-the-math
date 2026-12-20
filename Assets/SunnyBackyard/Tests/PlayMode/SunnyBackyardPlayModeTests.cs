using System.Collections;
using System.Linq;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.XR.Interaction.Toolkit;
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