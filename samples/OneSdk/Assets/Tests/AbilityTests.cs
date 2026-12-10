using System.Collections;
using NUnit.Framework;
using Sample.Game.Runner;
using Sample.Game.Runner.Abilities;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// What each ability actually does to the character, measured rather than read.
/// </summary>
/// <remarks>
/// The rule every one of them has to obey is the same: none may change the forward speed or the height
/// of a single jump. Every gap in the chunk library was measured against those two numbers, so an
/// ability that moved them would change what the whole level asks for without anything saying so. The
/// jump measurements here are the same ones the plain character has always been held to.
/// </remarks>
public class AbilityTests
{
    const string ScenePath = "Assets/Game/Scenes/Playground.unity";

    PlayerMotor motor;
    PlayerInputReader input;
    Rigidbody2D body;

    [TearDown]
    public void RestoreTime()
    {
        Time.timeScale = 1f;
    }

    IEnumerator Ready(params AbilityKind[] abilities)
    {
#if UNITY_EDITOR
        EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
        yield return null;
        yield return null;

        motor = Object.FindFirstObjectByType<PlayerMotor>();
        input = motor.GetComponent<PlayerInputReader>();
        body = motor.GetComponent<Rigidbody2D>();

        motor.UseAbilities(AbilityFactory.CreateAll(abilities));

        yield return new WaitForSeconds(0.3f);
    }

    /// <summary>Jumps once, holding as asked, and reports the highest the character got.</summary>
    IEnumerator Jump(bool hold, bool jumpAgainAtApex, System.Action<float> peak)
    {
        float start = motor.transform.position.y;
        float highest = start;

        input.DriveJump(true, true);
        yield return new WaitForFixedUpdate();

        bool usedSecond = false;
        float until = Time.time + 1.6f;

        while (Time.time < until)
        {
            highest = Mathf.Max(highest, motor.transform.position.y);

            if (jumpAgainAtApex && !usedSecond && body.linearVelocityY <= 0f && !motor.IsGrounded)
            {
                usedSecond = true;
                input.DriveJump(true, hold);
            }
            else
            {
                input.DriveJump(false, hold);
            }

            if (motor.IsGrounded && Time.time > until - 1.3f)
            {
                break;
            }

            yield return null;
        }

        input.DriveJump(false, false);
        peak(highest - start);
    }

    [UnityTest]
    public IEnumerator WithoutAnAbilityTheCharacterHasOneJump()
    {
        yield return Ready();

        Assert.AreEqual(0, motor.MaxAirJumps, "the plain character can leave the ground twice");

        float peak = 0f;
        yield return Jump(true, true, p => peak = p);

        Debug.Log($"[Test] plain character, jump then jump again: peak {peak:F2} u");
        Assert.That(peak, Is.EqualTo(3.02f).Within(0.2f),
            "the plain character reached higher than one jump");
    }

    [UnityTest]
    public IEnumerator DoubleJumpAddsExactlyOneJumpAndNothingElse()
    {
        yield return Ready(AbilityKind.DoubleJump);

        Assert.AreEqual(1, motor.MaxAirJumps);

        float single = 0f;
        yield return Jump(true, false, p => single = p);

        Debug.Log($"[Test] double jump character, one jump: peak {single:F2} u");
        Assert.That(single, Is.EqualTo(3.02f).Within(0.2f),
            "the ability changed the height of a single jump, which every gap is measured against");

        yield return new WaitForSeconds(0.4f);

        float twice = 0f;
        yield return Jump(true, true, p => twice = p);

        Debug.Log($"[Test] double jump character, both jumps: peak {twice:F2} u");
        Assert.Greater(twice, single + 1.5f, "the second jump barely lifted the character");
    }

    [UnityTest]
    public IEnumerator GlideSlowsTheFallWithoutChangingTheRise()
    {
        yield return Ready(AbilityKind.Glide);

        // The fall is what it touches, so it is measured against the plain character making the same
        // held jump. Comparing the two is the honest test: a number written here would only say what this
        // tuning happens to produce today. Both drops start from a freshly loaded playground, because a
        // long glide can carry the character off the end of its floor.
        float gliding = 0f;
        yield return FastestDrop(true, v => gliding = v);

        yield return new WaitForSeconds(0.4f);

        float held = 0f;
        yield return Jump(true, false, p => held = p);

        Debug.Log($"[Test] gliding character, jump held: peak {held:F2} u");
        Assert.That(held, Is.EqualTo(3.02f).Within(0.2f),
            "gliding changed how high the jump goes, not just how it comes down");

        yield return Ready();

        float dropping = 0f;
        yield return FastestDrop(true, v => dropping = v);

        Debug.Log($"[Test] held jump: {gliding:F2} u/s gliding, {dropping:F2} u/s without the ability");

        Assert.Less(gliding, 0f, "the character never came down");
        Assert.Less(Mathf.Abs(gliding), Mathf.Abs(dropping) * 0.7f,
            "holding the button barely changed how fast the character fell");
    }

    /// <summary>Jumps and reports the fastest the character was falling before it got back to take-off height.</summary>
    /// <remarks>
    /// Only the fall above take-off height counts. A long glide can carry the character past the end of the
    /// playground's floor, and what it does in the pit after that is an ordinary fall, not the glide.
    /// </remarks>
    IEnumerator FastestDrop(bool keepHolding, System.Action<float> result)
    {
        float takeOff = motor.transform.position.y;

        input.DriveJump(true, true);
        yield return new WaitForFixedUpdate();

        float fastest = 0f;
        float until = Time.time + 1.4f;

        while (Time.time < until)
        {
            input.DriveJump(false, keepHolding);

            if (!motor.IsGrounded && motor.transform.position.y > takeOff)
            {
                fastest = Mathf.Min(fastest, motor.VerticalSpeed);
            }
            else if (fastest < 0f)
            {
                break;
            }

            yield return null;
        }

        input.DriveJump(false, false);
        result(fastest);
    }

    [Test]
    public void AShieldTakesOneDeathPerRunAndNoMore()
    {
        ShieldAbility shield = new ShieldAbility();
        shield.BeginRun();

        Assert.IsTrue(shield.Intact);
        Assert.IsTrue(shield.TryPreventDeath(), "the shield did not take the first death");
        Assert.IsFalse(shield.Intact);
        Assert.IsFalse(shield.TryPreventDeath(), "the shield took a second death");

        // A new run, not a revive: reviving must not hand it back.
        shield.BeginRun();
        Assert.IsTrue(shield.TryPreventDeath(), "the shield did not come back for the next run");
    }

    [Test]
    public void TheDriftersGlideFallsSlowerAndLastsLongerThanTheShortOne()
    {
        IRunnerAbility full = AbilityFactory.Create(AbilityKind.Glide);
        IRunnerAbility shorter = AbilityFactory.Create(AbilityKind.ShortGlide);
        full.BeginRun();
        shorter.BeginRun();

        MotorState gliding = new MotorState(false, true, -1f, 1f);

        Assert.Less(full.FallGravityScale(gliding), shorter.FallGravityScale(gliding),
            "the drifter's glide does not fall any slower than the short one");

        float fullSeconds = GlideSeconds(full, gliding);
        float shortSeconds = GlideSeconds(shorter, gliding);
        Debug.Log($"[Test] one glide lasts {fullSeconds:F2} s (full) and {shortSeconds:F2} s (short)");
        Assert.Greater(fullSeconds, shortSeconds, "the drifter's glide does not last any longer than the short one");
    }

    /// <summary>How long a glide keeps easing gravity when the button is never let go.</summary>
    static float GlideSeconds(IRunnerAbility glide, MotorState state)
    {
        glide.BeginRun();
        float seconds = 0f;
        while (glide.FallGravityScale(state) < 1f && seconds < 10f)
        {
            seconds += Time.fixedDeltaTime;
        }

        return seconds;
    }

    [Test]
    public void AnAbilityWithoutAShieldNeverSwallowsADeath()
    {
        foreach (AbilityKind kind in new[] { AbilityKind.DoubleJump, AbilityKind.Glide, AbilityKind.ShortGlide })
        {
            IRunnerAbility ability = AbilityFactory.Create(kind);
            ability.BeginRun();
            Assert.IsFalse(ability.TryPreventDeath(), kind + " swallowed a death");
        }
    }

    [Test]
    public void EveryAbilityTheGameNamesCanBeBuilt()
    {
        foreach (AbilityKind kind in System.Enum.GetValues(typeof(AbilityKind)))
        {
            Assert.IsNotNull(AbilityFactory.Create(kind), kind + " has no implementation");
        }
    }
}
