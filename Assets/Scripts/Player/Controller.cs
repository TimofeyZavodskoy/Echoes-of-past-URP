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
    [SerializeField] private Animator _animator;
    [SerializeField] private Transform modelTransform;

    [Header("Crouch Settings")]
    [SerializeField] private float crouchHeight = 1f;
    [SerializeField] private float crouchSpeed = 1.5f;
    [SerializeField] private int raycastCount = 5;

    [Header("Rotation Settings")]
    [SerializeField] private float rotationSpeed = 10f;

    private Vector2 _move;
    private Vector3 _verticalSpeed;
    private bool _jumpRequested = false;
    private float _initHeight;
    private bool _isCrouching = false;
    private Vector3 _modelInitialPosition;

    private void Awake()
    {
        _characterController = GetComponent<CharacterController>();
        _animator = GetComponent<Animator>();
        _initHeight = _characterController.height;

        if (modelTransform != null)
        {
            _modelInitialPosition = modelTransform.localPosition;
        }
    }

    public void Start()
    {
        currentSpeed = walkSpeed;
        Cursor.lockState = CursorLockMode.Locked;
        Cursor.visible = false;
    }

    public void OnMove(InputValue val)
    {
        _move = val.Get<Vector2>();
    }

    public void OnSprint(InputValue val)
    {
        if (_isCrouching) return;

        if (val.Get<float>() > 0.5f)
        {
            currentSpeed = runSpeed;
        }
        else
        {
            currentSpeed = walkSpeed;
        }
    }

    public void OnJump(InputValue val)
    {
        if (_isCrouching) return;

        if (val.Get<float>() > 0.1f)
        {
            _jumpRequested = true;
        }
        else
        {
            _jumpRequested = false;
        }
    }

    public void OnCrouch(InputValue val)
    {
        if (val.Get<float>() > 0.5f)
        {
            Crouch();
        }
        else
        {
            StandUp();
        }
    }

    private void Update()
    {
        if (_characterController.isGrounded)
        {
            if (_verticalSpeed.y < 0)
            {
                _verticalSpeed.y = -2f;
            }

            if (_jumpRequested && !_isCrouching)
            {
                if (_animator != null)
                {
                    _animator.SetTrigger("Jump");
                }

                _verticalSpeed.y = Mathf.Sqrt(jumpForce * -2f * gravity);
                _jumpRequested = false;
            }
        }
        else
        {
            _verticalSpeed.y += gravity * Time.deltaTime;
        }

        Vector3 horizontalMovement = (GetForward() * _move.y + GetRight() * _move.x) * currentSpeed * Time.deltaTime;
        Vector3 verticalMovement = Vector3.up * _verticalSpeed.y * Time.deltaTime;

        _characterController.Move(horizontalMovement + verticalMovement);

        UpdateAnimator();

        if (_jumpRequested && _verticalSpeed.y < 0)
        {
            _jumpRequested = false;
        }
    }


    private void UpdateAnimator()
    {
        if (_animator == null) return;

        _animator.SetBool("IsGrounded", _characterController.isGrounded);
        _animator.SetBool("IsCrouching", _isCrouching);

        if (_move.magnitude < 0.1f)
        {
            _animator.SetFloat("Speed", 0f);
            _animator.SetFloat("StrafeX", 0f);
            return;
        }

        float normalizedSpeed = 0f;

        if (_isCrouching)
        {
            normalizedSpeed = 0.3f;
        }
        else if (currentSpeed >= runSpeed - 0.1f)
        {
            normalizedSpeed = 1f; // Run
        }
        else
        {
            normalizedSpeed = 0.5f; // Walk
        }

        _animator.SetFloat("Speed", _move.magnitude * normalizedSpeed);
        _animator.SetFloat("StrafeX", _move.x);
    }

    private Vector3 GetForward()
    {
        Vector3 forward = Camera.main.transform.forward;
        forward.y = 0f;
        return forward.normalized;
    }

    private Vector3 GetRight()
    {
        Vector3 right = Camera.main.transform.right;
        right.y = 0f;
        return right.normalized;
    }

    private void Crouch()
    {
        if (_isCrouching) return;

        _isCrouching = true;

        float heightDifference = _initHeight - crouchHeight;

        _characterController.height = crouchHeight;

        if (modelTransform != null)
        {
            modelTransform.localPosition = _modelInitialPosition + Vector3.down * (heightDifference / 2f);
        }

        currentSpeed = crouchSpeed;
    }

    private void StandUp()
    {
        if (!_isCrouching) return;

        if (CanStandUp())
        {
            _isCrouching = false;

            _characterController.height = _initHeight;

            if (modelTransform != null)
            {
                modelTransform.localPosition = _modelInitialPosition;
            }

            currentSpeed = walkSpeed;
        }
    }

    private bool CanStandUp()
    {
        Vector3 currentTop = transform.position + _characterController.center + Vector3.up * (_characterController.height / 2f);
        float checkDistance = _initHeight - _characterController.height + 0.2f;

        for (int i = 0; i < raycastCount; i++)
        {
            float angle = (360f / raycastCount) * i * Mathf.Deg2Rad;
            float offsetX = Mathf.Cos(angle) * _characterController.radius * 0.8f;
            float offsetZ = Mathf.Sin(angle) * _characterController.radius * 0.8f;

            Vector3 rayStart = currentTop + new Vector3(offsetX, 0f, offsetZ);

            RaycastHit hit;
            if (Physics.Raycast(rayStart, Vector3.up, out hit, checkDistance, ~0, QueryTriggerInteraction.Ignore))
            {
                if (hit.collider.transform.root != transform.root)
                {
                    return false;
                }
            }
        }

        RaycastHit centerHit;
        if (Physics.Raycast(currentTop, Vector3.up, out centerHit, checkDistance, ~0, QueryTriggerInteraction.Ignore))
        {
            if (centerHit.collider.transform.root != transform.root)
            {
                return false;
            }
        }

        return true;
    }
}