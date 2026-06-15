using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public class RaceCarController : MonoBehaviour
{
    [Header("Wheels")]
    public WheelColliders colliders;
    public WheelMeshes wheelMeshes;
    public WheelParticles wheelParticles;

    [Header("Drive")]
    public float motorPower = 2600f;
    public float brakePower = 4500f;
    public float reversePower = 900f;
    public float forwardAcceleration = 11f;
    public float reverseAcceleration = 6f;
    public float maxReverseSpeed = 45f;
    [HideInInspector] public float speed;
    public float maxSpeed = 180f;
    public float maxSteeringAngle = 30f;

    [Header("Downforce")]
    public float downforceMultiplier = 180f;

    [Header("Engine UI / Audio")]
    public float RPM;
    public float redLine = 6500f;
    public float idleRPM = 800f;
    public TMP_Text rpmText;
    public TMP_Text gearText;
    public Transform rpmNeedle;
    public float minNeedleRotation;
    public float maxNeedleRotation;
    public int currentGear;
    public float[] gearRatios;
    public float differentialRatio = 3.5f;
    public AnimationCurve hpToRPMCurve;
    public float increaseGearRPM = 5800f;
    public float decreaseGearRPM = 2500f;
    public float changeGearTime = 0.5f;
    public int isEngineRunning;

    [Header("Visual")]
    public GameObject smokePrefab;
    public GameObject tireTrail;
    public Material brakeMaterial;
    public Color brakingColor;
    public float brakeColorIntensity;

    private Rigidbody playerRB;
    private float gasInput;
    private float brakeInput;
    private float steeringInput;
    private float currentBrake;
    private bool particlesReady;
    private int debugTick;

    private void Awake()
    {
        CacheRigidbody();
        EnsureRuntimeDefaults();
    }

    private void Start()
    {
        CacheRigidbody();
        EnsureRuntimeDefaults();
        SetRacePhysics();
        ConfigureWheelPhysics();
        SetupRaceUi();
        InitParticlesOnce();
        SetWheelFriction();
        isEngineRunning = 2;
    }

    private void OnEnable()
    {
        CacheRigidbody();
        EnsureRuntimeDefaults();
        SetRacePhysics();
        ConfigureWheelPhysics();
        ClearWheelForces();
        isEngineRunning = 2;
    }

    private void OnDisable()
    {
        ClearWheelForces();
    }

    private void Update()
    {
        ReadPlayerInput();
        UpdateSpeedAndEngineUi();
        ApplyWheelPositions();
        CheckParticles();

        if (++debugTick >= 120)
        {
            debugTick = 0;
            bool grounded = IsAnyDriveWheelGrounded();
            Debug.Log($"[RacePlayer:{name}] gas={gasInput:F2} brake={brakeInput:F2} steer={steeringInput:F2} speed={speed:F1} grounded={grounded} engine={isEngineRunning}");
        }
    }

    private void FixedUpdate()
    {
        ApplyMotor();
        ApplySteering();
        ApplyBrake();
        ApplyDownforce();
    }

    private void CacheRigidbody()
    {
        if (playerRB == null)
            playerRB = GetComponent<Rigidbody>()
                ?? GetComponentInParent<Rigidbody>()
                ?? GetComponentInChildren<Rigidbody>(true);
    }

    private void EnsureRuntimeDefaults()
    {
        if (motorPower < 500f) motorPower = 2600f;
        if (reversePower <= 0f) reversePower = 900f;
        if (forwardAcceleration <= 0f) forwardAcceleration = 11f;
        if (reverseAcceleration <= 0f) reverseAcceleration = 6f;
        if (maxReverseSpeed <= 0f) maxReverseSpeed = 45f;
        if (brakePower <= 0f || brakePower > 20000f) brakePower = 4500f;
        if (maxSpeed <= 20f) maxSpeed = 180f;
        if (maxSteeringAngle <= 0f) maxSteeringAngle = 30f;
        if (redLine <= 0f) redLine = 6500f;
        if (idleRPM <= 0f) idleRPM = 800f;
        if (downforceMultiplier <= 0f) downforceMultiplier = 180f;
        if (differentialRatio <= 0f) differentialRatio = 3.5f;
        if (gearRatios == null || gearRatios.Length == 0)
            gearRatios = new[] { 3.2f, 2.1f, 1.5f, 1.1f, 0.85f };
    }

    private void SetRacePhysics()
    {
        if (playerRB == null) return;

        playerRB.isKinematic = false;
        playerRB.useGravity = true;
        playerRB.mass = 1250f;
        playerRB.drag = 0.02f;
        playerRB.angularDrag = 2.5f;
        playerRB.centerOfMass = new Vector3(0f, -0.6f, 0.1f);
    }

    private void SetupRaceUi()
    {
        if (SceneManager.GetActiveScene().name != "MountainMap") return;

        rpmText = rpmText ?? GameObject.Find("RPMtext")?.GetComponent<TextMeshProUGUI>();
        gearText = gearText ?? GameObject.Find("GearText")?.GetComponent<TextMeshProUGUI>();
        if (rpmNeedle == null)
        {
            GameObject needle = GameObject.Find("needle");
            if (needle != null) rpmNeedle = needle.transform;
        }
    }

    private void ReadPlayerInput()
    {
        float rawGas = Input.GetAxis("Vertical");
        float rawSteer = Input.GetAxis("Horizontal");

        if (Mathf.Approximately(rawGas, 0f))
        {
            if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) rawGas = 1f;
            else if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) rawGas = -1f;
        }

        if (Mathf.Approximately(rawSteer, 0f))
        {
            if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) rawSteer = 1f;
            else if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) rawSteer = -1f;
        }

        steeringInput = Mathf.Clamp(rawSteer, -1f, 1f);

        float forwardSpeed = GetForwardSpeedKmh();
        bool wantsReverse = rawGas < -0.1f;
        bool movingForward = forwardSpeed > 2f;

        if (wantsReverse && movingForward)
        {
            gasInput = 0f;
            brakeInput = Mathf.Clamp01(-rawGas);
        }
        else
        {
            gasInput = Mathf.Clamp(rawGas, -1f, 1f);
            brakeInput = Input.GetKey(KeyCode.Space) ? 1f : 0f;
        }
    }

    private void ApplyMotor()
    {
        if (colliders == null) return;

        float forwardSpeed = GetForwardSpeedKmh();
        float throttle = gasInput;
        if (throttle > 0f && forwardSpeed >= maxSpeed) throttle = 0f;
        if (throttle < 0f && forwardSpeed <= -maxReverseSpeed) throttle = 0f;

        float torquePower = throttle >= 0f ? motorPower : reversePower;
        float torque = throttle * torquePower;

        ApplyDriveTorque(torque);

        if (playerRB != null && Mathf.Abs(throttle) > 0.01f)
        {
            float acceleration = throttle > 0f ? forwardAcceleration : reverseAcceleration;
            playerRB.AddForce(transform.forward * throttle * acceleration, ForceMode.Acceleration);
        }
    }

    private void ApplyDriveTorque(float torque)
    {
        float steeringLoad = Mathf.Abs(steeringInput) * 0.15f;
        float rearTorque = torque * (0.72f - steeringLoad);
        float frontTorque = torque * (0.28f + steeringLoad);

        SetMotorTorque(colliders.RRWheel, rearTorque * 0.5f);
        SetMotorTorque(colliders.RLWheel, rearTorque * 0.5f);
        SetMotorTorque(colliders.FRWheel, frontTorque * 0.5f);
        SetMotorTorque(colliders.FLWheel, frontTorque * 0.5f);
    }

    private static void SetMotorTorque(WheelCollider wheel, float torque)
    {
        if (wheel != null) wheel.motorTorque = torque;
    }

    private void ApplySteering()
    {
        if (colliders == null) return;

        float speedFactor = Mathf.Clamp01(Mathf.Abs(speed) / Mathf.Max(1f, maxSpeed));
        float angle = Mathf.Lerp(maxSteeringAngle, maxSteeringAngle * 0.45f, speedFactor) * steeringInput;
        if (colliders.FRWheel != null) colliders.FRWheel.steerAngle = angle;
        if (colliders.FLWheel != null) colliders.FLWheel.steerAngle = angle;
    }

    private void ApplyBrake()
    {
        if (colliders == null) return;

        currentBrake = Mathf.MoveTowards(currentBrake, brakeInput, Time.fixedDeltaTime * 6f);
        float brake = currentBrake * brakePower;

        SetBrakeTorque(colliders.FRWheel, brake * 0.75f);
        SetBrakeTorque(colliders.FLWheel, brake * 0.75f);
        SetBrakeTorque(colliders.RRWheel, brake * 0.25f);
        SetBrakeTorque(colliders.RLWheel, brake * 0.25f);

        if (brakeMaterial == null) return;
        if (currentBrake > 0.05f)
        {
            brakeMaterial.EnableKeyword("_EMISSION");
            brakeMaterial.SetColor("_EmissionColor", brakingColor * Mathf.Pow(2, brakeColorIntensity));
        }
        else
        {
            brakeMaterial.DisableKeyword("_EMISSION");
            brakeMaterial.SetColor("_EmissionColor", Color.black);
        }
    }

    private static void SetBrakeTorque(WheelCollider wheel, float torque)
    {
        if (wheel != null) wheel.brakeTorque = torque;
    }

    private void ApplyDownforce()
    {
        if (playerRB == null) return;
        float force = Mathf.Clamp(Mathf.Abs(speed) * downforceMultiplier, 0f, downforceMultiplier * 80f);
        playerRB.AddForce(-transform.up * force, ForceMode.Force);
    }

    private void UpdateSpeedAndEngineUi()
    {
        speed = GetForwardSpeedKmh();
        float absSpeed = Mathf.Abs(speed);
        float speedRatio = Mathf.Clamp01(absSpeed / Mathf.Max(1f, maxSpeed));
        RPM = Mathf.Lerp(RPM, idleRPM + speedRatio * (redLine - idleRPM) + Mathf.Abs(gasInput) * 900f, Time.deltaTime * 6f);
        currentGear = Mathf.Clamp(Mathf.FloorToInt(speedRatio * Mathf.Max(1, gearRatios.Length)), 0, Mathf.Max(0, gearRatios.Length - 1));

        if (rpmNeedle != null)
            rpmNeedle.rotation = Quaternion.Euler(0f, 0f, Mathf.Lerp(minNeedleRotation, maxNeedleRotation, RPM / (redLine * 1.1f)));
        if (rpmText != null) rpmText.text = RPM.ToString("0,000") + "rpm";
        if (gearText != null) gearText.text = gasInput < -0.1f ? "R" : (currentGear + 1).ToString();
    }

    private float GetForwardSpeedKmh()
    {
        if (playerRB != null) return Vector3.Dot(transform.forward, playerRB.velocity) * 3.6f;
        if (colliders?.RRWheel != null) return colliders.RRWheel.rpm * colliders.RRWheel.radius * 2f * Mathf.PI / 60f * 3.6f;
        return 0f;
    }

    private void ApplyWheelPositions()
    {
        if (colliders == null || wheelMeshes == null) return;
        UpdateWheel(colliders.FRWheel, wheelMeshes.FRWheel);
        UpdateWheel(colliders.FLWheel, wheelMeshes.FLWheel);
        UpdateWheel(colliders.RRWheel, wheelMeshes.RRWheel);
        UpdateWheel(colliders.RLWheel, wheelMeshes.RLWheel);
    }

    private static void UpdateWheel(WheelCollider wheel, MeshRenderer mesh)
    {
        if (wheel == null || mesh == null) return;
        wheel.GetWorldPose(out Vector3 pos, out Quaternion rot);
        mesh.transform.SetPositionAndRotation(pos, rot);
    }

    private void InitParticlesOnce()
    {
        if (particlesReady || colliders == null || wheelParticles == null) return;
        particlesReady = true;
        SpawnParticle(ref wheelParticles.FRWheel, ref wheelParticles.FRWheelTrail, colliders.FRWheel);
        SpawnParticle(ref wheelParticles.FLWheel, ref wheelParticles.FLWheelTrail, colliders.FLWheel);
        SpawnParticle(ref wheelParticles.RRWheel, ref wheelParticles.RRWheelTrail, colliders.RRWheel);
        SpawnParticle(ref wheelParticles.RLWheel, ref wheelParticles.RLWheelTrail, colliders.RLWheel);
    }

    private void SpawnParticle(ref ParticleSystem ps, ref TrailRenderer trail, WheelCollider wheel)
    {
        if (wheel == null) return;
        Vector3 pos = wheel.transform.position - Vector3.up * wheel.radius;
        if (smokePrefab != null && ps == null) ps = Instantiate(smokePrefab, pos, Quaternion.identity, wheel.transform).GetComponent<ParticleSystem>();
        if (tireTrail != null && trail == null) trail = Instantiate(tireTrail, pos, Quaternion.identity, wheel.transform).GetComponent<TrailRenderer>();
    }

    private void CheckParticles()
    {
        if (colliders == null || wheelParticles == null) return;
        TickParticle(colliders.FRWheel, wheelParticles.FRWheel, wheelParticles.FRWheelTrail);
        TickParticle(colliders.FLWheel, wheelParticles.FLWheel, wheelParticles.FLWheelTrail);
        TickParticle(colliders.RRWheel, wheelParticles.RRWheel, wheelParticles.RRWheelTrail);
        TickParticle(colliders.RLWheel, wheelParticles.RLWheel, wheelParticles.RLWheelTrail);
    }

    private static void TickParticle(WheelCollider wheel, ParticleSystem ps, TrailRenderer trail)
    {
        if (wheel == null || ps == null) return;
        bool slip = false;
        if (wheel.GetGroundHit(out WheelHit hit))
            slip = Mathf.Abs(hit.sidewaysSlip) + Mathf.Abs(hit.forwardSlip) > 0.35f;

        if (slip)
        {
            if (!ps.isPlaying) ps.Play();
            if (trail != null) trail.emitting = true;
        }
        else
        {
            if (ps.isPlaying) ps.Stop();
            if (trail != null) trail.emitting = false;
        }
    }

    private void SetWheelFriction()
    {
        if (colliders == null) return;
        SetFriction(colliders.FRWheel, 2.2f, 3.0f);
        SetFriction(colliders.FLWheel, 2.2f, 3.0f);
        SetFriction(colliders.RRWheel, 2.5f, 3.2f);
        SetFriction(colliders.RLWheel, 2.5f, 3.2f);
    }

    private void ConfigureWheelPhysics()
    {
        if (colliders == null) return;
        ConfigureWheel(colliders.FRWheel);
        ConfigureWheel(colliders.FLWheel);
        ConfigureWheel(colliders.RRWheel);
        ConfigureWheel(colliders.RLWheel);
    }

    private static void ConfigureWheel(WheelCollider wheel)
    {
        if (wheel == null) return;

        wheel.suspensionDistance = Mathf.Max(wheel.suspensionDistance, 0.18f);
        wheel.forceAppPointDistance = Mathf.Max(wheel.forceAppPointDistance, 0.1f);
        wheel.mass = Mathf.Max(wheel.mass, 20f);
        wheel.wheelDampingRate = Mathf.Clamp(wheel.wheelDampingRate, 0.25f, 1.5f);

        JointSpring spring = wheel.suspensionSpring;
        spring.spring = Mathf.Max(spring.spring, 32000f);
        spring.damper = Mathf.Max(spring.damper, 4200f);
        spring.targetPosition = 0.5f;
        wheel.suspensionSpring = spring;
    }

    private static void SetFriction(WheelCollider wheel, float forwardStiffness, float sidewaysStiffness)
    {
        if (wheel == null) return;
        WheelFrictionCurve forward = wheel.forwardFriction;
        forward.extremumSlip = 0.35f;
        forward.extremumValue = 1f;
        forward.asymptoteSlip = 0.8f;
        forward.asymptoteValue = 0.75f;
        forward.stiffness = forwardStiffness;
        wheel.forwardFriction = forward;

        WheelFrictionCurve sideways = wheel.sidewaysFriction;
        sideways.extremumSlip = 0.25f;
        sideways.extremumValue = 1f;
        sideways.asymptoteSlip = 0.65f;
        sideways.asymptoteValue = 0.75f;
        sideways.stiffness = sidewaysStiffness;
        wheel.sidewaysFriction = sideways;
    }

    private void ClearWheelForces()
    {
        if (colliders == null) return;
        SetMotorTorque(colliders.FRWheel, 0f);
        SetMotorTorque(colliders.FLWheel, 0f);
        SetMotorTorque(colliders.RRWheel, 0f);
        SetMotorTorque(colliders.RLWheel, 0f);
        SetBrakeTorque(colliders.FRWheel, 0f);
        SetBrakeTorque(colliders.FLWheel, 0f);
        SetBrakeTorque(colliders.RRWheel, 0f);
        SetBrakeTorque(colliders.RLWheel, 0f);
    }

    private bool IsAnyDriveWheelGrounded()
    {
        return IsGrounded(colliders?.RRWheel) || IsGrounded(colliders?.RLWheel) || IsGrounded(colliders?.FRWheel) || IsGrounded(colliders?.FLWheel);
    }

    private static bool IsGrounded(WheelCollider wheel)
    {
        return wheel != null && wheel.GetGroundHit(out _);
    }

    public float GetSpeedRatio()
    {
        return Mathf.Clamp01(Mathf.Abs(speed) / Mathf.Max(1f, maxSpeed));
    }

    public void ConfigureFrom(CarController source)
    {
        if (source == null) return;

        colliders = source.colliders;
        wheelMeshes = source.wheelMeshes;
        wheelParticles = source.wheelParticles;
        smokePrefab = source.smokePrefab;
        tireTrail = source.tireTrail;
        brakeMaterial = source.brakeMaterial;
        brakingColor = source.brakingColor;
        brakeColorIntensity = source.brakeColorIntensity;
        gearRatios = source.gearRatios;
        differentialRatio = source.differentialRatio;
        hpToRPMCurve = source.hpToRPMCurve;
        redLine = source.redLine;
        idleRPM = source.idleRPM;
        increaseGearRPM = source.increaseGearRPM;
        decreaseGearRPM = source.decreaseGearRPM;
        changeGearTime = source.changeGearTime;
        motorPower = Mathf.Max(source.motorPower, 2600f);
        brakePower = source.brakePower > 0f && source.brakePower <= 20000f
            ? source.brakePower
            : 4500f;

        EnsureRuntimeDefaults();
        ConfigureWheelPhysics();
    }
}
