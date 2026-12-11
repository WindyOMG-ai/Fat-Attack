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

    
    [Header("Turordning")]
    public TurnController turnController;
    
    [Tooltip("Sekunder att vänta efter att sista matbiten i listan kastats innan turen byts.")]
    [Min(0.1f)] public float endTurnDelayAfterLastThrow = 2.0f;

    [Header("Kontroll-inställning")]
    [Tooltip("Kryssa i om Player 1 och Player 2 har varsin Joy-Con (0 och 1). Lämna urkryssad om ni delar på en Joy-Con.")]
    public bool twoSeparateControllers = false;

    [Header("Player 1")]
    public Transform player1HandPoint;
    public Transform player1Camera;

    [Header("Player 2")]
    public Transform player2HandPoint;
    public Transform player2Camera;

    [Header("Mat-lista (Dra in dina mat-prefabs här)")]
    public List<GameObject> foodPrefabs = new List<GameObject>();
    [Min(1)] public int throwsPerTurn = 2;

    [Header("Kastriktning (Rakt fram)")]
    [Range(0f, 45f)] public float throwUpwardAngle = 15f;

    [Header("Kaststyrka (Sving)")]
    [Min(0.1f)] public float minThrowSpeed = 5f;
    [Min(1f)] public float maxThrowSpeed = 22f;
    [Range(0.002f, 0.08f)] public float gyroSensitivity = 0.015f;
    [Range(0f, 300f)] public float swingDeadzone = 60f;
    [Range(0.05f, 0.35f)] public float swingSampleWindow = 0.15f;

    [Header("Sikteslinje & Landningspunkt")]
    public bool showTrajectory = true;
    public bool showAimLineEvenWhenEmpty = true;
    [Range(10, 60)] public int trajectoryPoints = 35;
    [Range(0.01f, 0.1f)] public float trajectoryTimeStep = 0.035f;
    public Color trajectoryStartColor = new Color(0.2f, 0.95f, 1f, 0.95f);
    public Color trajectoryEndColor = new Color(0.2f, 0.95f, 1f, 0.1f);

    private readonly List<GameObject> remainingFood = new List<GameObject>();
    private bool waitingForTurnPass = false;
    private Coroutine passTurnCoroutine;

    private int activePlayerIndex = 0;
    private Transform activeHandPoint;
    private Transform activeCamera;
    private Collider[] activeHandColliders;

    private LineRenderer lineRenderer;
    private Material lineMaterial;
    private GameObject landingMarker;

    private GameObject heldFood = null;
    private Rigidbody heldFoodRb = null;
    private bool prevGrabDown = false;

    private struct SwingSample
    {
        public float time;
        public float speed;
    }

    private readonly List<SwingSample> swingHistory = new List<SwingSample>(64);

    private void Awake()
    {
        if (turnController == null)
            turnController = FindAnyObjectByType<TurnController>();

        SetupTrajectoryLine();
        SetupLandingMarker();
        SetActivePlayer(0);
    }

    private void Start()
    {
        InputSystem.settings.maxEventBytesPerUpdate = 0;

        connectedDevices = JoyShockNative.JSLConnectDevices();
        if (connectedDevices > 0)
        {
            JoyShockNative.JSLGetConnectedDeviceHandles(deviceHandles, Mathf.Min(connectedDevices, MaxDevices));
        }

        Debug.Log($"[JoyCon] Redo. Anslutna kontroller: {connectedDevices}");
    }

    public void SetActivePlayer(int playerIndex)
    {
        if (passTurnCoroutine != null)
        {
            StopCoroutine(passTurnCoroutine);
            passTurnCoroutine = null;
        }
        waitingForTurnPass = false;

        if (heldFood != null)
        {
            Destroy(heldFood);
            heldFood = null;
            heldFoodRb = null;
        }

        remainingFood.Clear();
        if (foodPrefabs != null)
        {
            List<GameObject> tempPool = new List<GameObject>();
            for (int i = 0; i < foodPrefabs.Count; i++)
            {
                if (foodPrefabs[i] != null)
                    tempPool.Add(foodPrefabs[i]);
            }

            int count = Mathf.Min(throwsPerTurn, tempPool.Count);
            for (int i = 0; i < count; i++)
            {
                int randomIndex = Random.Range(0, tempPool.Count);
                remainingFood.Add(tempPool[randomIndex]);
                tempPool.RemoveAt(randomIndex);
            }
        }

        activePlayerIndex = playerIndex;
        prevGrabDown = false;
        swingHistory.Clear();

        if (playerIndex == 0)
        {
            activeHandPoint = player1HandPoint;
            activeCamera = player1Camera;
        }
        else
        {
            activeHandPoint = player2HandPoint;
            activeCamera = player2Camera;
        }

        activeHandColliders = activeHandPoint != null
            ? activeHandPoint.GetComponentsInChildren<Collider>()
            : null;
    }

    private void Update()
    {
        if (connectedDevices <= 0 || waitingForTurnPass) return;

        int deviceSlot = twoSeparateControllers ? activePlayerIndex : 0;
        if (deviceSlot >= connectedDevices) return;

        int handle = deviceHandles[deviceSlot];
        JoyShockNative.IMU_STATE imu = JoyShockNative.JSLGetIMUState(handle);
        JoyShockNative.JOY_SHOCK_STATE state = JoyShockNative.JSLGetSimpleState(handle);

        Vector3 throwDir = GetForwardThrowDirection();

        if (activeHandPoint != null)
        {
            activeHandPoint.rotation = Quaternion.LookRotation(throwDir, Vector3.up);
        }

        bool grabDown = state.triggerR > 0.5f || state.triggerL > 0.5f ||
                        (state.buttons & (0x0400 | 0x0800)) != 0;
        bool grabPressed = grabDown && !prevGrabDown;
        bool grabReleased = !grabDown && prevGrabDown;
        prevGrabDown = grabDown;

        if (grabPressed && heldFood == null && remainingFood.Count > 0)
        {
            SpawnNextFoodInHand();
        }

        float currentAngularSpeed = new Vector3(imu.gyroX, imu.gyroY, imu.gyroZ).magnitude;
        RecordSwingSample(currentAngularSpeed);

        float throwSpeed = minThrowSpeed;

        if (heldFood != null)
        {
            float peakSwing = Mathf.Max(0f, GetPeakSwingSpeed() - swingDeadzone);
            throwSpeed = Mathf.Clamp(minThrowSpeed + (peakSwing * gyroSensitivity), minThrowSpeed, maxThrowSpeed);

            if (grabReleased)
            {
                ReleaseAndThrow(throwDir, throwSpeed);
            }
        }

        if (showTrajectory && (heldFood != null || (showAimLineEvenWhenEmpty && remainingFood.Count > 0)))
        {
            Vector3 origin = activeHandPoint != null ? activeHandPoint.position : transform.position;
            DrawTrajectory(origin, throwDir * throwSpeed);
        }
        else
        {
            HideTrajectory();
        }
    }

    private void SpawnNextFoodInHand()
    {
        if (remainingFood.Count == 0) return;

        int randomIndex = Random.Range(0, remainingFood.Count);
        GameObject prefabToSpawn = remainingFood[randomIndex];
        remainingFood.RemoveAt(randomIndex);

        Transform spawnParent = activeHandPoint != null ? activeHandPoint : transform;
        GameObject spawned = Instantiate(prefabToSpawn, spawnParent.position, Quaternion.identity);
        HoldFoodObject(spawned);
    }

    private void HoldFoodObject(GameObject targetFood)
    {
        heldFood = targetFood;
        heldFoodRb = heldFood.GetComponent<Rigidbody>();
        swingHistory.Clear();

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

        Transform targetParent = activeHandPoint != null ? activeHandPoint : transform;
        heldFood.transform.SetParent(targetParent, worldPositionStays: false);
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

        if (remainingFood.Count == 0 && turnController != null)
        {
            waitingForTurnPass = true;
            HideTrajectory();
            passTurnCoroutine = StartCoroutine(PassTurnAfterDelay());
        }
    }

    private IEnumerator PassTurnAfterDelay()
    {
        yield return new WaitForSeconds(endTurnDelayAfterLastThrow);
        passTurnCoroutine = null;
        turnController.PassTurn();
    }

    private Vector3 GetForwardThrowDirection()
    {
        Transform refTransform = activeCamera != null ? activeCamera : (Camera.main != null ? Camera.main.transform : transform);

        Vector3 flatForward = Vector3.ProjectOnPlane(refTransform.forward, Vector3.up);
        if (flatForward.sqrMagnitude < 0.0001f)
            flatForward = Vector3.forward;
        flatForward.Normalize();

        Vector3 rightAxis = Vector3.Cross(Vector3.up, flatForward).normalized;
        Quaternion arcRotation = Quaternion.AngleAxis(-throwUpwardAngle, rightAxis);

        return (arcRotation * flatForward).normalized;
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

    private void SetIgnoreHandCollision(GameObject food, bool ignore)
    {
        if (food == null || activeHandColliders == null || activeHandColliders.Length == 0) return;

        Collider[] foodColliders = food.GetComponentsInChildren<Collider>();
        for (int i = 0; i < activeHandColliders.Length; i++)
        {
            if (activeHandColliders[i] == null) continue;
            for (int j = 0; j < foodColliders.Length; j++)
            {
                if (foodColliders[j] != null)
                    Physics.IgnoreCollision(activeHandColliders[i], foodColliders[j], ignore);
            }
        }
    }

    private IEnumerator ReenableHandCollisionAfterDelay(GameObject food, float delay)
    {
        yield return new WaitForSeconds(delay);
        if (food != null)
            SetIgnoreHandCollision(food, false);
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

    private void OnDestroy()
    {
        if (lineMaterial != null) Destroy(lineMaterial);
        if (landingMarker != null) Destroy(landingMarker);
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