using UnityEngine;

public sealed class PepperGrain : MonoBehaviour
{
    private float speed;
    private Vector2 direction = Vector2.right;
    private int damage;
    private Collider2D owner;
    private Vector2 spawnPoint;
    private LineRenderer outline, trail;
    private FoodSurvival game;

    public void Initialize(float travelSpeed, Collider2D shooter, Vector2 aim, int hitDamage)
    {
        speed = travelSpeed;
        direction = aim;
        damage = hitDamage;
        owner = shooter;
        game = shooter.GetComponent<FoodSurvival>();
        spawnPoint = transform.position;
        if (game != null)
        {
            outline = WeaponVfx.Line(transform, game.CombatMaterial, "Bullet Trail Outline", .13f,
                new Color(.3f, .12f, .025f, .9f), 10);
            trail = WeaponVfx.Line(transform, game.CombatMaterial, "Bullet Trail", .065f,
                new Color(1f, .85f, .2f), 11);
            UpdateTrail(spawnPoint);
        }
        Destroy(gameObject, 1f);
    }

    private void Update()
    {
        if (FoodSurvival.Instance != null && FoodSurvival.Instance.IsTimeStopped) return;
        if (FoodSurvival.Instance != null && FoodSurvival.Instance.Finished) { Destroy(gameObject); return; }
        Vector2 start = transform.position;
        Vector2 end = start + direction * (speed * Time.deltaTime);
        foreach (var hit in Physics2D.LinecastAll(start, end))
        {
            if (hit.collider == owner)
                continue;
            var enemy = hit.collider.GetComponent<FoodEnemy>();
            if (enemy != null) enemy.Hit(damage);
            else if (hit.collider.isTrigger) continue;
            if (game != null)
                WeaponVfx.Impact(game.StageRoot, game.CombatMaterial, hit.point, enemy != null);
            Destroy(gameObject);
            return;
        }

        transform.position = end;
        UpdateTrail(end);
    }

    private void UpdateTrail(Vector2 head)
    {
        if (trail == null) return;
        float length = Mathf.Min(.65f, Vector2.Distance(spawnPoint, head));
        Vector2 tail = head - direction * length;
        outline.SetPosition(0, tail);
        outline.SetPosition(1, head);
        trail.SetPosition(0, tail);
        trail.SetPosition(1, head);
    }
}
