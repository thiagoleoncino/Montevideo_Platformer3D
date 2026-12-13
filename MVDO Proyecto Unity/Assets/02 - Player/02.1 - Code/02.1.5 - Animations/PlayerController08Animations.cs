using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using Lightbug.CharacterControllerPro.Core;
using Lightbug.CharacterControllerPro.Implementation;
using Lightbug.CharacterControllerPro.Demo;

public class PlayerController08Animations : MonoBehaviour
{
    public Animator playerAnimator;
    [Space] //Skate Model Reference
    public Transform rollerskateL;
    public Transform rollerskateR;
    private bool activateRollerskate;
    //State Detection
    private CharacterStateController stateScriptReference;

    private void Awake()
    {
        stateScriptReference = transform.parent.GetComponentInChildren<CharacterStateController>();
    }

    void Update()
    {
        //Activate Roller Skate Visual
        activateRollerskate = stateScriptReference.CurrentState is PlayerState02InertiaMovement || stateScriptReference.CurrentState is PlayerState03HalfPipe;
        
        if (activateRollerskate) { rollerskateL.gameObject.SetActive(true); rollerskateR.gameObject.SetActive(true); }
        else { rollerskateL.gameObject.SetActive(false); rollerskateR.gameObject.SetActive(false); }
    }
}