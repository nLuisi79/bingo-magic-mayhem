using System.Collections;
using System.Reflection;
using NUnit.Framework;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.TestTools;

// Starts the real game scene in Play mode and lets it run for a few seconds. The test framework fails the test on any
// error or exception logged meanwhile, so startup bugs (like the 999+ NullReferenceException from EnsureRuntimeState)
// are caught by the test run instead of when someone presses Play.
// Note: like pressing Play, this loads and may save this machine's local prototype save.
public sealed class StartupSmokeTests
{
    private const string GameScenePath = "Assets/Scenes/SampleScene.unity";
    private const float LoadTimeoutSeconds = 20f;
    private const float RunAfterLoadSeconds = 3f;

    [UnityTest]
    public IEnumerator GameSceneStartsAndRunsWithoutErrors()
    {
        EditorSceneManager.OpenScene(GameScenePath);
        yield return new EnterPlayMode();

        BingoPrototype prototype = Object.FindAnyObjectByType<BingoPrototype>();
        Assert.IsNotNull(prototype, "BingoPrototype is missing from the game scene");

        FieldInfo inventoryField = typeof(BingoPrototype).GetField("inventory", BindingFlags.Instance | BindingFlags.NonPublic);
        Assert.IsNotNull(inventoryField, "BingoPrototype.inventory field not found");

        // Start() awaits infrastructure before loading the save; wait until the inventory reports it has loaded.
        float deadline = Time.realtimeSinceStartup + LoadTimeoutSeconds;
        PlayerInventoryState inventory = null;
        while (Time.realtimeSinceStartup < deadline)
        {
            inventory = inventoryField.GetValue(prototype) as PlayerInventoryState;
            if (inventory != null && inventory.IsLoaded)
            {
                break;
            }

            yield return null;
        }

        Assert.IsNotNull(inventory, "inventory was never created");
        Assert.IsTrue(inventory.IsLoaded, $"save did not finish loading within {LoadTimeoutSeconds}s");

        // Keep running so per-frame code (Update/LateUpdate, UI build) gets exercised.
        float runUntil = Time.realtimeSinceStartup + RunAfterLoadSeconds;
        while (Time.realtimeSinceStartup < runUntil)
        {
            yield return null;
        }

        Assert.IsTrue(prototype != null && prototype.isActiveAndEnabled, "BingoPrototype was destroyed or disabled while running");
        yield return new ExitPlayMode();
    }
}
