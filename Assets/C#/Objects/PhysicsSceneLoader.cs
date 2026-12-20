using UnityEngine;
using UnityEngine.SceneManagement;

public class PhysicsSceneLoader : MonoBehaviour
{
    public string physiscSceneName;
    public float physiscSceneTimeScale = 1;
    public PhysicsScene physicsScene;

    private void Start()
    {
        LoadSceneParameters param = new LoadSceneParameters(LoadSceneMode.Additive, LocalPhysicsMode.Physics3D);
        Scene scene = SceneManager.LoadScene(physiscSceneName, param);
        
        physicsScene = scene.GetPhysicsScene();
    }

    void FixedUpdate()
    {
        if (physicsScene != null)
        {
            physicsScene.Simulate(Time.fixedDeltaTime * physiscSceneTimeScale);
        }
    }
}
