using TMPro;
using Unity.VisualScripting;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.InputSystem;
using UnityEngine.UI;
using UnityEngine.Windows;

/// <summary>
/// A class to control the top-down character.
/// Implements the player controls for moving and shooting.
/// Updates the player animator so the character animates based on input.
/// </summary>
public class TopDownCharacterController : MonoBehaviour
{
    #region Framework Variables

    //The inputs that we need to retrieve from the input system.
    private InputAction m_moveAction;
    private InputAction m_attackAction;

    //The components that we need to edit to make the player move smoothly.
    private Animator m_animator;
    private Rigidbody2D m_rigidbody;
    
    //The direction that the player is moving in.
    private Vector2 m_playerDirection;
   

    [Header("Movement parameters")]
    //The speed at which the player moves
    [SerializeField] private float m_playerSpeed = 200f;
    //The maximum speed the player can move
    [SerializeField] private float m_playerMaxSpeed = 1000f;

    #endregion

    #region Student Variables

    [Header("Spell parameters")]
    [SerializeField] private GameObject m_selectedSpell;
    [SerializeField] private float m_spellLifetime = 5f;
    [SerializeField] private GameObject[] m_activeSpellSlots = new GameObject[9];
    private int m_currentSelectedSpellSlot = 0;

    //Keybinds
    private PlayerInput m_playerInput;
    private InputAction m_cursorPos;
    private InputAction m_enableBuildMode;
    private InputAction m_destroyAction;
    private InputAction m_hotbarSelectorAction;

    private bool m_bBuildModeEnabled;


    [Header("References")]
    [SerializeField] private Camera m_playerCamera;
    [SerializeField] private GameObject m_Staff;
    [SerializeField] private GameObject m_buildUI;
	[SerializeField] private GameObject m_spellUI;
    [SerializeField] private Image m_healthBar;
    [SerializeField] private Image m_manaBar;
    [SerializeField] private TextMeshProUGUI m_healthUIText;
    [SerializeField] private TextMeshProUGUI m_manaUIText;
    [SerializeField] private GameObject m_selectedBuilding;

    [Header("Player Stats")]
    [SerializeField] private float m_maxHealth;
    [SerializeField] private float m_maxMana;
    [SerializeField] private float m_currentHealth;
    [SerializeField] private float m_currentMana;
    [SerializeField] private float m_healthRegen;
    [SerializeField] private float m_manaRegen;
    [SerializeField] private int m_souls = 0;
    private float m_startingMaxHealth = 100;
    private float m_startingHealthRegen = 1;
    private float m_startingMaxMana = 100;
    private float m_startingManaRegen = 1;

    #endregion

    /// <summary>
    /// When the script first initialises this gets called.
    /// Use this for grabbing components and setting up input bindings.
    /// </summary>
    private void Awake()
    {
        //bind movement inputs to variables
        m_moveAction = InputSystem.actions.FindAction("Move");
        m_attackAction = InputSystem.actions.FindAction("Attack");

        //binds input from my action map
        m_playerInput = GetComponent<PlayerInput>();
        InputActionMap spellInputMap = m_playerInput.currentActionMap;
        m_cursorPos = spellInputMap.FindAction("CursorPos");
        m_enableBuildMode = spellInputMap.FindAction("Build");
        m_destroyAction = spellInputMap.FindAction("DestroyBuilding");
        m_hotbarSelectorAction = spellInputMap.FindAction("HotbarSelector");

		//get components from Character game object so that we can use them later.
		m_animator = GetComponent<Animator>();
        m_rigidbody = GetComponent<Rigidbody2D>();

        //Set default ui
		m_buildUI.SetActive(false);
		m_spellUI.SetActive(true);
	}

    /// <summary>
    /// Called after Awake(), and is used to initialize variables e.g. set values on the player
    /// </summary>
    void Start()
    {
        m_attackAction.performed += SpawnSpell;
        m_enableBuildMode.performed += ToggleBuildMode;
        m_hotbarSelectorAction.performed += SetSelectedSpell;

		m_currentHealth = m_startingMaxHealth;
        m_maxHealth = m_startingMaxHealth;
        m_currentMana = m_startingMaxMana;
        m_maxMana = m_startingMaxMana;
        m_healthRegen = m_startingHealthRegen;
        m_manaRegen = m_startingManaRegen;

		m_selectedSpell = m_activeSpellSlots[m_currentSelectedSpellSlot];

	}

    /// <summary>
    /// When a fixed update loop is called, it runs at a constant rate, regardless of pc performance.
    /// This ensures that physics are calculated properly.
    /// </summary>
    private void FixedUpdate()
    {
        //clamp the speed to the maximum speed for if the speed has been changed in code.
        float speed = m_playerSpeed > m_playerMaxSpeed ? m_playerMaxSpeed : m_playerSpeed;
        
        //apply the movement to the character using the clamped speed value.
        m_rigidbody.linearVelocity = m_playerDirection * (speed * Time.fixedDeltaTime);
    }
    
    /// <summary>
    /// When the update loop is called, it runs every frame.
    /// Therefore, this will run more or less frequently depending on performance.
    /// Used to catch changes in variables or input.
    /// </summary>
    void Update()
    {
        // store any movement inputs into m_playerDirection - this will be used in FixedUpdate to move the player.
        m_playerDirection = m_moveAction.ReadValue<Vector2>();
        
        // ~~ handle animator ~~
        // Update the animator speed to ensure that we revert to idle if the player doesn't move.
        m_animator.SetFloat("Speed", m_playerDirection.magnitude);
        
        // If there is movement, set the directional values to ensure the character is facing the way they are moving.
        if (m_playerDirection.magnitude > 0)
        {
            m_animator.SetFloat("Horizontal", m_playerDirection.x);
            m_animator.SetFloat("Vertical", m_playerDirection.y);
        }


		Vector2 dif = GetCursorPosInWorldRelativeToPlayer();
		dif -= new Vector2(transform.position.x, transform.position.y);
		dif = Vector2.Normalize(dif);
		float angle = Mathf.Atan2(dif.y, dif.x) * 180 / Mathf.PI;
        m_Staff.transform.eulerAngles = new Vector3(0f, 0f, angle);

        RegenStats();
        UpdateUI();
    }

    Vector2 GetCursorPosInWorldRelativeToPlayer()
	{
		Vector2 dif = m_playerCamera.ScreenToWorldPoint(m_cursorPos.ReadValue<Vector2>());
        return dif;
	}

    void SpawnSpell(InputAction.CallbackContext ctx)
    {
        if (m_selectedSpell.GetComponent<ProjectileSpellManager>().GetCost() <= m_currentMana)
        {
            m_currentMana -= m_selectedSpell.GetComponent<ProjectileSpellManager>().GetCost();
            Vector2 dif = GetCursorPosInWorldRelativeToPlayer();
            dif -= new Vector2(transform.position.x, transform.position.y);
            dif = Vector2.Normalize(dif);
            float angle = Mathf.Atan2(dif.y, dif.x) * 180 / Mathf.PI;
            GameObject newSpell = Instantiate(m_selectedSpell, transform.position, transform.rotation);
            newSpell.transform.eulerAngles = new Vector3(0f, 0f, angle - 90f);
            Destroy(newSpell, m_spellLifetime);
        }
	}

    void PlaceBuilding(InputAction.CallbackContext ctx)
    {
        if (!Physics2D.OverlapPoint(GetCursorPosInWorldRelativeToPlayer()) &&
			!EventSystem.current.IsPointerOverGameObject())
        {
            Vector2 cursorPos = GetCursorPosInWorldRelativeToPlayer();
            if (m_selectedBuilding)
            {
                Instantiate(m_selectedBuilding, new Vector3(cursorPos.x, cursorPos.y), new Quaternion());
            }
        }
	}

    void DestroyBuilding(InputAction.CallbackContext ctx)
    {
        if (!EventSystem.current.IsPointerOverGameObject() &&
            Physics2D.OverlapPoint(GetCursorPosInWorldRelativeToPlayer()))
        {
            GameObject highlightedObject = Physics2D.OverlapPoint(GetCursorPosInWorldRelativeToPlayer()).gameObject;
            if (highlightedObject.CompareTag("Building"))
            {
                Destroy(highlightedObject);
            }
            else
            {
                return;
            }
        }

    }

	void ToggleBuildMode(InputAction.CallbackContext ctx)
    {
        m_bBuildModeEnabled = !m_bBuildModeEnabled;
        Debug.Log($"build mode is {m_bBuildModeEnabled}");
        if (m_bBuildModeEnabled)
        {
			m_attackAction.performed -= SpawnSpell;
			m_attackAction.performed += PlaceBuilding;
            m_destroyAction.performed += DestroyBuilding;
			m_buildUI.SetActive(true);
            m_spellUI.SetActive(false);
		}
		else
		{
			m_attackAction.performed += SpawnSpell;
			m_attackAction.performed -= PlaceBuilding;
            m_destroyAction.performed -= DestroyBuilding;
            m_selectedBuilding = null;
			m_buildUI.SetActive(false);
			m_spellUI.SetActive(true);
		}
	}

    public void SetSelectedBuilding(GameObject building)
    {
        m_selectedBuilding = building;
    }

    public void SetSelectedSpell(InputAction.CallbackContext ctx)
    {
        int input = Mathf.CeilToInt(ctx.ReadValue<float>());
        input--;
        Debug.Log(input);
        if (m_activeSpellSlots.Length > input && input >= 0)
		{
			m_currentSelectedSpellSlot = input;
			m_selectedSpell = m_activeSpellSlots[m_currentSelectedSpellSlot];
		}
    }

    public void SetSpellInSlot(int slot, GameObject newSpell)
	{
		if (m_activeSpellSlots.Length > slot && slot >= 0)
		{
            m_activeSpellSlots[slot] = newSpell;
            m_selectedSpell = m_currentSelectedSpellSlot != slot ? m_selectedSpell : m_activeSpellSlots[slot];
		}
    }

    void RegenStats()
    {
        m_currentHealth = Mathf.Clamp(m_currentHealth + m_healthRegen * Time.deltaTime, 0f, m_maxHealth);
        m_currentMana = Mathf.Clamp(m_currentMana + m_manaRegen * Time.deltaTime, 0f, m_maxMana);
    }

    void UpdateUI()
    {
        m_healthBar.fillAmount = m_currentHealth / m_maxHealth;
        m_healthUIText.text = Mathf.RoundToInt(m_currentHealth).ToString();
        m_manaBar.fillAmount = m_currentMana / m_maxMana;
        m_manaUIText.text = Mathf.RoundToInt(m_currentMana).ToString();
    }
}
