using UnityEngine;

public sealed class ChefShotgun : MonoBehaviour
{
    public const int Capacity = 3;
    public int Ammo { get; private set; } = Capacity;
    public float ReloadRemaining => Ammo == Capacity ? 0 : Mathf.Max(0, reloadAt - Time.time);
    public float FireCooldownRemaining => Mathf.Max(0, fireAt - Time.time);
    public float ReloadDuration => reloadSeconds;
    public float Range => range;
    public float HalfAngle => halfAngle;
    [SerializeField, Min(.1f)] private float reloadSeconds = 4f;
    [SerializeField, Min(.1f)] private float fireInterval = .45f;
    [SerializeField, Min(1)] private int damage = 24;
    [SerializeField, Min(.1f)] private float range = 3.2f;
    [SerializeField, Range(1, 89)] private float halfAngle = 35f;
    [SerializeField, Min(0)] private float knockbackStrength = 9f;
    private FoodSurvival game;
    private Material material;
    private float reloadAt, fireAt;

    public void Initialize(FoodSurvival session, Material effectMaterial)
    {
        game = session;
        material = effectMaterial;
    }

    public void ResetSkill()
    {
        Ammo = Capacity;
        reloadAt = fireAt = 0;
    }

    private void Update()
    {
        if (game.Finished || game.IsTimeStopped) return;
        Reload();
    }

    private void Reload()
    {
        while (Ammo < Capacity && Time.time >= reloadAt)
        {
            Ammo++;
            reloadAt += reloadSeconds;
        }
    }

    public bool TryFire()
    {
        if (game.Finished || game.IsTimeStopped) return false;
        Reload();
        if (Ammo <= 0 || FireCooldownRemaining > 0) return false;
        if (Ammo == Capacity) reloadAt = Time.time + reloadSeconds;
        Ammo--;
        fireAt = Time.time + fireInterval;
        game.Sound.PlayGun(true);
        game.HitShotgunCone(range, halfAngle, damage, knockbackStrength);
        DrawBlast();
        return true;
    }

    private void DrawBlast()
    {
        float heading = Mathf.Atan2(game.Aim.y, game.Aim.x);
        for (int i = 0; i < 9; i++)
        {
            float angle = heading + Mathf.Lerp(-halfAngle, halfAngle, i / 8f) * Mathf.Deg2Rad;
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle));
            Vector2 origin = transform.position;
            Vector2 end = game.TraceShot(origin, direction, range, false);
            float startDistance = Mathf.Min(.35f, Vector2.Distance(origin, end));
            WeaponVfx.Beam(game.StageRoot, material, origin + direction * startDistance, end, .045f, .22f);
            if (Vector2.Distance(origin, end) < range - .02f)
                WeaponVfx.Impact(game.StageRoot, material, end, false);
        }
    }
}
