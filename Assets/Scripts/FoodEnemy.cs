using UnityEngine;

public sealed class FoodEnemy : MonoBehaviour
{
    public float Radius => IsBoss ? .85f : IsElite ? .34f : .26f;
    public int Health { get; private set; }
    public int MaxHealth { get; private set; }
    public bool IsBoss { get; private set; }
    public bool IsElite { get; private set; }
    public float MoveSpeed => speed;
    private FoodSurvival game;
    private Transform target;
    private int damage;
    private float speed, flashUntil;
    private SpriteRenderer visual;
    private Color normalColor;
    private Vector2 knockbackVelocity;
    private readonly RaycastHit2D[] knockbackHits = new RaycastHit2D[8];
    private ContactFilter2D knockbackFilter;
    private Collider2D chefCollider;

    public void Setup(FoodSurvival session, Transform chef, int hp, float movementSpeed,
        int contactDamage, bool isBoss = false, bool isElite = false)
    {
        game = session;
        target = chef;
        Health = MaxHealth = hp;
        speed = movementSpeed;
        damage = contactDamage;
        IsBoss = isBoss;
        IsElite = isElite;
        chefCollider = chef.GetComponent<Collider2D>();
        knockbackFilter.SetLayerMask(Physics2D.DefaultRaycastLayers);
        knockbackFilter.useTriggers = false;
        visual = GetComponent<SpriteRenderer>();
        normalColor = visual.color;
    }

    private void Update()
    {
        if (game.IsTimeStopped || game.Finished) return;
        visual.color = Time.time < flashUntil ? Color.white : normalColor;
        if (IsBoss) return;
        if (knockbackVelocity.sqrMagnitude > .01f)
        {
            MoveKnockback();
            return;
        }
        Vector2 delta = target.position - transform.position;
        transform.position += (Vector3)(delta.normalized * speed * Time.deltaTime);
        if (delta.magnitude < Radius + .37f) game.Contact(damage);
    }

    public void Hit(int amount)
    {
        if (Health <= 0 || game.Finished || amount <= 0) return;
        int actualDamage = Mathf.Min(Health, amount);
        Health -= actualDamage;
        game.Sound.PlayImpact(transform.position, Health == 0);
        game.RecordDamage(this, actualDamage, Health == 0);
        flashUntil = Time.time + .08f;
        if (Health > 0) return;
        GetComponent<Collider2D>().enabled = false;
        game.Defeated(this);
        gameObject.SetActive(false);
        Destroy(gameObject);
    }

    public void KnockBack(Vector2 direction, float strength)
    {
        if (IsBoss || Health <= 0) return;
        knockbackVelocity = direction.normalized * strength * (IsElite ? .7f : 1f);
    }

    private void MoveKnockback()
    {
        float distance = knockbackVelocity.magnitude * Time.deltaTime;
        Vector2 direction = knockbackVelocity.normalized;
        int count = Physics2D.CircleCast(transform.position, Radius, direction,
            knockbackFilter, knockbackHits, distance);
        for (int i = 0; i < count; i++)
            if (knockbackHits[i].collider != chefCollider)
                distance = Mathf.Min(distance, Mathf.Max(0, knockbackHits[i].distance - .02f));
        transform.position += (Vector3)(direction * distance);
        knockbackVelocity = Vector2.MoveTowards(knockbackVelocity, Vector2.zero, 28f * Time.deltaTime);
    }
}
