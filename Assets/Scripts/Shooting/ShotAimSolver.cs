using UnityEngine;

public static class ShotAimSolver
{
   private const int SolverIterations = 20;
   private const float MaxPredictionTime = 5f;

   private const float CorrectionStrength = 0.7f;
   private const float AcceptableMiss = 0.05f;
   private const float WarningMiss = 0.5f;
   private const float RaiseAimWhenShort = 0.5f;


   public static Vector3 SolveLaunchVelocity(
       BallSettings settings,
       Vector3 startPosition,
       Vector3 targetPoint,
       float shotSpeed,
       Vector3 shotSpin,
       float stepTime)
   {
       Vector3 goalLineNormal = startPosition - targetPoint;
       goalLineNormal.y = 0f;
       goalLineNormal.Normalize();

       Vector3 aimPoint = targetPoint;
       Vector3 bestAimPoint = targetPoint;
       float bestMissDistance = float.MaxValue;

       for (int iteration = 0; iteration < SolverIterations; iteration++)
       {
           Vector3 launchVelocity = (aimPoint - startPosition).normalized * shotSpeed;

           bool reachedGoalLine = TryPredictGoalLineCrossing(
               settings, startPosition, launchVelocity, shotSpin,
               targetPoint, goalLineNormal, stepTime,
               out Vector3 predictedCrossing);

           if (!reachedGoalLine)
           {
               aimPoint += Vector3.up * RaiseAimWhenShort;
               continue;
           }

           Vector3 aimError = targetPoint - predictedCrossing;
           float missDistance = aimError.magnitude;

           if (missDistance < bestMissDistance)
           {
               bestMissDistance = missDistance;
               bestAimPoint = aimPoint;
           }

           if (missDistance < AcceptableMiss)
           {
               break;
           }
           
           aimPoint += aimError * CorrectionStrength;
       }

       if (bestMissDistance > WarningMiss)
       {
           Debug.LogWarning($"Aim Solver: Best shot still miss by {bestMissDistance:F2} m");
       }
       return (bestAimPoint - startPosition).normalized * shotSpeed;
   }

   private static bool TryPredictGoalLineCrossing(
       BallSettings settings,
       Vector3 startPosition,
       Vector3 launchVelocity,
       Vector3 shotSpin,
       Vector3 pointOnGoalLine,
       Vector3 goalLineNormal,
       float stepTime,
       out Vector3 crossingPoint)
   {
       BallSimulation predictionBall = new BallSimulation(settings, startPosition, collisionsEnabled: false);
       predictionBall.Kick(launchVelocity,shotSpin);

       Vector3 previousPosition = startPosition;
       float previousDistance = Vector3.Dot(startPosition - pointOnGoalLine, goalLineNormal);

       for (float elapsedTime = 0f; elapsedTime < MaxPredictionTime; elapsedTime += stepTime)
       {
           predictionBall.Step(stepTime);

           float currentDistance = Vector3.Dot(predictionBall.Position - pointOnGoalLine, goalLineNormal);

           if (currentDistance <= 0f)
           {
               float crossingBlend = previousDistance / (previousDistance - currentDistance);
               crossingPoint = Vector3.Lerp(previousPosition, predictionBall.Position, crossingBlend);
               return true;
           }

           previousPosition = predictionBall.Position;
           previousDistance = currentDistance;
       }

       crossingPoint = Vector3.zero;
       return false;
   }
}
