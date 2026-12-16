using UnityEngine;

public class ProjectileSpellManager : MonoBehaviour
{
    [Header("Spell parameters")]
    [SerializeField] private float m_spellSpeed = 100f;
    [SerializeField] private float m_spellCost = 10f;

    // Start is called once before the first execution of Update after the MonoBehaviour is created
    void Start()
    {
        
    }

    // Update is called once per frame
    void Update()
    {
        transform.Translate(Vector3.up * m_spellSpeed * Time.deltaTime);
    }

    public float GetCost()
    {
        return m_spellCost;
    }
}
