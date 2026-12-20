using UnityEngine;

public class PlaneMovement : MonoBehaviour
{
    public float speed = 10f; // Единицы в секунду
    public float targetPositiveX = 47577f;
    public float targetNegativeX = -49943f;


    void Update()
    {
        float distance = speed * Time.deltaTime;

        transform.Translate(0, 0, distance);

        if (transform.position.x >= targetPositiveX)
        {
            transform.position = new Vector3(targetNegativeX, transform.position.y, transform.position.z);   
        }
    }
}