using UnityEngine;

public class BallSimulation
{
   public Vector3 Position { get; private set; }
   public Vector3 Velocity { get; private set; }
   public Vector3 Spin { get; private set; }

   private readonly BallSettings settings;
   private readonly bool collisionsEnabled;
   
   public bool PlaysSounds { get; set; }

   private const float MinimumHitSoundSpeed = 2f;
   private const string GoalPostLayerName = "Goal Post";
   
   public BallSimulation(BallSettings settings, Vector3 startPosition, bool collisionsEnabled = true)
   {
      this.settings = settings;
      this.collisionsEnabled = collisionsEnabled;
      ResetTo(startPosition);
   }

   public void Kick(Vector3 kickVelocity, Vector3 kickSpin)
   {
      Velocity = kickVelocity;
      Spin = kickSpin;
   }

   public void AddSpin(Vector3 extraSpin, float maxSpin)
   {
      Spin = Vector3.ClampMagnitude(Spin + extraSpin, maxSpin);
   }

   public void ResetTo(Vector3 newPosition)
   {
      Position = newPosition;
      Velocity = Vector3.zero;
      Spin = Vector3.zero;
   }

   public void SlowDownHorizontal(float speedToRemove)
   {
      Vector3 horizontalVelocity = new Vector3(Velocity.x, 0f, Velocity.z);
      float currentSpeed = horizontalVelocity.magnitude;

      if (currentSpeed <= 0f)
      {
         return;
      }

      float newSpeed = Mathf.Max(0f, currentSpeed - speedToRemove);
      float keptFraction = newSpeed / currentSpeed;
      
      Velocity = new Vector3(horizontalVelocity.x * keptFraction, Velocity.y, horizontalVelocity.z * keptFraction);
      Spin *= keptFraction;
   }

   public void Step(float deltaTime)
   {
      Vector3 acceleration = Vector3.down * settings.gravity;
      acceleration -= Velocity * settings.airDrag;

      acceleration += Vector3.Cross(Spin, Velocity) * settings.magnusStrength;
      
      Velocity += acceleration * deltaTime;
      MoveWithCollisions(deltaTime);

      Spin *= Mathf.Exp(-settings.spinDecay * deltaTime);
      
      HandleGroundContact(deltaTime);
   }

   private void MoveWithCollisions(float deltaTime)
   {
      Vector3 movement = Velocity * deltaTime;

      if (!collisionsEnabled)
      {
         Position += movement;
         return;
      }
      
      float moveDistance = movement.magnitude;

      if (moveDistance <= 0f)
      {
         return;
      }

      Vector3 moveDirection = movement / moveDistance;
      
      bool hitSomething = Physics.SphereCast(
         Position,
         settings.ballRadius,
         moveDirection,
         out RaycastHit hit,
         moveDistance,
         settings.collisionLayers);

      if (hitSomething)
      {
         PlayHitSound(hit.collider);
         Position += moveDirection * hit.distance;
         Velocity = Vector3.Reflect(Velocity, hit.normal) * settings.postBounciness;
      }
      else
      {
         Position += movement;
      }
   }
   
   private void PlayHitSound(Collider hitCollider)
   {
      // Slow rolls against the post shouldn't clang every frame
      if (!PlaysSounds || Velocity.magnitude < MinimumHitSoundSpeed)
      {
         return;
      }

      if (hitCollider.GetComponentInParent<GoalKeeperController>() != null)
      {
         AudioManager.Play(SoundEffect.KeeperSave);
         return;
      }

      if (LayerMask.LayerToName(hitCollider.gameObject.layer) == GoalPostLayerName)
      {
         AudioManager.Play(SoundEffect.PostHit);
      }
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
