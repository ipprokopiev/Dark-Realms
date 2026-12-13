using System.Collections;
using NUnit.Framework;
using UnityEngine;
using UnityEngine.AI;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.LowLevel;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;
using UnityEngine.UIElements;
using System.Linq;
using MouseButton = UnityEngine.InputSystem.LowLevel.MouseButton;

namespace DarkRealms.Tests
{
    public sealed class RavenwatchTests
    {
        private PlayerMotor player;
        private PlayerCombat combat;
        private Mouse mouse;
        private Keyboard keyboard;
        private InputSettings.EditorInputBehaviorInPlayMode previousEditorInput;
        private InputSettings.BackgroundBehavior previousBackgroundInput;

        [UnitySetUp]
        public IEnumerator OpenPrototype()
        {
            yield return SceneManager.LoadSceneAsync("RavenwatchOutskirts");
            yield return null;
            player = Object.FindAnyObjectByType<PlayerMotor>();
            combat = player.GetComponent<PlayerCombat>();
            var inputSettings = InputSystem.settings;
            previousEditorInput = inputSettings.editorInputBehaviorInPlayMode;
            previousBackgroundInput = inputSettings.backgroundBehavior;
            inputSettings.editorInputBehaviorInPlayMode = InputSettings.EditorInputBehaviorInPlayMode.AllDeviceInputAlwaysGoesToGameView;
            inputSettings.backgroundBehavior = InputSettings.BackgroundBehavior.IgnoreFocus;
            mouse = InputSystem.AddDevice<Mouse>();
            keyboard = InputSystem.AddDevice<Keyboard>();
        }

        [TearDown]
        public void RemoveVirtualDevices()
        {
            InputSystem.RemoveDevice(mouse);
            InputSystem.RemoveDevice(keyboard);
            InputSystem.settings.editorInputBehaviorInPlayMode = previousEditorInput;
            InputSystem.settings.backgroundBehavior = previousBackgroundInput;
        }

        [UnityTest]
        public IEnumerator MouseClickMovesTheHeroAndCameraFollows()
        {
            var spawn = player.transform.position;
            var camera = Camera.main;
            var cameraStart = camera.transform.position;
            var target = new Vector3(1f, 0f, -6.5f);
            yield return Click(target, MouseButton.Left);
            yield return Until(() => player.IsNavigating);
            Assert.That(GameObject.Find("Click Destination"), Is.Not.Null);
            yield return Until(() => Vector3.Distance(player.transform.position, target) < .45f);
            yield return Until(() => GameObject.Find("Click Destination") == null);
            Assert.That(Vector3.Distance(camera.transform.position, cameraStart), Is.GreaterThan(2f));
            player.ResetToSpawn();
            Assert.That(Vector3.Distance(player.transform.position, spawn), Is.LessThan(.15f));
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

            var route = Object.FindAnyObjectByType<WatchstoneRoute>();
            yield return Until(() => route.Reached);
            yield return null;
            var hud = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            Assert.That(hud.Q<Label>("objective").text, Is.EqualTo("Watchstone discovered"));
            foreach (var enemy in Object.FindObjectsByType<RavenwatchEnemy>())
                enemy.ReceiveHit(enemy.Vitals.Health);
            yield return null;
            Assert.That(hud.Q<Label>("objective").text, Is.EqualTo("Watchstone secured"));
        }

        [UnityTest]
        public IEnumerator UnreachableClickDoesNotReplaceCurrentRoute()
        {
            Assert.That(player.TryMove(new Vector3(1f, 0f, -6.5f), out var validTarget), Is.True);
            Assert.That(player.TryMove(new Vector3(200f, 0f, 200f), out _), Is.False);
            yield return Until(() => Vector3.Distance(player.transform.position, validTarget) < .4f);
        }

        [UnityTest]
        public IEnumerator LeftClickPursuesAndDefeatsATarget()
        {
            var enemy = WestGuardian();
            yield return WarpToCourtyard();
            yield return Click(enemy.transform.position + Vector3.up, MouseButton.Left);
            Assert.That(combat.Target, Is.SameAs(enemy));
            yield return Until(() => !enemy.Vitals.IsAlive);
            Assert.That(enemy.GetComponent<Collider>().enabled, Is.False);
            Assert.That(Object.FindAnyObjectByType<CombatEncounter>().Remaining, Is.EqualTo(2));
        }

        [UnityTest]
        public IEnumerator RightClickSpendsManaAndDamagesOnlyTheTargetArea()
        {
            var enemy = WestGuardian();
            var distant = Object.FindObjectsByType<RavenwatchEnemy>().Single(foe => foe.name == "Fallen Watchman");
            float initialMana = combat.Vitals.Mana;
            var attack = combat.Vitals.Profile.Skill;
            Assert.That(combat.TryCast(enemy.transform.position), Is.False);
            Assert.That(combat.Vitals.Mana, Is.EqualTo(initialMana));

            yield return WarpToCourtyard();
            yield return Click(enemy.transform.position + Vector3.up, MouseButton.Right);
            Assert.That(combat.Vitals.Mana, Is.EqualTo(initialMana - attack.ManaCost));
            Assert.That(combat.TryCast(enemy.transform.position), Is.False);
            yield return Until(() => enemy.Vitals.Health < enemy.Vitals.Profile.Health);
            Assert.That(enemy.Vitals.Health, Is.EqualTo(enemy.Vitals.Profile.Health - attack.Damage));
            Assert.That(distant.Vitals.Health, Is.EqualTo(distant.Vitals.Profile.Health));
            yield return Until(() => combat.SkillReady);
            Assert.That(combat.Vitals.TrySpendMana(Mathf.FloorToInt(combat.Vitals.Mana)), Is.True);
            Assert.That(combat.TryCast(enemy.transform.position), Is.False);
        }

        [UnityTest]
        public IEnumerator GuardiansPursueAndAttackAndRestartRestoresTheEncounter()
        {
            var enemy = WestGuardian();
            var idlePosition = enemy.transform.position;
            var origin = player.transform.position;
            yield return WarpToCourtyard();
            yield return Until(() => combat.Vitals.Health < combat.Vitals.Profile.Health);
            Assert.That(Vector3.Distance(enemy.transform.position, idlePosition), Is.GreaterThan(.5f));
            enemy.ReceiveHit(enemy.Vitals.Health);
            combat.Vitals.TakeDamage(combat.Vitals.Health);
            yield return null;
            var hud = Object.FindAnyObjectByType<UIDocument>().rootVisualElement;
            Assert.That(hud.Q("defeated").resolvedStyle.display, Is.EqualTo(DisplayStyle.Flex));
            Assert.That(combat.CanMove, Is.False);
            InputSystem.QueueStateEvent(keyboard, new KeyboardState(Key.R));
            yield return Until(() => combat.Vitals.IsAlive);
            Assert.That(combat.Vitals.Health, Is.EqualTo(combat.Vitals.Profile.Health));
            Assert.That(Vector3.Distance(player.transform.position, origin), Is.LessThan(.15f));
            Assert.That(Vector3.Distance(enemy.transform.position, idlePosition), Is.LessThan(.15f));
            Assert.That(Object.FindAnyObjectByType<CombatEncounter>().Remaining, Is.EqualTo(3));
        }

        private static RavenwatchEnemy WestGuardian() =>
            Object.FindObjectsByType<RavenwatchEnemy>().Single(foe => foe.transform.position.x < 0f);

        private IEnumerator WarpToCourtyard()
        {
            var agent = player.GetComponent<NavMeshAgent>();
            Assert.That(agent.Warp(new Vector3(-4.4f, .04f, 4.8f)), Is.True);
            yield return Until(() =>
                Vector3.Distance(Camera.main.transform.position - new Vector3(-13f, 19.3f, -13f), player.transform.position) < 1f);
        }

        private IEnumerator Click(Vector3 target, MouseButton button)
        {
            Vector2 position = Camera.main.WorldToScreenPoint(target);
            InputSystem.QueueStateEvent(mouse, new MouseState { position = position });
            yield return null;
            InputSystem.QueueStateEvent(mouse, new MouseState { position = position }.WithButton(button));
            yield return null;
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
