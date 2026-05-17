using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

public enum PlayerStateType 
{ 
    Idle,Move,Interacting,Dodge,Meleeattack,Hurt,Death
}

public class Player : Character
{
    //角色在场景中唯一
    static public Player Instance { get; private set; }
    
    [Header("移动")]
    public Vector2 inputDirection;
    public float curSpeed;//目前速度
    public float attackSpeed = 1f;//攻击时的行走速度
    
    [Header("战斗")]
    public WeaponManager weaponManager;//武器
    public bool ismeleeattack = false;
    
    [Header("头像")]
    public Sprite playerPhoto;  // 玩家头像
    
    private SpriteRenderer spriteRenderer;//用于判断Player是否转向了

    [Header("闪避")]
    public bool IsDodging;
    public float dodgeForce = 5f;//闪避时的推力
    public float dodgeDuration = 0.3f;//闪避时间
    public float dodgeCooldown = 2f;//闪避冷却时间
    public UnityEvent<float> OnDodgeUpdate;
    
    /*属性*/
    public Rigidbody2D rb;
    public SpriteRenderer sr;
    public Animator anim;
    [Header("金币数量")]
    public int coinsQuantity = 0;
    [Header("状态")]
    public bool isChangingHealth;//生命变化中
    public bool isChangingEnergy;//精力变化中
    public bool isChangingMagic;//法力变化中
    
    public bool IsdodgeCooldown = false;//闪避是否冷却
    public bool isDie;//死亡
    public bool isHurt;//受伤
    //读档
    public UnityEvent LoadArch;
    [Header("升级")]
    public int level = 1;
    public float maxExperience = 100f;
    public float curExperience = 0f;
    [Header("背包")]
    public Inventory mybag;
    //游戏时间
    [HideInInspector] public float GameTime;//当前总游戏时间
    [HideInInspector] public float startTime;
    [HideInInspector] public States curState;//当前状态
    //状态用字典表示
    public Dictionary<PlayerStateType, States> states = new Dictionary<PlayerStateType, States>();
    
    // Mobile input override - 手机输入优先
    private bool _mobileInputActive = false;
    private Vector2 _mobileInputDirection = Vector2.zero;
    public void SetMobileInputActive(bool active) { _mobileInputActive = active; }
    public void SetMobileInputDirection(Vector2 dir) { _mobileInputDirection = dir; }
    
    private void Awake()
    {
        if (Instance == null) 
        {
            Instance = this;
        }
        else if (Instance != this) 
        {
            Destroy(gameObject);
            return;
        }
        
        DontDestroyOnLoad(gameObject);
       
        spriteRenderer = GetComponent<SpriteRenderer>();
        rb = GetComponent<Rigidbody2D>();
        sr = GetComponent<SpriteRenderer>();
        anim = GetComponent<Animator>();
        weaponManager = transform.Find("Weapon").gameObject.GetComponent<WeaponManager>();
        
        states.Add(PlayerStateType.Idle, new PlayerIdleState(this));
        states.Add(PlayerStateType.Move, new PlayerMoveState(this));
        states.Add(PlayerStateType.Interacting, new PlayerInteractiveState(this));
        states.Add(PlayerStateType.Dodge, new PlayerDodgeState(this));
        states.Add(PlayerStateType.Meleeattack, new PlayerMeleeattackState(this));
        states.Add(PlayerStateType.Hurt, new PlayerHurtState(this));
        states.Add(PlayerStateType.Death, new PlayerDeathState(this));
        
        startTime = Time.time;
        IsDodging = false;
        TransitionState(PlayerStateType.Idle);
        mybag.BagIninitalize();
        
        Debug.Log("[Player] Awake complete, Instance=" + (Instance != null));
    }

    protected override void OnEnable()
    {
        // 延迟订阅，等 GameInputManager 完全初始化
        StartCoroutine(SubscribeToInputEvents());
    }
    
    private System.Collections.IEnumerator SubscribeToInputEvents()
    {
        // 等待一帧确保 GameInputManager.Awake 执行完毕
        yield return null;
        
        if (GameInputManager.Instance != null)
        {
            GameInputManager.Instance.OnMovePerformed += HandleMovePerformed;
            GameInputManager.Instance.OnMoveCanceled += HandleMoveCanceled;
            GameInputManager.Instance.OnMeleeAttackPerformed += HandleMeleeAttack;
            GameInputManager.Instance.OnDodgePerformed += HandleDodge;
            
            Debug.Log("[Player] Subscribed to GameInputManager events");
        }
        else
        {
            Debug.LogWarning("[Player] GameInputManager not found after retry!");
        }
    }

    private void OnDisable()
    {
        // 取消订阅
        if (GameInputManager.Instance != null)
        {
            GameInputManager.Instance.OnMovePerformed -= HandleMovePerformed;
            GameInputManager.Instance.OnMoveCanceled -= HandleMoveCanceled;
            GameInputManager.Instance.OnMeleeAttackPerformed -= HandleMeleeAttack;
            GameInputManager.Instance.OnDodgePerformed -= HandleDodge;
            
            Debug.Log("[Player] Unsubscribed from GameInputManager events");
        }
    }

    private void Start()
    {
        Ininitalize();
    }
    
    #region 初始化
    public void Ininitalize() 
    {
        startTime = Time.time;
        GameTime = 0f;
        maxHealth = 200f;
        baseAttr.PhysicalAttack = 30f;
        baseAttr.PhysicalDefense = 5f;
        curHealth = maxHealth;
        curSpeed = baseAttr.normalSpeed;
        baseAttr.CritRate = 0.2f;
        baseAttr.CritIndex = 3f;
        baseAttr.EvadeRate = 0.2f;
        baseAttr.hcRate = baseAttr.hrRate - baseAttr.hlRate;
        baseAttr.mcRate = baseAttr.mrRate - baseAttr.mlRate;
        baseAttr.ecRate = baseAttr.erRate - baseAttr.elRate;
        baseAttr.PhysicalDefense = (int)(0 + level * 0.5);
        baseAttr.PhysicalResistance = baseAttr.PhysicalDefense / 1000;
        baseAttr.ArmorPenetration = 0f;
        baseAttr.HitRate = 1f;
        baseAttr.MagicDefense = (int)(0 + level * 0.2);
        baseAttr.MagicResistance = baseAttr.MagicDefense / 1000;
        
        LoadArch?.Invoke();
        isDie = false;
        TransitionState(PlayerStateType.Idle);
        ResubscribeInputEvents();
    }
    
    public void UpdateAttr(int impovedLevel)
    {
        maxHealth += impovedLevel * baseAttr.maxHealthIndex;
        baseAttr.PhysicalAttack += (impovedLevel * baseAttr.PhysicalAttackIndex);
        baseAttr.EvadeRate += (float)(impovedLevel * 0.002);
        baseAttr.HitRate += (float)(impovedLevel * 0.005);
        baseAttr.PhysicalDefense += (float)(impovedLevel * 0.5);
        baseAttr.PhysicalResistance = baseAttr.PhysicalDefense / 1000;
        OnExperienceUpdate?.Invoke(curExperience, maxExperience);
        OnHealthUpdate?.Invoke(curHealth, maxHealth);
    }
    #endregion

    private void Update()
    {
        // 优先使用移动端输入，否则使用 GameInputManager
        if (_mobileInputActive && _mobileInputDirection != Vector2.zero)
        {
            inputDirection = _mobileInputDirection;
        }
        else if (GameInputManager.Instance != null)
        {
            inputDirection = GameInputManager.Instance.MoveDirection;
        }
        
        curState.OnUpdate();
    }

    private void FixedUpdate()
    {
        if (curHealth < maxHealth && !isChangingHealth && baseAttr.hcRate != 0) 
        {
            isChangingHealth = true;
            StartCoroutine(nameof(HealthyRecovery));
        }
        if (curEnergy < baseAttr.maxEnergy && !isChangingEnergy && baseAttr.ecRate != 0)
        {
            isChangingEnergy = true;
            StartCoroutine(nameof(EnergyRecovery));
        }
        curState.OnFixedUpdate();
    }

    #region 输入处理
    private void HandleMovePerformed()
    {
        // 通过 GameInputManager 获取移动方向
        if (GameInputManager.Instance != null)
        {
            inputDirection = GameInputManager.Instance.MoveDirection;
        }
        Debug.Log("[Player] Move performed: " + inputDirection);
    }

    private void HandleMoveCanceled()
    {
        inputDirection = Vector2.zero;
        Debug.Log("[Player] Move canceled");
    }

    private void HandleMeleeAttack()
    {
        if (!IsDodging)
        {
            Debug.Log("[Player] MeleeAttack triggered");
            ismeleeattack = true;
            anim.SetTrigger("MeleeAttack");
            
            if (weaponManager != null)
            {
                // 根据方向刷新武器图片
                string spriteName = GetWeaponSpriteName(inputDirection);
                var sprite = Resources.Load<Sprite>("Sprites/WeaponAnim/" + spriteName);
                if (sprite != null)
                {
                    weaponManager.weaponSprite.sprite = sprite;
                    Debug.Log($"[Player] Set weapon sprite: {spriteName}");
                }
                else
                {
                    Debug.LogWarning($"[Player] Failed to load sprite: {spriteName}");
                }
                
                // 触发动画
                weaponManager.weaponAnim.SetFloat("Horizontal", inputDirection[0]);
                weaponManager.weaponAnim.SetFloat("Vertical", inputDirection[1]);
                weaponManager.weaponAnim.SetTrigger("MeleeAttack");
            }
        }
    }
    
    private string GetWeaponSpriteName(Vector2 dir)
    {
        // 根据方向返回对应的武器图片名
        if (dir.y > 0)       return "knife1_attack_back";   // 上
        else if (dir.y < 0) return "knife1_attack_front";  // 下
        else if (dir.x < 0) return "knife1_attack_left";   // 左
        else                return "knife1_attack_right";  // 右
    }

    private void HandleDodge()
    {
        if (!IsDodging && !IsdodgeCooldown)
        {
            Debug.Log("[Player] Dodge triggered");
            IsDodging = true;
            OnDodgeUpdate?.Invoke(dodgeCooldown);
        }
    }
    
    /// <summary>
    /// 重新订阅输入事件（场景切换后调用）
    /// </summary>
    public void ResubscribeInputEvents()
    {
        Debug.Log("[Player] Resubscribing to GameInputManager events");
        
        if (GameInputManager.Instance != null)
        {
            GameInputManager.Instance.OnMovePerformed -= HandleMovePerformed;
            GameInputManager.Instance.OnMoveCanceled -= HandleMoveCanceled;
            GameInputManager.Instance.OnMeleeAttackPerformed -= HandleMeleeAttack;
            GameInputManager.Instance.OnDodgePerformed -= HandleDodge;
            
            GameInputManager.Instance.OnMovePerformed += HandleMovePerformed;
            GameInputManager.Instance.OnMoveCanceled += HandleMoveCanceled;
            GameInputManager.Instance.OnMeleeAttackPerformed += HandleMeleeAttack;
            GameInputManager.Instance.OnDodgePerformed += HandleDodge;
            
            Debug.Log("[Player] Resubscribed successfully");
        }
        else
        {
            Debug.LogWarning("[Player] GameInputManager not found!");
        }
    }
    #endregion

    #region 移动
    public void Move()
    {
        curSpeed = ismeleeattack ? attackSpeed : baseAttr.normalSpeed;
        rb.velocity = inputDirection * curSpeed;
    }
    #endregion

    #region 闪避
    public void DodgeOnCooldown() 
    {
        OnDodgeUpdate?.Invoke(dodgeCooldown);
        StartCoroutine(nameof(DodgeOnCooldownCoroutine));
    }
    
    public IEnumerator DodgeOnCooldownCoroutine() 
    {
        yield return new WaitForSeconds(dodgeCooldown);
        IsdodgeCooldown = false;
    }
    #endregion

    #region 恢复
    public IEnumerator HealthyRecovery() 
    {
        while (curHealth < maxHealth) 
        {
            Debug.Log("add curHeath");
            curHealth = Mathf.Min(curHealth + baseAttr.hcRate / 2, maxHealth);
            UIManager.Instance.UpdateHealthSlider(curHealth, maxHealth);
            yield return new WaitForSeconds(baseAttr.ChangeInterval);
        }
        isChangingHealth = false;
    }

    public IEnumerator EnergyRecovery()
    {
        while (curEnergy != baseAttr.maxEnergy && baseAttr.ecRate != 0)
        {
            curEnergy += baseAttr.ecRate / 2;
            yield return new WaitForSeconds(baseAttr.ChangeInterval);
        }
        curEnergy = baseAttr.maxEnergy;
        isChangingEnergy = false;
    }

    public IEnumerator MagicRecovery()
    {
        yield return null;
    }
    #endregion

    #region 受伤/死亡
    public void PlayerHurt() 
    {
        Instance.isHurt = true;
    }
    
    public void PlayerDead() 
    { 
        isDie = true;
        TransitionState(PlayerStateType.Death);
        UIManager.Instance.ShowGameOverPannel();
    }
    #endregion

    #region 交互状态(对话系统的入口事件)
    public void EnterInteraction() 
    {
        TransitionState(PlayerStateType.Interacting);
    }

    public void ExitInteraction()
    {
        TransitionState(PlayerStateType.Idle);
        ResubscribeInputEvents();
    }
    #endregion

    #region 经验/升级
    public void GetExperience(float exp) 
    {
        curExperience += exp;
        if (curExperience >= maxExperience) StartCoroutine(nameof(LevelUpCoroutine));
        OnExperienceUpdate?.Invoke(curExperience, maxExperience);
    }
    
    public void LoadLevel(int lev, float exp)
    {
        level = lev;
        curExperience = exp;
        OnExperienceUpdate?.Invoke(maxExperience, curExperience);
    }

    IEnumerator LevelUpCoroutine()
    {
        int curLevel = level;
        while (curExperience >= maxExperience) 
        {
            curExperience -= maxExperience;
            level++;
            maxExperience += 10;
            Debug.Log(maxExperience);
            yield return new WaitForSeconds(0.1f);
            if (level == 100f)
                break;
        }
        Debug.Log(maxExperience);
        UpdateAttr(level - curLevel);
        curHealth = maxHealth;
        UIManager.Instance.UpdateHealthSlider(curHealth, maxHealth);
        ParticleManager particle = FindObjectOfType<ParticleManager>();
        particle.LevelUpParticle();
        yield return null;
    }
    #endregion

    #region 时间
    public float GetCurTime()
    {
        GameTime += (Time.time - startTime);
        return GameTime;
    }
    #endregion

    #region 移动端输入接口（供 JavaScript 调用）
    public void OnMobileMove(string xStr)
    {
        Debug.Log("OnMobileMove called with: " + xStr);
        float x = 0f;
        if (float.TryParse(xStr, out x))
        {
            _mobileInputActive = true;
            _mobileInputDirection = new Vector2(x, 0f);
        }
    }
    
    public void OnMobileAttack()
    {
        Debug.Log("OnMobileAttack called");
        if (!IsDodging)
        {
            ismeleeattack = true;
            anim.SetTrigger("MeleeAttack");
            if (weaponManager != null)
            {
                weaponManager.weaponAnim.SetFloat("Horizontal", inputDirection.x);
                weaponManager.weaponAnim.SetFloat("Vertical", inputDirection.y);
                weaponManager.weaponAnim.SetTrigger("MeleeAttack");
            }
        }
    }
    
    public void OnMobileJump()
    {
        Debug.Log("OnMobileJump called");
        if (!IsDodging && !IsdodgeCooldown)
        {
            IsDodging = true;
            anim.SetTrigger("IsDodge");
            OnDodgeUpdate?.Invoke(dodgeCooldown);
        }
    }
    #endregion

    public void TransitionState(PlayerStateType type)
    {
        if (curState != null)
        {
            curState.OnExit();
        }
        curState = states[type];
        curState.OnEnter();
    }
}