using System;
using UnityEngine;
public class CharController : MonoBehaviour
{
    public event Action OnPlayerJumped;
    public event Action<PlayerState> OnStateChanged;

    [Header("REFERENCES")]
    
    [Header("Movement Settings")]
    [SerializeField] private float moveSpeed;
    [SerializeField] private float defaultDrag;
    [SerializeField] private Transform orientation;
    private StateController _stateController;
    private Rigidbody _rb;
    private float _startSpeed, _startJumpForce;
    private float _inputX, _inputY;
    private Vector3 _inputVector;

    [Header("Jump Settings")]
    [SerializeField] private KeyCode jumpKey;
    [SerializeField] private float jumpForce;
    [SerializeField] private bool canJump = true;
    [SerializeField] private float airMultiplier;
    [SerializeField] private float jumpCooldown;
    [SerializeField] private float airDrag;

    [Header("GroundCheck Settings")]
    [SerializeField] private LayerMask groundLayer;
    [SerializeField] private float playerHeight;

    [Header("Slide Settings")]
    [SerializeField] private KeyCode slideUpKey;
    [SerializeField] private float slideMultiplier;
    [SerializeField] private float slideDrag;
    [SerializeField] private bool isSliding;
    [SerializeField] private GameObject tires;

    private void Awake()
    {
        _stateController = GetComponent<StateController>();
        isSliding = false;
        _rb = GetComponent<Rigidbody>();
        _rb.freezeRotation = true;
        _startSpeed = moveSpeed;
        _startJumpForce = jumpForce;
    }

    private void Update()
    {
        SetStates();
        if(GameManager.Instance.GetCurrentState() != GameState.Play && GameManager.Instance.GetCurrentState() != GameState.Resume) return;
        SetPlayerInput();
        SetplayerDrag();
    }

    private void FixedUpdate()
    {
        if(GameManager.Instance.GetCurrentState() != GameState.Play && GameManager.Instance.GetCurrentState() != GameState.Resume)
        {
            _rb.linearVelocity = Vector3.zero;
            _rb.angularVelocity = Vector3.zero;
            return;
        } 
        SetPlayerMovement();
        SetPlayerJumping();
        LimitPlayerSpeed();
    }

    private void SetStates()
    {
        var moveDirection = GetMovementDirection();
        var isGrounded = IsGrounded();
        var sliding = IsSliding();
        var currentState = _stateController.GetCurrentState();
        var newState = currentState switch
        {
            _ when moveDirection == Vector3.zero && isGrounded && !sliding => PlayerState.Idle,
            _ when moveDirection != Vector3.zero && isGrounded && !sliding => PlayerState.Move,
            _ when moveDirection != Vector3.zero && isGrounded && sliding => PlayerState.Slide,
            _ when moveDirection == Vector3.zero && isGrounded && sliding => PlayerState.SlideIdle,
            _ when canJump && isGrounded => PlayerState.Jump,
            _ => currentState
        };

        if (newState == currentState) return;
        _stateController.ChangeState(newState);
        OnStateChanged?.Invoke(newState);
    }

    private void SetPlayerMovement()
    {
        _inputVector = orientation.forward * _inputY + orientation.right * _inputX;
        var forceMultiplier = _stateController.GetCurrentState() switch
        {
            PlayerState.Move => 1f,
            PlayerState.Idle => 1f,
            PlayerState.Slide => slideMultiplier,
            PlayerState.Jump => airMultiplier,
            _ => 1f
        };

        var targetVelocity = _inputVector.normalized * (moveSpeed * forceMultiplier);
       // _rb.linearVelocity = new Vector3(targetVelocity.x, _rb.linearVelocity.y, targetVelocity.z);
       _rb.AddForce(targetVelocity, ForceMode.VelocityChange);
    }

    // ReSharper disable Unity.PerformanceAnalysis
    private void SetPlayerJumping()
    {
        if (!Input.GetKey(jumpKey) || !canJump || !IsGrounded()) return;

        OnPlayerJumped?.Invoke();
        canJump = false;

        _rb.linearVelocity = new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z);
        _rb.AddForce(transform.up * jumpForce, ForceMode.Impulse);

        Invoke(nameof(ResetJumping), jumpCooldown);
    }

    private void ResetJumping()
    {
        canJump = true;
    }

    private void SetplayerDrag()
    {
        _rb.linearDamping = _stateController.GetCurrentState() switch
        {
            PlayerState.Idle => defaultDrag,
            PlayerState.Slide => slideDrag,
            PlayerState.Jump => airDrag,
            _ => _rb.linearDamping
        };
    }

    private void LimitPlayerSpeed()
    {
        var flatVelocity = new Vector3(_rb.linearVelocity.x, 0f, _rb.linearVelocity.z);
        if (!(flatVelocity.magnitude > moveSpeed)) return;
        var limitedVelocity = flatVelocity.normalized * moveSpeed;
        _rb.linearVelocity = new Vector3(limitedVelocity.x, _rb.linearVelocity.y, limitedVelocity.z);
    }

    private void SetPlayerInput()
    {
        _inputX = Input.GetAxisRaw("Horizontal");
        _inputY = Input.GetAxisRaw("Vertical");

        if (!Input.GetKeyDown(slideUpKey)) return;
        isSliding = !isSliding;
        tires.SetActive(!isSliding);
    }

    #region Helper Functions

    private Vector3 GetMovementDirection()
    {
        return _inputVector.normalized;
    }

    private bool IsSliding()
    {
        return isSliding;
    }

    private bool IsGrounded()
    {
        return Physics.Raycast(transform.position, Vector3.down, playerHeight * 0.5f + 0.2f, groundLayer);
    }

    public void SetMovementSpeed(float speed, float duration)
    {
        moveSpeed += speed;
        Invoke(nameof(ReSetMovementSpeed), duration);
    }

    private void ReSetMovementSpeed()
    {
        moveSpeed = _startSpeed;
    }

    public void SetJumpForce(float force, float duration)
    {
        jumpForce += force;
        Invoke(nameof(ResetJumpForce), duration);
    }

    private void ResetJumpForce()
    {
        jumpForce = _startJumpForce;
    }

    public Rigidbody GetRb()
    {
        return _rb;
    }

    public bool CatCanChase()
    {
        if (Physics.Raycast(transform.position, Vector3.down, out var hit, playerHeight * 0.5f + 0.2f, groundLayer))
        {
            if (hit.collider.gameObject.layer == LayerMask.NameToLayer("Floorr"))
            {
                return true;
            }
            
            if (hit.collider.gameObject.layer == LayerMask.NameToLayer("Ground"))
            {
                return false;
            }
        }
        return false;
    }
    #endregion
}
