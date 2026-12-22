using Lightbug.CharacterControllerPro.Core;
using Lightbug.CharacterControllerPro.Implementation;
using UnityEngine;

namespace Lightbug.CharacterControllerPro.Demo
{
    public class PlayerState02InertiaMovement : CharacterState
    {
        //Script Variables
        #region

        //Action States
        enum InertiaAction
        {
            Neutral,    //-- Idle, Neutral move
            Skate,      //-- Stick movement

            Fall,       //-- Airborne, Neutral air move
            TapJump,    //-- Tap jump
            Charging,   //-- Charging Jump
            ChargeJump, //-- Charge Jump

            Break,      //-- Breaking
        }
        [SerializeField]
        [Space(5)] private InertiaAction stateAction;

        //Reference to the Player Script
        private PlayerController01Velocity velocityController;
        private PlayerController02Gravity gravityController;
        private PlayerController03Attacks attackController;
        private PlayerController04Tricks trickController;
        private PlayerController05Interactions interactionController;

        //Reference to the Player State Variables
        [Space(5)] public directionParameters directionParameters = new directionParameters();
        [Space(5)] public flowHorizontalParameters flowHorizontalParameters = new flowHorizontalParameters();
        [Space(5)] public flowVerticalParameters flowVerticalParameters = new flowVerticalParameters();

        //Direction Variables
        protected Vector3 targetLookingDirection = default(Vector3); //Player looking direction             
        private float playerSide; //Player Side
        //private float baseRotation;
        private bool playerAirAction;
        [Space(5)]

        //Velocity handeling
        private bool breakInputReady = false;
        //private bool halfpipeAirExitPerformed = false;
        Vector3 airbornePlanarVelocity;

        //Jump Variables
        public event System.Action OnJumpPerformed; //Jump Event
        public event System.Action<bool> OnGroundedJumpPerformed;
        public event System.Action<int> OnNotGroundedJumpPerformed;

        protected int playerJumpsLeft = 0;
        private float jumpStartedTime;
        private bool preGroundedJumpFlag = false;
        private Vector3 jumpDirection = default;
        Vector3 smoothGroundNormal = Vector3.up;
        private bool canDynamicUpUpdate = true;
        private bool lockChargeJump;

        //private bool launchedBySpring;
        #endregion

        //Subscriptions to events or objects
        #region

        //Awake is called first
        protected override void Awake()
        {
            base.Awake();
            velocityController = GetComponent<PlayerController01Velocity>();
            gravityController = GetComponent<PlayerController02Gravity>();
            gravityController.Initialize(CharacterActor, velocityController.surfaceDetection.materialController);
            attackController = GetComponent<PlayerController03Attacks>();
            trickController = GetComponent<PlayerController04Tricks>();
            interactionController = GetComponent<PlayerController05Interactions>();

            playerJumpsLeft = gravityController.playerJump.maxPlayerJumps;
            //baseRotation = directionParameters.groundRotationSpeed;
        }

        //Handle character teleportation and resets the direction is looking
        private void OnEnable() { CharacterActor.OnTeleport += OnTeleport; }
        private void OnDisable() { CharacterActor.OnTeleport -= OnTeleport; }
        void OnTeleport(Vector3 position, Quaternion rotation) { targetLookingDirection = CharacterActor.Forward; }

        #endregion

        //Enter and Exit State
        #region

        //Character Behaviour for entering the State
        public override void EnterBehaviour(float dt, CharacterState fromState)
        {
            //Correct direction and surface detection when enetering the state
            targetLookingDirection = CharacterActor.Forward;
            CharacterActor.alwaysNotGrounded = false;

            //Ensures horizontal speed limit is the current one and disables the root motion
            velocityController.desiredPlayerSpeed = Mathf.Max(CharacterActor.PlanarVelocity.magnitude, velocityController.playerAcceleration.minSpeedLimit);
            CharacterActor.UseRootMotion = false;

            //Checks for the realase of the transition button
            breakInputReady = false;

            CharacterStateController.Animator.SetBool("StateNormal", false);
            CharacterStateController.Animator.SetBool("StateInertia", true);
            CharacterStateController.Animator.SetTrigger("ChangeToInertia");

            //Entering to the state Half Pipe - Spring
            velocityController.surfaceDetection.halfPipeTrayectory = null;
            //halfpipeAirExitPerformed = false;
            flowHorizontalParameters.exitingToHalfPipe = false;
        }
        public override void ExitBehaviour(float dt, CharacterState fromState)
        { 
            trickController.failTrick = false;
            trickController.playerIsTricking = false;
        }

        //Conditions for exiting this State
        public override void CheckExitTransition()
        {
            //Breaking. Change to Normal Movement
            if (CharacterActor.IsGrounded && CharacterActions.skate.value && velocityController.currentPlayerSpeed < 1)
            { CharacterStateController.EnqueueTransition<PlayerState01NormalMovement>(); }

            if (flowHorizontalParameters.exitingToHalfPipe)
            {CharacterStateController.EnqueueTransition<PlayerState03HalfPipe>();}

            //Interacting with Rail. Change to Rail Movement
            if (interactionController.railDetected && CharacterActions.interaction.value)
            { CharacterStateController.EnqueueTransition<PlayerState04BalanceMovement>(); }

            //Change to Fail State if player is Hit
            if (interactionController.playerHit || trickController.failTrick)
            { CharacterStateController.EnqueueTransition<PlayerState05Fail>();}
            
        }

        #endregion

        //Update and Bridge functions
        #region

        //Update is called every frame
        public override void UpdateBehaviour(float dt)
        {
            HandleVariables();
            HandleActions(dt);
            HandleDirection(dt);
            HandleVelocity(dt);
        }

        //Update the nessesary variables
        protected virtual void HandleVariables()
        {
            flowVerticalParameters.justLanded = CharacterActor.IsGrounded && !flowVerticalParameters.wasGroundedLastFrame;
            UpdateDynamicUpPermission();

            if (CharacterActor.IsGrounded)
            {
                velocityController.playerSurface.playerInTheGround = true;
                flowHorizontalParameters.playerIsCharging = stateAction == InertiaAction.Charging;
                //halfpipeAirExitPerformed = false;
                //flowVerticalParameters.verticalAirExitPerformed = false;
            }
            else
            {
                playerAirAction = (stateAction == InertiaAction.TapJump || stateAction == InertiaAction.ChargeJump);
                velocityController.playerSurface.playerInTheGround = false;
                lockChargeJump = false;
            }

            flowHorizontalParameters.playerIsBreaking = stateAction == InertiaAction.Break;
            attackController.playerCanGroundAttack = (stateAction == InertiaAction.Neutral || stateAction == InertiaAction.Skate) && !trickController.playerIsTricking;
            attackController.playerCanAirAttack = (stateAction == InertiaAction.Fall || stateAction == InertiaAction.TapJump || stateAction == InertiaAction.ChargeJump) && !trickController.playerIsTricking;
            trickController.playerCanTrick = (stateAction == InertiaAction.Fall || stateAction == InertiaAction.TapJump || stateAction == InertiaAction.ChargeJump) && !attackController.playerIsAttacking;
            trickController.failTrick = trickController.playerIsTricking && CharacterActor.IsGrounded;

            if (!CharacterActions.skate.value) { breakInputReady = true; }

            //Geometry or Velocity Control
            velocityController.playerGivesInput = CharacterActions.movement.Detected;
            float slopeDot = Vector3.Dot(flowHorizontalParameters.currentGroundNormal, Vector3.up);
            velocityController.playerCanControl = !(slopeDot < Mathf.Cos(velocityController.playerSurface.slopeMaximumaAngle * Mathf.Deg2Rad)
            && velocityController.currentPlayerSpeed <= velocityController.playerSurface.slopeMinimumVelocity);
        }

        //Calls logic of the funciotns
        protected virtual void HandleActions(float dt)
        { 
            ResolveAction(); ResolveCombatAction(); ResolveTrickAction(); ResolveInteraction();

            //Turbo 
            if (stateAction != InertiaAction.Break) {velocityController.AddTurbo(CharacterActor, CharacterActions.turbo.value);}
            //Mini Turbo
            //if (CharacterActions.interaction.Started) { velocityController.AddMiniTurbo(CharacterActor, velocityController.playerAcceleration.miniTurboSpeed); }

        }
        protected virtual void HandleDirection(float dt)
        { HandleLookingDirection(dt); }
        protected virtual void HandleVelocity(float dt)
        { 
            ProcessVerticalMovement(dt); 
            ProcessPlanarMovement(dt); 
            //AirborneVelocity();
            DetectAirExit();
        }

        void ProcessVerticalMovement(float dt)
        {
            gravityController.ApplyInertiaGravity(flowHorizontalParameters.stickToGroundForce, flowHorizontalParameters.currentGroundNormal, dt);
            ProcessJump(dt);
        }

        #endregion

        //State Actions Code 
        #region
        void ResolveAction()
        {
            //Pipe Jump [Object Interaction]
            //if (halfpipeAirExitPerformed)
            //{ stateAction = InertiaAction.PipeJump; return; }

            //Falling [No Input]
            if (!playerAirAction)
            { stateAction = InertiaAction.Fall; }

            //Actions in the ground 
            if (!CharacterActor.IsGrounded) return;

            //Charge Jump  [Previous action + Realase Input]
            if (flowHorizontalParameters.playerIsCharging && CharacterActions.jump.Canceled)
            { stateAction = InertiaAction.ChargeJump; flowHorizontalParameters.playerIsCharging = false; return; }

            //Break [Block is lifted + Input is pressed]
            if (breakInputReady && CharacterActions.skate.value)
            { stateAction = InertiaAction.Break; return; }

            //Charging Jump [Input is pressed)
            if (gravityController.playerJump.holdJumpInput || lockChargeJump)
            { stateAction = InertiaAction.Charging; return; }

            //Tap Jump [Input]
            if (gravityController.playerJump.tapJumpInput)
            { stateAction = InertiaAction.TapJump; return; }

            //If we move the Stick [Input]
            if (CharacterActions.movement.Detected)
            { stateAction = InertiaAction.Skate; return; }

            //Character in Idle [No Input]
            stateAction = InertiaAction.Neutral;
        }
        void ResolveCombatAction()
        {
            if (attackController.playerCanGroundAttack && CharacterActor.IsGrounded)
            { attackController.PlayAttackGround(CharacterActions); }

            if (attackController.playerCanAirAttack)
            { attackController.PlayAttackAir(CharacterActions, CharacterActor.IsGrounded); }

            if (attackController.playerIsAttacking && attackController.successAttack)
            {

                //This should happend only once
                if (attackController.canGroundRebound && CharacterActor.IsGrounded)
                {
                    Debug.Log("Ataque terrestre");
                    velocityController.AddMiniTurbo(CharacterActor, velocityController.playerAcceleration.miniTurboSpeed);
                    attackController.canGroundRebound = false;
                    //Miniturbo function
                }

                //Object Rebound
                if (attackController.canAirRebound && !CharacterActor.IsGrounded)
                {
                    Debug.Log("Ataque Aereo");
                    Jump(flowVerticalParameters.reboundJumpForce);
                    attackController.canAirRebound = false;
                    attackController.EndAttack();
                }

            }

        }
        void ResolveTrickAction()
        {
            //if (flowActionsParameters.playerCanTrick)
            //{ actionController.PlayAttackGround(CharacterActions); }
        }
        void ResolveInteraction()
        {
            velocityController.desiredPlayerSpeed = interactionController.DashPadInteraction(velocityController.desiredPlayerSpeed, CharacterActor);
            interactionController.SpringInteraction(CharacterActor);
        }
        #endregion

        //Direction Movement Code
        #region
        void HandleLookingDirection(float dt)
        {
            if (!CharacterActor.IsGrounded) { AirDirection(dt); return; }
            if (CharacterActor.IsGrounded) { GroundDirection(dt); return; }
        }
        
        //!HERE HALF PIPE -------------
        void DetectAirExit()
        {
            if (flowVerticalParameters.wasGroundedLastFrame && !CharacterActor.IsGrounded)
            {
                bool isGoingUp = Vector3.Dot(CharacterActor.Velocity, CharacterActor.Up) > 0.1f;
                bool enoughSpeed = CharacterActor.PlanarVelocity.magnitude > 8f;
                bool validHalfPipe = velocityController.surfaceDetection.halfPipeTrayectory != null;

                if (isGoingUp && enoughSpeed && validHalfPipe)
                {flowHorizontalParameters.exitingToHalfPipe = true;}
            }

            flowVerticalParameters.wasGroundedLastFrame = CharacterActor.IsGrounded;
        }

        //Direction in the Ground
        void GroundDirection(float dt)
        {
            //Update Up function
            UpdateDynamicUp(dt);

            //Choose where to look according to the settings (Looking Direction Mode)
            switch (directionParameters.lookingDirectionMode)
            {
                case directionParameters.LookingDirectionMode.Movement:

                    switch (CharacterActor.CurrentState)
                    {
                        case CharacterActorState.NotGrounded:
                            SetTargetLookingDirection(directionParameters.notGroundedLookingDirectionMode); break;

                        case CharacterActorState.StableGrounded:
                            SetTargetLookingDirection(directionParameters.stableGroundedLookingDirectionMode); break;

                        case CharacterActorState.UnstableGrounded:
                            SetTargetLookingDirection(directionParameters.unstableGroundedLookingDirectionMode); break;
                    }
                    break;

                case directionParameters.LookingDirectionMode.ExternalReference:
                    if (!CharacterActor.CharacterBody.Is2D) { targetLookingDirection = CharacterStateController.MovementReferenceForward; } break;

                case directionParameters.LookingDirectionMode.Target:
                    targetLookingDirection = (directionParameters.target.position - CharacterActor.Position).normalized; break;
            }

            //Smooth rotation (Inertia)
            Quaternion targetDeltaRotation = Quaternion.FromToRotation(CharacterActor.Forward, targetLookingDirection);
            Quaternion currentDeltaRotation = Quaternion.Slerp(Quaternion.identity, targetDeltaRotation, directionParameters.groundRotationSpeed * dt);

            Quaternion targetRotation = Quaternion.LookRotation(targetLookingDirection, CharacterActor.Up);

            float rotationTarget = getPlayerRotationValue();
            float getPlayerRotationValue()
            {
                switch (stateAction)
                {
                    case InertiaAction.Charging: return 0.45f;
                    default: return directionParameters.groundRotationSpeed;
                }
            }

            //Apply rotation
            if (velocityController.playerGivesInput && velocityController.playerCanControl)
            { // Rotación con inercia cuando el jugador controla
                Quaternion smoothRot = Quaternion.Slerp(CharacterActor.Rotation, targetRotation, rotationTarget * dt);
                CharacterActor.SetRotation(smoothRot * Vector3.forward, CharacterActor.Up);
            }
            else
            { // Alineación más rápida cuando solo seguimos la velocidad
                Quaternion alignRot = Quaternion.Slerp(CharacterActor.Rotation, targetRotation, 12f * dt);
                CharacterActor.SetRotation(alignRot * Vector3.forward, CharacterActor.Up);
            }

        }
        void UpdateDynamicUp(float dt)
        { 
            if (!canDynamicUpUpdate) return;

            Vector3 detectedNormal;
            //if (!velocityController.surfaceDetection.DetectSurfaceNormal(CharacterActor, velocityController.playerAcceleration.maxStepDistance, out detectedNormal)) return;
            if (!velocityController.surfaceDetection.DetectSurfaceNormal(CharacterActor, velocityController.playerAcceleration.maxStepDistance, out detectedNormal))
            {
                CharacterActor.Up = Vector3.up;
                smoothGroundNormal = Vector3.up;
                return;
            }

            smoothGroundNormal = Vector3.Slerp(smoothGroundNormal, detectedNormal, 12f * dt);
            flowHorizontalParameters.currentGroundNormal = smoothGroundNormal;
            flowHorizontalParameters.lastGroundNormal = smoothGroundNormal;
            CharacterActor.Up = smoothGroundNormal;
        }


        //Solves collideng into walls and traveling to them
        void UpdateDynamicUpPermission() 
        {
            if (!CharacterActor.IsGrounded) { canDynamicUpUpdate = false; return;}

            // Corret landing
            float slopeAngle = Vector3.Angle(CharacterActor.Up, CharacterActor.GroundContactNormal);
            canDynamicUpUpdate = slopeAngle <= velocityController.playerSurface.slopeMaximumaAngle;
        }

        //Direction in the Air
        void AirDirection(float dt)
        {
            //Changes the surface UP to the normal UP
            CharacterActor.Up = Vector3.Slerp(CharacterActor.Up,Vector3.up, 2f * dt);

            //Air direction handeling
            Vector3 planarVelocity = Vector3.ProjectOnPlane(CharacterActor.Velocity, CharacterActor.Up);
            if (planarVelocity.sqrMagnitude > 0.001f)
            {
                Vector3 forward = planarVelocity.normalized;
                Vector3 up = CharacterActor.Up;
                CharacterActor.SetRotation(forward, up);
            }
        }

        //Decide whether to look at the input or the speed
        void SetTargetLookingDirection(directionParameters.LookingDirectionMovementSource lookingDirectionMode)
        {
            // Siempre mirar hacia donde se viaja
            if (CharacterActor.PlanarVelocity.sqrMagnitude > 0.01f) { targetLookingDirection = CharacterActor.PlanarVelocity.normalized; }

            // Input-based look direction
            if (lookingDirectionMode == directionParameters.LookingDirectionMovementSource.Input)
            {
                if (CharacterStateController.InputMovementReference != Vector3.zero && velocityController.playerCanControl)
                { targetLookingDirection = CharacterStateController.InputMovementReference; return; }
            }

            // Velocity-based look direction
            if (CharacterActor.PlanarVelocity != Vector3.zero) { targetLookingDirection = Vector3.ProjectOnPlane(CharacterActor.PlanarVelocity, CharacterActor.Up); }
        }

        #endregion

        //Horizontal Movement Code
        #region

        //Character Horizontal movement core
        protected void ProcessPlanarMovement(float dt)
        {
            //Project the speed in the surface
            if (CharacterActor.IsGrounded && flowVerticalParameters.wasGroundedLastFrame && !flowVerticalParameters.justLanded) { CharacterActor.PlanarVelocity = Vector3.ProjectOnPlane(CharacterActor.PlanarVelocity, flowHorizontalParameters.currentGroundNormal); }

            //Update the current speed reference
            velocityController.currentPlayerSpeed = CharacterActor.PlanarVelocity.magnitude;

            //Decide the target speed
            Vector3 targetPlanarVelocity = default;

            //Get speed value depending on the action
            float speedTarget = getPlayerSpeedValue();
            float getPlayerSpeedValue()
            {
                switch (stateAction)
                {
                    case InertiaAction.Break: return 0f;
                    case InertiaAction.Charging: return flowHorizontalParameters.chargeSpeed;
                    case InertiaAction.Skate: return flowHorizontalParameters.baseSpeed;
                    case InertiaAction.Neutral: default: return velocityController.playerAcceleration.minSpeedLimit;
                }
            }

            // Ajustar velocidad hacia el objetivo
            float getPlayerSpeedTransitionRateDown()
            {
                if (stateAction == InertiaAction.Break) return velocityController.playerAcceleration.speedTransitionBreak;

                return velocityController.playerAcceleration.speedTransitionRateDown;
            }
            float transitionRate = speedTarget > velocityController.desiredPlayerSpeed ? velocityController.playerAcceleration.speedTransitionRateUp : getPlayerSpeedTransitionRateDown();
            velocityController.desiredPlayerSpeed = Mathf.MoveTowards(velocityController.desiredPlayerSpeed, speedTarget, transitionRate * dt);

            //Switch depending on character surface state
            switch (CharacterActor.CurrentState)
            {
                //Player not in ground
                case CharacterActorState.NotGrounded: return;
                //Player in stable ground
                case CharacterActorState.StableGrounded:
                case CharacterActorState.UnstableGrounded:
                    {
                        //Current horizontal direction
                        Vector3 movementDir = CharacterActor.PlanarVelocity.normalized;

                        //Slope multiplier
                        float slopeMultiplier = velocityController.GetGeometrySpeed(movementDir, flowHorizontalParameters.currentGroundNormal, dt);
                        velocityController.desiredPlayerSpeed += slopeMultiplier;

                        //Calculate a speed multiplier based on the material
                        float materialMultiplier = velocityController.surfaceDetection.GetMaterialSpeedMultiplier();

                        // Min and Max velocity
                        if(stateAction != InertiaAction.Break) { velocityController.VelocityLimits();}

                        //Movement (direction + (velocidad actual + geometry) + material multiplier)         
                        if (velocityController.playerGivesInput && velocityController.playerCanControl)
                        { targetPlanarVelocity = Vector3.ProjectOnPlane(CharacterActor.Forward, flowHorizontalParameters.currentGroundNormal).normalized * velocityController.desiredPlayerSpeed * materialMultiplier; }

                        //"Inertia by geometry" (direction + (velocidad actual + geometry) + material multiplier)
                        //else { targetPlanarVelocity = movementDir * currentPlanarSpeed * materialMultiplier; }
                        // Inercia normal o deslizamiento cuesta abajo.
                       
                        else
                        {
                            float slopeDot = Vector3.Dot(flowHorizontalParameters.currentGroundNormal, Vector3.up );

                            float minimumSlopeDot = Mathf.Cos( velocityController.playerSurface.slopeMaximumaAngle * Mathf.Deg2Rad);

                            bool steepSlope = slopeDot < minimumSlopeDot;

                            bool insufficientSpeed = velocityController.desiredPlayerSpeed <= velocityController.playerSurface.slopeMinimumVelocity;

                            if (steepSlope && insufficientSpeed)
                            {
                                // Dirección descendente proyectada sobre la pendiente.
                                Vector3 downhillDirection = Vector3.ProjectOnPlane(Vector3.down, flowHorizontalParameters.currentGroundNormal).normalized;
                                targetPlanarVelocity = downhillDirection * velocityController.desiredPlayerSpeed * materialMultiplier;
                            }
                            else { targetPlanarVelocity = movementDir * velocityController.desiredPlayerSpeed * materialMultiplier; }
                        }

                        break;
                    }
            }

            //Configure the Acceleration / Deceleration values (Original to CCP)
            velocityController.SetMotionValues(CharacterActor, targetPlanarVelocity);

            //Compare the magnitude of the desired speed vs the current speed
            bool needToAccelerate = targetPlanarVelocity.sqrMagnitude > CharacterActor.PlanarVelocity.sqrMagnitude; //If true We need to accelerat
            float acceleration = velocityController.currentPlayerMotion.currentAcceleration; //Takes current aceleration

            //Accelerates or decelerates depending on whether acceleration is needed
            if (needToAccelerate) { acceleration *= velocityController.currentPlayerMotion.currentAngleMultiplier; }
            else { acceleration = velocityController.currentPlayerMotion.currentDeceleration; }

            //Substep
            velocityController.ApplyVelocitySubstepped(CharacterActor, targetPlanarVelocity, acceleration, dt);
        }

        #endregion

        //Vertical Movement Code
        #region

        //Air Velocity
        void AirborneVelocity()
        {
            if (flowVerticalParameters.wasGroundedLastFrame && !CharacterActor.IsGrounded) { airbornePlanarVelocity = CharacterActor.PlanarVelocity; }
            flowVerticalParameters.wasGroundedLastFrame = CharacterActor.IsGrounded;
        }

        //Main jump logic
        protected virtual void ProcessJump(float dt)
        {
            //Detect player is in ramp (Default is here to handle bugs)
            bool playerInRamp = (velocityController.surfaceDetection.groundLayer == "Half Pipe" || velocityController.surfaceDetection.groundLayer == "Ramp"); // || velocityController.surfaceDetection.groundLayer == "Default");

            //Charge jump amount
            if (stateAction == InertiaAction.Charging || stateAction == InertiaAction.ChargeJump) 
            { flowVerticalParameters.actualChargeJumpForce = Mathf.MoveTowards(flowVerticalParameters.actualChargeJumpForce, flowVerticalParameters.chargeJumpMaxForce, 0.01f); }
            else { flowVerticalParameters.actualChargeJumpForce = flowVerticalParameters.chargeJumpMinForce; }

            //If character is on the ground
            if (CharacterActor.IsGrounded)
            {
                //Ramp & Halfpipe minitrubo 
                if (playerInRamp && (stateAction == InertiaAction.TapJump || stateAction == InertiaAction.Charging && this.flowVerticalParameters.playerCanJump)) // stateAction == InertiaAction.Charging
                { 
                    
                    if(stateAction == InertiaAction.TapJump)
                    {
                        velocityController.AddMiniTurbo(CharacterActor, flowVerticalParameters.jumpRampForce); 
                        this.flowVerticalParameters.playerCanJump = false; return; 
                    }
                    else if(stateAction == InertiaAction.Charging && this.flowVerticalParameters.playerCanJump)
                    {
                        velocityController.AddMiniTurbo(CharacterActor, flowVerticalParameters.jumpRampForce);
                        lockChargeJump = true; 
                        flowHorizontalParameters.playerIsCharging = false; 
                        this.flowVerticalParameters.playerCanJump = false; return; 
                    }
                }

                //Reset the amount of available jumps
                playerJumpsLeft = gravityController.playerJump.maxPlayerJumps; this.flowVerticalParameters.playerCanJump = true;

                //Normal Jump
                if (!playerInRamp && this.flowVerticalParameters.playerCanJump)
                {
                    if (stateAction == InertiaAction.TapJump) { Jump(flowVerticalParameters.tapJumpForce); this.flowVerticalParameters.playerCanJump = false; }
                    else if (stateAction == InertiaAction.ChargeJump) { Jump(flowVerticalParameters.actualChargeJumpForce); this.flowVerticalParameters.playerCanJump = false; stateAction = InertiaAction.ChargeJump; }
                }
            }
        }

        //Jump action logic function
        void Jump(float jumpForce)
        {
            flowHorizontalParameters.lastGroundNormal = CharacterActor.Up;
            flowHorizontalParameters.currentGroundNormal = CharacterActor.Up;

            jumpStartedTime = Time.time;

            if (CharacterActor.IsGrounded) OnGroundedJumpPerformed?.Invoke(true);
            else OnNotGroundedJumpPerformed?.Invoke(playerJumpsLeft);

            OnJumpPerformed?.Invoke();

            if (CharacterActor.IsGrounded) CharacterActor.ForceNotGrounded();

            airbornePlanarVelocity = Vector3.ProjectOnPlane(CharacterActor.Velocity, CharacterActor.Up);

            CharacterActor.Velocity -= Vector3.Project(CharacterActor.Velocity, CharacterActor.Up);

            CharacterActor.Velocity += jumpForce * CharacterActor.Up;
        }

        #endregion

        //Animator variables and Gizmos
        #region
        public override void PreCharacterSimulation(float dt)
        {
            if (!CharacterActor.IsAnimatorValid()) return;
            CharacterStateController.Animator.SetBool("Grounded", CharacterActor.IsGrounded);
            CharacterStateController.Animator.SetBool("isCharging", stateAction == InertiaAction.Charging);
            CharacterStateController.Animator.SetBool("isBreaking", stateAction == InertiaAction.Break);
        }
        public override void PostCharacterSimulation(float dt)
        {
            if (!CharacterActor.IsAnimatorValid()) return;
            CharacterStateController.Animator.SetFloat("HorizontalSpeed", CharacterActor.PlanarVelocity.magnitude);
            CharacterStateController.Animator.SetFloat("VerticalSpeed", Mathf.Abs(CharacterActor.LocalVelocity.y) < 0.05f ? 0f : CharacterActor.LocalVelocity.y);
        }

        /*/Gizmos
        void OnDrawGizmos()
        {
            if (CharacterActor == null || velocityController == null) return;

            Vector3 up = CharacterActor.Up;

            Vector3 bodySize = CharacterActor.BodySize;
            float radius = bodySize.x * 0.5f * 0.95f;
            float height = bodySize.y;

            Vector3 p1 = transform.position + up * (radius + 0.05f);
            Vector3 p2 = transform.position + up * (height - radius);

            float distance = velocityController.surfaceDetection.raycastLenght + velocityController.playerAcceleration.maxStepDistance;

            Vector3 castOffset = -up * distance;

            Gizmos.color = Color.cyan;

            DrawCapsule(p1 + castOffset, p2 + castOffset, radius);
        }
        void DrawCapsule(Vector3 p1, Vector3 p2, float radius)
        {
            Gizmos.DrawWireSphere(p1, radius);
            Gizmos.DrawWireSphere(p2, radius);

            Gizmos.DrawLine(p1 + transform.right * radius, p2 + transform.right * radius);
            Gizmos.DrawLine(p1 - transform.right * radius, p2 - transform.right * radius);

            Gizmos.DrawLine(p1 + transform.forward * radius, p2 + transform.forward * radius);
            Gizmos.DrawLine(p1 - transform.forward * radius, p2 - transform.forward * radius);
        }
        */
        #endregion
    }
}