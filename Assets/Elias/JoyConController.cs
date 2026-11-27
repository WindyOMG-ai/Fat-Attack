using UnityEngine;
using UnityEngine.InputSystem;

public class JoyConController : MonoBehaviour
{
    private int[] deviceHandles = new int[16];
    private int connectedDevices = 0;

    [Header("Hand & Rullband")]
    public JoyConThrowHandler throwHandler;
    public Transform handPoint;
    public float grabRadius = 1.5f;
    public float throwForceMultiplier = 12f;

    [Header("Kalibrering & Axlar")]
    [Tooltip("Testa olika lägen om lutningen är spegelvänd eller vriden 90 grader")]
    public AxisMapping axisMode = AxisMapping.VerticalRightJoyCon;
    private Quaternion calibrationOffset = Quaternion.identity;
    private bool hasAutoCalibrated = false;

    public enum AxisMapping
    {
        VerticalRightJoyCon,
        VerticalLeftJoyCon,
        HorizontalSideways
    }

    private GameObject heldFood = null;
    private bool prevZrState = false;

    void Start()
    {
        InputSystem.settings.maxEventBytesPerUpdate = 0;

        if (throwHandler == null)
            throwHandler = gameObject.AddComponent<JoyConThrowHandler>();

        connectedDevices = JoyShockNative.JSLConnectDevices();
        if (connectedDevices > 0)
            JoyShockNative.JSLGetConnectedDeviceHandles(deviceHandles, connectedDevices);

        Debug.Log($"Hittade: {connectedDevices}");
    }

    void Update()
    {
        if (connectedDevices == 0) return;

        int handle = deviceHandles[0];
        JoyShockNative.IMU_STATE imu = JoyShockNative.JSLGetIMUState(handle);
        JoyShockNative.JOY_SHOCK_STATE state = JoyShockNative.JSLGetSimpleState(handle);
        JoyShockNative.MOTION_STATE motion = JoyShockNative.JSLGetMotionState(handle);

        // Hämta rårotation omvandlad till Unitys koordinatsystem
        Quaternion rawUnityRot = GetMappedQuaternion(motion);

        // Nollställ automatiskt första framen, eller manuellt med R (0x0020) / L (0x0010) / Plus / Minus
        bool recenterPressed = (state.buttons & 0x0020) != 0 || (state.buttons & 0x0010) != 0 ||
                               (state.buttons & 0x0002) != 0 || (state.buttons & 0x0001) != 0;

        if ((!hasAutoCalibrated && rawUnityRot != Quaternion.identity) || recenterPressed)
        {
            calibrationOffset = Quaternion.Inverse(rawUnityRot);
            hasAutoCalibrated = true;
        }

        // Uppdatera handens rotation relativt till kalibreringen
        if (handPoint != null)
        {
            handPoint.rotation = calibrationOffset * rawUnityRot;
        }

        // Läs av ZR eller ZL
        bool zrIsDown = state.triggerR > 0.5f || state.triggerL > 0.5f ||
                        (state.buttons & 0x0400) != 0 || (state.buttons & 0x0800) != 0;
        bool zrPressed = zrIsDown && !prevZrState;
        bool zrReleased = !zrIsDown && prevZrState;
        prevZrState = zrIsDown;

        if (zrPressed && heldFood == null)
        {
            TryGrabFromConveyor();
        }

        if (heldFood != null)
        {
            Quaternion currentOrientation = handPoint != null ? handPoint.rotation : transform.rotation;

            JoyConThrowHandler.ThrowData throwData = throwHandler.ProcessThrow(
                imu.gyroX, imu.gyroY, imu.gyroZ,
                currentOrientation,
                zrPressed, zrReleased
            );

            if (throwData.hasThrown)
            {
                ReleaseAndThrow(throwData.power, throwData.throwDirection);
            }
        }
    }

    private Quaternion GetMappedQuaternion(JoyShockNative.MOTION_STATE m)
    {
        switch (axisMode)
        {
            case AxisMapping.VerticalLeftJoyCon:
                return new Quaternion(m.quatX, -m.quatZ, m.quatY, m.quatW);
            case AxisMapping.HorizontalSideways:
                return new Quaternion(-m.quatY, -m.quatZ, m.quatX, m.quatW);
            case AxisMapping.VerticalRightJoyCon:
            default:
                return new Quaternion(-m.quatX, -m.quatZ, -m.quatY, m.quatW);
        }
    }

    void TryGrabFromConveyor()
    {
        Collider[] hitColliders = Physics.OverlapSphere(handPoint.position, grabRadius);
        GameObject closestFood = null;
        float closestDistance = Mathf.Infinity;

        foreach (var hit in hitColliders)
        {
            if (hit.CompareTag("Food"))
            {
                float dist = Vector3.Distance(handPoint.position, hit.transform.position);
                if (dist < closestDistance)
                {
                    closestDistance = dist;
                    closestFood = hit.gameObject;
                }
            }
        }

        if (closestFood != null)
        {
            heldFood = closestFood;
            Rigidbody rb = heldFood.GetComponent<Rigidbody>();
            if (rb != null) rb.isKinematic = true;

            heldFood.transform.SetParent(handPoint);
            heldFood.transform.localPosition = Vector3.zero;
        }
    }

    void ReleaseAndThrow(float power, Vector3 direction)
    {
        if (heldFood == null) return;

        heldFood.transform.SetParent(null);
        Rigidbody rb = heldFood.GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.isKinematic = false;
            rb.AddForce(direction * power * throwForceMultiplier, ForceMode.Impulse);
        }

        heldFood = null;
    }

    void OnDrawGizmosSelected()
    {
        if (handPoint != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(handPoint.position, grabRadius);
        }
    }

    void OnApplicationQuit()
    {
        JoyShockNative.JSLDisconnectAndDisposeAll();
    }
}