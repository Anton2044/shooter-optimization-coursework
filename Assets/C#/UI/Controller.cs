using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public class Controller : MonoBehaviour
{
    public void GoGame()
    {
        SceneTransition.SwitchToScene("TestScene 1");
    }
}