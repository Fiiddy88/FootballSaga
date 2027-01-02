using UnityEngine;

// Decides whether a shot is still "alive".
// A shot is dead (a miss) as soon as the ball crosses the goal line OUTSIDE the goal mouth,
// i.e. wide of the posts or over the bar. After that it can never count as a goal,
// even if it bounces off the stands and rolls into the back of the net.
//
// Usage:
//   when the shot is taken:  goalLine.StartShot(goalZone.bounds, ball.Position);
//   every physics step:      if (goalLine.HasMissed(ball.Position)) { ...miss... }
public class GoalLineJudge
{
    private Bounds goalBounds;
    private bool goalDepthAlongX;   // which horizontal axis points into the goal
    private float frontSide;        // +1 or -1: which side of the goal the field is on
    private float goalLinePosition; // the goal line (front face of the goal zone) on that axis
    private bool missed;

    public void StartShot(Bounds goalZoneBounds, Vector3 shotPosition)
    {
        goalBounds = goalZoneBounds;

        // The goal is wide across the mouth and shallow in depth,
        // so the shallow horizontal axis is the one that points into the net
        goalDepthAlongX = goalBounds.size.x < goalBounds.size.z;

        float shotCoordinate = goalDepthAlongX ? shotPosition.x : shotPosition.z;
        float centerCoordinate = goalDepthAlongX ? goalBounds.center.x : goalBounds.center.z;
        float halfDepth = goalDepthAlongX ? goalBounds.extents.x : goalBounds.extents.z;

        frontSide = Mathf.Sign(shotCoordinate - centerCoordinate);
        goalLinePosition = centerCoordinate + frontSide * halfDepth;
        missed = false;
    }

    // True once the ball has gone behind the goal line anywhere outside the goal mouth.
    // Stays true for the rest of the shot.
    public bool HasMissed(Vector3 ballPosition)
    {
        if (missed)
        {
            return true;
        }

        float ballCoordinate = goalDepthAlongX ? ballPosition.x : ballPosition.z;
        bool behindGoalLine = (ballCoordinate - goalLinePosition) * frontSide < 0f;

        if (behindGoalLine && !IsInsideGoalMouth(ballPosition))
        {
            missed = true;
        }

        return missed;
    }

    private bool IsInsideGoalMouth(Vector3 ballPosition)
    {
        float acrossCoordinate = goalDepthAlongX ? ballPosition.z : ballPosition.x;
        float acrossMin = goalDepthAlongX ? goalBounds.min.z : goalBounds.min.x;
        float acrossMax = goalDepthAlongX ? goalBounds.max.z : goalBounds.max.x;

        bool betweenPosts = acrossCoordinate >= acrossMin && acrossCoordinate <= acrossMax;
        bool underBar = ballPosition.y <= goalBounds.max.y;

        return betweenPosts && underBar;
    }
}