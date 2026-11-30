using UnityEngine;

[System.Serializable]
public class BallSettings
{ 
  [Header("Flight")]
  public float gravity = 9.8f;
  public float airDrag = 0.15f;

  [Header("Spin")] 
  public float magnusStrength = 0.02f;
  public float spinDecay = 0.3f;

  [Header("Ground")] 
  public float ballRadius = 0.11f;
  [Range(0f,1f)] public float groundBounciness = 0.5f;
  public float groundFriction = 3f;

  [Header("Collisions")] 
  public LayerMask collisionLayers;

  [Range(0f, 1f)] public float postBounciness = 0.6f;
}

