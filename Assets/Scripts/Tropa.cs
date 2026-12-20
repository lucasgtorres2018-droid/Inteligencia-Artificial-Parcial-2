using System;
using System.Collections.Generic;
using UnityEngine;


public enum TeamId { Red, Blue }


[RequireComponent(typeof(VistaNpc))]
public class Unit : MonoBehaviour
{
    public static readonly List<Unit> All = new List<Unit>();


    public TeamId team;

    [SerializeField] float MaxHealth = 100f;
    [SerializeField] private float health;
    [SerializeField] float Regen = 3f;
    float regenDelay = 3f;

     float attackDamage = 10f;
     float attackRange = 2f;
     float attackCooldown = 1f;

    public float Health => health;
    public float HealthPercent => health / MaxHealth;
    public bool IsDead { get; private set; }
    public Unit LastAttacker { get; private set; }
    public float LastDamageTime { get; private set; } = -999f;

    public event Action<Unit> OnDied;
    public event Action<Unit> OnDamaged;
    public event Action<Unit> OnAttacked;

    private VistaNpc fov;
    private float nextAttackTime;

    private void Awake()
    {
        fov = GetComponent<VistaNpc>();
        health = MaxHealth;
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

        if (Regen > 0f && health < MaxHealth && Time.time - LastDamageTime >= regenDelay)
            health = Mathf.Min(MaxHealth, health + Regen * Time.deltaTime);

    }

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