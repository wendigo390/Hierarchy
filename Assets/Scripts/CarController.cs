using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;

public enum GearState
{
    Neutral,
    Running,
    CheckingChange,
    Changing
};

public class CarController : MonoBehaviour
{
    private Rigidbody playerRB;
    public WheelColliders colliders;
    public WheelMeshes wheelMeshes;
    public WheelParticles wheelParticles;
    private float gasInput;
    private float brakeInput;
    private float steeringInput;
    public GameObject smokePrefab;
    public float motorPower;
    public float brakePower;
    public float slipAngle;
    public float speed;
    private float speedClamped;
    public float maxSpeed;
    public AnimationCurve steeringCurve;
    public int isEngineRunning;

    public float RPM;
    public float redLine;
    public float idleRPM;
    public TMP_Text rpmText;
    public TMP_Text gearText;
    public Transform rpmNeedle;
    public float minNeedleRotation;
    public float maxNeedleRotation;
    public int currentGear;

    public float[] gearRatios;
    public float differentialRatio;
    private float currentTorque;
    private float clutch;
    private float wheelRPM;
    public AnimationCurve hpToRPMCurve;
    private GearState gearState;
    public float increaseGearRPM;
    public float decreaseGearRPM;
    public float changeGearTime = 0.5f;

    public GameObject tireTrail;
    public Material brakeMaterial;
    public Color brakingColor;
    public float brakeColorIntensity;

    void Start()
    {
        playerRB = gameObject.GetComponent<Rigidbody>();
        InitiateParticles();
        if (SceneManager.GetActiveScene().name == "CityNightMap")
        {
            if (rpmText == null || gearText == null)
            {
                rpmText = GameObject.Find("RPMtext").GetComponent<TextMeshProUGUI>();
                gearText = GameObject.Find("GearText").GetComponent<TextMeshProUGUI>();

                if (rpmNeedle == null)
                {
                    GameObject agujaEncontrada = GameObject.Find("needle");

                    if (agujaEncontrada != null)
                    {
                        rpmNeedle = agujaEncontrada.transform;
                    }
                }


            }
        }

    }

    void InitiateParticles()
    {
        if (colliders == null || wheelParticles == null) return;

        if (smokePrefab)
        {
            if (colliders.FRWheel != null)
                wheelParticles.FRWheel = Instantiate(smokePrefab, colliders.FRWheel.transform.position - Vector3.up * colliders.FRWheel.radius, Quaternion.identity, colliders.FRWheel.transform).GetComponent<ParticleSystem>();
            if (colliders.FLWheel != null)
                wheelParticles.FLWheel = Instantiate(smokePrefab, colliders.FLWheel.transform.position - Vector3.up * colliders.FRWheel.radius, Quaternion.identity, colliders.FLWheel.transform).GetComponent<ParticleSystem>();
            if (colliders.RRWheel != null)
                wheelParticles.RRWheel = Instantiate(smokePrefab, colliders.RRWheel.transform.position - Vector3.up * colliders.FRWheel.radius, Quaternion.identity, colliders.RRWheel.transform).GetComponent<ParticleSystem>();
            if (colliders.RLWheel != null)
                wheelParticles.RLWheel = Instantiate(smokePrefab, colliders.RLWheel.transform.position - Vector3.up * colliders.FRWheel.radius, Quaternion.identity, colliders.RLWheel.transform).GetComponent<ParticleSystem>();
        }

        if (tireTrail)
        {
            if (colliders.FRWheel != null)
                wheelParticles.FRWheelTrail = Instantiate(tireTrail, colliders.FRWheel.transform.position - Vector3.up * colliders.FRWheel.radius, Quaternion.identity, colliders.FRWheel.transform).GetComponent<TrailRenderer>();
            if (colliders.FLWheel != null)
                wheelParticles.FLWheelTrail = Instantiate(tireTrail, colliders.FLWheel.transform.position - Vector3.up * colliders.FRWheel.radius, Quaternion.identity, colliders.FLWheel.transform).GetComponent<TrailRenderer>();
            if (colliders.RRWheel != null)
                wheelParticles.RRWheelTrail = Instantiate(tireTrail, colliders.RRWheel.transform.position - Vector3.up * colliders.FRWheel.radius, Quaternion.identity, colliders.RRWheel.transform).GetComponent<TrailRenderer>();
            if (colliders.RLWheel != null)
                wheelParticles.RLWheelTrail = Instantiate(tireTrail, colliders.RLWheel.transform.position - Vector3.up * colliders.FRWheel.radius, Quaternion.identity, colliders.RLWheel.transform).GetComponent<TrailRenderer>();
        }
    }

    void Update()
    {
        if (rpmNeedle != null && redLine > 0f)
            rpmNeedle.rotation = Quaternion.Euler(0, 0, Mathf.Lerp(minNeedleRotation, maxNeedleRotation, RPM / (redLine * 1.1f)));

        if (rpmText != null)
            rpmText.text = RPM.ToString("0,000") + "rpm";

        if (gearText != null)
            gearText.text = (gearState == GearState.Neutral) ? "N" : (currentGear + 1).ToString();

        if (colliders != null && colliders.RRWheel != null)
        {
            speed = colliders.RRWheel.rpm * colliders.RRWheel.radius * 2f * Mathf.PI / 10f;
        }
        speedClamped = Mathf.Lerp(speedClamped, speed, Time.deltaTime);

        CheckInput();
        ApplyMotor();
        ApplySteering();
        ApplyBrake();
        CheckParticles();
        ApplyWheelPositions();
    }

    void CheckInput()
    {
        gasInput = Input.GetAxis("Vertical");

        if (Mathf.Abs(gasInput) > 0 && isEngineRunning == 0)
        {
            var engineAudio = GetComponent<EngineAudio>();
            if (engineAudio != null) StartCoroutine(engineAudio.StartEngine());
            gearState = GearState.Running;
        }
        steeringInput = Input.GetAxis("Horizontal");

        slipAngle = Vector3.Angle(transform.forward, playerRB != null ? playerRB.velocity - transform.forward : Vector3.zero);

        float movingDirection = playerRB != null ? Vector3.Dot(transform.forward, playerRB.velocity) : 0f;
        if (gearState != GearState.Changing)
        {
            if (gearState == GearState.Neutral)
            {
                clutch = 0;
                if (Mathf.Abs(gasInput) > 0) gearState = GearState.Running;
            }
            else
            {
                clutch = Input.GetKey(KeyCode.LeftShift) ? 0 : Mathf.Lerp(clutch, 1, Time.deltaTime);
            }
        }
        else
        {
            clutch = 0;
        }

        if (movingDirection < -0.5f && gasInput > 0)
        {
            brakeInput = Mathf.Abs(gasInput);
        }
        else if (movingDirection > 0.5f && gasInput < 0)
        {
            brakeInput = Mathf.Abs(gasInput);
        }
        else
        {
            brakeInput = 0;
        }
    }

    void ApplyBrake()
    {
        if (colliders == null) return;

        if (colliders.FRWheel != null) colliders.FRWheel.brakeTorque = brakeInput * brakePower * 0.7f;
        if (colliders.FLWheel != null) colliders.FLWheel.brakeTorque = brakeInput * brakePower * 0.7f;
        if (colliders.RRWheel != null) colliders.RRWheel.brakeTorque = brakeInput * brakePower * 0.3f;
        if (colliders.RLWheel != null) colliders.RLWheel.brakeTorque = brakeInput * brakePower * 0.3f;

        if (brakeMaterial)
        {
            if (brakeInput > 0)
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
    }

    void ApplyMotor()
    {
        currentTorque = CalculateTorque();

        float torqueToApply = currentTorque * gasInput;
        if (colliders != null)
        {
            if (colliders.RRWheel != null) colliders.RRWheel.motorTorque = torqueToApply;
            if (colliders.RLWheel != null) colliders.RLWheel.motorTorque = torqueToApply;
        }
    }

    float CalculateTorque()
    {
        float torque = 0f;

        if (gearRatios == null || gearRatios.Length == 0)
            return 0f;

        currentGear = Mathf.Clamp(currentGear, 0, gearRatios.Length - 1);

        if (RPM < idleRPM + 200 && Mathf.Approximately(gasInput, 0f) && currentGear == 0)
        {
            gearState = GearState.Neutral;
        }

        if (gearState == GearState.Running && clutch > 0)
        {
            if (RPM > increaseGearRPM)
            {
                StartCoroutine(ChangeGear(1));
            }
            else if (RPM < decreaseGearRPM)
            {
                StartCoroutine(ChangeGear(-1));
            }
        }

        if (isEngineRunning > 0)
        {
            if (clutch < 0.1f)
            {
                RPM = Mathf.Lerp(RPM, Mathf.Max(idleRPM, redLine * gasInput) + Random.Range(-50, 50), Time.deltaTime);
            }
            else
            {
                float safeRedLine = Mathf.Max(1f, redLine);
                float safeRPM = Mathf.Max(1f, RPM);

                if (colliders != null && colliders.RRWheel != null && colliders.RLWheel != null)
                {
                    wheelRPM = Mathf.Abs((colliders.RRWheel.rpm + colliders.RLWheel.rpm) / 2f) * gearRatios[currentGear] * differentialRatio;
                }
                else
                {
                    wheelRPM = RPM;
                }

                RPM = Mathf.Lerp(RPM, Mathf.Max(idleRPM - 100, wheelRPM), Time.deltaTime * 3f);

                float tEval = Mathf.Clamp01(RPM / safeRedLine);
                float curveVal = hpToRPMCurve != null ? hpToRPMCurve.Evaluate(tEval) : 1f;

                torque = (curveVal * motorPower / safeRPM) * gearRatios[currentGear] * differentialRatio * 5252f * clutch;
            }
        }

        return torque;
    }

    void ApplySteering()
    {
        float steeringAngle = steeringInput * (steeringCurve != null ? steeringCurve.Evaluate(speed) : 1f);
        if (slipAngle < 120f)
        {
            steeringAngle += Vector3.SignedAngle(transform.forward, playerRB != null ? playerRB.velocity + transform.forward : transform.forward, Vector3.up);
        }

        steeringAngle = Mathf.Clamp(steeringAngle, -90f, 90f);

        if (colliders != null)
        {
            if (colliders.FRWheel != null) colliders.FRWheel.steerAngle = steeringAngle;
            if (colliders.FLWheel != null) colliders.FLWheel.steerAngle = steeringAngle;
        }
    }

    void ApplyWheelPositions()
    {
        if (colliders == null || wheelMeshes == null) return;

        UpdateWheel(colliders.FRWheel, wheelMeshes.FRWheel);
        UpdateWheel(colliders.FLWheel, wheelMeshes.FLWheel);
        UpdateWheel(colliders.RRWheel, wheelMeshes.RRWheel);
        UpdateWheel(colliders.RLWheel, wheelMeshes.RLWheel);
    }

    void CheckParticles()
    {
        if (colliders == null || wheelParticles == null) return;

        WheelHit[] wheelHits = new WheelHit[4];
        if (colliders.FRWheel != null) colliders.FRWheel.GetGroundHit(out wheelHits[0]);
        if (colliders.FLWheel != null) colliders.FLWheel.GetGroundHit(out wheelHits[1]);
        if (colliders.RRWheel != null) colliders.RRWheel.GetGroundHit(out wheelHits[2]);
        if (colliders.RLWheel != null) colliders.RLWheel.GetGroundHit(out wheelHits[3]);

        float slipAllowance = 0.2f;

        if (wheelParticles.FRWheel != null)
        {
            if ((Mathf.Abs(wheelHits[0].sidewaysSlip) + Mathf.Abs(wheelHits[0].forwardSlip) > slipAllowance))
            {
                wheelParticles.FRWheel.Play();
                if (wheelParticles.FRWheelTrail != null) wheelParticles.FRWheelTrail.emitting = true;
            }
            else
            {
                wheelParticles.FRWheel.Stop();
                if (wheelParticles.FRWheelTrail != null) wheelParticles.FRWheelTrail.emitting = false;
            }
        }

        if (wheelParticles.FLWheel != null)
        {
            if ((Mathf.Abs(wheelHits[1].sidewaysSlip) + Mathf.Abs(wheelHits[1].forwardSlip) > slipAllowance))
            {
                wheelParticles.FLWheel.Play();
                if (wheelParticles.FLWheelTrail != null) wheelParticles.FLWheelTrail.emitting = true;
            }
            else
            {
                wheelParticles.FLWheel.Stop();
                if (wheelParticles.FLWheelTrail != null) wheelParticles.FLWheelTrail.emitting = false;
            }
        }

        if (wheelParticles.RRWheel != null)
        {
            if ((Mathf.Abs(wheelHits[2].sidewaysSlip) + Mathf.Abs(wheelHits[2].forwardSlip) > slipAllowance))
            {
                wheelParticles.RRWheel.Play();
                if (wheelParticles.RRWheelTrail != null) wheelParticles.RRWheelTrail.emitting = true;
            }
            else
            {
                wheelParticles.RRWheel.Stop();
                if (wheelParticles.RRWheelTrail != null) wheelParticles.RRWheelTrail.emitting = false;
            }
        }

        if (wheelParticles.RLWheel != null)
        {
            if ((Mathf.Abs(wheelHits[3].sidewaysSlip) + Mathf.Abs(wheelHits[3].forwardSlip) > slipAllowance))
            {
                wheelParticles.RLWheel.Play();
                if (wheelParticles.RLWheelTrail != null) wheelParticles.RLWheelTrail.emitting = true;
            }
            else
            {
                wheelParticles.RLWheel.Stop();
                if (wheelParticles.RLWheelTrail != null) wheelParticles.RLWheelTrail.emitting = false;
            }
        }
    }

    void UpdateWheel(WheelCollider coll, MeshRenderer wheelMesh)
    {
        if (coll == null || wheelMesh == null) return;
        Quaternion quat;
        Vector3 position;
        coll.GetWorldPose(out position, out quat);
        wheelMesh.transform.position = position;
        wheelMesh.transform.rotation = quat;
    }

    public float GetSpeedRatio()
    {
        var gas = Mathf.Clamp(Mathf.Abs(gasInput), 0.5f, 1f);
        float safeRedLine = Mathf.Max(1f, redLine);
        return RPM * gas / safeRedLine;
    }

    IEnumerator ChangeGear(int gearChange)
    {
        gearState = GearState.CheckingChange;
        if (gearRatios == null || gearRatios.Length == 0)
        {
            gearState = GearState.Running;
            yield break;
        }

        if (currentGear + gearChange >= 0)
        {
            if (gearChange > 0)
            {
                yield return new WaitForSeconds(0.7f);
                if (RPM < increaseGearRPM || currentGear >= gearRatios.Length - 1)
                {
                    gearState = GearState.Running;
                    yield break;
                }
            }
            if (gearChange < 0)
            {
                yield return new WaitForSeconds(0.1f);

                if (RPM > decreaseGearRPM || currentGear <= 0)
                {
                    gearState = GearState.Running;
                    yield break;
                }
            }
            gearState = GearState.Changing;
            yield return new WaitForSeconds(changeGearTime);
            currentGear += gearChange;
            currentGear = Mathf.Clamp(currentGear, 0, gearRatios.Length - 1);
        }

        if (gearState != GearState.Neutral)
            gearState = GearState.Running;
    }
}

[System.Serializable]
public class WheelColliders
{
    public WheelCollider FRWheel;
    public WheelCollider FLWheel;
    public WheelCollider RRWheel;
    public WheelCollider RLWheel;
}
[System.Serializable]
public class WheelMeshes
{
    public MeshRenderer FRWheel;
    public MeshRenderer FLWheel;
    public MeshRenderer RRWheel;
    public MeshRenderer RLWheel;
}
[System.Serializable]
public class WheelParticles
{
    public ParticleSystem FRWheel;
    public ParticleSystem FLWheel;
    public ParticleSystem RRWheel;
    public ParticleSystem RLWheel;

    public TrailRenderer FRWheelTrail;
    public TrailRenderer FLWheelTrail;
    public TrailRenderer RRWheelTrail;
    public TrailRenderer RLWheelTrail;
}