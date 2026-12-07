namespace BossMod;

public static class GoalSpotExtensions
{
    // A spot the player has to stand on by a deadline.
    // The forbidden zone alone makes the AI wait until the last moment (it keeps casting while there is leeway) and then cross whatever is in the way.
    // Adding a goal at the same place makes it walk there as soon as the way is clear; the pathfinder still times other AOEs, so it only crosses
    // one that goes off after it has passed, and the deadline still forces the move if the goal was not reached.
    public static void AddGoalSpot(this AIHints hints, WPos spot, float radius, DateTime deadline = default)
    {
        hints.GoalZones.Add(AIHints.GoalProximity(spot, 30f, 20f));
        hints.RoleSpots.Add((spot, radius));
        hints.AddForbiddenZone(new SDInvertedCircle(spot, radius), deadline);
    }
}
