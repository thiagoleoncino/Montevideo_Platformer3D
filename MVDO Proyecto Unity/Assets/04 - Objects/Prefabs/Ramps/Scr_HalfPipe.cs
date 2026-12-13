using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.ProBuilder;

public class Scr_HalfPipe : MonoBehaviour
{
    public bool pipeDetected;
    private Scr_Plane scriptPlane;
    public ProBuilderMesh halfPipeTrayectory;
    [Space(5)]
    [Header("Transfer")]
    public bool pipeTransfer;
    private Scr_Plane secondaryPlane;
    public ProBuilderMesh secondaryTrayectory;

    // Start is called before the first frame update
    void Start()
    {
        halfPipeTrayectory = GetComponentInChildren<ProBuilderMesh>();
        scriptPlane = GetComponentInChildren<Scr_Plane>();
        halfPipeTrayectory.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (!pipeDetected & !scriptPlane.planeDetected) { TurnOffPlane(); }
    }

    private void OnTriggerStay(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            pipeDetected = true;
            halfPipeTrayectory.gameObject.SetActive(true);
            if(pipeTransfer) { secondaryTrayectory.gameObject.SetActive(true); }
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Player")) { pipeDetected = false; }
    }

    public void TurnOffPlane()
    {
        halfPipeTrayectory.gameObject.SetActive(false);
        if (pipeTransfer) { secondaryTrayectory.gameObject.SetActive(false); }
    }
}
