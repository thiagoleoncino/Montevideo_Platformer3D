using Lightbug.CharacterControllerPro.Core;
using Lightbug.CharacterControllerPro.Demo;
using PathCreation;
using System.Collections;
using System.Collections.Generic;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Interactions;

public class SharedParameters : MonoBehaviour
{
    public bool isDamage;
    public PlayerScript03HurtBox hurtBox;
    public PlayerScript06TrickInputReader trickInputs;

    private void Update()
    { isDamage = hurtBox.enemyDetected; }

    /*
    void OnDrawGizmos()
    {
        if (!Application.isPlaying)
            return;

        CharacterActor actor = GetComponent<CharacterActor>();
        if (actor == null)
            return;

        Vector3 origin = transform.position + actor.Up * 0.2f;

        Gizmos.color = Color.cyan;
        Gizmos.DrawLine(
            origin,
            origin + (-actor.Up * 1.5f)
        );
    }
    */
}