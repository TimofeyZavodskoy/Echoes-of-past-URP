using Unity.Cinemachine;
using UnityEngine;
using UnityEngine.InputSystem;

public class Controller : MonoBehaviour
{
    [Header("Movement Settings")]
    public float currentSpeed;
    public float walkSpeed = 3f;
    public float runSpeed = 7f;
    public float jumpForce = 0.5f;
    public float gravity = -9.81f;

    [Header("Components")]
    [SerializeField] private CharacterController _characterController;
    [SerializeField] private CinemachineCamera _cinemachineCamera;
    [SerializeField] private Transform modelTransform;
    [SerializeField] private Animator _animator;

    [Header("Crouch Settings")]
    [SerializeField] private float crouchHeight = 1f;
    [SerializeField] private float crouchSpeed = 1.5f;
    [SerializeField] private int raycastCount = 5;

    [Header("Rotation Settings (FPS)")]
    [SerializeField] private float mouseSensitivity = 0.5f;

    private float _yaw;
    private float _pitch;

    private Vector2 _move;
    private Vector3 _verticalSpeed;
    private bool _jumpRequested = false;
    private float _initHeight;
    private bool _isCrouching = false;
    private Vector3 _modelInitialPosition;

    public bool jumpConsumed = false;
    public bool wasGroundedLastFrame = false;

    private int _animIDInputX;
    private int _animIDInputZ;
    private int _animIDIsGrounded;
    private int _animIDJump;
    private int _animIDIsCrouching;

    private void Awake()
    {
        _characterController = GetComponent<CharacterController>();

        if (_animator == null)
            _animator = GetComponentInChildren<Animator>();

        _initHeight = _characterController.height;

        if (modelTransform != null)
            _modelInitialPosition = modelTransform.localPosition;

        AssignAnimationIDs();
    }

    private void AssignAnimationIDs()
    {
        _animIDInputX = Animator.StringToHash("InputX");
        _animIDInputZ = Animator.StringToHash("InputZ");
        _animIDIsGrounded = Animator.StringToHash("IsGrounded");
        _animIDJump = Animator.StringToHash("Jump");
        _animIDIsCrouching = Animator.StringToHash("IsCrouching");
    }

    private void Start()
    {
        currentSpeed = walkSpeed;

        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;

        Vector3 rot = transform.rotation.eulerAngles;
        _yaw = rot.y;
    }

    public void OnMove(InputValue val)
    {
        _move = val.Get<Vector2>();
    }

    public void OnSprint(InputValue val)
    {
        if (_isCrouching) return;
        currentSpeed = val.Get<float>() > 0.5f ? runSpeed : walkSpeed;
    }

    public void OnJump(InputValue val)
    {
        if (_isCrouching) return;
        if (val.Get<float>() > 0.1f)
            _jumpRequested = true;
    }

    public void OnCrouch(InputValue val)
    {
        if (val.Get<float>() > 0.5f) Crouch();
        else StandUp();
    }

    public void OnLook(InputValue val)
    {
        Vector2 look = val.Get<Vector2>();

        _yaw += look.x * mouseSensitivity;
        _pitch -= look.y * mouseSensitivity;

        _pitch = Mathf.Clamp(_pitch, -85f, 85f);
    }

    private void Update()
    {
        wasGroundedLastFrame = _characterController.isGrounded;
        HandleMovement();
        UpdateAnimator(); 
    }

    private void LateUpdate()
    {
        HandleViewRotation();
    }

    private void HandleMovement()
    {
        if (_characterController.isGrounded)
        {
            if (_verticalSpeed.y < 0)
                _verticalSpeed.y = -2f;

            if (_jumpRequested && !_isCrouching)
            {
                jumpConsumed = true;
                _verticalSpeed.y = Mathf.Sqrt(jumpForce * -2f * gravity);

                if (_animator != null) _animator.SetTrigger(_animIDJump);

                _jumpRequested = false;
            }
        }
        else
        {
            _verticalSpeed.y += gravity * Time.deltaTime;
        }

        Vector3 horizontalMovement =
            (GetForward() * _move.y + GetRight() * _move.x) *
            currentSpeed * Time.deltaTime;

        Vector3 verticalMovement = Vector3.up * _verticalSpeed.y * Time.deltaTime;

        _characterController.Move(horizontalMovement + verticalMovement);
    }

    private void UpdateAnimator()
    {
        if (_animator == null) return;

        _animator.SetBool(_animIDIsGrounded, _characterController.isGrounded);
        _animator.SetBool(_animIDIsCrouching, _isCrouching);

        float vX = _move.x;
        float vZ = _move.y;


        if (_move.sqrMagnitude > 0.01f)
        {
            Vector2 normalizedInput = _move.normalized;

            float maxInput = Mathf.Max(Mathf.Abs(vX), Mathf.Abs(vZ));
            if (maxInput > 0)
            {
                vX = (vX / maxInput);
                vZ = (vZ / maxInput);
            }
        }

        float targetX = vX * currentSpeed;
        float targetZ = vZ * currentSpeed;

        _animator.SetFloat(_animIDInputX, targetX, 0.1f, Time.deltaTime);
        _animator.SetFloat(_animIDInputZ, targetZ, 0.1f, Time.deltaTime);
    }
    private void HandleViewRotation()
    {
        _cinemachineCamera.transform.localRotation =
            Quaternion.Euler(_pitch, 0, 0);

        if (modelTransform != null)
            modelTransform.rotation = Quaternion.Euler(0, _yaw, 0);
    }

    private Vector3 GetForward()
    {

        Vector3 f = modelTransform.forward;
        f.y = 0;
        return f.normalized;
    }

    private Vector3 GetRight()
    {
        Vector3 r = modelTransform.right;
        r.y = 0;
        return r.normalized;
    }

    private void Crouch()
    {
        if (_isCrouching) return;
        _isCrouching = true;

        float diff = _initHeight - crouchHeight;
        _characterController.height = crouchHeight;

        if (modelTransform != null)
            modelTransform.localPosition =
                _modelInitialPosition + Vector3.down * (diff / 2f);

        currentSpeed = crouchSpeed;
    }

    private void StandUp()
    {
        if (!_isCrouching) return;
        if (!CanStandUp()) return;

        _isCrouching = false;

        _characterController.height = _initHeight;

        if (modelTransform != null)
            modelTransform.localPosition = _modelInitialPosition;

        currentSpeed = walkSpeed;
    }

    private bool CanStandUp()
    {
        Vector3 currentTop =
            transform.position +
            _characterController.center +
            Vector3.up * (_characterController.height / 2f);

        float checkDistance =
            _initHeight - _characterController.height + 0.2f;

        for (int i = 0; i < raycastCount; i++)
        {
            float angle = (360f / raycastCount) * i * Mathf.Deg2Rad;
            float offsetX = Mathf.Cos(angle) * _characterController.radius * 0.8f;
            float offsetZ = Mathf.Sin(angle) * _characterController.radius * 0.8f;

            Vector3 start = currentTop + new Vector3(offsetX, 0, offsetZ);

            if (Physics.Raycast(start, Vector3.up, out RaycastHit hit, checkDistance))
                if (hit.collider.transform.root != transform.root)
                    return false;
        }

        if (Physics.Raycast(currentTop, Vector3.up, out RaycastHit centerHit, checkDistance))
            if (centerHit.collider.transform.root != transform.root)
                return false;

        return true;
    }
}