using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

/// <summary>
/// Unified Input Manager - Singleton
/// </summary>
public class GameInputManager : MonoBehaviour
{
    public static GameInputManager Instance { get; private set; }

    [Header("Input Actions Asset")]
    [SerializeField] private InputActionAsset inputActions;

    [Header("Debug")]
    [SerializeField] private bool enableDebugLog = true;

    // Input Action references
    private InputAction moveAction;
    private InputAction meleeAttackAction;
    private InputAction dodgeAction;
    private InputAction bagAction;
    private InputAction pauseAction;
    private InputAction attrAction;
    private InputAction interactAction;
    private InputAction tradeAction;
    private InputAction useItemAction1;

    // Current input state
    public Vector2 MoveDirection { get; private set; }
    public bool IsMoving => MoveDirection != Vector2.zero;

    // Events
    public event Action OnMovePerformed;
    public event Action OnMoveCanceled;
    public event Action OnMeleeAttackPerformed;
    public event Action OnDodgePerformed;
    public event Action OnBagPerformed;
    public event Action OnPausePerformed;
    public event Action OnAttrPerformed;
    public event Action OnInteractPerformed;
    public event Action OnTradePerformed;
    public event Action OnUseItem1Performed;

    private void Awake()
    {
        if (Instance != null)
        {
            Destroy(gameObject);
            return;
        }
        Instance = this;
        DontDestroyOnLoad(gameObject);
        InitializeInputActions();
    }

    private void InitializeInputActions()
    {
        if (inputActions == null)
        {
            Debug.LogError("[GameInputManager] InputActionAsset not assigned!");
            return;
        }

        var gameplayMap = inputActions.FindActionMap("Gameplay");
        if (gameplayMap == null)
        {
            Debug.LogError("[GameInputManager] Gameplay action map not found!");
            return;
        }

        moveAction = gameplayMap.FindAction("Move");
        meleeAttackAction = gameplayMap.FindAction("MeleeAttack");
        dodgeAction = gameplayMap.FindAction("Dodge");
        bagAction = gameplayMap.FindAction("Bag");
        pauseAction = gameplayMap.FindAction("Pause");
        attrAction = gameplayMap.FindAction("Attr");
        interactAction = gameplayMap.FindAction("Interaction");
        tradeAction = gameplayMap.FindAction("Trade");
        useItemAction1 = gameplayMap.FindAction("UseItem");

        if (enableDebugLog)
        {
            Debug.Log($"[GameInputManager] Move: {(moveAction != null ? "OK" : "NULL")}");
            Debug.Log($"[GameInputManager] MeleeAttack: {(meleeAttackAction != null ? "OK" : "NULL")}");
            Debug.Log($"[GameInputManager] Dodge: {(dodgeAction != null ? "OK" : "NULL")}");
        }
    }

    private void OnEnable()
    {
        EnableAllActions();

        if (moveAction != null)
        {
            moveAction.performed += OnMovePerformedHandler;
            moveAction.canceled += OnMoveCanceledHandler;
        }

        if (meleeAttackAction != null)
        {
            meleeAttackAction.performed += ctx => {
                Debug.Log("[GameInputManager] MeleeAttack triggered");
                OnMeleeAttackPerformed?.Invoke();
            };
        }

        if (dodgeAction != null)
        {
            dodgeAction.performed += ctx => {
                Debug.Log("[GameInputManager] Dodge triggered");
                OnDodgePerformed?.Invoke();
            };
        }

        if (bagAction != null)
        {
            bagAction.performed += ctx => {
                Debug.Log("[GameInputManager] Bag triggered");
                OnBagPerformed?.Invoke();
            };
        }

        if (pauseAction != null)
        {
            pauseAction.performed += ctx => {
                Debug.Log("[GameInputManager] Pause triggered");
                OnPausePerformed?.Invoke();
            };
        }

        if (attrAction != null)
        {
            attrAction.performed += ctx => {
                Debug.Log("[GameInputManager] Attr triggered");
                OnAttrPerformed?.Invoke();
            };
        }

        if (interactAction != null)
        {
            interactAction.performed += ctx => {
                Debug.Log("[GameInputManager] Interaction triggered");
                OnInteractPerformed?.Invoke();
            };
        }

        if (tradeAction != null)
        {
            tradeAction.performed += ctx => {
                Debug.Log("[GameInputManager] Trade triggered");
                OnTradePerformed?.Invoke();
            };
        }

        if (useItemAction1 != null)
        {
            useItemAction1.performed += ctx => {
                Debug.Log("[GameInputManager] UseItem triggered");
                OnUseItem1Performed?.Invoke();
            };
        }
    }

    private void OnDisable()
    {
        if (moveAction != null)
        {
            moveAction.performed -= OnMovePerformedHandler;
            moveAction.canceled -= OnMoveCanceledHandler;
        }
        DisableAllActions();
    }

    private void OnMovePerformedHandler(InputAction.CallbackContext ctx)
    {
        MoveDirection = ctx.ReadValue<Vector2>();
        Debug.Log($"[GameInputManager] Move: {MoveDirection}");
        OnMovePerformed?.Invoke();
    }

    private void OnMoveCanceledHandler(InputAction.CallbackContext ctx)
    {
        MoveDirection = Vector2.zero;
        Debug.Log("[GameInputManager] Move canceled");
        OnMoveCanceled?.Invoke();
    }

    public void EnableAllActions()
    {
        inputActions?.Enable();
    }

    public void DisableAllActions()
    {
        inputActions?.Disable();
    }

    // Trigger methods for mobile buttons
    public void TriggerInteract() => OnInteractPerformed?.Invoke();
    public void TriggerTrade() => OnTradePerformed?.Invoke();
    public void TriggerMeleeAttack() => OnMeleeAttackPerformed?.Invoke();
    public void TriggerDodge() => OnDodgePerformed?.Invoke();
    public void TriggerBag() => OnBagPerformed?.Invoke();
    public void TriggerUseItem(int slot)
    {
        if (slot == 1) OnUseItem1Performed?.Invoke();
    }
}