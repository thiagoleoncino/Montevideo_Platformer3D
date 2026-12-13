using Lightbug.CharacterControllerPro.Core;
using PathCreation;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.TextCore.Text;

public class PlayerController05Interactions : MonoBehaviour
{
    [HideInInspector] public PlayerScript05ObjectDetection scriptObjectDetection;
    private PlayerController03Attacks attackController;
    
    [Header("Hurtbox")]
    public PlayerScript03HurtBox playerHurtBox;

    [Space(5)] [Header("Obstacle Interaction")] //Hit Variables
    public bool playerHit;
    public bool activateIFrames = false;
    private float IFramesPerdiod = 1f;
    public float actualIFrames = 0f;

    [Space(5)][Header("Object Interaction")]
    public bool objectInteraction;

    [Space(5)][Header("Spring Interaction")] //Spring Variables
    public float springForce;
    public Vector3 springDirection;

    [Space(5)][Header("Dash Pad Interaction")] //Dash Pad Variables
    public float dashPadSpeed;
    public Vector3 dashpadDirection;

    [Space(5)][Header("Rail Interaction")] //Rail Variables
    public bool railDetected;

    private void Awake()
    {
        attackController = GetComponent<PlayerController03Attacks>();
        scriptObjectDetection = GetComponentInChildren<PlayerScript05ObjectDetection>();     
    }

    private void Update()
    {
        springDirection = scriptObjectDetection.springDir;
        dashpadDirection = scriptObjectDetection.dashpadDir;
        dashPadSpeed = scriptObjectDetection.dashpadForce;
        springDirection = scriptObjectDetection.springDir;
        springForce = scriptObjectDetection.springForce;
        objectInteraction = (scriptObjectDetection.dashpadActivated || scriptObjectDetection.springActivated);

        HitDetection();

        railDetected = (scriptObjectDetection.railPathObjective != null);
    }

    public void HitDetection()
    {
        
        if (attackController.attackHitbox.ataqueExitoso) { activateIFrames = true; }
        if (activateIFrames) 
        {
            actualIFrames += Time.deltaTime;

            if (actualIFrames >= IFramesPerdiod)
            {
                actualIFrames = 0f;
                activateIFrames = false;
                attackController.attackHitbox.ataqueExitoso = false;
            }
        }

        if (actualIFrames != 0f) return;

        playerHit = playerHurtBox.enemyDetected || playerHurtBox.obstacleDetected;
    }

    //Dash Pad Function
    public float DashPadInteraction(float playerSpeed, CharacterActor actor)
    {
        if (scriptObjectDetection.dashpadActivated)
        {
            playerSpeed += dashPadSpeed;

            //Dashpad changes players direction
            if (scriptObjectDetection.forceDashpadDirection)
            {
                Vector3 dashDir = scriptObjectDetection.dashpadDir.normalized;
                actor.SetRotation(dashDir, actor.Up);
                if (!actor.IsGrounded) { actor.Velocity = dashDir * playerSpeed;}
                else { actor.PlanarVelocity = dashDir * playerSpeed;}
            }
        }

        return playerSpeed;
    }

    //Spring Function
    public void SpringInteraction(CharacterActor actor)
    {
        if (scriptObjectDetection.springActivated)
        {
            Vector3 springDir = scriptObjectDetection.springDir.normalized;
            if (springDir.sqrMagnitude > 0.001f) { actor.SetRotation(springDir.normalized, Vector3.up); }
            actor.ForceNotGrounded();
            actor.Velocity = actor.PlanarVelocity + springDirection * springForce;
        }
    }
   
    //Rail Function
    public void DeactivateRail()
    {
        scriptObjectDetection.railPathObjective = null;
    }
}
