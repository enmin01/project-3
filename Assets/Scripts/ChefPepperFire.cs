using UnityEngine;
using UnityEngine.InputSystem;

public sealed class ChefPepperFire : MonoBehaviour
{
    [SerializeField] private SpriteRenderer chefSprite;
    [SerializeField] private Sprite pepperSprite;
    [SerializeField] private Sprite[] firingFrames;
    [SerializeField, Min(1f)] private float framesPerSecond = 8f;
    [SerializeField, Min(1f)] private float shotsPerSecond = 12f;
    [SerializeField, Min(1f)] private float pepperSpeed = 14f;
    [SerializeField, Min(1)] private int pepperDamage = 10;

    private Sprite standingSprite;
    private Collider2D chefCollider;
    private float frameTime;
    private float shotTime;
    private int frame;
    private bool firing;
    public bool IsFiring => firing;
    public Vector2 AimDirection => aim;
    public Vector2 FireOrigin => chefSprite.transform.position;
    public SpriteRenderer CharacterRenderer => chefSprite;
    public float ProjectileRange => pepperSpeed + .45f;
    public Sprite CurrentFiringSprite => firingFrames[frame];
    private Vector2 aim = Vector2.right;
    private FoodSurvival game;

    private void Awake()
    {
        game = GetComponent<FoodSurvival>();
        standingSprite = chefSprite.sprite;
        chefCollider = GetComponent<Collider2D>();
    }

    private void Update()
    {
        if (FoodSurvival.Instance != null && FoodSurvival.Instance.IsTimeStopped) return;
        if (game != null && game.Finished)
        {
            if (firing) StopFiring();
            return;
        }
        var target = game != null && game.AutoFire ? game.Nearest() : null;
        aim = target != null ? ((Vector2)(target.transform.position - transform.position)).normalized :
            game != null ? game.Aim : Vector2.right;
        chefSprite.flipX = aim.x < 0;
        bool held = Keyboard.current?.spaceKey.isPressed == true ||
                    Mouse.current?.leftButton.isPressed == true;
        if (game != null && game.AutoFire) held = target != null;
        if (!held)
        {
            if (firing)
                StopFiring();
            return;
        }

        if (!firing)
        {
            firing = true;
            frame = 0;
            frameTime = 0f;
            shotTime = 0f;
            ShootPepper();
            chefSprite.sprite = firingFrames[frame];
            return;
        }

        frameTime += Time.deltaTime * framesPerSecond;
        while (frameTime >= 1f)
        {
            frameTime -= 1f;
            frame = (frame + 1) % firingFrames.Length;
            chefSprite.sprite = firingFrames[frame];
        }

        shotTime += Time.deltaTime * (game != null && game.AutoFire ? shotsPerSecond * .5f : shotsPerSecond);
        while (shotTime >= 1f)
        {
            shotTime -= 1f;
            ShootPepper();
        }
    }

    private void ShootPepper()
    {
        if (game != null) game.Sound.PlayGun();
        Vector2 origin = chefSprite.transform.position;
        Vector2 muzzle = origin + aim * .45f;
        // Include the muzzle offset so a nearby target cannot be skipped by the shot.
        foreach (var hit in Physics2D.LinecastAll(origin, muzzle))
        {
            if (hit.collider == chefCollider) continue;
            var enemy = hit.collider.GetComponent<FoodEnemy>();
            if (enemy == null && hit.collider.isTrigger) continue;
            if (enemy != null) enemy.Hit(pepperDamage);
            if (game != null)
            {
                WeaponVfx.Beam(game.StageRoot, game.CombatMaterial, origin, hit.point, .065f, .1f);
                WeaponVfx.Impact(game.StageRoot, game.CombatMaterial, hit.point, enemy != null);
            }
            return;
        }

        var pepper = new GameObject("Pepper Grain");
        if (game != null) pepper.transform.SetParent(game.StageRoot, false);
        pepper.transform.position = muzzle;
        pepper.transform.rotation = Quaternion.Euler(0, 0, Mathf.Atan2(aim.y, aim.x) * Mathf.Rad2Deg);
        pepper.transform.localScale = new Vector3(.24f, .10f, 1f);
        var sprite = pepper.AddComponent<SpriteRenderer>();
        sprite.sprite = pepperSprite;
        sprite.color = new Color32(255, 162, 25, 255);
        sprite.sortingOrder = chefSprite.sortingOrder + 1;
        var core = new GameObject("Bright Bullet Core");
        core.transform.SetParent(pepper.transform, false);
        core.transform.localScale = new Vector3(.65f, .45f, 1f);
        var coreSprite = core.AddComponent<SpriteRenderer>();
        coreSprite.sprite = pepperSprite;
        coreSprite.color = new Color(1f, .98f, .8f);
        coreSprite.sortingOrder = sprite.sortingOrder + 1;
        pepper.AddComponent<PepperGrain>().Initialize(pepperSpeed, chefCollider, aim, pepperDamage);
        if (game != null)
            WeaponVfx.Beam(game.StageRoot, game.CombatMaterial, muzzle, muzzle + aim * .32f, .11f, .07f);
    }

    private void OnDisable()
    {
        if (firing)
            StopFiring();
    }

    private void StopFiring()
    {
        firing = false;
        chefSprite.sprite = standingSprite;
    }

    public void ResetWeapon()
    {
        StopFiring();
        frame = 0;
        frameTime = 0;
        shotTime = 0;
    }
}
