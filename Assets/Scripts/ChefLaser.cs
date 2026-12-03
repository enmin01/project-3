using UnityEngine;

public sealed class ChefLaser : MonoBehaviour
{
    [SerializeField, Min(.1f)] private float duration = .65f;
    [SerializeField, Min(1f)] private float range = 9f;
    [SerializeField, Min(.05f)] private float beamWidth = .36f;
    [SerializeField, Min(1)] private int damagePerTick = 35;
    [SerializeField, Min(.05f)] private float hitInterval = .12f;
    public bool Active => beamRoot != null;
    public float Remaining => Active ? Mathf.Max(0, duration - age) : 0;
    private FoodSurvival game;
    private ChefPepperFire gun;
    private Transform beamRoot;
    private LineRenderer outline, glow, core;
    private Vector2 start, end;
    private float age, tickTime;

    public void Initialize(FoodSurvival session)
    {
        game = session;
        gun = GetComponent<ChefPepperFire>();
    }

    public void Begin()
    {
        ResetSkill();
        beamRoot = new GameObject("Skill 2 - Piercing Laser").transform;
        beamRoot.SetParent(game.StageRoot, false);
        outline = WeaponVfx.Line(beamRoot, game.CombatMaterial, "Beam Outline", beamWidth + .08f,
            new Color(.035f, .15f, .24f, .85f), 12);
        glow = WeaponVfx.Line(beamRoot, game.CombatMaterial, "Cyan Beam", beamWidth,
            new Color(.12f, .85f, 1f, .9f), 13);
        core = WeaponVfx.Line(beamRoot, game.CombatMaterial, "White Hot Core", beamWidth * .35f,
            new Color(.9f, 1f, 1f), 14);
        age = 0;
        tickTime = hitInterval;
        UpdateBeam();
        DealDamage();
    }

    private void LateUpdate()
    {
        if (!Active) return;
        if (game.Finished) { ResetSkill(); return; }
        if (game.IsTimeStopped) return;
        age += Time.deltaTime;
        if (age >= duration) { ResetSkill(); return; }
        UpdateBeam();
        tickTime -= Time.deltaTime;
        while (tickTime <= 0)
        {
            tickTime += hitInterval;
            DealDamage();
        }
    }

    private void UpdateBeam()
    {
        Physics2D.SyncTransforms();
        Vector2 origin = gun.FireOrigin;
        end = game.TraceShot(origin, game.Aim, range, false);
        start = origin + game.Aim * Mathf.Min(.45f, Vector2.Distance(origin, end));
        SetEnds(outline);
        SetEnds(glow);
        SetEnds(core);
        float pulse = 1f + .07f * Mathf.Sin(age * 85f);
        glow.startWidth = glow.endWidth = beamWidth * pulse;
    }

    private void SetEnds(LineRenderer line)
    {
        line.SetPosition(0, start);
        line.SetPosition(1, end);
    }

    private void DealDamage()
    {
        game.HitLaser(gun.FireOrigin, end, beamWidth * .5f, damagePerTick);
        if (Vector2.Distance(gun.FireOrigin, end) < range - .02f)
            WeaponVfx.Impact(game.StageRoot, game.CombatMaterial, end, false);
    }

    public void ResetSkill()
    {
        if (beamRoot != null)
        {
            beamRoot.gameObject.SetActive(false);
            Destroy(beamRoot.gameObject);
        }
        beamRoot = null;
        age = tickTime = 0;
    }

    private void OnDisable() => ResetSkill();
}
