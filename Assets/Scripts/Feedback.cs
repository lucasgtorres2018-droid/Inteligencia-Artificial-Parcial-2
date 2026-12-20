using System.Collections.Generic;
using UnityEngine;


[RequireComponent(typeof(Unit))]
public class UnitFeedback : MonoBehaviour
{
    [Header("Etiqueta de estado")]
    public bool showLabel = true;
    public float heightOffset = 2.2f;
    public float labelOffset = 14f;

    [Header("Barra de vida")]
    public bool showHealthBar = true;
    public float barWidth = 60f;
    public float barHeight = 7f;

    [Header("Destellos")]
    public bool flashEnabled = true;
    public float flashDuration = 0.2f;
    public Color attackFlashColor = Color.yellow;
    public Color hitFlashColor = Color.white;

    [Header("Animator (opcional)")]
    [Tooltip("Si tu modelo tiene Animator, se completa solo. Se usan solo los parametros que existan.")]
    public Animator animator;
    public string speedParam = "Speed";
    public string attackTrigger = "Attack";
    public string hitTrigger = "Hit";

    private Unit unit;
    private Leader leader;
    private Boid boid;
    private Renderer rend;
    private Camera cam;
    private GUIStyle style;

    private Color baseColor = Color.white;
    private Color flashColor;
    private float flashTimer;

    private Vector3 lastPosition;
    private float smoothSpeed;
    private readonly HashSet<string> animatorParams = new HashSet<string>();

    private void Awake()
    {
        unit = GetComponent<Unit>();
        leader = GetComponent<Leader>();
        boid = GetComponent<Boid>();
        rend = GetComponentInChildren<Renderer>();
        cam = Camera.main;

        if (animator == null) animator = GetComponentInChildren<Animator>();

        unit.OnDamaged += HandleDamaged;
        unit.OnAttacked += HandleAttacked;
    }

    private void Start()
    {
        // Unit ya pinto la unidad del color de su equipo en Awake
        if (rend != null) baseColor = rend.material.color;
        lastPosition = transform.position;

        if (animator != null && animator.runtimeAnimatorController != null)
        {
            foreach (AnimatorControllerParameter p in animator.parameters)
                animatorParams.Add(p.name);
        }
    }

    private void OnDestroy()
    {
        if (unit == null) return;
        unit.OnDamaged -= HandleDamaged;
        unit.OnAttacked -= HandleAttacked;
    }

    private void Update()
    {
        UpdateFlash();
        UpdateAnimator();
    }

    // ---------- Destellos ----------

    private void HandleDamaged(Unit attacker)
    {
        StartFlash(hitFlashColor);
        SetTrigger(hitTrigger);
    }

    private void HandleAttacked(Unit target)
    {
        StartFlash(attackFlashColor);
        SetTrigger(attackTrigger);
    }

    private void StartFlash(Color color)
    {
        if (!flashEnabled || rend == null) return;
        flashColor = color;
        flashTimer = flashDuration;
    }

    private void UpdateFlash()
    {
        if (rend == null || flashTimer <= 0f) return;

        flashTimer -= Time.deltaTime;
        float t = Mathf.Clamp01(flashTimer / flashDuration);
        rend.material.color = flashTimer > 0f ? Color.Lerp(baseColor, flashColor, t) : baseColor;
    }

    // ---------- Animator ----------

    private void UpdateAnimator()
    {
        if (animator == null || animatorParams.Count == 0) return;

        float dt = Time.deltaTime;
        if (dt > 0f)
        {
            float speed = (transform.position - lastPosition).magnitude / dt;
            smoothSpeed = Mathf.Lerp(smoothSpeed, speed, 10f * dt);
        }
        lastPosition = transform.position;

        if (animatorParams.Contains(speedParam))
            animator.SetFloat(speedParam, smoothSpeed);
    }

    private void SetTrigger(string trigger)
    {
        if (animator != null && animatorParams.Contains(trigger))
            animator.SetTrigger(trigger);
    }

    // ---------- Estado (texto y color) ----------

    private void GetStateInfo(out string text, out Color color)
    {
        text = "";
        color = Color.white;

        if (leader != null)
        {
            switch (leader.currentState)
            {
                case LeaderState.Idle: text = "Lider: Quieto"; color = Color.gray; break;
                case LeaderState.MoveToPoint: text = "Lider: Yendo al punto"; color = Color.cyan; break;
                case LeaderState.Chase: text = "Lider: Persiguiendo"; color = new Color(1f, 0.6f, 0.1f); break;
                case LeaderState.Attack: text = "Lider: Atacando"; color = Color.red; break;
            }
        }
        else if (boid != null)
        {
            switch (boid.currentState)
            {
                case BoidState.Follow: text = "Siguiendo al lider"; color = Color.green; break;
                case BoidState.Chase: text = "Persiguiendo"; color = new Color(1f, 0.6f, 0.1f); break;
                case BoidState.Attack: text = "Atacando"; color = Color.red; break;
                case BoidState.Flee: text = "Escapando"; color = Color.yellow; break;
            }
        }
    }

    // ---------- UI en pantalla ----------

    private void OnGUI()
    {
        if (Event.current.type != EventType.Repaint) return;
        if (unit == null || unit.IsDead) return;

        if (cam == null)
        {
            cam = Camera.main;
            if (cam == null) return;
        }

        Vector3 screen = cam.WorldToScreenPoint(transform.position + Vector3.up * heightOffset);
        if (screen.z <= 0f) return;

        float x = screen.x;
        float y = Screen.height - screen.y; // en GUI el eje Y va hacia abajo

        if (showHealthBar) DrawHealthBar(x, y);
        if (showLabel) DrawLabel(x, y - labelOffset);
    }

    private void DrawHealthBar(float x, float y)
    {
        Rect back = new Rect(x - barWidth / 2f, y, barWidth, barHeight);

        GUI.color = new Color(0f, 0f, 0f, 0.7f);
        GUI.DrawTexture(back, Texture2D.whiteTexture);

        float percent = Mathf.Clamp01(unit.HealthPercent);
        GUI.color = Color.Lerp(Color.red, Color.green, percent);
        GUI.DrawTexture(new Rect(back.x + 1f, back.y + 1f, (barWidth - 2f) * percent, barHeight - 2f), Texture2D.whiteTexture);

        GUI.color = Color.white;
    }

    private void DrawLabel(float x, float y)
    {
        GetStateInfo(out string text, out Color color);
        if (string.IsNullOrEmpty(text)) return;

        if (style == null)
        {
            style = new GUIStyle(GUI.skin.label)
            {
                alignment = TextAnchor.MiddleCenter,
                fontSize = 12,
                fontStyle = FontStyle.Bold
            };
        }

        Rect rect = new Rect(x - 100f, y - 10f, 200f, 20f);

        // Sombra para que se lea sobre cualquier fondo
        GUI.color = Color.black;
        GUI.Label(new Rect(rect.x + 1f, rect.y + 1f, rect.width, rect.height), text, style);

        GUI.color = color;
        GUI.Label(rect, text, style);

        GUI.color = Color.white;
    }
}