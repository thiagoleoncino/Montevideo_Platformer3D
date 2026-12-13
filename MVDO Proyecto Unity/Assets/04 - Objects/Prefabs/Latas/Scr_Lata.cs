using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class Scr_Lata : MonoBehaviour
{
    private RectTransform UiIcon;
    public bool isCollected;
    public float collectSpeed;
    private Camera mainCamara;

    public float maxCollectTime = 2f; // segundos máximos para destruir
    private float collectTimer = 0f;

    public int turboValue;

    private void Start()
    {
        UiIcon = GameObject.Find("Boost Fill").GetComponent<RectTransform>();
        mainCamara = GameObject.Find("Object Camera").GetComponent<Camera>();
    }

    // Update is called once per frame
    void Update()
    {
        // Rotar el objeto en el eje Y
        transform.Rotate(0, 100f * Time.deltaTime, 0);

        if (isCollected)
        {
            // Mover hacia targetWorldPos (puedes seguir usando la forma que tengas)
            float distanceToCamera = Vector3.Distance(transform.position, mainCamara.transform.position);
            Vector3 screenPos = RectTransformUtility.WorldToScreenPoint(null, UiIcon.position);
            screenPos.z = distanceToCamera;
            Vector3 targetWorldPos = mainCamara.ScreenToWorldPoint(screenPos);

            transform.position = Vector3.MoveTowards(transform.position, targetWorldPos, collectSpeed * Time.deltaTime);

            // Incrementar el timer
            collectTimer += Time.deltaTime;

            // Si llega o se pasa el tiempo máximo, destruir
            if (Vector3.Distance(transform.position, targetWorldPos) < 0.1f || collectTimer >= maxCollectTime)
            {
                Destroy(gameObject);
                PlayerController07Meters.instance.IncreaseTurbo(turboValue);
            }
        }
    }

    void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("PlayerDetection"))
        {
            if(!isCollected)
            {
                isCollected = true;
                collectTimer = 0f;
            }  
        }
    }
}
