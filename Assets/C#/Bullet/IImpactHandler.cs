using UnityEngine;

public interface IImpactHandler
{
    // Метод, который будет вызываться пулей при попадании
    void HandleImpact(Bullet bullet, Vector3 point, Vector3 normal, float distance);
}