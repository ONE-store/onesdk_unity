using Sample.Game.Runner;
using UnityEngine;

/// <summary>
/// Plays the game, either carefully or greedily.
/// </summary>
/// <remarks>
/// Two bots rather than one, because the question this project keeps needing answered is not "can the
/// level be crossed" on its own. A coin placed where the player was already going is not a reward, it is
/// scenery that adds up, and the only way to tell a real choice from a decorative one is to send two
/// players through: one that takes the safe line and must always live, and one that takes every coin it
/// sees and, in the chunks built to punish that, must not.
///
/// The careful bot is the one that has been finding design faults in this library since the beginning,
/// and its behaviour here is unchanged. The greedy one is new: it aims at the nearest coin ahead and
/// leaves the ground only when the coin is too high to be swept up while running. That single rule
/// produces all three mistakes the risk chunks are built around - it stays low across a spike, it leaves
/// the floor too early before one, and it follows a line of coins down into a pit.
/// </remarks>
public sealed class RunnerBot
{
    /// <summary>
    /// Held until the character stops rising, which is what a player clearing a wide gap does. The
    /// timeout is only a safety net for a press that never became a jump.
    /// </summary>
    const float MaxHoldSeconds = 0.6f;

    /// <summary>How far in front the careful bot checks that there is still ground.</summary>
    /// <remarks>
    /// Looking further ahead makes it take off early and spend part of the jump's reach before the gap
    /// even starts, which is not theoretical: at 1.6 units it stopped reaching the raised landing in
    /// Chunk_11_StepUp that it clears comfortably from the edge.
    /// </remarks>
    const float LookAhead = 1f;

    /// <summary>How far ahead the greedy bot will chase a coin.</summary>
    const float CoinReach = 3.5f;

    /// <summary>
    /// How far above the character a coin has to be before reaching it needs a jump.
    /// </summary>
    /// <remarks>
    /// The character is 1.92 tall and sweeps up anything its body passes through, so a coin at head
    /// height or below is taken by running at it. Above that it has to leave the floor.
    /// </remarks>
    const float ReachableWhileRunning = 1.6f;

    readonly Collider2D[] triggerBuffer = new Collider2D[16];
    readonly Collider2D[] solidBuffer = new Collider2D[4];
    readonly RaycastHit2D[] hitBuffer = new RaycastHit2D[4];
    readonly Transform player;
    readonly Rigidbody2D body;
    readonly PlayerMotor motor;
    readonly PlayerInputReader input;

    bool holding;
    float releaseAt;

    public RunnerBot(Transform player, PlayerMotor motor, PlayerInputReader input, Rigidbody2D body)
    {
        this.player = player;
        this.motor = motor;
        this.input = input;
        this.body = body;
    }

    /// <summary>Takes every coin it can see, and worries about the ground only when it cannot see one.</summary>
    public bool Greedy { get; set; }

    /// <summary>Drives one frame of input.</summary>
    public void Step()
    {
        // Released at the top of the jump: held any longer and the second jump would never get the fresh
        // press it needs, released any earlier and the motor cuts the jump short.
        bool pastApex = !motor.IsGrounded && body.linearVelocityY <= 0f;
        if (holding && (pastApex || Time.time >= releaseAt))
        {
            holding = false;
        }

        if (!holding && WantsToJump())
        {
            holding = true;
            releaseAt = Time.time + MaxHoldSeconds;
            input.DriveJump(true, true);
        }
        else
        {
            input.DriveJump(false, holding);
        }
    }

    bool WantsToJump()
    {
        if (Greedy)
        {
            Collectible coin = NearestCoinAhead();
            if (coin != null)
            {
                // Aim at it. High enough to need the floor left behind, and otherwise hold the ground
                // and run through it - which is exactly the mistake the bait is there to invite.
                return coin.transform.position.y - player.position.y > ReachableWhileRunning;
            }
        }

        return WantsToSurvive();
    }

    /// <summary>Jumps when the ground the character is about to reach is not there, or a spike is.</summary>
    bool WantsToSurvive()
    {
        Vector2 position = player.position;

        if (motor.IsGrounded)
        {
            // The probe follows the slope underfoot. On the steepest ramp in the library the ground a
            // unit ahead is half a unit lower, which is most of the probe's own height, and a bot that
            // looked straight ahead read the far side of a descent as a gap and jumped off the ramp.
            Vector2 probe = new Vector2(position.x + LookAhead,
                position.y - 0.3f + motor.GroundSlope * LookAhead);

            if (Physics2D.OverlapBox(probe, new Vector2(0.4f, 0.5f), 0f, Solid, solidBuffer) == 0)
            {
                return true;
            }

            return HazardAhead(position);
        }

        // In the air and dropping with nothing underneath, the second jump is what saves the run.
        return body.linearVelocityY < 0f
               && Physics2D.Raycast(position + Vector2.up * 0.1f, Vector2.down, Solid, hitBuffer,
                   7f) == 0;
    }

    /// <summary>Ground only: the same query with triggers left out.</summary>
    /// <remarks>
    /// Physics2D answers overlap queries with triggers included unless it is told not to, and a coin is a
    /// trigger. So "is there ground where I am about to land" was being answered yes by a coin hanging in
    /// the air over the gap, and this bot has been walking off ledges it thought were floors for as long
    /// as it has existed - it simply happened to be jumping for other reasons at the time.
    ///
    /// Making the coins smaller is what exposed it: the same arcs stopped filling the probe and the bot
    /// fell at 1,830 m on a ramp it had been crossing all along. The coins were never the problem, and
    /// neither was the ramp.
    /// </remarks>
    static readonly ContactFilter2D Solid =
        new ContactFilter2D { useTriggers = false, useLayerMask = false };

    bool HazardAhead(Vector2 position)
    {
        ContactFilter2D filter = new ContactFilter2D { useTriggers = true, useLayerMask = false };
        int count = Physics2D.OverlapBox(new Vector2(position.x + 0.9f, position.y + 0.4f),
            new Vector2(1.4f, 0.9f), 0f, filter, triggerBuffer);

        for (int i = 0; i < count; i++)
        {
            if (triggerBuffer[i].GetComponent<Hazard>() != null)
            {
                return true;
            }
        }

        return false;
    }

    /// <summary>The first coin in front of the character that nobody has taken yet.</summary>
    Collectible NearestCoinAhead()
    {
        ContactFilter2D filter = new ContactFilter2D { useTriggers = true, useLayerMask = false };

        // Tall enough to see the coins strung down inside a pit as well as the ones overhead, because
        // the greedy bot is meant to be tempted by both.
        Vector2 centre = new Vector2(player.position.x + CoinReach * 0.5f, player.position.y);
        int count = Physics2D.OverlapBox(centre, new Vector2(CoinReach, 16f), 0f, filter, triggerBuffer);

        Collectible nearest = null;
        float nearestX = float.MaxValue;

        for (int i = 0; i < count; i++)
        {
            Collectible found = triggerBuffer[i].GetComponent<Collectible>();
            if (found == null || found.Collected)
            {
                continue;
            }

            float x = found.transform.position.x;
            if (x > player.position.x && x < nearestX)
            {
                nearest = found;
                nearestX = x;
            }
        }

        return nearest;
    }
}
