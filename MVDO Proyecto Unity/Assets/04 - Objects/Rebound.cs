using Lightbug.CharacterControllerPro.Core;
using System.Collections;
using UnityEngine;
using UnityEngine.TextCore.Text;

public class Rebound : MonoBehaviour
{
    int reboundLayer;
    public bool boolCollider = true;
    private float reboundTime = 1.5f;
    private float timer;
    private CharacterActor character = null;

    private void Start()
    {
        reboundLayer = LayerMask.NameToLayer("Rebound");
    }

    private void Update()
    {
        if (character == null) return;

        if (!boolCollider)
        {
            timer += Time.deltaTime;

            if (timer >= reboundTime)
            {
                character.PhysicsComponent.IgnoreLayerCollision(reboundLayer, false);
                boolCollider = true;
                timer = 0f;
            }
        }
    }

    private void OnTriggerEnter(Collider other)
    { 
        if (!other.CompareTag("PlayerHitboxTag")) return;

        character = other.GetComponentInParent<CharacterActor>(); if (character == null) return;

        boolCollider = false;
        timer = 0f;
        character.PhysicsComponent.IgnoreLayerCollision(reboundLayer, true);
    }
}