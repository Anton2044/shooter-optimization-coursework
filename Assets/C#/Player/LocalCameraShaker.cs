using UnityEngine;

public class LocalCameraShaker : MonoBehaviour
{
    [Header("Настройки шейка при выстреле")]
    [Tooltip("Максимальная амплитуда ротации по X (небольшой боковой эффект)")]
    public float rotationAmplitudeX = 0.1f;
    [Tooltip("Максимальная амплитуда ротации по Y (практически не используем)")]
    public float rotationAmplitudeY = 0.05f;
    [Tooltip("Максимальная амплитуда ротации по Z (немного наклона)")]
    public float rotationAmplitudeZ = 0.15f;
    [Tooltip("Максимальная амплитуда подъема камеры")]
    public float positionAmplitudeY = 0.3f;
    [Tooltip("Частота шейка (колебаний в секунду).  Чем выше, тем нервознее.")]
    public float frequency = 25f; // Увеличил для резкости
    [Tooltip("Время затухания шейка (в секундах).  Короткое для быстрого возврата.")]
    public float decayTime = 0.3f; // Уменьшил для быстрого возврата
    [Tooltip("Кривая затухания.  Настройте для более резкого начала.")]
    public AnimationCurve decayCurve;

    [Header("Настройки шейка при движении")]
    [Tooltip("Максимальная амплитуда ротации по X (небольшой боковой эффект) во время ходьбы")]
    public float walkRotationAmplitudeX = 0.02f;
    [Tooltip("Максимальная амплитуда ротации по Y (практически не используем) во время ходьбы")]
    public float walkRotationAmplitudeY = 0.01f;
    [Tooltip("Максимальная амплитуда ротации по Z (немного наклона) во время ходьбы")]
    public float walkRotationAmplitudeZ = 0.03f;
    [Tooltip("Максимальная амплитуда подъема камеры во время ходьбы")]
    public float walkPositionAmplitudeY = 0.05f;
    [Tooltip("Частота шейка (колебаний в секунду) во время ходьбы.  Чем выше, тем нервознее.")]
    public float walkFrequency = 5f;
    [Tooltip("Время нарастания/затухания шейка во время ходьбы")]
    public float walkFadeTime = 0.2f;


    [Tooltip("Максимальная амплитуда ротации по X (небольшой боковой эффект) во время бега")]
    public float runRotationAmplitudeX = 0.05f;
    [Tooltip("Максимальная амплитуда ротации по Y (практически не используем) во время бега")]
    public float runRotationAmplitudeY = 0.02f;
    [Tooltip("Максимальная амплитуда ротации по Z (немного наклона) во время бега")]
    public float runRotationAmplitudeZ = 0.07f;
    [Tooltip("Максимальная амплитуда подъема камеры во время бега")]
    public float runPositionAmplitudeY = 0.15f;
    [Tooltip("Частота шейка (колебаний в секунду) во время бега.  Чем выше, тем нервознее.")]
    public float runFrequency = 12f;
    [Tooltip("Время нарастания/затухания шейка во время бега")]
    public float runFadeTime = 0.3f;
    private float _shakeTimer;
    private Quaternion _initialRotation;
    private Vector3 _initialPosition;
    public bool _isWalking = false;
    public bool _isRunning = false;
    private float _walkShakeIntensity = 0f;
    private float _runShakeIntensity = 0f;
    void Start()
    {
        _initialRotation = transform.localRotation;
        _initialPosition = transform.localPosition;
    }
    public void StartWalkingShake()
    {
        _isWalking = true;
    }

    public void StopWalkingShake()
    {
        _isWalking = false;
    }

    public void StartRunningShake()
    {
        _isRunning = true;
        _isWalking = false; // Бег отменяет ходьбу
    }

    public void StopRunningShake()
    {
        _isRunning = false;
    }
    public void ShakeCamera()
    {
        _shakeTimer = decayTime;
    }

    void LateUpdate()
    {
        if (_shakeTimer > 0)
        {
            _shakeTimer -= Time.deltaTime;

            float rotationX = Mathf.PerlinNoise(Time.time * frequency, 0);
            rotationX = -rotationX * rotationAmplitudeX;

            float rotationY = (Mathf.PerlinNoise(0, Time.time * frequency) * 2 - 1) * rotationAmplitudeY;
            float rotationZ = (Mathf.PerlinNoise(Time.time * frequency, Time.time * frequency) * 2 - 1) * rotationAmplitudeZ;

            transform.localRotation = _initialRotation * Quaternion.Euler(rotationX, rotationY, rotationZ);

            float positionY = Mathf.Abs(Mathf.PerlinNoise(Time.time * frequency, 20) * 2 - 1) * positionAmplitudeY;

            transform.localPosition = _initialPosition + new Vector3(0, positionY, 0);

            float normalizedTime = _shakeTimer / decayTime;
            float curveValue = decayCurve.Evaluate(normalizedTime);

            transform.localRotation = Quaternion.Slerp(transform.localRotation, _initialRotation, curveValue);
            transform.localPosition = Vector3.Lerp(transform.localPosition, _initialPosition, curveValue);
        }
        // Шейк во время бега
        else if (_isRunning)
        {
            _runShakeIntensity = Mathf.MoveTowards(_runShakeIntensity, 1f, Time.deltaTime / runFadeTime); // Нарастание
            ApplyMovementShake(runFrequency, runRotationAmplitudeX, runRotationAmplitudeY, runRotationAmplitudeZ, runPositionAmplitudeY, _runShakeIntensity);
        }
        // Шейк во время ходьбы
        else if (_isWalking)
        {
            _walkShakeIntensity = Mathf.MoveTowards(_walkShakeIntensity, 1f, Time.deltaTime / walkFadeTime); // Нарастание
            ApplyMovementShake(walkFrequency, walkRotationAmplitudeX, walkRotationAmplitudeY, walkRotationAmplitudeZ, walkPositionAmplitudeY, _walkShakeIntensity);
        }
        else
        {
            // Затухание шейка ходьбы и бега
            _walkShakeIntensity = Mathf.MoveTowards(_walkShakeIntensity, 0f, Time.deltaTime / (walkFadeTime / 50)); // Затухание
            _runShakeIntensity = Mathf.MoveTowards(_runShakeIntensity, 0f, Time.deltaTime / (runFadeTime / 50));  // Затухание

            // Применяем затухающий шейк, даже если не ходим и не бегаем, для плавного перехода
            ApplyMovementShake(walkFrequency, walkRotationAmplitudeX, walkRotationAmplitudeY, walkRotationAmplitudeZ, walkPositionAmplitudeY, _walkShakeIntensity); //Используем параметры ходьбы, можно изменить.
            ApplyMovementShake(runFrequency, runRotationAmplitudeX, runRotationAmplitudeY, runRotationAmplitudeZ, runPositionAmplitudeY, _runShakeIntensity);   //Используем параметры бега, можно изменить.


            if (_walkShakeIntensity == 0 && _runShakeIntensity == 0 && (transform.localRotation != _initialRotation || transform.localPosition != _initialPosition))
            {
                transform.localRotation = _initialRotation;
                transform.localPosition = _initialPosition;
            }
        }
    }

    private void ApplyMovementShake(float freq, float rotX, float rotY, float rotZ, float posY, float intensity)
    {
        float rotationX = (Mathf.PerlinNoise(Time.time * freq, 0) * 2 - 1) * rotX * intensity;
        float rotationY = (Mathf.PerlinNoise(0, Time.time * freq) * 2 - 1) * rotY * intensity;
        float rotationZ = (Mathf.PerlinNoise(Time.time * freq, Time.time * freq) * 2 - 1) * rotZ * intensity;
        float positionY = Mathf.Abs(Mathf.PerlinNoise(Time.time * freq, 20) * 2 - 1) * posY * intensity;

        transform.localRotation = _initialRotation * Quaternion.Euler(rotationX, rotationY, rotationZ);
        transform.localPosition = _initialPosition + new Vector3(0, positionY, 0);
    }
}