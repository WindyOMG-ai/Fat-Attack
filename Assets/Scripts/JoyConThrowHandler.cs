using UnityEngine;

public class JoyConThrowHandler : MonoBehaviour
{
    private float peakGyro = 0f;
    private bool isCharging = false;
                
    public struct ThrowData
    {
        public bool hasThrown;
        public float power;
        public Vector3 throwDirection;
    }

    public ThrowData ProcessThrow(float gyroX, float gyroY, float gyroZ, Quaternion currentOrientation, bool zrPressed, bool zrReleased)
    {
        ThrowData result = new ThrowData { hasThrown = false, power = 0f, throwDirection = Vector3.forward };

        if (zrPressed && !isCharging)
        {
            isCharging = true;
            peakGyro = 0f;
        }

        if (isCharging)
        {
            float currentGyroMagnitude = Mathf.Sqrt(gyroX * gyroX + gyroY * gyroY + gyroZ * gyroZ);

            if (currentGyroMagnitude > peakGyro)
            {
                peakGyro = currentGyroMagnitude;
            }

            if (zrReleased)
            {
                isCharging = false;
                result.hasThrown = true;
                result.power = Mathf.Clamp(peakGyro / 500f, 0.5f, 3.5f);
                result.throwDirection = currentOrientation * Vector3.forward;
                peakGyro = 0f;
            }
        }

        return result;
    }
}