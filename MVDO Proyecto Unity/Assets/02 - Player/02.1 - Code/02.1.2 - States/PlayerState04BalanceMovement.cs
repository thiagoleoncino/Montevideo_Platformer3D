using UnityEngine;
using Lightbug.CharacterControllerPro.Core;
using Lightbug.Utilities;
using Lightbug.CharacterControllerPro.Implementation;
using OLDLightbug.CharacterControllerPro.Demo;
using System;
using System.Collections.Generic;
using UnityEngine.TextCore.Text;
using static UnityEditor.Experimental.GraphView.GraphView;
using System.Collections;
using PathCreation;

namespace Lightbug.CharacterControllerPro.Demo
{
    public class PlayerState04BalanceMovement : CharacterState
    {
        //Script Variables
        #region
        
        //Reference to the script that stores the variables
        private PlayerController01Velocity velocityController;
        private PlayerController05Interactions interactionController;
        private PlayerController07Meters meterController;


        [Space(5)] //Rail Path Variables
        public bool isRailGrinding;
        public PathCreator actualRailPath;
        public EndOfPathInstruction railEndType;
        
        //Reference to the Balance Parameters
        [Space(5)] public balanceParameters balanceParameters = new balanceParameters();

        //Position and direction of the rail
        private Vector3 stableUp;
        private float railPosition;
        private float railDirection = 1;
        private float lastBalanceDirection = 1f;
        public bool playerLostBalance;

        #endregion

        //Subscriptions to events or objects
        #region

        //Awake is called first
        protected override void Awake()
        {
            base.Awake();
            velocityController = GetComponent<PlayerController01Velocity>();
            interactionController = GetComponent<PlayerController05Interactions>();
            meterController = GetComponent<PlayerController07Meters>();
        }
        #endregion

        //Enter and Exit State
        #region

        // Write your transitions here
        public override bool CheckEnterTransition(CharacterState fromState)
        {
            //Returns if we dont have a Rail Object assigned
            if (interactionController.scriptObjectDetection.railPathObjective != null)
            {
                //Saves reference to Path Object and Position
                actualRailPath = interactionController.scriptObjectDetection.railPathObjective;
                railPosition = actualRailPath.path.GetClosestDistanceAlongPath(CharacterActor.Position);

                //Takes the actual Speed of the player
                balanceParameters.balanceSpeedMovement = velocityController.currentPlayerSpeed;

                //Move character to Rail position
                Vector3 railObjectPosition = actualRailPath.path.GetPointAtDistance(railPosition, railEndType);
                CharacterActor.Position = railObjectPosition;

                //Calculates player movement direction
                Vector3 railObjectDirection = actualRailPath.path.GetDirectionAtDistance(railPosition, railEndType);
                railDirection = Vector3.Dot(CharacterActor.Forward, railObjectDirection) >= 0 ? 1 : -1;

                //Calculates player object rotation
                Vector3 aheadPosition = actualRailPath.path.GetPointAtDistance( Mathf.Clamp(railPosition + (railDirection * 0.1f), 0f, actualRailPath.path.length), railEndType);
                
                Vector3 railForward = (aheadPosition - railObjectPosition).normalized;
                if (railForward == Vector3.zero) { railForward = CharacterActor.Forward; } //Prevent movment if there is no point
                
                CharacterActor.Rotation = Quaternion.LookRotation(railForward, Vector3.up);

                //Activates the State
                isRailGrinding = true;
            }

            return base.CheckEnterTransition(fromState);
        }

        public override void EnterBehaviour(float dt, CharacterState fromState)
        {
            balanceParameters.playerActualBalancePoint = 0f;
            playerLostBalance = false;
        }

        // Write your transitions here
        public override void CheckExitTransition()
        {
            //Jumping of the Rail. Change to Flow Movement
            if (CharacterActions.jump.Started)
            {
                RailJump();
                isRailGrinding = false;
                CharacterStateController.EnqueueTransition<PlayerState02InertiaMovement>();
                interactionController.DeactivateRail();
            }

            //If rail has and end and we reach it. Change to Flow Movement
            if ((railDirection > 0 && railPosition >= actualRailPath.path.length) || (railDirection < 0 && railPosition <= 0f))
            {
                isRailGrinding = false;

                Vector3 exitVelocity = actualRailPath.path.GetDirectionAtDistance(railPosition, railEndType) * (railDirection * balanceParameters.balanceSpeedMovement);
                CharacterActor.Velocity = exitVelocity;

                CharacterStateController.EnqueueTransition<PlayerState02InertiaMovement>();
                interactionController.DeactivateRail();
            } 

            //Change to Fail State if player is Hit
            if (interactionController.playerHit || playerLostBalance)
            { CharacterStateController.EnqueueTransition<PlayerState05Fail>(); 
                balanceParameters.playerActualBalancePoint = 0f;
                playerLostBalance = false;
            }
        }

        #endregion

        //Update and Bridge functions
        #region

        public override void UpdateBehaviour(float dt)
        {
            HandleRailVariables(dt);
            HandleRailGrind(dt);
            UpdateBalanceBar();
        }
        
        //Update the necessary variables
        protected virtual void HandleRailVariables(float dt)
        {
            //Rail position and up
            actualRailPath = interactionController.scriptObjectDetection.railPathObjective;
            stableUp = actualRailPath.path.GetNormalAtDistance(railPosition, railEndType);

            //Bring speed to the minimum velocity for the state if needed
            if (balanceParameters.balanceSpeedMovement < balanceParameters.balanceMinSpeedMovement)
            { balanceParameters.balanceSpeedMovement = Mathf.MoveTowards(balanceParameters.balanceSpeedMovement, balanceParameters.balanceMinSpeedMovement, 1f * dt); }
        }

        protected virtual void HandleRailGrind(float dt)
        {
            if (!actualRailPath) return;

            isRailGrinding = true;

            // movimiento
            railPosition += railDirection * balanceParameters.balanceSpeedMovement * dt;

            if (interactionController.scriptObjectDetection.isRailClosed) { railPosition = Mathf.Repeat(railPosition, actualRailPath.path.length); }
            else { railPosition = Mathf.Clamp(railPosition, 0f, actualRailPath.path.length); }

            // posición
            Vector3 nextPos = actualRailPath.path.GetPointAtDistance(railPosition, railEndType);
            CharacterActor.Position = nextPos;

            // dirección adelantada para evitar rotación cero
            float aheadDist = Mathf.Clamp(railPosition + (railDirection * 0.1f), 0f, actualRailPath.path.length);
            Vector3 aheadPos = actualRailPath.path.GetPointAtDistance(aheadDist, railEndType);

            Vector3 forward = (aheadPos - nextPos).normalized;
            if (forward == Vector3.zero) { forward = CharacterActor.Forward; }

            Vector3 pathUp = actualRailPath.path.GetNormalAtDistance(railPosition, railEndType);

            // ---- EVITAR FLIP DE NORMAL ----
            if (Vector3.Dot(stableUp, pathUp) < 0f) { pathUp = -pathUp; }

            // Suavizar el up
            stableUp = Vector3.Slerp(stableUp, pathUp, 10f * dt);

            // Rotación final
            Quaternion targetRot = Quaternion.LookRotation(forward, stableUp);

            CharacterActor.Rotation = Quaternion.Slerp(CharacterActor.Rotation, targetRot, 12f * dt);

        }

        //Jump action logic function
        void RailJump()
        {
            //Force not grounded
            if (CharacterActor.IsGrounded) CharacterActor.ForceNotGrounded();
            
            //Decides the horizontal direction when jumping depending on the last direction of the balance
            float balanceAmount = balanceParameters.playerActualBalancePoint / balanceParameters.maxBalancePointValue;
            //Jump code
            CharacterActor.Velocity = (CharacterActor.Forward * balanceParameters.balanceSpeedMovement) + (CharacterActor.Right * balanceAmount * balanceParameters.balanceSpeedMovement) + (CharacterActor.Up * 4f);
        }

        //Balance Bar Function
        private void UpdateBalanceBar()
        {
            if (CharacterActions.tleft.value) { lastBalanceDirection = -1f; }
            else if (CharacterActions.tright.value) { lastBalanceDirection = 1f; }

            // Moves to last direction
            balanceParameters.playerActualBalancePoint += lastBalanceDirection * balanceParameters.balanceSpeedMovement * Time.deltaTime;

            meterController.currentBalancePoint = balanceParameters.playerActualBalancePoint;
            meterController.maxBalancePointValue = balanceParameters.maxBalancePointValue;

            //Player fails Mini game   
            if(balanceParameters.playerActualBalancePoint > balanceParameters.maxBalancePointValue || balanceParameters.playerActualBalancePoint < -balanceParameters.maxBalancePointValue)
            { playerLostBalance = true; }

        }

        #endregion
    }
}