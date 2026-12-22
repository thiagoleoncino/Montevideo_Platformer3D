using UnityEngine;
using Lightbug.Utilities;
using Lightbug.CharacterControllerPro.Core;

namespace Lightbug.CharacterControllerPro.Demo
{
    //Velocity Parameters
    [System.Serializable] public class accelerationParameters
    {
        [Header("Speed")]
        [Min(0f)] public float speedTransitionRateUp;
        [Min(0f)] public float speedTransitionRateDown;
        [Min(0f)] public float speedTransitionBreak;

        [Space(5)] [Header("Turbo")]
        [Min(0f)] public float turboSpeed;
        [Min(0f)] public float miniTurboSpeed;

        [Space(5)] [Header("Limits")]
        [Min(0f)] public float minSpeedLimit;
        [Min(0f)] public float maxSpeedLimit;

        [Header("Velocity In Stable Ground")]
        [Min(0f)] public float stableGroundedAcceleration = 50f; //how fast accelerates on stable ground
        [Min(0f)] public float stableGroundedDeceleration = 40f; //how fast decelerates on stable ground
        [Header("Velocity In Unstable Ground")]
        [Min(0f)] public float unstableGroundedAcceleration = 10f; //how fast accelerates on unstable ground
        [Min(0f)] public float unstableGroundedDeceleration = 2f; //how fast decelerates on unstable ground
        [Header("Velocity In the Air")]
        [Min(0f)] public float notGroundedAcceleration = 20f; //how much control the player has in the air
        [Min(0f)] public float notGroundedDeceleration = 5f; //how fast it decelerates in the air

        [Header("Velocity Curves")]
        public AnimationCurve flowAngleAcceleration = AnimationCurve.EaseInOut(0f, 1f, 180f, 2f);
        //public AnimationCurve driftAngleAcceleration = AnimationCurve.EaseInOut(0f, 1f, 180f, 2f);

        [Header("Substepping")]
        [Min(0f)] public float maxStepDistance = 0.25f;
        [Min(0f)] public int maxSubsteps = 6;
    }
    [System.Serializable] public class surfaceParameters
    {
        [Space(1)] [Header("Surface and Material")]
        public bool playerInTheGround; //True if player is in a surface
        [Min(0f)] public float speedMaterialMultiplier; //Multiplier given by the material

        [Space(1)][Header("Slope Multiplier")]
        [Min(0f)] public float slopeAccelerationUp;
        [Min(0f)] public float slopeAccelerationDown;
        [Tooltip("Determines the minimum speed required for the character to maintain control on steep slopes")]
        [Min(0f)] public float slopeMinimumVelocity;
        [Tooltip("Determine at what angle a slope is considered steep")]
        [Min(0f)] public float slopeMaximumaAngle;
    }

    //Gravity Parameters
    [System.Serializable] public class gravityParameters
    {
        //Jump force and gravity of the player, autocalculates values with jumpApexHeight and jumpApexDuration
        [Min(0f)] public float gravityForce;
        [Min(0f)] public float jumpForce;
    }
    [System.Serializable] public class jumpParameters
    {
        [Space(5)] [Header("Jumps")]
        [Tooltip("Number of jumps available for the character")]
        [Min(0f)] public int maxPlayerJumps;
        [Tooltip("The time to allow a jump to be executed just before touching the ground.")]
        [Min(0f)] public float preGroundedJumpTime;
        [Tooltip("The time to allow a jump to be executed just after touching the ground.")] //Coyote time
        [Min(0f)] public float postGroundedJumpTime;
        
        [Space(5)] [Header("Jump Type")]
        public bool tapJumpInput;
        public bool holdJumpInput;
    }

    // Direction Parameters
    [System.Serializable]  public class directionParameters
    {

        [Header("Rotation properties")]
        public float groundRotationSpeed = 10f;
        public float airRotationSpeed;

        [Header("Target Direction")]
        public LookingDirectionMode lookingDirectionMode = LookingDirectionMode.Movement;

        [Condition("lookingDirectionMode", ConditionAttribute.ConditionType.IsEqualTo, ConditionAttribute.VisibilityType.Hidden, (int)LookingDirectionMode.Target)]
        [Space(5f)]
        public Transform target = null;

        [Space(5f)]
        [Condition("lookingDirectionMode", ConditionAttribute.ConditionType.IsEqualTo, ConditionAttribute.VisibilityType.Hidden, (int)LookingDirectionMode.Movement)]
        public LookingDirectionMovementSource stableGroundedLookingDirectionMode = LookingDirectionMovementSource.Input;

        [Condition("lookingDirectionMode", ConditionAttribute.ConditionType.IsEqualTo, ConditionAttribute.VisibilityType.Hidden, (int)LookingDirectionMode.Movement)]
        public LookingDirectionMovementSource unstableGroundedLookingDirectionMode = LookingDirectionMovementSource.Velocity;

        [Condition("lookingDirectionMode", ConditionAttribute.ConditionType.IsEqualTo, ConditionAttribute.VisibilityType.Hidden, (int)LookingDirectionMode.Movement)]
        public LookingDirectionMovementSource notGroundedLookingDirectionMode = LookingDirectionMovementSource.Input;

        public enum LookingDirectionMode
        {
            Movement,
            Target,
            ExternalReference
        }

        public enum LookingDirectionMovementSource
        {
            Velocity,
            Input
        }

    }

    //State: Normal Parameters
    [System.Serializable] public class normalHorizontalParameters
    {
        [Space(5)]
        [Min(0f)] public float walkSpeedLimit;
        [Min(0f)] public float runSpeedLimit;
        public bool maxNormalSpeedReach;
    }
    [System.Serializable]  public class normalVerticalParameters
    {
        [Space(5)]
        [Min(0f)] public float normalJumpForce;
        [Space(5)]
        public float cancelJumpMultiplier = 0.5f; //"How much the vertical velocity is reduced when canceling the jump (0 = no effect , 1 = zero velocity)."
        public float cancelJumpMinTime = 0.1f; //"When canceling the jump , if the jump time is less than this value nothing is going to happen."
        public float cancelJumpMaxTime = 0.3f; //"When canceling the jump, if the jump time is less than this value the velocity will be affected."
    }

    //State: Flow Parameters
    [System.Serializable] public class flowHorizontalParameters
    {
        [Header("Up Properties")]
        public Vector3 currentGroundNormal = Vector3.up;
        [HideInInspector] public Vector3 lastGroundNormal = Vector3.up;
        public float stickToGroundForce = 15f;

        [Space] [Header("Speed Variables")]
        public float baseSpeed;
        public float chargeSpeed;

        [Space] [Header("Horizontal Actions")]
        public bool playerIsBoosting;
        public bool playerIsCharging;
        public bool playerIsBreaking;
        public bool exitingToHalfPipe;
    }
    [System.Serializable]  public class flowVerticalParameters
    {
        [Header("Bool Properties")]
        public bool playerCanJump = false;
        public bool wasGroundedLastFrame;
        public bool justLanded;
        [Space(5)] [Header("Jump Force")]
        [Min(0f)] public float tapJumpForce;
        [Space]
        [Min(0f)] public float chargeJumpMinForce;
        [Min(0f)] public float chargeJumpMaxForce;
        [Min(1f)] public float actualChargeJumpForce;

        [Space(5)] [Header("Rebound Force")]
        [Tooltip("The amount of force that applies bouncing off object")] public float reboundJumpForce;
        [Tooltip("The amount of force that applies jumping on ramps")] public float jumpRampForce = 7f;
    }
    
    //State: Half Pipe
    [System.Serializable] public class halfPipeParameters
    {
        [Header("Transfer")]
        public bool playerIsRealigning;
        [Tooltip("The point from which an exit jump is considered vertical")]
        public float verticalExitThreshold = 0.75f;
        public float transferRotationSpeed = 1.5f; //Speed of the character at the transfer

        [Header("Rebound")]
        public float reboundForce;
    }

    //State: Balance
    [System.Serializable] public class balanceParameters
    {
        [Header("Balance Movement")]
        public float balanceSpeedMovement;
        public float balanceMinSpeedMovement;
        
        [Space(5)] [Header("Balance Point")]
        public float playerActualBalancePoint;
        public float maxBalancePointValue; 
    }

}