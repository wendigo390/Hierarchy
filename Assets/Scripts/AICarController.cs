using System.Collections.Generic;
using UnityEngine;

[RequireComponent(typeof(RaceCarControllerIA))]
public class AICarController : MonoBehaviour
{
    [Header("Waypoints")]
    public WaypointContainer waypointContainer;
    public List<Transform> waypoints;
    public int currentWaypoint;
    public float waypointRange = 12f;

    [Header("Conduccion")]
    public float maximumAngle = 50f;
    public float maximumSpeed = 150f;
    [Range(0f, 1f)] public float gasReductionInCurves = 0.3f;

    [Header("Frenado anticipado")]
    public float minSpeedForBraking = 15f;
    public float maxBrakeInCurves = 1f;
    public int lookaheadSegments = 50;
    public float brakeDistanceFactor = 3.5f;
    [Range(0.1f, 1f)] public float cornerEntrySpeedFactor = 0.35f;
    [Range(1f, 3f)] public float cornerSharpnessPower = 2f;
    public int cornerDetectionWindow = 12;
    [Range(0.5f, 1f)] public float highSpeedSteeringFactor = 0.72f;

    [Header("Control de gas")]
    public bool enableDynamicGas = true;
    public float torqueLossThreshold = 2f;
    [Range(0.5f, 1.2f)] public float gasLiftFactor = 0.8f;

    [Header("Debug")]
    public string dbEstado = "Iniciando";
    public float dbSpeed;
    public float dbRPM;
    public int dbGear;
    public float dbAngle;
    public float dbTargetSpeed;
    public float dbUpcomingSharpness;
    public float dbGasTarget;
    public float dbGasDampen;
    public float dbDynamicGasRed;
    public float dbSteer;
    public float dbBrake;
    public int dbWpIndex;
    public int dbWpTotal;
    public float dbWpDist;
    public float dbAngleDeltaRate;

    [Header("Debug: Overlay")]
    public bool showOnScreenDebug;
    public float panelX = 10f;
    public float panelY = 10f;

    private RaceCarControllerIA car;
    private bool routeReady;
    private float smoothedGas = 1f;
    private float previousAngle;
    private int debugTick;

    private void Awake()
    {
        FindCarController();
        ApplyDefaults();
    }

    private void Start()
    {
        PrepareRoute();
    }

    private void OnEnable()
    {
        FindCarController();
        ApplyDefaults();
        routeReady = false;
        smoothedGas = 1f;

        if (car != null)
        {
            car.aiGasInput = 1f;
            car.aiSteeringInput = 0f;
            car.aiBrakeInput = 0f;
        }
    }

    private void Update()
    {
        if (!routeReady && !PrepareRoute())
        {
            SetInputs(0f, 0f, 1f);
            return;
        }

        AdvancePassedWaypoints();

        float speed = Mathf.Abs(car.speed);
        int targetIndex = GetTargetWaypointIndex(speed);
        Transform target = waypoints[targetIndex];

        Vector3 localTarget = transform.InverseTransformPoint(target.position);
        float angle = Mathf.Atan2(localTarget.x, localTarget.z) * Mathf.Rad2Deg;
        float steer = Mathf.Clamp(
            angle / Mathf.Max(1f, maximumAngle),
            -1f,
            1f);

        float curveRatio = CalculateUpcomingCurve();
        float targetSpeed = Mathf.Lerp(
            maximumSpeed,
            maximumSpeed * cornerEntrySpeedFactor,
            Mathf.Pow(curveRatio, cornerSharpnessPower));

        float gasTarget;
        float brake;

        // The launch override prevents curve calculations or a waypoint behind
        // the car from holding a bot stationary at the starting grid.
        if (speed < 8f)
        {
            gasTarget = 1f;
            brake = 0f;
        }
        else
        {
            float steeringReduction =
                Mathf.Abs(steer) * gasReductionInCurves;
            gasTarget = Mathf.Clamp01(1f - steeringReduction);

            if (speed > targetSpeed)
            {
                float excess =
                    (speed - targetSpeed) / Mathf.Max(1f, maximumSpeed);
                float brakeLimit =
                    maxBrakeInCurves > 1f
                        ? 1f
                        : Mathf.Clamp01(maxBrakeInCurves);
                brake = Mathf.Clamp01(excess * 3f) * brakeLimit;
                gasTarget *= 1f - brake;
            }
            else
            {
                brake = 0f;
            }
        }

        smoothedGas = Mathf.MoveTowards(
            smoothedGas,
            gasTarget,
            Time.deltaTime * 2.5f);

        SetInputs(smoothedGas, steer, brake);
        UpdateDebug(target, angle, steer, targetSpeed, curveRatio, brake);
    }

    public void ResetToNearestWaypoint()
    {
        routeReady = false;
        PrepareRoute();
    }

    private void FindCarController()
    {
        if (car != null) return;

        car = GetComponent<RaceCarControllerIA>();
        if (car == null)
            car = GetComponentInChildren<RaceCarControllerIA>(true);
        if (car == null)
            car = GetComponentInParent<RaceCarControllerIA>();

        if (car == null)
            Debug.LogError(
                $"[AI:{name}] No se encontro RaceCarControllerIA.");
    }

    private void ApplyDefaults()
    {
        if (waypointRange < 2f) waypointRange = 12f;
        if (maximumAngle < 10f) maximumAngle = 50f;
        if (maximumSpeed < 20f) maximumSpeed = 150f;
        if (minSpeedForBraking < 1f) minSpeedForBraking = 15f;
        if (lookaheadSegments < 2) lookaheadSegments = 20;
        if (cornerDetectionWindow < 2) cornerDetectionWindow = 8;
        if (cornerEntrySpeedFactor <= 0f)
            cornerEntrySpeedFactor = 0.35f;
        if (cornerSharpnessPower < 1f)
            cornerSharpnessPower = 2f;
        if (gasReductionInCurves <= 0f)
            gasReductionInCurves = 0.3f;
    }

    private bool PrepareRoute()
    {
        FindCarController();
        if (car == null) return false;

        if ((waypoints == null || waypoints.Count == 0) &&
            waypointContainer != null)
        {
            waypoints =
                new List<Transform>(waypointContainer.waypoints);
        }

        if (waypoints == null) return false;

        waypoints.RemoveAll(waypoint => waypoint == null);
        if (waypoints.Count < 2)
        {
            dbEstado = "Sin waypoints";
            return false;
        }

        int nearest = FindClosestWaypointIndex();
        currentWaypoint = (nearest + 1) % waypoints.Count;
        previousAngle = 0f;
        routeReady = true;

        Debug.Log(
            $"[AI:{name}] Ruta lista: {waypoints.Count} waypoints, " +
            $"inicio={currentWaypoint}.");
        return true;
    }

    private int FindClosestWaypointIndex()
    {
        int closest = 0;
        float bestDistance = float.MaxValue;

        for (int i = 0; i < waypoints.Count; i++)
        {
            float distance =
                (waypoints[i].position - transform.position).sqrMagnitude;
            if (distance >= bestDistance) continue;

            bestDistance = distance;
            closest = i;
        }

        return closest;
    }

    private void AdvancePassedWaypoints()
    {
        int guard = Mathf.Min(waypoints.Count, 8);

        for (int i = 0; i < guard; i++)
        {
            Transform waypoint = waypoints[currentWaypoint];
            Vector3 localPoint =
                transform.InverseTransformPoint(waypoint.position);
            float distance =
                Vector3.Distance(transform.position, waypoint.position);

            if (distance > waypointRange && localPoint.z > 0f) break;

            currentWaypoint =
                (currentWaypoint + 1) % waypoints.Count;
        }
    }

    private int GetTargetWaypointIndex(float speed)
    {
        int speedLookahead =
            Mathf.Clamp(Mathf.RoundToInt(speed / 30f), 1, 6);
        return (currentWaypoint + speedLookahead - 1) % waypoints.Count;
    }

    private float CalculateUpcomingCurve()
    {
        int count = waypoints.Count;
        int samples = Mathf.Min(
            Mathf.Max(2, lookaheadSegments),
            count - 1);
        int stride = Mathf.Max(1, cornerDetectionWindow);
        float sharpestAngle = 0f;

        for (int i = 0; i < samples; i += stride)
        {
            int a = (currentWaypoint + i) % count;
            int b = (a + 1) % count;
            int c = (a + stride) % count;
            int d = (c + 1) % count;

            Vector3 first =
                waypoints[b].position - waypoints[a].position;
            Vector3 second =
                waypoints[d].position - waypoints[c].position;

            if (first.sqrMagnitude < 0.01f ||
                second.sqrMagnitude < 0.01f)
            {
                continue;
            }

            sharpestAngle = Mathf.Max(
                sharpestAngle,
                Vector3.Angle(first, second));
        }

        return Mathf.Clamp01(
            sharpestAngle / Mathf.Max(1f, maximumAngle));
    }

    private void SetInputs(float gas, float steer, float brake)
    {
        if (car == null) return;

        car.aiGasInput = Mathf.Clamp(gas, -1f, 1f);
        car.aiSteeringInput = Mathf.Clamp(steer, -1f, 1f);
        car.aiBrakeInput = Mathf.Clamp01(brake);
    }

    private void UpdateDebug(
        Transform target,
        float angle,
        float steer,
        float targetSpeed,
        float curveRatio,
        float brake)
    {
        float distance =
            Vector3.Distance(transform.position, target.position);
        float angleRate =
            (Mathf.Abs(angle) - previousAngle) /
            Mathf.Max(Time.deltaTime, 0.001f);
        previousAngle = Mathf.Abs(angle);

        dbEstado = $"wp{currentWaypoint}/{waypoints.Count}";
        dbSpeed = car.speed;
        dbRPM = car.RPM;
        dbGear = car.currentGear;
        dbAngle = angle;
        dbTargetSpeed = targetSpeed;
        dbUpcomingSharpness = curveRatio;
        dbGasTarget = car.aiGasInput;
        dbGasDampen = smoothedGas;
        dbDynamicGasRed = gasReductionInCurves;
        dbSteer = steer;
        dbBrake = brake;
        dbWpIndex = currentWaypoint;
        dbWpTotal = waypoints.Count;
        dbWpDist = distance;
        dbAngleDeltaRate = angleRate;

        if (++debugTick < 120) return;
        debugTick = 0;
        Debug.Log(
            $"[AI:{name}] wp={currentWaypoint} gas={car.aiGasInput:F2} " +
            $"brake={car.aiBrakeInput:F2} steer={steer:F2} " +
            $"speed={car.speed:F1}");
    }
}
