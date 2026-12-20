using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.UI;

public class Weather : MonoBehaviour
{
    public Light sunDefault;
    public float timer;
    public Text timerText;
    public bool Change = false;
    public List<Light> sunNight;
    float thickness;
    float lightDay = 1;
    float lightNight = 0;

    private void Start()
    {
        thickness = 1;
    }

    private void Update()
    {
        timer -= Time.deltaTime;
        timerText.text = timer.ToString("F2");
        if (Input.GetKey(KeyCode.P))
        {
            Change = true;
        }
        if (Change)
        {
            
            if (thickness < 5)
            {
                thickness += Time.deltaTime / 30;
                RenderSettings.skybox.SetFloat("_AtmosphereThickness", thickness);
            }
            if (lightDay > 0)
            {
                lightDay -= Time.deltaTime / 200;
                sunDefault.intensity = lightDay;
            }
            if (lightNight < 1)
            {
                foreach (var i in sunNight)
                {
                    lightNight += Time.deltaTime / 120;
                    i.intensity = lightNight;
                }
            }
        }
    }
}
