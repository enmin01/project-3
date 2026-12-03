using UnityEngine;

[RequireComponent(typeof(FoodEnemy))]
public sealed class BurgerBoss : MonoBehaviour
{
    private enum AttackState { Recovery, ChargeWarning, Charge, SlamWarning, Slam }
    public string AttackLabel { get; private set; } = "Preparing attack";
    public bool Enraged => health.Health <= health.MaxHealth / 2;

    private FoodSurvival game;
    private FoodEnemy health;
    private Transform chef;
    private LineRenderer warning;
    private AttackState state;
    private float timer = 1.4f;
    private int attackNumber;
    private Vector2 attackPoint, chargeStart;
    private float chargeProgress;
    private const float SlamRadius = 1.65f;

    public void Initialize(FoodSurvival session, Transform target, Material material)
    {
        game = session;
        chef = target;
        health = GetComponent<FoodEnemy>();
        var indicator = new GameObject("Boss Attack Warning");
        indicator.transform.SetParent(transform, false);
        warning = indicator.AddComponent<LineRenderer>();
        warning.sharedMaterial = material;
        warning.useWorldSpace = true;
        warning.widthMultiplier = .075f;
        warning.sortingOrder = 8;
        warning.enabled = false;
    }

    private void Update()
    {
        if (game.Finished || game.IsTimeStopped) return;
        timer -= Time.deltaTime;
        if (state == AttackState.Charge)
        {
            Vector2 previous = transform.position;
            chargeProgress = Mathf.Min(1, chargeProgress + Time.deltaTime / .55f);
            Vector2 next = Vector2.Lerp(chargeStart, attackPoint, chargeProgress);
            transform.position = next;
            Vector2 segment = next - previous;
            float t = segment.sqrMagnitude > 0 ?
                Mathf.Clamp01(Vector2.Dot((Vector2)chef.position - previous, segment) / segment.sqrMagnitude) : 0;
            if (Vector2.Distance(chef.position, previous + segment * t) < 1.05f) game.Contact(18);
        }
        else if (state == AttackState.Slam && Vector2.Distance(chef.position, attackPoint) < SlamRadius + .3f)
        {
            game.Contact(22);
        }

        if (timer > 0) return;
        switch (state)
        {
            case AttackState.Recovery:
                BeginAttack();
                break;
            case AttackState.ChargeWarning:
                state = AttackState.Charge;
                timer = .55f;
                chargeProgress = 0;
                warning.enabled = false;
                AttackLabel = "CHARGE!";
                break;
            case AttackState.SlamWarning:
                state = AttackState.Slam;
                timer = .3f;
                warning.startColor = warning.endColor = new Color(1f, .9f, .25f);
                AttackLabel = "SLAM!";
                break;
            default:
                state = AttackState.Recovery;
                timer = Enraged ? .65f : 1.2f;
                warning.enabled = false;
                AttackLabel = "Recovering - attack now";
                break;
        }
    }

    private void BeginAttack()
    {
        warning.enabled = true;
        warning.startColor = warning.endColor = new Color(1f, .25f, .15f);
        timer = Enraged ? .7f : 1.1f;
        attackNumber++;
        if (attackNumber % 2 == 1)
        {
            state = AttackState.ChargeWarning;
            chargeStart = transform.position;
            Vector2 delta = (Vector2)chef.position - chargeStart;
            if (delta.sqrMagnitude < .01f) delta = Vector2.down;
            attackPoint = chargeStart + delta.normalized * 5;
            // The boss fights in the open area below the kitchen counters.
            attackPoint = new Vector2(Mathf.Clamp(attackPoint.x, -5f, 5f), Mathf.Clamp(attackPoint.y, -3f, 1.5f));
            Vector2 side = Vector2.Perpendicular((attackPoint - chargeStart).normalized) * .85f;
            warning.positionCount = 4;
            warning.loop = true;
            warning.SetPositions(new Vector3[] { chargeStart + side, attackPoint + side,
                attackPoint - side, chargeStart - side });
            AttackLabel = "Red lane: dodge the charge";
        }
        else
        {
            state = AttackState.SlamWarning;
            attackPoint = chef.position;
            warning.positionCount = 48;
            warning.loop = true;
            for (int i = 0; i < 48; i++)
            {
                float angle = i * Mathf.PI * 2 / 48;
                warning.SetPosition(i, attackPoint + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * SlamRadius);
            }
            AttackLabel = "Red circle: leave before the slam";
        }
    }
}
