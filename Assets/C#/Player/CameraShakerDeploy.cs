using UnityEngine;

public class CameraShakerDeploy : MonoBehaviour
{
    [Header("Position Shake")]
    [Tooltip("Максимальная величина смещения по каждой оси")]
    public float positionShakeAmplitude = 0.1f;
    [Tooltip("Частота смещения")]
    public float positionShakeFrequency = 20.0f;

    [Header("Rotation Shake")]
    [Tooltip("Максимальный угол вращения по каждой оси (в градусах)")]
    public float rotationShakeAmplitude = 2.0f;
    [Tooltip("Частота вращения")]
    public float rotationShakeFrequency = 15.0f;

    [Header("General")]
    [Tooltip("Продолжительность тряски")]
    public float shakeDuration = 0.5f;
    [Tooltip("Как быстро эффект затухает.")]
    public float decreaseFactor = 1.0f;

    private Vector3 originalPosition;
    private Quaternion originalRotation;
    public float timeElapsed = 1f;
    public float currentShakeDuration = 0.5f;

    private void Start()
    {
        originalPosition = transform.localPosition; // Сохраняем локальную позицию
        originalRotation = transform.localRotation; // Сохраняем локальную ориентацию
    }


    void Update()
    {
        // Рассчитываем смещения и повороты
        float positionalX = Mathf.PerlinNoise(Time.time * positionShakeFrequency, 0) * 2 - 1;
        float positionalY = Mathf.PerlinNoise(0, Time.time * positionShakeFrequency) * 2 - 1;
        float positionalZ = Mathf.PerlinNoise(Time.time * positionShakeFrequency, Time.time * positionShakeFrequency) * 2 - 1;

        float rotationalX = Mathf.PerlinNoise(Time.time * rotationShakeFrequency, 0) * 2 - 1;
        float rotationalY = Mathf.PerlinNoise(0, Time.time * rotationShakeFrequency) * 2 - 1;
        float rotationalZ = Mathf.PerlinNoise(Time.time * rotationShakeFrequency, Time.time * rotationShakeFrequency) * 2 - 1;


        // Применяем смещения и повороты, учитывая затухание
        float decreaseModifier = 1 - Mathf.Clamp01(timeElapsed / currentShakeDuration);
        float currentPositionAmplitude = positionShakeAmplitude * decreaseModifier;
        float currentRotationAmplitude = rotationShakeAmplitude * decreaseModifier;

        Vector3 randomPositionOffset = new Vector3(positionalX * currentPositionAmplitude, positionalY * currentPositionAmplitude, positionalZ * currentPositionAmplitude);
        Quaternion randomRotationOffset = Quaternion.Euler(rotationalX * currentRotationAmplitude, rotationalY * currentRotationAmplitude, rotationalZ * currentRotationAmplitude);

        transform.localPosition = originalPosition + randomPositionOffset;
        transform.localRotation = originalRotation * randomRotationOffset;
    }

}