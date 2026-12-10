using System.Collections;
using NUnit.Framework;
using Sample.Game.Runner;
#if UNITY_EDITOR
using UnityEditor.SceneManagement;
#endif
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.TestTools;

/// <summary>
/// How the character behaves on ground that is not flat.
/// </summary>
/// <remarks>
/// Three things had to be true before ramps could go in the level, and none of them were free.
///
/// It has to stay on the ground. The motor writes the vertical speed itself every step, so a surface that
/// pushes the body up has that push overwritten a step later and the character climbs in visible stairs;
/// going down, nothing holds it to a surface that is falling away, and it spends the descent in the air
/// with its coyote window spent and no jump available.
///
/// It has to keep its forward speed. Every number in the level - how far a gap is, how much warning a
/// spike gives, how far the run has come - is measured along x. A ramp that traded forward speed for
/// climb would quietly invalidate all of them.
///
/// And the flat has to be exactly what it was. That is not tested here: it is tested by the measurements
/// in PlaygroundPlayTests, which were taken before any of this existed and still have to hold.
/// </remarks>
public class SlopeMotionTests
{
    const string ScenePath = "Assets/Game/Scenes/Playground.unity";

    /// <summary>Level ground before the first ramp.</summary>
    const float SectionStartX = 100f;

    /// <summary>The far end of the ramp section, on level ground again.</summary>
    const float SectionEndX = 160f;

    PlayerMotor motor;
    Rigidbody2D body;

    /// <summary>
    /// The speed the character is actually being driven at, read from the motor rather than the asset.
    /// </summary>
    /// <remarks>
    /// The playground has no run director raising it, so this stays at the authored value for the whole
    /// test - which is exactly what the ramps must not change.
    /// </remarks>
    float ForwardSpeed => motor.ForwardSpeed;

    IEnumerator Ready()
    {
#if UNITY_EDITOR
        EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
        yield return null;
        yield return null;

        motor = Object.FindFirstObjectByType<PlayerMotor>();
        Assert.IsNotNull(motor, "no PlayerMotor in the playground");

        body = motor.GetComponent<Rigidbody2D>();
        Assert.Greater(motor.ForwardSpeed, 0f, "the character is not being driven forward");
    }

    /// <summary>Puts the character down on the level ground before the first ramp.</summary>
    IEnumerator StartOfSection()
    {
        body.position = new Vector2(SectionStartX + 2f, 0.2f);
        body.linearVelocity = Vector2.zero;
        motor.transform.position = body.position;

        // Long enough to settle onto the ground before anything is measured.
        yield return new WaitForSeconds(0.3f);
    }

    [UnityTest]
    public IEnumerator TheCharacterKeepsItsForwardSpeedOnEveryRamp()
    {
        yield return Ready();
        yield return StartOfSection();

        float startX = motor.transform.position.x;
        float startTime = Time.time;

        while (motor.transform.position.x < SectionEndX && Time.time - startTime < 20f)
        {
            yield return null;
        }

        float travelled = motor.transform.position.x - startX;
        float measured = travelled / (Time.time - startTime);

        Debug.Log($"[Test] across the ramp section: {travelled:F2} u in {Time.time - startTime:F2} s, " +
                  $"{measured:F3} u/s against an authored {ForwardSpeed:F2}");

        // The loop above stops the moment the far end is reached, so the character is standing exactly on
        // it - asking for strictly more than it would be asking the loop to have overshot.
        Assert.GreaterOrEqual(motor.transform.position.x, SectionEndX,
            "the character did not get across the ramp section");

        // One per cent. The ramps climb 2.85 units and come back down, and none of that may come out of
        // the distance the run is measured in.
        Assert.That(measured, Is.EqualTo(ForwardSpeed).Within(ForwardSpeed * 0.01f),
            "the ramps cost the character forward speed");
    }

    [UnityTest]
    public IEnumerator TheCharacterStaysOnTheRampsInsteadOfFallingThroughOrFloating()
    {
        yield return Ready();
        yield return StartOfSection();

        int frames = 0;
        int airborne = 0;
        float lowest = float.MaxValue;
        float startTime = Time.time;

        while (motor.transform.position.x < SectionEndX && Time.time - startTime < 20f)
        {
            frames++;
            if (!motor.IsGrounded)
            {
                airborne++;
            }

            lowest = Mathf.Min(lowest, motor.transform.position.y);
            yield return null;
        }

        float airborneShare = airborne / (float)frames;
        Debug.Log($"[Test] across the ramp section: airborne {airborneShare:P1} of frames, " +
                  $"lowest point {lowest:F3} u");

        // Never below the ground it started on. Falling through a turned collider is the failure this
        // catches, and it would show as a large negative number rather than a small one.
        Assert.Greater(lowest, -0.2f, "the character dropped below the ground");

        // A crest throws the character a little way up - it leaves a rising ramp still rising, which is
        // what a ramp is for. Four crests over sixty units is a few frames each, not a third of the run.
        Assert.Less(airborneShare, 0.15f,
            "the character spent too much of the ramp section off the ground");
    }

    [UnityTest]
    public IEnumerator TheCharacterCanStillJumpWhileItIsOnARamp()
    {
        yield return Ready();
        yield return StartOfSection();

        PlayerInputReader input = motor.GetComponent<PlayerInputReader>();

        // Walk on until the ground under the feet is tilted, then jump from there.
        float startTime = Time.time;
        while (Mathf.Abs(motor.GroundSlope) < 0.2f && Time.time - startTime < 10f)
        {
            yield return null;
        }

        Assert.Greater(Mathf.Abs(motor.GroundSlope), 0.2f, "the character never reached a ramp");

        float slope = motor.GroundSlope;
        float launchY = motor.transform.position.y;
        float launchX = motor.transform.position.x;

        input.DriveJump(true, true);
        yield return new WaitForFixedUpdate();
        yield return new WaitForFixedUpdate();

        float peak = motor.transform.position.y;
        float until = Time.time + 0.5f;
        while (Time.time < until)
        {
            peak = Mathf.Max(peak, motor.transform.position.y);
            input.DriveJump(false, true);
            yield return null;
        }

        input.DriveJump(false, false);

        // What the ramp itself would have lifted the character by over the same stretch, so that a climb
        // is not mistaken for a jump.
        float carried = slope * (motor.transform.position.x - launchX);
        float climbed = peak - launchY - Mathf.Max(0f, carried);

        Debug.Log($"[Test] jumped from a slope of {slope:F2}: rose {climbed:F2} u above what the ramp " +
                  "would have carried it");

        Assert.Greater(climbed, 1.5f, "a jump taken on a ramp barely left the ground");
    }

    [UnityTest]
    public IEnumerator TheGroundSlopeIsZeroOnLevelGroundAndSignedOnARamp()
    {
        yield return Ready();
        yield return StartOfSection();

        Assert.That(motor.GroundSlope, Is.EqualTo(0f).Within(0.0001f),
            "level ground reports a slope, which would take it off the path the flat has always used");

        bool sawUphill = false;
        bool sawDownhill = false;
        float startTime = Time.time;

        while (motor.transform.position.x < SectionEndX && Time.time - startTime < 20f)
        {
            sawUphill |= motor.GroundSlope > 0.2f;
            sawDownhill |= motor.GroundSlope < -0.2f;
            yield return null;
        }

        Assert.IsTrue(sawUphill, "the character never reported climbing");
        Assert.IsTrue(sawDownhill, "the character never reported descending");
    }
}
