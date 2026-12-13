using UnityEngine;
using UnityEngine.InputSystem;
using TMPro;
using System;

public class MovementScript : MonoBehaviour
{
    [Header("References")]
    public Transform orientor;
    public Transform CameraAnchor;
    public TMP_Text spedometer;
    public LayerMask groundMask;
    public LayerMask obstructionMask;
    [Header("Movement")]
    public float speed; // regular speed
    public float boostSpeed; // speed while sprinting
    public float crouchSpeedFactor;
    public float slideTurnFactor; //factor of redirecting angles
    public float slideAcceleration;
    public float slideInitialBoost;
    public float slideSteering;
    public float slideSlopeFactor;
    public float jumpHeight;
    public float coyoteTime = 0.15f;
    public float airStrafeFactor;
    [Header("Physics")]
    public float gravity;
    public float airControl;
    public float drag;
    public float staticFriction;
    public float kineticFriction;
    [Header("Player Attributes")]
    public float playerHeight;
    public float standingHeight;
    public float crouchedHeight;
    [Header("Speed Caps")]
    public float speedCap;
    public float boostCap;
    public float masterSpeedCap;
    public float minSlideSpeed;
    public float slideStopSpeed;

    private Rigidbody rb;
    private CapsuleCollider cc;
    private Vector2 moveInput;
    private Vector3 moveDirection;
    private Vector3 slideDirection;
    private RaycastHit groundHit;
    private bool isInputting;
    private bool isGrounded;
    private bool wasGrounded;
    private bool isMoving;
    private bool isBoosting;
    private bool isCrouching;
    private bool isForcedCrouching;
    private bool isSliding;
    private bool slideBoostPending;
    private bool slideSpeedReached;
    private int jumpCounter = 2;
    private float coyoteCounter;
   


    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        cc = GetComponent<CapsuleCollider>();
    }

    void Update() 
    {
        Vector3 horizontalVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        spedometer.text = horizontalVelocity.magnitude.ToString("F1");
    }

    void FixedUpdate()
    {
        Vector3 horizontalVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        isMoving = horizontalVelocity.sqrMagnitude > 0.01;
        isGrounded = Physics.Raycast(transform.position, Vector3.down, out groundHit, playerHeight * 0.5f + 0.2f, groundMask);
        //Player Height * 0.5 gets to the center of the bottom, and then + 0.2 gets just bellow the feel to penetrate whats bellow.
        if (isGrounded && !wasGrounded) jumpCounter = 2;

        if (isForcedCrouching) UpdatePlayerHeight();
        ApplyGravity();
        ApplyFriction();
        ApplyAirDrag();
        MovePlayer();
        AirStrafe();
        Slide();
        ClampSpeed();

        if (isGrounded)
        {
            coyoteCounter = coyoteTime;

        }
        else
        {
            coyoteCounter -= Time.fixedDeltaTime;
        }

        if (coyoteCounter <= 0 && jumpCounter == 2) jumpCounter = 1;


        wasGrounded = isGrounded;
    }

    private void ApplyGravity()
    {
        if (!isGrounded)
        {
            Vector3 gravityForce = Physics.gravity * gravity * rb.mass;
            rb.AddForce(gravityForce, ForceMode.Force);
        }
    }

    private void ApplyFriction()
    {
        if (isSliding && isGrounded) return;
        Vector3 horizontalVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);

        if (!isInputting && isGrounded)
        {
            rb.linearVelocity = Vector3.MoveTowards(horizontalVelocity, Vector3.zero, staticFriction) + Vector3.up * rb.linearVelocity.y;
        }
        else if (isGrounded)
        {
            rb.linearVelocity = Vector3.MoveTowards(horizontalVelocity, Vector3.zero, kineticFriction) + Vector3.up * rb.linearVelocity.y;
        }
    }

    private void ApplyAirDrag()
    {
        Vector3 horizontalVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        if (isInputting)
        {
            Vector3 dragDir = -horizontalVelocity.normalized;
            float dragAmount = drag * horizontalVelocity.sqrMagnitude * rb.mass;
            if (!isGrounded)
            {
                rb.AddForce(dragDir * dragAmount, ForceMode.Force);
            }
        }
    }

    private void MovePlayer()
    {
        if (isSliding && isGrounded) return;
        moveDirection = orientor.forward * moveInput.y + orientor.right * moveInput.x; //For Future note, transform.forward represents the blue arrow, and transform.right represents the red arrow. The y axis or the green arrow is transform.up and we aren't touching that now.

        if (moveDirection.sqrMagnitude > 1f)
        {
            moveDirection.Normalize();
        }
        
        float projection = Vector3.Dot(moveDirection, rb.linearVelocity);
        float activeCap = isBoosting ? boostCap : speedCap;
        float activeSpeed = isBoosting ? boostSpeed : speed;

        if (isCrouching || isForcedCrouching)
        {
            activeCap *= crouchSpeedFactor;
            activeSpeed *= crouchSpeedFactor;
        }

        float headroom = activeCap - projection;
        float force = Mathf.Min (activeSpeed, headroom);

        if (headroom > 0f)
        {
            if (!isGrounded)
            {
                rb.AddForce(moveDirection * force * airControl, ForceMode.VelocityChange);
            }
            else
            {
                rb.AddForce(moveDirection * force, ForceMode.VelocityChange);
            }
            
        }
    }

    private void AirStrafe()
    {
        if (!isInputting && !isGrounded && isMoving)
        {
            Vector3 horizontalVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            Vector3 targetDirection = orientor.forward;
            targetDirection.y = 0f;
            targetDirection.Normalize();
            rb.linearVelocity = Vector3.RotateTowards(horizontalVelocity, targetDirection * horizontalVelocity.magnitude, airStrafeFactor * Time.fixedDeltaTime, 0f) + Vector3.up * rb.linearVelocity.y;
        }
    }
    private void Slide()
    {
        if (isSliding && isGrounded)
        {
            Vector3 horizontalVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
            if (horizontalVelocity.magnitude >= minSlideSpeed * 0.5f)
            {
                slideSpeedReached = true;
            }

            if (slideSpeedReached && horizontalVelocity.magnitude < slideStopSpeed)
            {
                EndSlide();
                return;
            }
            Vector3 targetDirection = slideDirection;
            targetDirection.y = 0f;
            targetDirection.Normalize();
            if (slideBoostPending)
            {
                Vector3 boostDirection = horizontalVelocity.sqrMagnitude > 0.01f
                    ? horizontalVelocity.normalized
                    : targetDirection;

                horizontalVelocity = boostDirection * (horizontalVelocity.magnitude + slideInitialBoost);
                slideBoostPending = false;
            }

            float currentSpeed = horizontalVelocity.magnitude;

            Vector3 slopeGravity = Vector3.ProjectOnPlane(Physics.gravity, groundHit.normal);

            float slopeInfluence = Vector3.Dot(horizontalVelocity.normalized, slopeGravity);

            float slopeSpeedChange = slopeInfluence * slideSlopeFactor * Time.fixedDeltaTime;
            float targetSlideSpeed = Mathf.Max(currentSpeed, minSlideSpeed) + Mathf.Max(0f, slopeSpeedChange);
            Vector3 slideRight = Vector3.Cross(Vector3.up, targetDirection);
            Vector3 targetForwardVelocity = targetDirection * targetSlideSpeed;
            Vector3 targetLateralVelocity = slideRight * moveInput.x * slideSteering;
            Vector3 targetVelocity = targetForwardVelocity + targetLateralVelocity;
            targetVelocity = targetVelocity.normalized * targetSlideSpeed;
            rb.linearVelocity = Vector3.RotateTowards(horizontalVelocity, targetVelocity, slideTurnFactor * Time.fixedDeltaTime, slideAcceleration * Time.fixedDeltaTime) + Vector3.up * rb.linearVelocity.y;
        }

        
    }
    private void EndSlide()
    {
        isSliding = false;
        slideBoostPending = false;
        slideSpeedReached = false;
        UpdatePlayerHeight();
    }
    private bool CanStand()
    {
        float radius = cc.radius;
        Vector3 feet = transform.position - Vector3.up * (standingHeight / 2f);

        Vector3 bottom = feet + Vector3.up * (crouchedHeight - radius);

        Vector3 top = feet + Vector3.up * (standingHeight - radius);

        return !Physics.CheckCapsule(
        bottom,
        top,
        radius - 0.01f,
        obstructionMask,
        QueryTriggerInteraction.Ignore
        );
    }
    private void ClampSpeed()
    {
        Vector3 horizontalVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);

        if (horizontalVelocity.magnitude > masterSpeedCap)
        {
            horizontalVelocity = horizontalVelocity.normalized * masterSpeedCap;
            rb.linearVelocity = horizontalVelocity + (Vector3.up * rb.linearVelocity.y);
        }
    }
    private void UpdatePlayerHeight()
    {
        isForcedCrouching = !isSliding && !isCrouching && !CanStand();
        bool isLowered = isCrouching || isSliding || isForcedCrouching;
        float newY = isLowered ? 0.05f : 0.5f;
        CameraAnchor.localPosition = new Vector3(
            CameraAnchor.localPosition.x,
            newY,
            CameraAnchor.localPosition.z
        );
        float newHeight = isLowered ? crouchedHeight : standingHeight;
        cc.height = newHeight;
        float centerY = isLowered ? -(standingHeight - crouchedHeight) / 2 : 0;
        cc.center = new Vector3(
            0,
            centerY,
            0
        );
    }

    public void OnMove(InputValue value)
    {
        moveInput = value.Get<Vector2>();
        isInputting = moveInput != Vector2.zero;
    }

    public void OnJump(InputValue value)
    {
        Vector3 horizontalVelocity = new Vector3(rb.linearVelocity.x, 0f, rb.linearVelocity.z);
        float totalGravity = Physics.gravity.magnitude * gravity;
        float jumpVelocity = Mathf.Sqrt(2 * totalGravity * jumpHeight);
        if (isSliding) jumpVelocity *= 0.9f;
        else if (isCrouching || isForcedCrouching) jumpVelocity *= 0.75f;
        if ((isGrounded|| coyoteCounter >0 || jumpCounter == 1) && value.isPressed)
        {
            rb.linearVelocity = Vector3.up * jumpVelocity + horizontalVelocity;
            jumpCounter--;
            coyoteCounter = 0f;
            EndSlide();
        }
    }
    public void OnSprint(InputValue value)
    {
        isBoosting = value.isPressed;
    }

    public void OnSlide(InputValue value)
    {
        if (value.isPressed)
        {
            isSliding = true;
            slideBoostPending = true;
            slideSpeedReached = false;
            slideDirection = orientor.forward;
            UpdatePlayerHeight();
        }
        else
        {
            EndSlide();
        }
    }

    public void OnCrouch(InputValue value)
    {
        if (!value.isPressed) return;
        isCrouching = !isCrouching;

        UpdatePlayerHeight();
    }
}
