using UnityEngine;

[System.Serializable]
public class BallSettings
{
    public float gravity = 9.81f;
    public float airDrag = 0.15f;
    public float ballRadius = 0.11f;
    [Range(0f, 1f)] public float groundBounciness = 0.5f;
    public float groundFriction = 3f;
}
