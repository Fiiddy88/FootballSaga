using UnityEngine;

public class BallCameraFollow : MonoBehaviour
{
    [SerializeField] private Transform ballTarget;
    [SerializeField] private Vector3 followOffset = new Vector3(0f, 2.5f, 6f);
    [SerializeField] private float lookHeightOffset = 1f;
    [SerializeField] private float followSmoothTime = 0.15f;
    [SerializeField] private float lookSmoothSpeed = 10f;

    private Vector3 currentFollowVelocity;
    private Vector3 currentOffset;

    private void Awake()
    {
        currentOffset = followOffset;
    }

    private void LateUpdate()
    {
        Vector3 desiredPosition = ballTarget.position + currentOffset;
        transform.position = Vector3.SmoothDamp(
            transform.position,
            desiredPosition,
            ref currentFollowVelocity,
            followSmoothTime);
        
        Vector3 lookPoint = ballTarget.position + Vector3.up * lookHeightOffset;
        Quaternion desiredRotation = Quaternion.LookRotation(lookPoint - transform.position);
        transform.rotation = Quaternion.Slerp(
            transform.rotation,
            desiredRotation,
            lookSmoothSpeed * Time.deltaTime);
    }

    // Flipped = the camera turns around to look towards the other goal (Ronald's shots)
    public void SetViewFlipped(bool flipped)
    {
        currentOffset = flipped
            ? new Vector3(-followOffset.x, followOffset.y, -followOffset.z)
            : followOffset;

        SnapToTarget();
    }

    // Jumps straight to the new spot instead of sliding across the pitch
    private void SnapToTarget()
    {
        transform.position = ballTarget.position + currentOffset;
        Vector3 lookPoint = ballTarget.position + Vector3.up * lookHeightOffset;
        transform.rotation = Quaternion.LookRotation(lookPoint - transform.position);
        currentFollowVelocity = Vector3.zero;
    }
}