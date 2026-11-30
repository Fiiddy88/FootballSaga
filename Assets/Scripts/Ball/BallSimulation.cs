using UnityEngine;

public class BallSimulation : MonoBehaviour
{
   public Vector3 Position { get; private set; }
   public Vector3 Velocity { get; private set; }

   private readonly BallSettings settings;
   
   public BallSimulation(BallSettings settings, Vector3 startPosition)
   {
      this.settings = settings;
      Position = startPosition;
      Velocity = Vector3.zero;
   }

   public void Kick(Vector3 kickVelocity)
   {
      Velocity = kickVelocity;
   }

   public void ResetTo(Vector3 newPosition)
   {
      Position = newPosition;
      Velocity = Vector3.zero;
   }

   public void Step(float deltaTime)
   {
      Vector3 acceleration = Vector3.down * settings.gravity;
      acceleration -= Velocity * settings.airDrag;
      
      Velocity += acceleration * deltaTime;
      Position += Velocity * deltaTime;
      
      HandleGroundContact(deltaTime);
   }

   private void HandleGroundContact(float deltaTime)
   {
      if (Position.y > settings.ballRadius)
      {
         return;
      }
      
      Position = new Vector3(Position.x, settings.ballRadius, Position.z);

      float bounceSpeed = 0f;
      if (Velocity.y < 0f)
      {
         bounceSpeed = -Velocity.y * settings.groundBounciness;
         if (bounceSpeed < 0.5f)
         {
            bounceSpeed = 0f;
         }
      }
      
      Vector3 groundVelocity = new Vector3(Velocity.x, 0f, Velocity.z);
      groundVelocity = Vector3.MoveTowards(groundVelocity, Vector3.zero,settings.groundFriction * deltaTime);
     Velocity = new Vector3(groundVelocity.x, bounceSpeed, groundVelocity.z);
   }
}
