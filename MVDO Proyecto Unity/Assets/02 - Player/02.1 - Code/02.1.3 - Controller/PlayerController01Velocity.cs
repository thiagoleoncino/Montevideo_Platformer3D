using Lightbug.CharacterControllerPro.Core;
using Lightbug.CharacterControllerPro.Demo;
using UnityEngine;

public class PlayerController01Velocity : MonoBehaviour
{
    [Header("Control Properties")]
    public bool playerCanControl; //Indicates if the player is allowed to control the character
    public bool playerGivesInput; //Indicates whether the player is providing input

    [Space][Header("Current Velocity")] //Current player variables
    public float currentPlayerSpeed;
    [HideInInspector] public float desiredPlayerSpeed;
    [System.Serializable] public struct PlanarMovementProperties
    {
        [Tooltip("How fast the character increases its current velocity.")]
        public float currentAcceleration;

        [Tooltip("How fast the character reduces its current velocity.")]
        public float currentDeceleration;

        [Tooltip("How fast the character reduces its current velocity.")]
        public float currentAngleMultiplier;

        public PlanarMovementProperties(float acceleration, float deceleration, float angleAccelerationBoost)
        {
            this.currentAcceleration = acceleration;
            this.currentDeceleration = deceleration;
            this.currentAngleMultiplier = angleAccelerationBoost;
        }
    }
    public PlanarMovementProperties currentPlayerMotion; 

    [Space][Header("Velocity Parameters")] //Velocity Parameters reference
    public accelerationParameters playerAcceleration = new accelerationParameters();
    public surfaceParameters playerSurface = new surfaceParameters();
    
    //Surface Detection reference
    [HideInInspector] public PlayerScript04SurfaceDetection surfaceDetection;
    [HideInInspector] public PlayerController07Meters metersController;

    private void Awake()
    {
        surfaceDetection = GetComponentInChildren<PlayerScript04SurfaceDetection>();
        metersController = GetComponent<PlayerController07Meters>();
    }

    // Acceleration and Deceleration Function
    public void SetMotionValues(CharacterActor actor, Vector3 targetPlanarVelocity)
    {
        //Calculate the angle in degrees
        float angleCurrentTargetVelocity = Vector3.Angle(actor.PlanarVelocity, targetPlanarVelocity);

        //Each surface state has its own speed curve
        float angleMultiplier = 1f;

        //Acceleration and Deceleration depending on the surface
        switch (actor.CurrentState)
        {
            case CharacterActorState.StableGrounded:
                currentPlayerMotion.currentAcceleration = playerAcceleration.stableGroundedAcceleration;
                currentPlayerMotion.currentDeceleration = playerAcceleration.stableGroundedAcceleration;
                AnimationCurve angleCurve = playerAcceleration.flowAngleAcceleration;
                angleMultiplier = angleCurve.Evaluate(angleCurrentTargetVelocity);
                break;

            case CharacterActorState.UnstableGrounded:
                currentPlayerMotion.currentAcceleration = playerAcceleration.unstableGroundedAcceleration;
                currentPlayerMotion.currentDeceleration = playerAcceleration.unstableGroundedAcceleration;
                angleMultiplier = playerAcceleration.flowAngleAcceleration.Evaluate(angleCurrentTargetVelocity);

                break;

            case CharacterActorState.NotGrounded:
                currentPlayerMotion.currentAcceleration = playerAcceleration.notGroundedAcceleration;
                currentPlayerMotion.currentDeceleration = playerAcceleration.notGroundedDeceleration;
                angleMultiplier = 1f;

                break;
        }

        //If the object has materialController
        if (surfaceDetection.materialController != null)
        {
            //modifies the speed according to the surface material
            if (actor.IsGrounded)
            {
                currentPlayerMotion.currentAcceleration *= surfaceDetection.materialController.CurrentSurface.accelerationMultiplier * surfaceDetection.materialController.CurrentVolume.accelerationMultiplier;
                currentPlayerMotion.currentDeceleration *= surfaceDetection.materialController.CurrentSurface.decelerationMultiplier * surfaceDetection.materialController.CurrentVolume.decelerationMultiplier;
            }
            else
            {
                currentPlayerMotion.currentAcceleration *= surfaceDetection.materialController.CurrentVolume.accelerationMultiplier;
                currentPlayerMotion.currentDeceleration *= surfaceDetection.materialController.CurrentVolume.decelerationMultiplier;
            }
        }

        //Speed transition influence
        float transitionMultiplier = targetPlanarVelocity.sqrMagnitude > actor.PlanarVelocity.sqrMagnitude ? playerAcceleration.speedTransitionRateUp : playerAcceleration.speedTransitionRateDown;
        currentPlayerMotion.currentAcceleration *= transitionMultiplier;

        //Final angle multiplier
        currentPlayerMotion.currentAngleMultiplier = angleMultiplier;
    }

    //Geometry Velocity Modifier Function
    public float GetGeometrySpeed(Vector3 movementDirection, Vector3 groundNormal, float dt)
    {
        Vector3 downhillDirection = Vector3.ProjectOnPlane(Vector3.down, groundNormal).normalized;

        float slopeFactor = Vector3.Dot(movementDirection, downhillDirection);

        if (slopeFactor > 0f) { return slopeFactor * playerSurface.slopeAccelerationDown * dt; }
        if (slopeFactor < 0f) { return -Mathf.Abs(slopeFactor) * playerSurface.slopeAccelerationUp * dt; }
        return 0f;
    }

    //Add trubo Function
    public void AddTurbo(CharacterActor actor, bool turboInput)
    {
        if (!turboInput || metersController.currentTurboAmount <= 5) return;

        if(actor.IsGrounded)
        { desiredPlayerSpeed = playerAcceleration.turboSpeed; }
        else if (!actor.IsGrounded)
        { AddMiniTurbo(actor, playerAcceleration.turboSpeed);}

        metersController.currentTurboAmount -= 1f;
    }
    
    //Add Turbo Function
    public void AddMiniTurbo(CharacterActor actor, float boostAmount)
    {
        Debug.Log("MiniTurbo!");

        //Direction on the ground plane
        Vector3 boostDirection = Vector3.ProjectOnPlane(actor.Forward, actor.Up).normalized;

        //If the player is already moving, use their actual direction
        if (actor.PlanarVelocity.sqrMagnitude > 0.01f)
        { boostDirection = actor.PlanarVelocity.normalized; }

        //Apply momentum
        actor.PlanarVelocity += boostDirection * boostAmount;

        if (actor.PlanarVelocity.magnitude > playerAcceleration.maxSpeedLimit)
        { actor.PlanarVelocity = actor.PlanarVelocity.normalized * playerAcceleration.maxSpeedLimit; }

        //Sync internal speed variable
        currentPlayerSpeed = actor.PlanarVelocity.magnitude;
    }

    //Clamp (Velocity max/min limits) Function
    public float VelocityLimits() 
    { return Mathf.Clamp(desiredPlayerSpeed, playerAcceleration.minSpeedLimit, playerAcceleration.maxSpeedLimit); }

    //Substepp Function
    public void ApplyVelocitySubstepped(CharacterActor actor, Vector3 targetVelocity, float acceleration, float dt)
    {
        float speed = targetVelocity.magnitude;
        int substeps = Mathf.Clamp(Mathf.CeilToInt((speed * dt) / playerAcceleration.maxStepDistance), 1, playerAcceleration.maxSubsteps);
        float subDt = dt / substeps;

        for (int i = 0; i < substeps; i++)
        { actor.PlanarVelocity = Vector3.MoveTowards(actor.PlanarVelocity, targetVelocity, acceleration * subDt); }
    }

}