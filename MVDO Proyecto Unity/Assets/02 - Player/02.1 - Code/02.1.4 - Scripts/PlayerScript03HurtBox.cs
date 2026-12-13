using Lightbug.CharacterControllerPro.Core;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerScript03HurtBox : MonoBehaviour
{
    public bool enemyDetected;
    public bool obstacleDetected;
    public bool groundDetected;

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Enemy")) { enemyDetected = true;}
        if (other.CompareTag("Obstacle")) { obstacleDetected = true;}
        if (other.CompareTag("Ground")) { groundDetected = true; }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Enemy")) { enemyDetected = false; }
        if (other.CompareTag("Obstacle")) { obstacleDetected = false; }
        if (other.CompareTag("Ground")) { groundDetected = false; }
    }
}