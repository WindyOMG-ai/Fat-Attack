using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

[DisallowMultipleComponent]
public class JoyConController : MonoBehaviour
{
    private const int MaxDevices = 16;
    private readonly int[] deviceHandles = new int[MaxDevices];
    private int connectedDevices = 0;

    [Header("Hand & Grepp")]
    public Transform handPoint;
    [Min(0.1f)] public float grabRadius = 1.5f;
    public string foodTag = "Food";

    [Header("IRL-Sikte & Känslighet")]
    public Transform aimCamera;
    [Range(0.5f, 3f)] public float horizontalAimMultiplier = 1.4f;
    [Range(0.5f, 3f)] public float verticalAimMultiplier = 1.2f;
    [Range(0f, 0.5f)] public float baseUpwardArc = 0.15f;

    [Header("Kastfysik & Svinglås")]
    [Min(0.1f)] public float minThrowSpeed = 7f;
    [Min(1f)] public float maxThrowSpeed = 20f;
    [Range(0.005f, 0.1f)] public float gyroSensitivity = 0.03f;
    public float swingLockThreshold = 140f;
    [Range(0.05f, 0.35f)] public float swingSampleWindow = 0.15f;
    [Range(1f, 35f)] public float rotationSmoothing = 22f;

    [Header("Sikteslinje & Landningspunkt")]
    public bool showTrajectory = true;
    public bool showAimLineEvenWhenEmpty = true;
    [Range(10, 60)] public int trajectoryPoints = 35;
    [Range(0.01f, 0.1f)] public float trajectoryTimeStep = 0.035f;
    public Color trajectoryStartColor = new Color(0.2f, 0.95f, 1f, 0.95f);
    public Color trajectoryEndColor = new Color(0.2f, 0.95f, 1f, 0.1f);

    [Header("Kontroll & Axlar")]
    public AxisMapping axisMode = AxisMapping.Mode1_RightVertical;
    public bool invertPitch = false;
    public bool invertYaw = false;
    public bool invertRoll = false;
    public bool showDebugPointer = true;

    public enum AxisMapping
    {
        Mode1_RightVertical,
        Mode2_LeftVertical,
        Mode3_Horizontal,
        Mode4_RawUnity,
        Mode5_SwapYZ,
        Mode6_SwapXZ,
        Mode7_NegateXY,
        Mode8_NegateYZ
    }

    private LineRenderer lineRenderer;
    private Material lineMaterial;
    private GameObject landingMarker;
    private GameObject debugPointer;
    private Collider[] handColliders;

    private Quaternion calibrationOffset = Quaternion.identity;
    private Quaternion smoothedRotation = Quaternion.identity;
    private bool hasAutoCalibrated = false;

    private Vector3 lockedThrowDirection = Vector3.forward;
    private bool isSwingLocked = false;

    private GameObject heldFood = null;
    private Rigidbody heldFoodRb = null;
    private bool prevGrabDown = false;

    private struct SwingSample
    {
        public float time;
        public float speed;
    }

    private readonly List<SwingSample> swingHistory = new List<SwingSample>(32);

    private void Awake()
    {
        if (aimCamera == null && Camera.main != null)
            aimCamera = Camera.main.transform;

        if (handPoint != null)
            handColliders = handPoint.GetComponentsInChildren<Collider>();

        SetupTrajectoryLine();
        SetupLandingMarker();


        /*
        if (showDebugPointer && handPoint != null)
        {
            debugPointer = GameObject.CreatePrimitive(PrimitiveType.Cube);
            debugPointer.name = "HandForwardPointer";
            Destroy(debugPointer.GetComponent<Collider>());
            debugPointer.transform.SetParent(handPoint, false);
            debugPointer.transform.localPosition = new Vector3(0f, 0f, 0.65f);
            debugPointer.transform.localScale = new Vector3(0.15f, 0.15f, 0.8f);
        }
        */
    }

    private void Start()
    {
        InputSystem.settings.maxEventBytesPerUpdate = 0;

        connectedDevices = JoyShockNative.JSLConnectDevices();
        if (connectedDevices > 0)
        {
            JoyShockNative.JSLGetConnectedDeviceHandles(deviceHandles, Mathf.Min(connectedDevices, MaxDevices));
        }

        Debug.Log($"[JoyCon] Redo (IRL-sikte). Anslutna kontroller: {connectedDevices}");
    }

    private void Update()
    {
        if (connectedDevices <= 0) return;

        int handle = deviceHandles[0];
        JoyShockNative.IMU_STATE imu = JoyShockNative.JSLGetIMUState(handle);
        JoyShockNative.JOY_SHOCK_STATE state = JoyShockNative.JSLGetSimpleState(handle);
        JoyShockNative.MOTION_STATE motion = JoyShockNative.JSLGetMotionState(handle);

        Quaternion rawUnityRot = GetMappedQuaternion(motion);
        const int recenterMask = 0x0020 | 0x0010 | 0x0002 | 0x0001 | 0x4000 | 0x8000;
        bool recenterPressed = (state.buttons & recenterMask) != 0;

        if ((!hasAutoCalibrated && IsValidQuaternion(rawUnityRot)) || recenterPressed)
        {
            calibrationOffset = Quaternion.Inverse(rawUnityRot);
            smoothedRotation = Quaternion.identity;
            hasAutoCalibrated = true;
            isSwingLocked = false;
        }

        Quaternion targetRot = calibrationOffset * rawUnityRot;
        float t = 1f - Mathf.Exp(-rotationSmoothing * Time.deltaTime);
        smoothedRotation = Quaternion.Slerp(smoothedRotation, targetRot, t);

        if (handPoint != null)
        {
            handPoint.rotation = smoothedRotation;
        }

        bool grabDown = state.triggerR > 0.5f || state.triggerL > 0.5f ||
                        (state.buttons & (0x0400 | 0x0800)) != 0;
        bool grabPressed = grabDown && !prevGrabDown;
        bool grabReleased = !grabDown && prevGrabDown;
        prevGrabDown = grabDown;

        if (grabPressed && heldFood == null)
        {
            TryGrabClosestFood();
        }

        float currentAngularSpeed = new Vector3(imu.gyroX, imu.gyroY, imu.gyroZ).magnitude;
        Vector3 liveAimDir = CalculateIRLAimDirection(smoothedRotation);

        if (heldFood != null)
        {
            RecordSwingSample(currentAngularSpeed);

            if (!isSwingLocked && currentAngularSpeed > swingLockThreshold)
            {
                isSwingLocked = true;
            }
            else if (!isSwingLocked)
            {
                lockedThrowDirection = liveAimDir;
            }
        }
        else
        {
            isSwingLocked = false;
            lockedThrowDirection = liveAimDir;
        }

        Vector3 activeDir = isSwingLocked ? lockedThrowDirection : liveAimDir;
        float throwSpeed = minThrowSpeed + 3f;

        if (heldFood != null)
        {
            float peakSwing = GetPeakSwingSpeed();
            throwSpeed = Mathf.Clamp(minThrowSpeed + (peakSwing * gyroSensitivity), minThrowSpeed, maxThrowSpeed);

            if (grabReleased)
            {
                ReleaseAndThrow(activeDir, throwSpeed);
                isSwingLocked = false;
            }
        }

        if (showTrajectory && (heldFood != null || showAimLineEvenWhenEmpty))
        {
            Vector3 origin = handPoint != null ? handPoint.position : transform.position;
            DrawTrajectory(origin, activeDir * throwSpeed);
        }
        else
        {
            HideTrajectory();
        }
    }

    private Vector3 CalculateIRLAimDirection(Quaternion controllerRot)
    {
        Transform refTransform = aimCamera != null ? aimCamera : (Camera.main != null ? Camera.main.transform : transform);

        Vector3 localForward = controllerRot * Vector3.forward;
        float yawAngle = Mathf.Atan2(localForward.x, localForward.z) * Mathf.Rad2Deg * horizontalAimMultiplier;
        float pitchAngle = Mathf.Asin(Mathf.Clamp(localForward.y, -0.95f, 0.95f)) * Mathf.Rad2Deg * verticalAimMultiplier;

        yawAngle = Mathf.Clamp(yawAngle, -80f, 80f);
        pitchAngle = Mathf.Clamp(pitchAngle, -25f, 60f);

        Vector3 flatCamForward = Vector3.ProjectOnPlane(refTransform.forward, Vector3.up);
        if (flatCamForward.sqrMagnitude < 0.0001f)
            flatCamForward = Vector3.forward;
        flatCamForward.Normalize();

        Quaternion yawRot = Quaternion.AngleAxis(yawAngle, Vector3.up);
        Vector3 horizontalDir = yawRot * flatCamForward;
        Vector3 rightAxis = Vector3.Cross(Vector3.up, horizontalDir).normalized;
        Quaternion pitchRot = Quaternion.AngleAxis(-pitchAngle, rightAxis);

        Vector3 aimedDir = (pitchRot * horizontalDir) + Vector3.up * baseUpwardArc;
        return aimedDir.normalized;
    }

    private void RecordSwingSample(float angularSpeed)
    {
        float now = Time.time;
        swingHistory.Add(new SwingSample { time = now, speed = angularSpeed });

        for (int i = swingHistory.Count - 1; i >= 0; i--)
        {
            if (now - swingHistory[i].time > swingSampleWindow)
                swingHistory.RemoveAt(i);
        }
    }

    private float GetPeakSwingSpeed()
    {
        float peak = 0f;
        for (int i = 0; i < swingHistory.Count; i++)
        {
            if (swingHistory[i].speed > peak)
                peak = swingHistory[i].speed;
        }
        return peak;
    }

    private void TryGrabClosestFood()
    {
        if (handPoint == null) return;

        Collider[] hits = Physics.OverlapSphere(handPoint.position, grabRadius);
        GameObject closest = null;
        float closestDistSq = float.PositiveInfinity;

        for (int i = 0; i < hits.Length; i++)
        {
            Collider col = hits[i];
            if (col == null || !IsTagMatch(col.gameObject, foodTag)) continue;

            float distSq = (col.transform.position - handPoint.position).sqrMagnitude;
            if (distSq < closestDistSq)
            {
                closestDistSq = distSq;
                closest = col.gameObject;
            }
        }

        if (closest == null) return;

        heldFood = closest;
        heldFoodRb = heldFood.GetComponent<Rigidbody>();
        swingHistory.Clear();
        isSwingLocked = false;

        if (heldFoodRb != null)
        {
            if (!heldFoodRb.isKinematic)
            {
                heldFoodRb.linearVelocity = Vector3.zero;
                heldFoodRb.angularVelocity = Vector3.zero;
            }
            heldFoodRb.isKinematic = true;
        }

        SetIgnoreHandCollision(heldFood, true);

        heldFood.transform.SetParent(handPoint, worldPositionStays: false);
        heldFood.transform.localPosition = Vector3.zero;
        heldFood.transform.localRotation = Quaternion.identity;
    }

    private void ReleaseAndThrow(Vector3 direction, float speed)
    {
        if (heldFood == null) return;

        GameObject thrownObject = heldFood;
        Rigidbody rb = heldFoodRb;

        heldFood = null;
        heldFoodRb = null;

        thrownObject.transform.SetParent(null, worldPositionStays: true);

        if (rb != null)
        {
            rb.isKinematic = false;
            rb.linearVelocity = direction * speed;
            rb.angularVelocity = Random.insideUnitSphere * 4f;
        }

        StartCoroutine(ReenableHandCollisionAfterDelay(thrownObject, 0.25f));
    }

    private void SetIgnoreHandCollision(GameObject food, bool ignore)
    {
        if (food == null || handColliders == null || handColliders.Length == 0) return;

        Collider[] foodColliders = food.GetComponentsInChildren<Collider>();
        for (int i = 0; i < handColliders.Length; i++)
        {
            if (handColliders[i] == null) continue;
            for (int j = 0; j < foodColliders.Length; j++)
            {
                if (foodColliders[j] != null)
                    Physics.IgnoreCollision(handColliders[i], foodColliders[j], ignore);
            }
        }
    }

    private IEnumerator ReenableHandCollisionAfterDelay(GameObject food, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (food != null)
            SetIgnoreHandCollision(food, false);
    }

    private static bool IsTagMatch(GameObject obj, string tagName)
    {
        if (string.IsNullOrEmpty(tagName)) return false;
        try { return obj.CompareTag(tagName); }
        catch (UnityException) { return false; }
    }

    private static bool IsValidQuaternion(Quaternion q)
    {
        float magSq = q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w;
        return magSq > 0.0001f && q != Quaternion.identity;
    }

    private Quaternion GetMappedQuaternion(JoyShockNative.MOTION_STATE m)
    {
        Quaternion q;
        switch (axisMode)
        {
            case AxisMapping.Mode2_LeftVertical:
                q = new Quaternion(m.quatX, -m.quatZ, m.quatY, m.quatW);
                break;
            case AxisMapping.Mode3_Horizontal:
                q = new Quaternion(-m.quatY, -m.quatZ, m.quatX, m.quatW);
                break;
            case AxisMapping.Mode4_RawUnity:
                q = new Quaternion(m.quatX, m.quatY, m.quatZ, m.quatW);
                break;
            case AxisMapping.Mode5_SwapYZ:
                q = new Quaternion(m.quatX, m.quatZ, m.quatY, m.quatW);
                break;
            case AxisMapping.Mode6_SwapXZ:
                q = new Quaternion(m.quatZ, m.quatY, m.quatX, m.quatW);
                break;
            case AxisMapping.Mode7_NegateXY:
                q = new Quaternion(-m.quatX, -m.quatY, m.quatZ, m.quatW);
                break;
            case AxisMapping.Mode8_NegateYZ:
                q = new Quaternion(m.quatX, -m.quatY, -m.quatZ, m.quatW);
                break;
            case AxisMapping.Mode1_RightVertical:
            default:
                q = new Quaternion(-m.quatX, -m.quatZ, -m.quatY, m.quatW);
                break;
        }

        Vector3 euler = q.eulerAngles;
        if (invertPitch) euler.x = -euler.x;
        if (invertYaw) euler.y = -euler.y;
        if (invertRoll) euler.z = -euler.z;
        return Quaternion.Euler(euler);
    }

    private void SetupTrajectoryLine()
    {
        lineRenderer = GetComponent<LineRenderer>();
        if (lineRenderer == null)
            lineRenderer = gameObject.AddComponent<LineRenderer>();

        Shader shader = Shader.Find("Sprites/Default");
        if (shader == null) shader = Shader.Find("Unlit/Color");

        lineMaterial = new Material(shader);
        lineRenderer.material = lineMaterial;
        lineRenderer.positionCount = trajectoryPoints;
        lineRenderer.startWidth = 0.07f;
        lineRenderer.endWidth = 0.02f;
        lineRenderer.startColor = trajectoryStartColor;
        lineRenderer.endColor = trajectoryEndColor;
        lineRenderer.useWorldSpace = true;
        lineRenderer.enabled = false;
    }

    private void SetupLandingMarker()
    {
        landingMarker = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        landingMarker.name = "AimLandingMarker";
        landingMarker.transform.localScale = Vector3.one * 0.22f;
        Destroy(landingMarker.GetComponent<Collider>());

        Renderer r = landingMarker.GetComponent<Renderer>();
        if (r != null && lineMaterial != null)
        {
            r.material = lineMaterial;
            r.material.color = trajectoryStartColor;
        }
        landingMarker.SetActive(false);
    }

    private void DrawTrajectory(Vector3 startPos, Vector3 initialVelocity)
    {
        if (lineRenderer == null) return;

        if (lineRenderer.positionCount != trajectoryPoints)
            lineRenderer.positionCount = trajectoryPoints;

        lineRenderer.enabled = true;
        Vector3 prevPoint = startPos;
        bool hitSurface = false;

        for (int i = 0; i < trajectoryPoints; i++)
        {
            float t = i * trajectoryTimeStep;
            Vector3 point = startPos + initialVelocity * t + 0.5f * Physics.gravity * (t * t);

            if (i > 0 && !hitSurface && Physics.Linecast(prevPoint, point, out RaycastHit hit))
            {
                lineRenderer.SetPosition(i, hit.point);
                if (landingMarker != null)
                {
                    landingMarker.SetActive(true);
                    landingMarker.transform.position = hit.point + Vector3.up * 0.05f;
                }
                for (int j = i + 1; j < trajectoryPoints; j++)
                    lineRenderer.SetPosition(j, hit.point);

                hitSurface = true;
                break;
            }

            lineRenderer.SetPosition(i, point);
            prevPoint = point;
        }

        if (!hitSurface && landingMarker != null)
            landingMarker.SetActive(false);
    }

    private void HideTrajectory()
    {
        if (lineRenderer != null && lineRenderer.enabled)
            lineRenderer.enabled = false;
        if (landingMarker != null && landingMarker.activeSelf)
            landingMarker.SetActive(false);
    }

    private void OnDrawGizmosSelected()
    {
        if (handPoint != null)
        {
            Gizmos.color = Color.yellow;
            Gizmos.DrawWireSphere(handPoint.position, grabRadius);
        }
    }

    private void OnDestroy()
    {
        if (lineMaterial != null) Destroy(lineMaterial);
        if (landingMarker != null) Destroy(landingMarker);
        if (debugPointer != null) Destroy(debugPointer);
    }

    private void OnApplicationQuit()
    {
        if (connectedDevices > 0)
        {
            JoyShockNative.JSLDisconnectAndDisposeAll();
            connectedDevices = 0;
        }
    }
}