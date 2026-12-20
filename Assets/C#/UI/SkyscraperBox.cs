using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

public class SkyscraperBox : MonoBehaviour
{
    [SerializeField] Material boxMat;
    [SerializeField] Text textMat;
    [SerializeField] public bool fill;
    [SerializeField] public float f = 0.3f;

    private void Start()
    {
        boxMat.color = new Color(1, 1, 1, f);
    }
    void Update()
    {
        if (fill)
        {
            if (f <= 0.3)
            {
                f += Time.deltaTime * 0.15f;
            }
            boxMat.color = new Color(1, 1, 1, f);
            textMat.color = new Color(1, 1, 1, f * 3);
        }
        if (!fill)
        {
            if (f >= 0)
            {
                f -= Time.deltaTime * 0.15f;
            }
            boxMat.color = new Color(1, 1, 1, f);
            textMat.color = new Color(1, 1, 1, f * 3);
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (other.tag == "skyBox")
        {
            fill = true;
        }

        if(other.tag == "Player")
        {
            fill = false;
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.tag == "skyBox")
        {
            fill = false;
        }
    }
}
