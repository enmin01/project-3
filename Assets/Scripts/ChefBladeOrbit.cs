using UnityEngine;

public sealed class ChefBladeOrbit : MonoBehaviour
{
    [SerializeField, Min(.1f)] private float duration = 4f;
    [SerializeField, Range(3, 16)] private int bladeCount = 10;
    [SerializeField, Min(.2f)] private float orbitRadius = 1.2f;
    [SerializeField, Min(1)] private float degreesPerSecond = 240f;
    public bool Active => orbitRoot != null;
    public float Remaining => Active ? Mathf.Max(0, duration - age) : 0;
    private FoodSurvival game;
    private Transform orbitRoot;
    private Transform[] blades;
    private LineRenderer[] trails;
    private Mesh bladeMesh;
    private float age, heading, tickTime;

    public void Initialize(FoodSurvival session) => game = session;

    public void Begin()
    {
        ResetSkill();
        if (bladeMesh == null) CreateBladeMesh();
        orbitRoot = new GameObject("Skill 3 - Orbiting Knives").transform;
        orbitRoot.SetParent(game.StageRoot, false);
        blades = new Transform[bladeCount];
        trails = new LineRenderer[bladeCount];
        for (int i = 0; i < bladeCount; i++)
        {
            var blade = new GameObject("Orbit Knife " + (i + 1));
            blade.transform.SetParent(orbitRoot, false);
            blade.transform.localScale = Vector3.one * .65f;
            blade.AddComponent<MeshFilter>().sharedMesh = bladeMesh;
            var renderer = blade.AddComponent<MeshRenderer>();
            renderer.sharedMaterial = game.CombatMaterial;
            renderer.sortingOrder = 9;
            blades[i] = blade.transform;
            var edge = WeaponVfx.Line(blade.transform, game.CombatMaterial, "Blade Edge", .025f,
                new Color(.08f, .16f, .2f), 10, false);
            edge.loop = true;
            edge.positionCount = bladeMesh.vertexCount;
            edge.SetPositions(bladeMesh.vertices);
            var grip = WeaponVfx.Line(blade.transform, game.CombatMaterial, "Wooden Grip", .12f,
                new Color(.28f, .11f, .035f), 9, false);
            grip.SetPosition(0, new Vector3(-.36f, .02f));
            grip.SetPosition(1, new Vector3(-.1f, .02f));
            var guard = WeaponVfx.Line(blade.transform, game.CombatMaterial, "Gold Guard", .06f,
                new Color(1f, .67f, .15f), 11, false);
            guard.SetPosition(0, new Vector3(-.13f, -.12f));
            guard.SetPosition(1, new Vector3(-.13f, .16f));
            trails[i] = WeaponVfx.Line(orbitRoot, game.CombatMaterial, "Knife Motion Arc", .055f,
                new Color(.15f, .75f, 1f, .45f), 8, false);
            trails[i].positionCount = 8;
            trails[i].startColor = new Color(.15f, .75f, 1f, 0);
        }
        age = heading = 0;
        tickTime = .2f;
        UpdatePositions();
        game.HitBladeCircle(orbitRadius + .15f);
    }

    private void CreateBladeMesh()
    {
        bladeMesh = new Mesh { name = "Orbit Knife Blade" };
        bladeMesh.vertices = new[] { new Vector3(-.1f,-.09f), new Vector3(.35f,-.09f),
            new Vector3(.55f,.02f), new Vector3(.35f,.13f), new Vector3(-.1f,.13f) };
        bladeMesh.triangles = new[] { 0,1,2, 0,2,3, 0,3,4 };
        bladeMesh.colors = new[] { new Color(.55f,.72f,.8f), Color.white, Color.white,
            Color.white, new Color(.55f,.72f,.8f) };
        bladeMesh.uv = new Vector2[5];
        bladeMesh.RecalculateBounds();
    }

    private void LateUpdate()
    {
        if (!Active) return;
        if (game.Finished) { ResetSkill(); return; }
        if (game.IsTimeStopped) return;
        age += Time.deltaTime;
        if (age >= duration) { ResetSkill(); return; }
        heading = (heading + degreesPerSecond * Time.deltaTime) % 360;
        UpdatePositions();
        tickTime -= Time.deltaTime;
        while (tickTime <= 0)
        {
            tickTime += .2f;
            game.HitBladeCircle(orbitRadius + .15f);
        }
    }

    private void UpdatePositions()
    {
        orbitRoot.position = transform.position;
        for (int i = 0; i < bladeCount; i++)
        {
            float angle = heading + i * 360f / bladeCount;
            blades[i].localPosition = Direction(angle) * orbitRadius;
            blades[i].localRotation = Quaternion.Euler(0, 0, angle + 90);
            for (int j = 0; j < 8; j++)
                trails[i].SetPosition(j, Direction(angle - 32f + j * 32f / 7f) * orbitRadius);
        }
    }

    private static Vector3 Direction(float degrees) =>
        new Vector3(Mathf.Cos(degrees * Mathf.Deg2Rad), Mathf.Sin(degrees * Mathf.Deg2Rad));

    public void ResetSkill()
    {
        if (orbitRoot != null)
        {
            orbitRoot.gameObject.SetActive(false);
            Destroy(orbitRoot.gameObject);
        }
        orbitRoot = null;
        age = heading = tickTime = 0;
    }

    private void OnDisable() => ResetSkill();
    private void OnDestroy() { if (bladeMesh != null) Destroy(bladeMesh); }
}
