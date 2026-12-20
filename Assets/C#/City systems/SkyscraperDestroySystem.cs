using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class SkyscraperDestroySystem : MonoBehaviour
{
    public GameObject baseSkyscraper;
    public GameObject destroySkyscraper;
    public List<GameObject> fires;


    void Update()
    {
        if (Input.GetKeyDown(KeyCode.O))
        {
            baseSkyscraper.SetActive(false);
            destroySkyscraper.SetActive(true);
            fires[Random.Range(0, fires.Count)].SetActive(true);

        }
        if (Input.GetKeyDown(KeyCode.P))
        {
            baseSkyscraper.SetActive(true);
            destroySkyscraper.SetActive(false);
            foreach (var i in fires)
            {
                i.SetActive(false);
            }
        }
    }
}
