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
/// What the camera shows on every shape of screen the game is expected to run on.
/// </summary>
/// <remarks>
/// Landscape made the height the binding constraint. A double jump reaches 6.4 units and the character
/// stands 1.92 tall, so 8.32 units of world above the ground have to be on screen or the top of the jump
/// is not there to be read - and the one framing number that used to be held constant, the visible width,
/// would have left under four units of height on a 20 by 9 handset.
///
/// The aspect is forced rather than the game view resized, because Camera.aspect is exactly what the
/// framing reads and forcing it is the only way to cover a tablet and a 21 by 9 phone in one run.
/// </remarks>
public class CameraFramingTests
{
    const string ScenePath = "Assets/Game/Scenes/Game.unity";

    /// <summary>Top of a double jump, plus the character's own height.</summary>
    /// <remarks>
    /// Both jumps are taken at full strength and the second at the top of the first, which is the highest
    /// the character can be: 3.2 twice. Anything less is a jump the player could have made and did not.
    /// </remarks>
    const float HeadroomNeeded = 3.2f * 2f + 1.92f;

    static readonly (string Name, float Aspect)[] Screens =
    {
        ("16:9", 16f / 9f),
        ("18:9", 2f),
        ("19.5:9", 19.5f / 9f),
        ("20:9", 20f / 9f),
        ("21:9", 21f / 9f),
        ("4:3 tablet", 4f / 3f),
        ("16:10", 1.6f)
    };

    Camera view;
    CameraFollow follow;

    IEnumerator LoadScene()
    {
#if UNITY_EDITOR
        EditorSceneManager.LoadSceneInPlayMode(ScenePath, new LoadSceneParameters(LoadSceneMode.Single));
#endif
        yield return null;
        yield return null;

        follow = Object.FindFirstObjectByType<CameraFollow>();
        Assert.IsNotNull(follow, "no CameraFollow in the scene");

        view = follow.GetComponent<Camera>();
    }

    IEnumerator Frame(float aspect)
    {
        // Setting the aspect leaves it overridden until it is reset, which is what the framing reacts to.
        view.aspect = aspect;

        // One frame for LateUpdate to notice the change, one more for the camera to settle on it.
        yield return null;
        yield return null;
    }

    [TearDown]
    public void ReleaseTheForcedAspect()
    {
        if (view != null)
        {
            view.ResetAspect();
        }
    }

    [UnityTest]
    public IEnumerator TheTopOfAJumpIsOnScreenWhateverShapeTheScreenIs()
    {
        yield return LoadScene();

        foreach ((string name, float aspect) in Screens)
        {
            yield return Frame(aspect);

            float aboveGround = view.orthographicSize * 2f * (1f - follow.GroundScreenFraction);

            Debug.Log($"[Test] {name}: ortho {view.orthographicSize:F2}, " +
                      $"{view.orthographicSize * 2f * aspect:F2} x {view.orthographicSize * 2f:F2} units, " +
                      $"{aboveGround:F2} above the ground");

            Assert.GreaterOrEqual(aboveGround, HeadroomNeeded,
                $"{name} shows only {aboveGround:F2} units above the ground, and the top of a double jump "
                + $"is at {HeadroomNeeded:F2}");
        }
    }

    [UnityTest]
    public IEnumerator EveryScreenShowsAtLeastTheTrackTheLevelWasJudgedAgainst()
    {
        yield return LoadScene();

        foreach ((string name, float aspect) in Screens)
        {
            yield return Frame(aspect);

            float visibleWidth = view.orthographicSize * 2f * aspect;

            Assert.GreaterOrEqual(visibleWidth, follow.MinVisibleWidth - 0.01f,
                $"{name} shows {visibleWidth:F2} units of track, under the {follow.MinVisibleWidth} every "
                + "gap width and obstacle spacing is judged against");
        }
    }

    [UnityTest]
    public IEnumerator TheCharacterSitsWhereTheFramingSaysItDoes()
    {
        yield return LoadScene();

        Transform player = Object.FindFirstObjectByType<PlayerMotor>().transform;

        foreach ((string name, float aspect) in Screens)
        {
            yield return Frame(aspect);

            // The camera eases towards its target, so it is snapped rather than waited out - this is about
            // where it frames the character, not how fast it gets there.
            follow.SnapToTarget();
            yield return null;

            float halfWidth = view.orthographicSize * aspect;
            float fromLeftEdge = player.position.x - (view.transform.position.x - halfWidth);
            float fraction = fromLeftEdge / (halfWidth * 2f);

            Debug.Log($"[Test] {name}: the character sits {fraction:P0} across the screen");

            Assert.That(fraction, Is.EqualTo(follow.CharacterScreenFraction).Within(0.02f),
                $"{name} puts the character {fraction:P0} across rather than "
                + $"{follow.CharacterScreenFraction:P0}");
        }
    }

    [UnityTest]
    public IEnumerator TheGroundSitsWhereTheFramingSaysItDoes()
    {
        yield return LoadScene();

        foreach ((string name, float aspect) in Screens)
        {
            yield return Frame(aspect);
            follow.SnapToTarget();
            yield return null;

            float bottom = view.transform.position.y - view.orthographicSize;
            float fraction = (follow.GroundHeight - bottom) / (view.orthographicSize * 2f);

            Assert.That(fraction, Is.EqualTo(follow.GroundScreenFraction).Within(0.02f),
                $"{name} puts the ground {fraction:P0} up the screen rather than "
                + $"{follow.GroundScreenFraction:P0}");
        }
    }

    [UnityTest]
    public IEnumerator TheWidthFloorOnlyTakesOverOnAScreenCloseToSquare()
    {
        yield return LoadScene();

        // A phone is framed on height alone: the width it happens to have is always more than the floor.
        yield return Frame(20f / 9f);
        Assert.That(view.orthographicSize * 2f, Is.EqualTo(follow.VisibleHeight).Within(0.01f),
            "a 20 by 9 phone should be framed on the authored height");

        // A tablet is the case the floor exists for. Height alone would leave 15.3 units of track.
        yield return Frame(4f / 3f);
        Assert.Greater(view.orthographicSize * 2f, follow.VisibleHeight + 0.01f,
            "a 4 by 3 tablet should be framed on the width floor, which gives it more height than asked");
    }
}
