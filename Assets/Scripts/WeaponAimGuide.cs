using UnityEngine;

public sealed class WeaponAimGuide : MonoBehaviour
{
    private FoodSurvival game;
    private ChefPepperFire gun;
    private ChefShotgun shotgun;
    private Transform guideRoot;
    private LineRenderer aimBorder, aimLine, crossBorder, crosshair, spread;
    private readonly Vector3[] spreadPoints = new Vector3[19];
    private readonly Vector3[] markerPoints = new Vector3[17];

    public void Initialize(FoodSurvival session, Material material)
    {
        game = session;
        gun = GetComponent<ChefPepperFire>();
        shotgun = GetComponent<ChefShotgun>();
        guideRoot = new GameObject("Weapon Aim Guides").transform;
        guideRoot.SetParent(transform, false);
        aimBorder = WeaponVfx.Line(guideRoot, material, "Aim Contrast", .045f,
            new Color(.04f, .15f, .2f, .4f), 8);
        aimLine = WeaponVfx.Line(guideRoot, material, "Gun Aim", .018f,
            new Color(.3f, .9f, 1f, .6f), 9);
        crossBorder = WeaponVfx.Line(guideRoot, material, "Reticle Contrast", .06f,
            new Color(.06f, .1f, .14f, .9f), 10);
        crosshair = WeaponVfx.Line(guideRoot, material, "Hit Reticle", .025f,
            new Color(.5f, .95f, 1f), 11);
        crossBorder.positionCount = crosshair.positionCount = markerPoints.Length;
        spread = WeaponVfx.Line(guideRoot, material, "Shotgun Range", .025f,
            new Color(.55f, .24f, .03f, .5f), 8);
        spread.positionCount = spreadPoints.Length;
    }

    private void LateUpdate()
    {
        bool visible = !game.Finished && !game.IsTimeStopped;
        guideRoot.gameObject.SetActive(visible);
        if (!visible) return;
        Physics2D.SyncTransforms();
        Vector2 origin = gun.FireOrigin;
        Vector2 direction = gun.AimDirection;
        Vector2 end = game.TraceShot(origin, direction, gun.ProjectileRange, true);
        foreach (var line in new[] { aimBorder, aimLine })
        {
            line.SetPosition(0, origin);
            line.SetPosition(1, end);
        }
        for (int i = 0; i < markerPoints.Length; i++)
        {
            float angle = i / 16f * Mathf.PI * 2;
            markerPoints[i] = end + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * .13f;
        }
        crossBorder.SetPositions(markerPoints);
        crosshair.SetPositions(markerPoints);

        // The shotgun always uses the mouse aim, including in auto-fire mode.
        spread.enabled = shotgun.Ammo > 0;
        Vector2 center = transform.position;
        float heading = Mathf.Atan2(game.Aim.y, game.Aim.x);
        spreadPoints[0] = spreadPoints[18] = center;
        for (int i = 0; i <= 16; i++)
        {
            float angle = heading + Mathf.Lerp(-shotgun.HalfAngle, shotgun.HalfAngle, i / 16f) * Mathf.Deg2Rad;
            spreadPoints[i + 1] = game.TraceShot(center, new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)), shotgun.Range, false);
        }
        spread.SetPositions(spreadPoints);
    }
}
