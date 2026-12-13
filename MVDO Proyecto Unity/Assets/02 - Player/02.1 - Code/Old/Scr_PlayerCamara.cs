using Cinemachine;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Interactions;

public class Scr_PlayerCamara : MonoBehaviour
{
    [Header("References")]
    public CinemachineVirtualCamera vcam;
    public Transform cameraTransform;
    public Transform playerTransform;

    [Header("Rotation Settings")]
    public float followRotationSpeed = 6f;

    private Quaternion targetRotation;

    private void Start()
    {
        if (cameraTransform == null)
            cameraTransform = vcam.transform;

        targetRotation = cameraTransform.rotation;
    }
    private void Update()
    {
        FollowObjectForward(playerTransform);

        cameraTransform.rotation = Quaternion.Lerp(
            cameraTransform.rotation,
            targetRotation,
            Time.deltaTime * followRotationSpeed
        );
    }

    private void FollowObjectForward(Transform target)
    {
        if (target == null) return;

        Vector3 forward = target.forward;
        forward.y = 0f; // solo rotación horizontal

        if (forward.sqrMagnitude < 0.001f)
            return;

        targetRotation = Quaternion.LookRotation(forward);
    }
}