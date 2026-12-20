using System;
using System.Collections.Generic;
using UnityEngine;


public enum TeamId { Red, Blue }


[RequireComponent(typeof(VistaNpc))]
public class Unit : MonoBehaviour
{
    public static readonly List<Unit> All = new List<Unit>();

    [Header("Equipo")]
    public TeamId team;
    public bool tintByTeam = true;

    [Header("Vida")]
    public float maxHealth = 100f;
    [SerializeField] private float health;
    [Tooltip("Vida que recupera por segundo cuando no recibio dano hace un rato. 0 = sin regeneracion.")]
    public float regenPerSecond = 3f;
    public float regenDelay = 3f;

    [Header("Ataque")]
    public float attackDamage = 10f;
    public float attackRange = 2f;
    public float attackCooldown = 1f;

    [Header("Test")]
    [Tooltip("Temporal: ataca solo a un enemigo visto y al alcance. Lo apagan las FSM de Leader y Boid.")]
    public bool autoAttack = false;
    public bool logDamage = false;

    public float Health => health;
    public float HealthPercent => health / maxHealth;
    public bool IsDead { get; private set; }
    public Unit LastAttacker { get; private set; }
    public float LastDamageTime { get; private set; } = -999f;

    public event Action<Unit> OnDied;
    public event Action<Unit> OnDamaged;
    /// Se dispara cuando esta unidad ataca. El parametro es el objetivo.
    public event Action<Unit> OnAttacked;

    private VistaNpc fov;
    private float nextAttackTime;

    private void Awake()
    {
        fov = GetComponent<VistaNpc>();
        health = maxHealth;

        if (tintByTeam)
        {
            Renderer rend = GetComponentInChildren<Renderer>();
            if (rend != null)
                rend.material.color = team == TeamId.Red ? Color.red : Color.blue;
        }
    }

    private void OnEnable()
    {
        if (!All.Contains(this)) All.Add(this);
    }

    private void OnDisable()
    {
        All.Remove(this);
    }

    private void Update()
    {
        if (IsDead) return;

        if (regenPerSecond > 0f && health < maxHealth && Time.time - LastDamageTime >= regenDelay)
            health = Mathf.Min(maxHealth, health + regenPerSecond * Time.deltaTime);

        if (autoAttack)
        {
            Unit enemy = FindVisibleEnemy();
            if (enemy != null)
                TryAttack(enemy);
        }
    }

    // ---------- Deteccion ----------

    /// Enemigo vivo mas cercano que este dentro del FoV (rango + angulo + linea de vista).
    public Unit FindVisibleEnemy()
    {
        Unit best = null;
        float bestDistance = Mathf.Infinity;

        foreach (Unit other in All)
        {
            if (other == this || other.IsDead || other.team == team) continue;

            Vector3 otherPos = other.transform.position;
            if (!fov.IsInFOV(otherPos)) continue;

            float distance = FlatDistance(otherPos);
            if (distance < bestDistance)
            {
                bestDistance = distance;
                best = other;
            }
        }

        return best;
    }

    // ---------- Combate ----------

    public bool InAttackRange(Unit target)
    {
        return target != null && FlatDistance(target.transform.position) <= attackRange;
    }

    public bool CanAttack(Unit target)
    {
        return !IsDead && target != null && !target.IsDead
               && Time.time >= nextAttackTime
               && InAttackRange(target);
    }

    public bool TryAttack(Unit target)
    {
        if (!CanAttack(target)) return false;

        nextAttackTime = Time.time + attackCooldown;
        OnAttacked?.Invoke(target);
        target.TakeDamage(attackDamage, this);
        Debug.DrawLine(transform.position, target.transform.position, Color.red, 0.2f);
        return true;
    }

    public void TakeDamage(float amount, Unit attacker)
    {
        if (IsDead) return;

        health = Mathf.Max(0f, health - amount);
        LastDamageTime = Time.time;
        if (attacker != null) LastAttacker = attacker;

        if (logDamage)
            Debug.Log($"{name} ({team}) recibio {amount} de {(attacker != null ? attacker.name : "?")} -> vida {health}/{maxHealth}");

        if (health <= 0f)
        {
            Die();
            return;
        }

        OnDamaged?.Invoke(attacker);
    }

    private void Die()
    {
        IsDead = true;
        OnDied?.Invoke(this);
        Destroy(gameObject);
    }

    private float FlatDistance(Vector3 point)
    {
        Vector3 d = point - transform.position;
        d.y = 0f;
        return d.magnitude;
    }
}