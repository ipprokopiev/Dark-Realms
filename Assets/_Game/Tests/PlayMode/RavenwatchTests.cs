using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;

namespace DarkRealms.Tests
{
    public sealed class RavenwatchTests
    {
        private PlayerMotor player;

        [UnitySetUp]
        public IEnumerator OpenPrototype()
        {
            yield return SceneManager.LoadSceneAsync("RavenwatchOutskirts");
            yield return null;
            player = Object.FindFirstObjectByType<PlayerMotor>();
        }

        [UnityTest]
        public IEnumerator MouseClickMovesTheHeroAndCameraFollows()
        {
            var spawn = player.transform.position;
            var camera = Camera.main;
            var cameraStart = camera.transform.position;
            var target = new Vector3(1f, 0f, -6.5f);
            Vector2 point = camera.WorldToScreenPoint(target);
            var inputSettings = InputSystem.settings;
            var previousEditorInput = inputSettings.editorInputBehaviorInPlayMode;
            var previousBackgroundInput = inputSettings.backgroundBehavior;
            inputSettings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            inputSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            var mouse = InputSystem.AddDevice<Mouse>();
            try
            {
                InputSystem.QueueStateEvent(mouse, new MouseState { position = point });
                yield return null;
                InputSystem.QueueStateEvent(mouse, new MouseState { position = point }.WithButton(MouseButton.Left));
                yield return Until(() => player.IsNavigating);
                Assert.That(GameObject.Find("Click Destination"), Is.Not.Null);
                yield return Until(() => Vector3.Distance(player.transform.position, target) < .45f);
                yield return Until(() => GameObject.Find("Click Destination") == null);
                Assert.That(Vector3.Distance(camera.transform.position, cameraStart), Is.GreaterThan(2f));
                player.ResetToSpawn();
                Assert.That(Vector3.Distance(player.transform.position, spawn), Is.LessThan(.15f));
            }
            finally
            {
                InputSystem.RemoveDevice(mouse);
                inputSettings.editorInputBehaviorInPlayMode = previousEditorInput;
                inputSettings.backgroundBehavior = previousBackgroundInput;
            }
        }

        [UnityTest]
        public IEnumerator WatchstoneIsReachableAroundCisternAndUpdatesHud()
        {
            var destination = new Vector3(0f, 0f, 11.6f);
            var path = new NavMeshPath();
            var agent = player.GetComponent<NavMeshAgent>();
            Assert.That(agent.CalculatePath(destination, path), Is.True);
            Assert.That(path.status, Is.EqualTo(NavMeshPathStatus.PathComplete));
            Assert.That(path.corners.Length, Is.GreaterThan(2));
            Assert.That(player.TryMove(destination, out _), Is.True);

            var route = Object.FindFirstObjectByType<WatchstoneRoute>();
            yield return Until(() => route.Reached);
            yield return null;
            var hud = Object.FindFirstObjectByType<UIDocument>().rootVisualElement;
            Assert.That(hud.Q<Label>("objective").text, Is.EqualTo("Watchstone discovered"));
        }

        [UnityTest]
        public IEnumerator UnreachableClickDoesNotReplaceCurrentRoute()
        {
            Assert.That(player.TryMove(new Vector3(1f, 0f, -6.5f), out var validTarget), Is.True);
            Assert.That(player.TryMove(new Vector3(200f, 0f, 200f), out _), Is.False);
            yield return Until(() => Vector3.Distance(player.transform.position, validTarget) < .4f);
        }

        private static IEnumerator Until(System.Func<bool> condition)
        {
            float deadline = Time.realtimeSinceStartup + 15f;
            while (!condition() && Time.realtimeSinceStartup < deadline)
                yield return null;
            Assert.That(condition(), Is.True, "Timed out waiting for the prototype state.");
        }
    }
}
