using System;
using System.Collections.Generic;
using System.Drawing;
using System.Linq;
using System.Runtime.InteropServices.WindowsRuntime;
using System.Security.Principal;
using Unity.Burst.Intrinsics;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.Assertions.Must;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Interactions;
using UnityEngine.Rendering;
using static UnityEngine.EventSystems.EventTrigger;

public class PlayerMovement : MonoBehaviour
{
    int speed = 5;
    public Vector2 MvmtInput { get; private set; } = Vector2.zero;

    [SerializeField] EnergyMeter energyMeter;

    bool blinking = false;
    bool sk8Blinking = false;
    readonly float defaultBlinkSpeed = 60f;  // basic blink speed
    float? actualBlinkSpeed;                 // the speed that gets recalculated at runtime
    float blinkDuration = 0.1f;
    float blinkStartTime;
    float blinkSk8CancelEfficiency = 0.65f;
    Vector2? blinkPredeterminedEndpoint;
    float defaultBlinkGrace = 5f;  // adds a certain amount of distance onto a blink to make it go over a wall
    float additionalBlinkGrace = 4f; // determines how much additional grace you will get based on your speed
    float blinkCost = 0.5f;

    float blink2Sk8CoyoteTime = 0.1f;
    bool sk8ing = false;
    float maxSk8Velocity = 16;
    float minSk8Velocity = 14;
    float initialSk8Acceleration = 5f;
    float regularSk8AccelerationRatio = .25f;
    float sk8DecayRate = .15f;
    int slerpStrength = 5;

    bool forcedSkidding = false;
    float forcedSkidStartTime = 0f;
    float forcedSkidMinSpeed = 5f;

    float mvmtLockoutMinSpeed = 0.5f;
    bool mvmtLockout = false;
    float mvmtLockoutStartTime = 0f;
    float mvmtLockoutDuration = 0.5f;

    float abilityLockoutMinSpeed = 0.5f;
    bool abilityLockout = false;
    float abilityLockoutStartTime = 0f;
    float abilityLockoutDuration = 0.5f;

    Vector3 lastFrameVelocity = Vector3.zero;

    public bool MouseControls = false;
    public float MouseSensitivity = 13f;
    public Vector2 AimState { get; private set; } = Vector2.zero;


    [SerializeField] Rigidbody2D rb;

    [SerializeField] InputActionReference move;
    [SerializeField] InputActionReference keyboardForward;
    [SerializeField] InputActionReference blink;
    [SerializeField] InputActionReference sk8;
    [SerializeField] InputActionReference shoot;

    [SerializeField] GameObject ringEffect;
    [SerializeField] SpriteRenderer ballWhite;
    [SerializeField] SpriteRenderer ballBlack;
    [SerializeField] SpriteRenderer ballShadow;
    [SerializeField] SpriteRenderer arrowBlack;
    [SerializeField] GameObject ball;
    [SerializeField] GameObject arrow;


    [SerializeField] Transform autoAim;
    [SerializeField] GameObject shot;

    void FixedUpdate()
    {
        if (MouseControls)
        {
            MvmtInput = keyboardForward.action.inProgress
                ? AimState.normalized
                : Vector2.zero;
        }
        else
        {
            MvmtInput = move.action.ReadValue<Vector2>();
        }

        OnFixedUpdate();

        lastFrameVelocity = rb.linearVelocity;
    }
    void Update()
    {
        if (MouseControls)
        {
            Vector2 mouseMov = new Vector2 (Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")) * MouseSensitivity * Time.deltaTime;
            //Vector2 mouseMov = Vector2.ClampMagnitude(new(Input.GetAxisRaw("Mouse X"), Input.GetAxisRaw("Mouse Y")), MouseSensitivity * Time.deltaTime);
            AimState = Vector2.ClampMagnitude(AimState + mouseMov, 1);
        }
        else
        {
            MvmtInput = move.action.ReadValue<Vector2>();
        }


        //if (Input.GetKeyDown(KeyCode.CapsLock)) MouseControls = !MouseControls;
        if (Input.GetKeyDown(KeyCode.Escape)) Cursor.lockState = (Cursor.lockState == CursorLockMode.Locked)
                                                                ? CursorLockMode.Confined
                                                                : CursorLockMode.Locked;
    }


    void OnFixedUpdate()
    {
        // continue movement lockout?
        bool lockout = mvmtLockout || abilityLockout;
        if (mvmtLockout)
            mvmtLockout = Time.time < mvmtLockoutStartTime + mvmtLockoutDuration && rb.linearVelocity.magnitude > mvmtLockoutMinSpeed;
        if (abilityLockout) 
            abilityLockout = Time.time < abilityLockoutStartTime + abilityLockoutDuration && rb.linearVelocity.magnitude > abilityLockoutMinSpeed;
            
        if (lockout && !abilityLockout) LateSk8Check();

        // continue blinking?
        if (blinking)
        {
            if (Time.time < blinkStartTime + blinkDuration && Time.time > blinkDuration) return; // assumes blink always has the same duration (which atm is the case)
            EndBlink();
        }

        if (sk8ing)
        {
            bool energyToSk8 = energyMeter.ExpendSk8();
            if (!energyToSk8) EndSk8();
        }
        
        // can't be "else", because if (sk8ing) can set sk8ing = false
        if (!sk8ing)
        {
            energyMeter.RegenEnergy();
        }


        // calculate changes in speed
        Vector2 newSpeed = Vector2.zero;
        if (forcedSkidding) newSpeed += ForcedSkidMovement();

        if (!sk8ing)
        {
            if (MvmtInput != Vector2.zero) newSpeed += BasicAcceleration(!mvmtLockout ? 1 : Time.time - mvmtLockoutStartTime);
            else if (!mvmtLockout && !forcedSkidding) newSpeed += BasicDeceleration();
        }
        else if (!mvmtLockout && !forcedSkidding) newSpeed += Sk8Movement();

        rb.linearVelocity += newSpeed;




        // stop smoothly
        if (!sk8ing && rb.linearVelocity.magnitude <= 0.01)
            rb.linearVelocity = Vector2.zero;


        // print speed for fun
        //print(rb.linearVelocity.magnitude);
    }

    Vector2 BasicAcceleration(float effectiveness = 1f)
    {
        //print(effectiveness);
        Vector2 desiredSpeed = (rb.linearVelocity) * 0.25f + (speed * MvmtInput.normalized) * .75f; // acceleration
        Vector2 diff = Vector2.ClampMagnitude(desiredSpeed - rb.linearVelocity, 5f);

        return diff * effectiveness;
    }
    Vector2 BasicDeceleration(float effectiveness = 1f)
    {
        Vector2 desiredSpeed = (rb.linearVelocity) * 0.75f;
        Vector2 diff = desiredSpeed - rb.linearVelocity;

        return diff * effectiveness;
    }

    Vector2 Sk8Movement()
    {
        Vector2 newSpeed = Vector2.zero;

        if (MvmtInput != Vector2.zero)
        {
            // turn
            float slerpStrengthModifier = (Vector2.Dot(rb.linearVelocity.normalized, MvmtInput.normalized) + 2) / 2;  // slerp softer when inputting opposite direction to current momentum
            Vector2 newDir = Vector3.Slerp(rb.linearVelocity.normalized, MvmtInput.normalized, slerpStrength * slerpStrengthModifier * Time.fixedDeltaTime);
            newSpeed += newDir * rb.linearVelocity.magnitude;

            // speed up / slow down
            if (rb.linearVelocity.magnitude < maxSk8Velocity)
            {
                if (rb.linearVelocity.magnitude < minSk8Velocity)
                    newSpeed += MvmtInput.normalized * initialSk8Acceleration * Time.fixedDeltaTime;

                newSpeed += rb.linearVelocity * regularSk8AccelerationRatio * Time.fixedDeltaTime;
            }
            else
            {
                newSpeed -= rb.linearVelocity * sk8DecayRate * Time.fixedDeltaTime;
            }

            newSpeed = newSpeed - rb.linearVelocity;
        }

        return newSpeed;
    }

    Vector2 ForcedSkidMovement()
    {
        forcedSkidding = rb.linearVelocity.magnitude > forcedSkidMinSpeed && mvmtLockout;

        if (!forcedSkidding) return Vector2.zero;

        float frictionStrength = 0.5f * (1 + Mathf.Clamp01(EaseOutCubic(Time.time - forcedSkidStartTime)));
        Vector2 newSpeed = -1f * frictionStrength * rb.linearVelocity.normalized;

        return newSpeed;
    }



    void DoBlinkReq(InputAction.CallbackContext ctx) => DoBlink();
    void DoBlink()
    {
        if (abilityLockout) return;
        if (mvmtLockout) mvmtLockout = false;

        bool blinkSuccess = energyMeter.TryBlink();
        if (!blinkSuccess) return;


        blinkPredeterminedEndpoint = null;


        if (sk8.action.inProgress)
        {
            sk8Blinking = true;
            arrowBlack.enabled = false;
        }
        else
        {
            ballBlack.enabled = false;
            ballShadow.enabled = false;

            float additionalGrace = (rb.linearVelocity.magnitude > minSk8Velocity)
                                ? additionalBlinkGrace
                                : 0f;
            float newGrace = defaultBlinkGrace + additionalGrace;

            // construct potential blink points
            Vector2 p1 = (Vector2)transform.position + MvmtInput.normalized * defaultBlinkSpeed * blinkDuration;
            Vector2[] potentialPoints = new Vector2[]
            {
                p1,
                p1 + (0.25f * newGrace) * MvmtInput.normalized,
                p1 + (0.5f * newGrace) * MvmtInput.normalized,
                p1 + (0.75f * newGrace) * MvmtInput.normalized,
            };
            List<Vector2> validPoints = new List<Vector2> { };

            // try a bunch of potential blink points
            foreach (Vector2 point in potentialPoints)
            {
                Collider2D collider = Physics2D.OverlapCircle(point, transform.localScale.x * 0.5f, Utils.LayerToLayerMask(Layers.Wall));
                //Instantiate(ringEffect, point, Quaternion.identity);
                if (collider == null) validPoints.Add(point);
            }


            // see if there's a wall between the player pos and the furthes valid blink point
            if (validPoints.Count > 0)
            {
                Vector2 pos = transform.position;
                Vector2 last = validPoints.Last();
                Vector2 lastToPos = pos - last;
                RaycastHit2D hit = Physics2D.Raycast(last, lastToPos, lastToPos.magnitude, Utils.LayerToLayerMask(Layers.Wall));
                if (hit.collider != null)
                {
                    // if portal in blink path, go to center of portal
                    RaycastHit2D hitPortal = Physics2D.Raycast(last, lastToPos, lastToPos.magnitude, Utils.LayerToLayerMask(Layers.Portal));
                    if (hitPortal.collider != null)
                        blinkPredeterminedEndpoint = hitPortal.transform.position;

                    // blink to far side of the furthest wall
                    else if ((hit.point - pos).magnitude > (p1 - pos).magnitude)  
                        blinkPredeterminedEndpoint = hit.point;
                    
                    // if wall closer than min blink distance, take the min distance instead
                    else
                        blinkPredeterminedEndpoint = p1;  

                    blinkPredeterminedEndpoint += MvmtInput.normalized * transform.localScale.x * 1f;
                }
            }

            //Instantiate(ringEffect, points.Last(), Quaternion.identity);
        }

        // if blinking over a wall
        if (blinkPredeterminedEndpoint.HasValue)
        {
            float distance = (blinkPredeterminedEndpoint.Value - (Vector2)transform.position).magnitude;
            actualBlinkSpeed = distance / blinkDuration;
            rb.excludeLayers = 255;
        }
        else
        {
            actualBlinkSpeed = defaultBlinkSpeed;
        }

        rb.linearVelocity = MvmtInput.normalized * actualBlinkSpeed.Value;
        blinking = true;
        blinkStartTime = Time.time;
        Instantiate(ringEffect, transform.position, Quaternion.identity);
    }

    void EndBlink()
    {
        if (!blinking) return;

        ballBlack.enabled = true;
        arrowBlack.enabled = true;
        ballShadow.enabled = true;

        blinking = false;
        bool wasSk8Blinking = sk8Blinking = false;

        if (!mvmtLockout && !sk8ing && !sk8.action.inProgress)
        {
            rb.linearVelocity = speed * 2 * MvmtInput.normalized;
        }
        else
        {
            ConserveBlinkMomentum();
            if (!wasSk8Blinking) DoSk8();
        }

        if (blinkPredeterminedEndpoint != null)
        {
            blinkPredeterminedEndpoint = null;
            rb.excludeLayers = 0;
        }
    }

    void ConserveBlinkMomentum(float? resetVelocity = null)
    {
        if (resetVelocity.HasValue) rb.linearVelocity = rb.linearVelocity.normalized * resetVelocity.Value;

        float clampedSpeed = Mathf.Clamp(rb.linearVelocity.magnitude, 0, defaultBlinkSpeed);  // if speed > defaultSpeed, clamp

        rb.linearVelocity = rb.linearVelocity.normalized * clampedSpeed * blinkSk8CancelEfficiency;
    }

    void DoSk8Req(InputAction.CallbackContext ctx) => DoSk8();
    void DoSk8()
    {
        if (blinking || abilityLockout || !energyMeter.CanStartSk8()) return;
        if (mvmtLockout) mvmtLockout = false;

        sk8ing = true;
        ball.SetActive(false);
        arrow.SetActive(true);

        if (Time.time < blinkStartTime + blinkDuration + blink2Sk8CoyoteTime    // coyote time
            && Time.time > blinkDuration + blink2Sk8CoyoteTime)                 // make sure it's not just the beginning of game
            ConserveBlinkMomentum(defaultBlinkSpeed);
        else if (Time.time < blinkStartTime + blinkDuration + blink2Sk8CoyoteTime * 2f
                && Time.time > blinkDuration + blink2Sk8CoyoteTime)             // make sure it's not just the beginning of game
        {
            print($"{Time.time} HALF");
            ConserveBlinkMomentum(defaultBlinkSpeed * 0.5f);
        }
    }

    void LateSk8Check()
    {
        if (!sk8ing && sk8.action.inProgress) DoSk8();
    }

    void EndSk8Req(InputAction.CallbackContext ctx) => EndSk8(!blinking);
    void EndSk8(bool forceSkid = true)
    {
        if (!sk8ing) return;

        sk8ing = false;
        arrow.SetActive(false);
        ball.SetActive(true);

        if (forceSkid) DoForcedSkid();
    }

    bool DoForcedSkid()
    {
        forcedSkidStartTime = mvmtLockoutStartTime = Time.time;
        return forcedSkidding = mvmtLockout = rb.linearVelocity.magnitude > forcedSkidMinSpeed;
    }
    void DoMvmtLockout()
    {
        mvmtLockoutStartTime = Time.time;
        mvmtLockout = true;
    }
    void DoAbilityLockout()
    {
        abilityLockoutStartTime = Time.time;
        abilityLockout = true;
    }


    void DoShootReq(InputAction.CallbackContext ctx) => DoShoot();
    void DoShoot()
    {
        if (!autoAim.GetComponent<AutoAim>().HasTarget)
            return;

        //print(Time.time + " stuff");
        GameObject shot1 = Instantiate(shot);
        shot1.transform.right = autoAim.right;
        shot1.transform.position = transform.position + shot1.transform.right;

        GameObject shot2 = Instantiate(shot);
        shot2.transform.right = autoAim.right;
        shot2.transform.Rotate(Vector3.forward, 5f);
        shot2.transform.position = transform.position + shot2.transform.right + shot2.transform.up * 0.25f;

        GameObject shot3 = Instantiate(shot);
        shot3.transform.right = autoAim.right;
        shot3.transform.Rotate(Vector3.forward, -5f);
        shot3.transform.position = transform.position + shot3.transform.right - shot3.transform.up * 0.25f;
    }


    public void BlinkReset()
    {
        energyMeter.AddBlinkCharge();
    }

    private void OnEnable()
    {
        blink.action.started += DoBlinkReq;
        sk8.action.started += DoSk8Req;
        sk8.action.canceled += EndSk8Req;
        shoot.action.started += DoShootReq;
    }

    float EaseOutCubic(float x)
    {
        return 1 - Mathf.Pow(1 - x, 3);
    }

    private void OnCollisionEnter2D(Collision2D collision)
    {
        if (collision == null) return;
        

        if (collision.collider.gameObject.layer == (int)Layers.Wall || collision.collider.gameObject.layer == (int)Layers.Enemy || collision.collider.gameObject.layer == (int)Layers.NonBlinkable)
        {
            if ((blinking && blinkPredeterminedEndpoint == null) || sk8ing)
            {
                // forgive the player if they hit the wall at a shallow angle
                if (Mathf.Abs(Vector2.Dot(lastFrameVelocity.normalized, collision.GetContact(0).normal)) < 0.75f)
                {
                    rb.linearVelocity += collision.GetContact(0).normal * 5f;
                    transform.position += (Vector3)collision.GetContact(0).normal * 0.25f;
                    return;
                }


                // rebound and lock movement and abilities
                if (blinking && !(sk8ing || sk8.action.inProgress))
                    rb.linearVelocity = Vector3.Reflect(lastFrameVelocity, collision.GetContact(0).normal) / 3f;    // if blinking normally
                else    
                    rb.linearVelocity = Vector3.Reflect(lastFrameVelocity, collision.GetContact(0).normal) / 1.5f;  // if sk8ing or sk8ing + blinking

                EndSk8(false);
                DoMvmtLockout();
                DoAbilityLockout();
                EndBlink();
            }

        }
    }
}