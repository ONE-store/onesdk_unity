using System.Collections;
using NUnit.Framework;
using Sample.Game.Runner;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

public class PlaygroundPlayTests : InputTestFixture
{
    const string ScenePath = "Assets/Game/Scenes/Playground.unity";

    Keyboard keyboard;
    Transform player;

    public override void Setup()
    {
        base.Setup();
        keyboard = InputSystem.AddDevice<Keyboard>();
#if UNITY_EDITOR
        EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
    }

    IEnumerator Ready()
    {
        yield return null;
        yield return null;
        GameObject found = GameObject.Find("Player");
        Assert.IsNotNull(found, "no Player object in the scene");
        player = found.transform;
        yield return Wait(0.3f);
    }

    static IEnumerator Wait(float seconds)
    {
        float until = Time.time + seconds;
        while (Time.time < until)
        {
            yield return null;
        }
    }

    // The peak has to be tracked every frame. Sampling at one fixed moment measures wherever the character
    // happens to be, which for a short hop is already on the way down.
    IEnumerator TrackPeak(float seconds, System.Action<float> result)
    {
        float peak = player.position.y;
        float until = Time.time + seconds;
        while (Time.time < until)
        {
            peak = Mathf.Max(peak, player.position.y);
            yield return null;
        }

        result(peak);
    }

    [UnityTest]
    public IEnumerator RunsForwardAtTheTunedSpeed()
    {
        yield return Ready();

        // The window stops short of the first gap, which the character reaches about two seconds in.
        Assert.Less(Mathf.Abs(player.position.y), 0.15f, "the character is not standing on the ground");

        float startX = player.position.x;
        yield return Wait(1.2f);

        float speed = (player.position.x - startX) / 1.2f;
        Debug.Log($"[Test] forward speed {speed:F2} u/s, y {player.position.y:F3}");
        Assert.That(speed, Is.EqualTo(7f).Within(0.2f), "forward speed does not match the tuning asset");
        Assert.Less(Mathf.Abs(player.position.y), 0.15f, "the character left the ground while running");
    }

    [UnityTest]
    public IEnumerator FullJumpReachesTheTunedHeight()
    {
        yield return Ready();

        float peak = 0f;
        Press(keyboard.spaceKey);
        yield return TrackPeak(0.4f, value => peak = value);
        Release(keyboard.spaceKey);
        yield return Wait(0.6f);

        Debug.Log($"[Test] full jump peak {peak:F2} u, landed at y {player.position.y:F3}");
        Assert.That(peak, Is.EqualTo(3.2f).Within(0.4f), "jump height does not match the tuning asset");
        Assert.Less(Mathf.Abs(player.position.y), 0.15f, "the character never landed");
    }

    [UnityTest]
    public IEnumerator ShortTapJumpsLower()
    {
        yield return Ready();

        float peak = 0f;
        Press(keyboard.spaceKey);
        yield return Wait(0.06f);
        Release(keyboard.spaceKey);
        yield return TrackPeak(0.4f, value => peak = value);

        Debug.Log($"[Test] short tap peak {peak:F2} u");
        Assert.Less(peak, 2.2f, "releasing early does not cut the jump");
        Assert.Greater(peak, 0.8f, "releasing early kills the jump entirely");
    }

    [UnityTest]
    public IEnumerator ACharacterWithADoubleJumpGoesHigherOnTheSecondPress()
    {
        yield return Ready();

        // A second jump is something a character brings rather than something the game gives away, so
        // the ability is handed over before it is measured. Everything after that point - the latch, the
        // buffer, the cut - is the code a device drives, which is the whole reason this measurement is
        // taken through the real keyboard rather than through the motor.
        Object.FindFirstObjectByType<PlayerMotor>()
            .UseAbilities(AbilityFactory.CreateAll(new[] { AbilityKind.DoubleJump }));

        Press(keyboard.spaceKey);
        yield return Wait(0.34f);
        Release(keyboard.spaceKey);
        yield return Wait(0.1f);

        float peak = 0f;
        Press(keyboard.spaceKey);
        yield return TrackPeak(0.4f, value => peak = value);
        Release(keyboard.spaceKey);

        Debug.Log($"[Test] double jump peak {peak:F2} u");
        Assert.Greater(peak, 4.5f, "the air jump does not add height");
    }

    [UnityTest]
    public IEnumerator APressJustBeforeLandingIsRemembered()
    {
        yield return Ready();

        // Both jumps are spent first, so a third press cannot be taken in the air. What is left is the
        // buffer: the press has to be remembered and spent the moment the feet touch down.
        Press(keyboard.spaceKey);
        yield return Wait(0.2f);
        Release(keyboard.spaceKey);

        Press(keyboard.spaceKey);
        yield return Wait(0.2f);
        Release(keyboard.spaceKey);

        float deadline = Time.time + 3f;
        while (player.position.y > 0.6f && Time.time < deadline)
        {
            yield return null;
        }

        Assert.Less(Time.time, deadline, "the character never came back down");
        float pressedAt = player.position.y;

        Press(keyboard.spaceKey);

        float peak = 0f;
        yield return TrackPeak(0.4f, value => peak = value);
        Release(keyboard.spaceKey);

        Debug.Log($"[Test] buffered press at y {pressedAt:F2} u, peak after landing {peak:F2} u");
        Assert.Greater(peak, 1.5f, "a press made just before landing was forgotten");
    }

    [UnityTest]
    public IEnumerator CoyoteTimeAllowsAJumpJustAfterAnEdge()
    {
        yield return Ready();

        // The press has to land inside the coyote window, so the test waits for the character to actually
        // drop off the first platform rather than guessing at a wall-clock moment.
        float deadline = Time.time + 6f;
        while (player.position.y > -0.05f && Time.time < deadline)
        {
            yield return null;
        }

        Assert.Less(Time.time, deadline, "the character never reached the first gap");
        float heightWhenPressed = player.position.y;

        float peak = 0f;
        Press(keyboard.spaceKey);
        yield return TrackPeak(0.4f, value => peak = value);
        Release(keyboard.spaceKey);

        Debug.Log($"[Test] coyote jump pressed at y {heightWhenPressed:F2} u, peak {peak:F2} u");
        Assert.Greater(peak, 1.5f, "a jump pressed just after leaving the edge did not fire");
    }
}
