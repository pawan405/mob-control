
using UnityEngine;
using UnityEngine.InputSystem;

[RequireComponent(typeof(Rigidbody))]
public class PlayerControl : MonoBehaviour
{
    [Header("Movement Settings")]
    public float forwardSpeed = 5f;
    public float sideSpeed = 8f;
    public float horizontalLimit = 3.2f;
    public bool followSpawnHeading;
    public bool startAutomatically;
    [Header("Mobile Drag")]
    [Range(0.5f, 4f)] public float mobileDragSensitivity = 1.25f;
    [Range(0.01f, 0.15f)] public float mobileSmoothing = 0.06f;

    private Rigidbody rb;
    private CrowdManager crowd;
    private bool isRunning = false;

    private float horizontalInput;
    private float targetLateral;
    private float lateralVelocity;
    private float previousPointerX;
    private bool trackingPointer;
    private bool pointerIsMouse;
    private Vector3 startPosition;
    private Vector3 forward;
    private Vector3 right;
    private bool roadAligned;
    private float roadHeight;
    private float rootGroundOffset;
    internal float SpawnX => startPosition.x;
    internal float RoadHeight => roadHeight;
    internal bool IsRoadAligned => roadAligned;

    private void Awake()
    {
        rb = GetComponent<Rigidbody>();
        crowd = GetComponent<CrowdManager>();
        if (Application.isMobilePlatform && rb.interpolation == RigidbodyInterpolation.None)
            rb.interpolation = RigidbodyInterpolation.Interpolate;
        startPosition = rb.position;
        forward = followSpawnHeading
            ? Vector3.ProjectOnPlane(transform.forward, Vector3.up).normalized
            : Vector3.forward;
        right = Vector3.Cross(Vector3.up, forward);
        isRunning = startAutomatically;
        if (NewSceneRoad.Applies(this))
        {
            roadAligned = NewSceneRoad.TryGround(startPosition, startPosition.y - 1.5f, out roadHeight);
            if (roadAligned) rootGroundOffset = startPosition.y - roadHeight;
        }
    }

    private void OnEnable()
    {
        if (rb)
            targetLateral = Vector3.Dot(rb.position - startPosition, right);
        lateralVelocity = 0f;
        trackingPointer = false;
        horizontalInput = 0f;
    }

    private void OnDisable()
    {
        trackingPointer = false;
        horizontalInput = 0f;
        lateralVelocity = 0f;
    }

    private void Update()
    {
        if (Time.timeScale == 0f)
        {
            trackingPointer = false;
            horizontalInput = 0f;
            return;
        }

        if (!isRunning)
        {
            if ((Mouse.current != null && Mouse.current.leftButton.wasPressedThisFrame) ||
                (Touchscreen.current != null && Touchscreen.current.primaryTouch.press.wasPressedThisFrame))
                isRunning = true;
        }

        if (!isRunning)
        {
            horizontalInput = 0f;
            trackingPointer = false;
            return;
        }

        horizontalInput = 0f;
        if (Keyboard.current != null)
        {
            if (Keyboard.current.aKey.isPressed || Keyboard.current.leftArrowKey.isPressed)
                horizontalInput -= 1f;
            if (Keyboard.current.dKey.isPressed || Keyboard.current.rightArrowKey.isPressed)
                horizontalInput += 1f;
        }

        bool touchDown = Touchscreen.current != null && Touchscreen.current.primaryTouch.press.isPressed;
        bool mouseDown = false;
#if UNITY_EDITOR || UNITY_STANDALONE
        mouseDown = Mouse.current != null && Mouse.current.leftButton.isPressed;
#endif
        if (touchDown || mouseDown)
        {
            bool isMouse = !touchDown;
            float pointerX = isMouse ? Mouse.current.position.ReadValue().x
                : Touchscreen.current.primaryTouch.position.ReadValue().x;
            if (trackingPointer && pointerIsMouse == isMouse)
            {
                // Map pointer travel to track distance, independent of frame rate.
                float screenFraction = (pointerX - previousPointerX) / Mathf.Max(1, Screen.width);
                targetLateral = Mathf.Clamp(targetLateral +
                    screenFraction * (2f * horizontalLimit) * mobileDragSensitivity,
                    -horizontalLimit, horizontalLimit);
            }
            previousPointerX = pointerX;
            pointerIsMouse = isMouse;
            trackingPointer = true;
            horizontalInput = 0f;
        }
        else
        {
            trackingPointer = false;
        }
    }

    private float CrowdLimit => Mathf.Max(0.1f, horizontalLimit -
        (crowd ? Mathf.Min(horizontalLimit * 0.6f, crowd.FormationHalfWidth) : 0f));

    private void FixedUpdate()
    {
        if (!isRunning)
            return ;

        if (!trackingPointer && horizontalInput != 0f)
        {
            targetLateral = Mathf.Clamp(targetLateral + horizontalInput * sideSpeed * Time.fixedDeltaTime,
                -horizontalLimit, horizontalLimit);
        }

        targetLateral = Mathf.Clamp(targetLateral, -CrowdLimit, CrowdLimit);

        float lateralNow = Vector3.Dot(rb.position - startPosition, right);
        float lateralNext = Mathf.SmoothDamp(lateralNow, targetLateral, ref lateralVelocity,
            Mathf.Max(0.01f, mobileSmoothing), Mathf.Max(1f, sideSpeed * 3f), Time.fixedDeltaTime);
        Vector3 newPosition = rb.position + forward * (forwardSpeed * Time.fixedDeltaTime) +
            right * (lateralNext - lateralNow);

        // Horizontal boundary
        float lateral = Vector3.Dot(newPosition - startPosition, right);
        newPosition += right * (Mathf.Clamp(lateral, -horizontalLimit, horizontalLimit) - lateral);

        if (roadAligned)
        {
            // Keep the crowd root inside the walkable road and follow its elevation.
            newPosition.x = Mathf.Clamp(newPosition.x, startPosition.x - 4.5f, startPosition.x + 4.5f);
            bool found = NewSceneRoad.TryGround(newPosition, roadHeight, out float ground);
            if (!found)
            {
                // At a narrowing edge, try positions toward the road center.
                float desiredX = newPosition.x;
                for (int i = 1; i <= 18 && !found; i++)
                {
                    newPosition.x = Mathf.MoveTowards(desiredX, startPosition.x, i * 0.25f);
                    found = NewSceneRoad.TryGround(newPosition, roadHeight, out ground);
                }
            }
            if (!found) return;
            roadHeight = ground;
            newPosition.y = ground + rootGroundOffset;
        }

        rb.MovePosition(newPosition);
    }
}
