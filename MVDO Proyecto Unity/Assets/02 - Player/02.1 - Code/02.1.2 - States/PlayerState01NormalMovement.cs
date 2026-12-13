using UnityEngine;
using Lightbug.CharacterControllerPro.Core;
using Lightbug.Utilities;
using Lightbug.CharacterControllerPro.Implementation;
using OLDLightbug.CharacterControllerPro.Demo;

namespace Lightbug.CharacterControllerPro.Demo
{
    public class PlayerState01NormalMovement : CharacterState
    {
        //* Script Variables
        #region

        //State actions
        enum NormalAction
        {
            Idle,   //-- Idle, Neutral move
            Walk,   //-- Stick movement velocity 1
            Run,    //-- Stick movement velocity 2

            Fall,   //-- Airborne, Neutral move
            Jump,   //-- Jump

            Attack  //-- Player Attack
        }
        [SerializeField] [Space(5)] private NormalAction stateAction;

        //Reference to Controllers Scripts
        private PlayerController01Velocity velocityController;
        private PlayerController02Gravity gravityController;
        private PlayerController03Attacks attackController;
        private PlayerController05Interactions interactionController;

        //Reference to the State Parameters
        [Space(5)] public directionParameters directionParameters = new directionParameters();
        [Space(5)] public normalHorizontalParameters horizontalParameters = new normalHorizontalParameters();
        [Space(5)] public normalVerticalParameters verticalParameters = new normalVerticalParameters();

        //Direction Parameters
        protected Vector3 targetLookingDirection = default(Vector3);

        //Velocity Parameters
        protected bool wantToRun = false; //True if the player is running
        protected float targetPlanarSpeed = 0f; //Target object velocity
        protected PlayerController01Velocity.PlanarMovementProperties currentMotion = new PlayerController01Velocity.PlanarMovementProperties(); //Current acceleration/deceleration values calculated each frame
       
        //Jump Parameters
        protected bool groundedJumpAvailable = false; //True if the player can jump on the ground (Coyote time)
        protected int notGroundedJumpsLeft = 0; //Remaining air jumps
        protected Vector3 jumpDirection = default; //Direction of the jump
        bool preGroundedJumpFlag = false; //True if the player pressed jump before landing (Jump buffering)
        float jumpStartedTime; //Time since the jump started

        //Events to notify when a jump occurs
        public event System.Action OnJumpPerformed;
        public event System.Action<bool> OnGroundedJumpPerformed;
        public event System.Action<int> OnNotGroundedJumpPerformed;

        //Actions Parameters
        private bool playerCanAttack; //True if the player can attack
        private bool playerCanJump; //True if the player can jump
        private bool playerCanAirAction; //True if the player is in the air and is performing an action
        #endregion

        //* Enter and Exit Behaviour
        #region

        //Awake is called first
        protected override void Awake()
        {
            base.Awake();

            velocityController = GetComponent<PlayerController01Velocity>();
            gravityController = GetComponent<PlayerController02Gravity>();           
            attackController = GetComponent<PlayerController03Attacks>();
            interactionController = GetComponent<PlayerController05Interactions>();

            notGroundedJumpsLeft = gravityController.playerJump.maxPlayerJumps;
        }

        //Character Behavior for entering the State
        public override void EnterBehaviour(float dt, CharacterState fromState)
        {
            //Correct direction, surface and speed limit when entering the state
            targetLookingDirection = CharacterActor.Forward;
            CharacterActor.alwaysNotGrounded = false;
            targetPlanarSpeed = Mathf.Max(CharacterActor.PlanarVelocity.magnitude, horizontalParameters.walkSpeedLimit); 
            
            //Set Animator parameters
            CharacterActor.UseRootMotion = false; //Disables the root motion
            CharacterStateController.Animator.SetBool("StateInertia", false);
            CharacterStateController.Animator.SetBool("StateNormal", true);
            CharacterStateController.Animator.SetTrigger("ChangeToNormal");
        }

        //Conditions for exiting this State
        public override void CheckExitTransition()
        {
            //Change to Inertia Movement State if max velocity is reached or object interaction is detected
            if (horizontalParameters.maxNormalSpeedReach && CharacterActions.skate.Started || interactionController.objectInteraction)
            {
                CharacterStateController.EnqueueTransition<PlayerState02InertiaMovement>();
                horizontalParameters.maxNormalSpeedReach = false; interactionController.objectInteraction = false;
            }

            //Change to Fail State if player is Hit
            if (interactionController.playerHit)
            { CharacterStateController.EnqueueTransition<PlayerState05Fail>(); }
        }

        #endregion

        //* Update and Bridge functions
        #region

        //Update is called every frame
        public override void UpdateBehaviour(float dt)
        {
            HandleVariables();
            HandleActions(dt);
            HandleMovement(dt);
        }

        //Update the necessary variables
        protected virtual void HandleVariables()
        {
            //Velocity Controller update
            velocityController.playerSurface.playerInTheGround = CharacterActor.IsGrounded;
            
            //Enable actions
            playerCanAttack = CharacterActor.IsGrounded;
            playerCanJump = !attackController.playerIsAttacking;
            playerCanAirAction = (stateAction == NormalAction.Jump);
        }

        //Calls logic of the functions
        protected virtual void HandleActions(float dt) 
        { 
            ResolveStateAction();
            ResolveCombatAction();
        }
        protected virtual void HandleMovement(float dt)
        {
            HandleLookingDirection(dt);
            ProcessVerticalMovement(dt);
            ProcessPlanarMovement(dt);
        }

        #endregion
        
        //* State Action Code
        #region

        void ResolveStateAction()
        {
            //Falling [No Input in the air]
            if (!playerCanAirAction)
            { stateAction = NormalAction.Fall; }

            //Actions in the ground 
            if (!CharacterActor.IsGrounded) return;

            //Jump [Flag true + Input]
            if (playerCanJump && CharacterActions.jump.value)
            { stateAction = NormalAction.Jump; return; }

            //Attack [Flag true]
            if (attackController.playerIsAttacking )
            { stateAction = NormalAction.Attack; return;}

            //Run [Flag true + Input]
            if (CharacterActions.movement.Detected && CharacterActions.run.value)
            { stateAction = NormalAction.Run; return; }

            //Walk [Input]
            if (CharacterActions.movement.Detected)
            { stateAction = NormalAction.Walk; return; }

            //Character in Idle [No Input]
            stateAction = NormalAction.Idle;
        }
        void ResolveCombatAction()
        {
            //If flag true and input detected call the attack function
            if(playerCanAttack)
            { attackController.PlayAttackGround(CharacterActions); }
        }

        #endregion

        //* Rotation Movement Code
        #region

        //Handle character rotation
        void HandleLookingDirection(float dt)
        {
            if (attackController.playerIsAttacking) { return; }

            //Controls the direction depending of the Looking Direction Mode variable
            switch (directionParameters.lookingDirectionMode)
            {
                //If Looking Direction Mode is Movement
                case directionParameters.LookingDirectionMode.Movement:
                    switch (CharacterActor.CurrentState)
                    {
                        case CharacterActorState.NotGrounded: SetTargetLookingDirection(directionParameters.notGroundedLookingDirectionMode); break;
                        case CharacterActorState.StableGrounded: SetTargetLookingDirection(directionParameters.stableGroundedLookingDirectionMode); break;
                        case CharacterActorState.UnstableGrounded: SetTargetLookingDirection(directionParameters.unstableGroundedLookingDirectionMode); break;
                    }
                    break;

                //If Looking Direction Mode is External Reference
                case directionParameters.LookingDirectionMode.ExternalReference:
                    if (!CharacterActor.CharacterBody.Is2D) targetLookingDirection = CharacterStateController.MovementReferenceForward; break;

                //If Looking Direction Mode is Target
                case directionParameters.LookingDirectionMode.Target:
                    targetLookingDirection = (directionParameters.target.position - CharacterActor.Position);
                    targetLookingDirection.Normalize(); break;
            }

            //Calculates the rotation and interpolates it smoothly
            Quaternion targetDeltaRotation = Quaternion.FromToRotation(CharacterActor.Forward, targetLookingDirection);
            Quaternion currentDeltaRotation = Quaternion.Slerp(Quaternion.identity, targetDeltaRotation, directionParameters.groundRotationSpeed * dt);

            //Apply rotation depending if character is 2D or 3D
            if (CharacterActor.CharacterBody.Is2D) CharacterActor.SetYaw(targetLookingDirection);
            else CharacterActor.SetYaw(currentDeltaRotation * CharacterActor.Forward);
        }

        //Only if LookingDirectionMode is Movement. Decide whether to look at the input or the speed
        void SetTargetLookingDirection(directionParameters.LookingDirectionMovementSource lookingDirectionMode)
        {
            //If looking direction mode is Input
            if (lookingDirectionMode == directionParameters.LookingDirectionMovementSource.Input)
            {
                //If the player is giving a direction, we look in that direction. If not, we continue looking forward
                if (CharacterStateController.InputMovementReference != Vector3.zero) targetLookingDirection = CharacterStateController.InputMovementReference;
                else targetLookingDirection = CharacterActor.Forward;
            }
            else //If looking direction mode is Velocity
            {
                //If the player is moving in a direction, we look in that direction. If not, we continue looking forward
                if (CharacterActor.PlanarVelocity != Vector3.zero) targetLookingDirection = Vector3.ProjectOnPlane(CharacterActor.PlanarVelocity, CharacterActor.Up);
                else targetLookingDirection = CharacterActor.Forward;
            }
        }

        #endregion

        //* Horizontal Movement Code
        #region

        //Character Horizontal movement core
        protected virtual void ProcessPlanarMovement(float dt)
        {
            if (attackController.playerIsAttacking)
            {CharacterActor.PlanarVelocity = Vector3.zero; return;}

            velocityController.currentPlayerSpeed = CharacterActor.PlanarVelocity.magnitude;

            //If a Materia Controller script exists, it multiplies the speed according to the surface material
            float speedMultiplier = velocityController.surfaceDetection.materialController != null ? velocityController.surfaceDetection.materialController.CurrentSurface.speedMultiplier 
            * velocityController.surfaceDetection.materialController.CurrentVolume.speedMultiplier : 1f;

            //Calculates whether the player input justifies accelerating or we should slow down
            bool needToAccelerate = CustomUtilities.Multiply(CharacterStateController.InputMovementReference, targetPlanarSpeed).sqrMagnitude >= CharacterActor.PlanarVelocity.sqrMagnitude;

            //Movement velocity variable
            Vector3 targetPlanarVelocity = default;

            //Change behavior depending on surface state
            switch (CharacterActor.CurrentState)
            {
                //If object is not in the ground and was just coming from the ground, adjust currentPlanarSpeedLimit so that it doesnt lose speed
                case CharacterActorState.NotGrounded:
                    if (CharacterActor.WasGrounded)  
                    targetPlanarSpeed = Mathf.Max(CharacterActor.PlanarVelocity.magnitude, horizontalParameters.walkSpeedLimit);
                    targetPlanarVelocity = CustomUtilities.Multiply(CharacterStateController.InputMovementReference, speedMultiplier, targetPlanarSpeed);
                    break;

                //If object is in the surface and holding run adjust currentPlanarSpeedLimit smoothly, making a transition between walking and running
                case CharacterActorState.StableGrounded:
                    wantToRun = CharacterActions.run.value;

                    float targetSpeedLimit = wantToRun ? horizontalParameters.runSpeedLimit : horizontalParameters.walkSpeedLimit;
                    targetPlanarSpeed = Mathf.MoveTowards(targetPlanarSpeed, targetSpeedLimit, 1f * dt );

                    targetPlanarVelocity = CustomUtilities.Multiply(CharacterStateController.InputMovementReference, speedMultiplier, targetPlanarSpeed);
                    break;

                //If object is in unstable surface, walkSpeedLimit is always used to calculate the target speed
                case CharacterActorState.UnstableGrounded:
                    targetPlanarSpeed = horizontalParameters.walkSpeedLimit;
                    targetPlanarVelocity = CustomUtilities.Multiply(CharacterStateController.InputMovementReference, speedMultiplier, targetPlanarSpeed);
                    break;
            }

            //Update acceleration and deceleration values
            SetMotionValues(targetPlanarVelocity);

            //If we need to accelerate, we use currentMotion.acceleration, if we need to decelerate, we use currentMotion.deceleration
            float acceleration = needToAccelerate ? currentMotion.currentAcceleration : currentMotion.currentDeceleration;

            //It moves the object from the current speed to the target speed smoothly
            CharacterActor.PlanarVelocity = Vector3.MoveTowards( CharacterActor.PlanarVelocity, targetPlanarVelocity, acceleration * dt );

            //Checks if the speed almost reached runSpeedLimit to activate maxVelocityReach
            horizontalParameters.maxNormalSpeedReach = CharacterActor.PlanarVelocity.magnitude >= horizontalParameters.runSpeedLimit - 0.1f;
        }

        //Acceleration and deceleration settings
        void SetMotionValues(Vector3 targetPlanarVelocity)
        {
            //Calculate the angle in degrees
            float angleCurrentTargetVelocity = Vector3.Angle(CharacterActor.PlanarVelocity, targetPlanarVelocity);

            //Each surface state has its own speed curve
            switch (CharacterActor.CurrentState)
            {
                //On stable ground high acceleration and brakes immediately
                case CharacterActorState.StableGrounded:
                    currentMotion.currentAcceleration = velocityController.playerAcceleration.stableGroundedAcceleration;
                    currentMotion.currentDeceleration = velocityController.playerAcceleration.stableGroundedDeceleration;
                    break;

                //On unstable ground less acceleration and brakes immediately
                case CharacterActorState.UnstableGrounded:
                    currentMotion.currentAcceleration = velocityController.playerAcceleration.unstableGroundedAcceleration;
                    currentMotion.currentDeceleration = velocityController.playerAcceleration.unstableGroundedDeceleration;
                    break;

                //In the air limited acceleration and cant break
                case CharacterActorState.NotGrounded:
                    currentMotion.currentAcceleration = velocityController.playerAcceleration.notGroundedAcceleration;
                    currentMotion.currentDeceleration = velocityController.playerAcceleration.notGroundedDeceleration;
                    break;
            }

            //If the object has materialController
            if (velocityController.surfaceDetection.materialController != null)
            {
                //modifies the speed according to the surface material
                if (CharacterActor.IsGrounded)
                {
                    currentMotion.currentAcceleration *= velocityController.surfaceDetection.materialController.CurrentSurface.accelerationMultiplier * velocityController.surfaceDetection.materialController.CurrentVolume.accelerationMultiplier;
                    currentMotion.currentDeceleration *= velocityController.surfaceDetection.materialController.CurrentSurface.decelerationMultiplier * velocityController.surfaceDetection.materialController.CurrentVolume.decelerationMultiplier;
                }
                else
                {
                    currentMotion.currentAcceleration *= velocityController.surfaceDetection.materialController.CurrentVolume.accelerationMultiplier;
                    currentMotion.currentDeceleration *= velocityController.surfaceDetection.materialController.CurrentVolume.decelerationMultiplier;
                }
            }
        }

        #endregion

        //* Vertical Movement Code
        #region
        void ProcessVerticalMovement(float dt)
        {
            gravityController.ApplyBasicGravity(dt);
            ProcessJump(dt);
        }
        
        //Main jump logic
        protected virtual void ProcessJump(float dt)
        {
            //If character is on the ground
            if (CharacterActor.IsGrounded)
            {
                //Reset the amount of available jumps
                if (CharacterActor.IsStable) //(verticalParameters.canJumpOnUnstableGround || CharacterActor.IsStable)
                {
                    notGroundedJumpsLeft = gravityController.playerJump.maxPlayerJumps;
                    groundedJumpAvailable = true;
                }

                //Coyote time code (jump post-ground)
                if (CharacterActions.jump.Started && groundedJumpAvailable && playerCanJump)
                {
                    Jump();
                    groundedJumpAvailable = false;
                } //Jump buffering code (jump pre-ground)
                else if (preGroundedJumpFlag && playerCanJump && CharacterActions.jump.StartedElapsedTime <= gravityController.playerJump.preGroundedJumpTime)
                {
                    Jump();
                    groundedJumpAvailable = false;
                    preGroundedJumpFlag = false;
                }
            }
            else //If character is on the air
            {
                //
                if (CharacterActions.jump.Started && playerCanJump)
                {
                    //Coyote time code (jump post-ground)
                    if (groundedJumpAvailable && CharacterActor.NotGroundedTime <= gravityController.playerJump.postGroundedJumpTime)
                    {
                        Jump();
                        groundedJumpAvailable = false;
                    }
                    else //Air jump code
                    {
                        if (notGroundedJumpsLeft > 0)
                        {
                            Jump();
                            notGroundedJumpsLeft--;
                        }
                        else { preGroundedJumpFlag = true;}
                    }
                }

                //Calls jump cancellation function
                ProcessJumpCancellation();
            }
        }

        //Jump action logic function
        void Jump()
        {
            //Marks the jump time
            jumpStartedTime = Time.time;

            //Invoke events
            if (CharacterActor.IsGrounded) OnGroundedJumpPerformed?.Invoke(true);
            else OnNotGroundedJumpPerformed?.Invoke(notGroundedJumpsLeft);

            OnJumpPerformed?.Invoke();

            //Gets jump direction
            jumpDirection = GetJumpDirection();

            //Forces to exit the grounded state
            if (CharacterActor.IsGrounded) CharacterActor.ForceNotGrounded();

            //Manage jump clean velocity transition
            CharacterActor.Velocity -= Vector3.Project(CharacterActor.Velocity, jumpDirection);
            CharacterActor.Velocity += verticalParameters.normalJumpForce * jumpDirection;
        }

        //Determine the direction of the jump
        protected virtual Vector3 GetJumpDirection() => CharacterActor.Up;

        //Jump cancellation function
        bool ProcessJumpCancellation()
        {
            //Cancel conditions
            //if (!verticalParameters.cancelJumpOnRelease) return false;
            if (CharacterActions.jump.value) return false;
            if (CharacterActor.IsFalling) return false;

            //Checks jump time
            float JumpDuration = Time.time - jumpStartedTime;
            if (JumpDuration < verticalParameters.cancelJumpMinTime || JumpDuration > verticalParameters.cancelJumpMaxTime) return false;

            //Cancel jump speed
            Vector3 projectedJumpVelocity = Vector3.Project(CharacterActor.Velocity, jumpDirection);
            CharacterActor.Velocity -= (1f - verticalParameters.cancelJumpMultiplier) * projectedJumpVelocity;

            return true;
        }

        #endregion

        //* Update animator variables
        #region
        public override void PreCharacterSimulation(float dt)
        {
            if (!CharacterActor.IsAnimatorValid()) return;
            CharacterStateController.Animator.SetBool("Grounded", CharacterActor.IsGrounded);
            CharacterStateController.Animator.SetBool("Stable", CharacterActor.IsStable);
        }

        public override void PostCharacterSimulation(float dt)
        {
            if (!CharacterActor.IsAnimatorValid()) return;
            CharacterStateController.Animator.SetFloat("VerticalSpeed", CharacterActor.LocalVelocity.y);
            CharacterStateController.Animator.SetFloat("HorizontalSpeed", CharacterActor.PlanarVelocity.magnitude);
        }
        #endregion
    }
}