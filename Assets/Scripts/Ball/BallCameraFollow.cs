using UnityEngine;

public class BallCameraFollow : MonoBehaviour
{
    [SerializeField] private Transform ballTarget;
    [SerializeField] private Vector3 followOffset = new Vector3(0f, 2.5f, 6f);
    [SerializeField] private float lookHeightOffset = 1f;
    [SerializeField] private float followSmoothTime = 0.15f;
    [SerializeField] private float lookSmoothSpeed = 10f;

    private Vector3 currentFollowVelocity;

    private void LateUpdate()
    {
        Vector3 desiredPosition = ballTarget.position + followOffset;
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
}
