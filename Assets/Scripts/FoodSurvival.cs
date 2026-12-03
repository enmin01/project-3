using System.Collections.Generic;
using UnityEngine;
using UnityEngine.InputSystem;

public sealed class FoodSurvival : MonoBehaviour
{
    public static FoodSurvival Instance { get; private set; }
    public bool IsTimeStopped => dimensionSlash != null && dimensionSlash.Playing;
    private DimensionSlash dimensionSlash;
    private ChefShotgun shotgun;
    private ChefLaser laser;
    private ChefBladeOrbit bladeOrbit;
    public const float MaxEnergy = 100f;
    public float Energy { get; private set; }
    public bool AutoFire { get; private set; }
    public enum Stage { Horde = 1, Boss = 2 }
    [SerializeField, Min(1)] private int regularEnemyHealth = 30;
    [SerializeField, Min(1)] private int hordeKillGoal = 150;
    [SerializeField, Min(1)] private int bossHealth = 4800;
    public Stage CurrentStage { get; private set; }
    public bool Finished => health <= 0 || stageCleared;
    public Transform StageRoot { get; private set; }
    private bool stageCleared;
    private FoodEnemy boss;
    private BurgerBoss bossController;
    private int spawnCount;
    private readonly List<GameObject> effects = new();
    public Vector2 Aim { get; private set; } = Vector2.right;
    private readonly List<FoodEnemy> enemies = new();
    private readonly float[] readyAt = new float[3];
    private readonly float[] cooldowns = { 6, 3, 6 };
    private Transform chef;
    private Sprite foodSprite;
    private Texture2D foodTexture;
    private float elapsed, spawnTime, protectedUntil;
    private int health = 100, kills;
    private Material effectMaterial;
    public Material CombatMaterial => effectMaterial;
    public CombatAudio Sound { get; private set; }

    private void Awake()
    {
        Instance = this;
        Sound = GetComponent<CombatAudio>();
        if (Sound == null) Sound = gameObject.AddComponent<CombatAudio>();
        dimensionSlash = gameObject.AddComponent<DimensionSlash>();
        dimensionSlash.Initialize(this);
        chef = GetComponent<ChefMovement>().transform;
        foodTexture = new Texture2D(32, 32);
        for (int y = 0; y < 32; y++)
            for (int x = 0; x < 32; x++)
                foodTexture.SetPixel(x, y, Vector2.Distance(new Vector2(x, y), new Vector2(15.5f, 15.5f)) < 15 ? Color.white : Color.clear);
        foodTexture.Apply();
        foodSprite = Sprite.Create(foodTexture, new Rect(0, 0, 32, 32), Vector2.one * .5f, 32);
        effectMaterial = new Material(Shader.Find("Sprites/Default"));
        shotgun = gameObject.AddComponent<ChefShotgun>();
        shotgun.Initialize(this, effectMaterial);
        laser = gameObject.AddComponent<ChefLaser>();
        laser.Initialize(this);
        bladeOrbit = gameObject.AddComponent<ChefBladeOrbit>();
        bladeOrbit.Initialize(this);
        gameObject.AddComponent<WeaponAimGuide>().Initialize(this, effectMaterial);
    }

    private void Start() => SelectStage(Stage.Horde);

    public void SelectStage(Stage stage)
    {
        dimensionSlash.ResetSkill();
        shotgun.ResetSkill();
        laser.ResetSkill();
        bladeOrbit.ResetSkill();
        Sound.ResetSounds();
        Energy = 0;
        spawnCount = 0;
        if (StageRoot != null)
        {
            StageRoot.gameObject.SetActive(false);
            Destroy(StageRoot.gameObject);
        }
        foreach (var effect in effects)
            if (effect != null) Destroy(effect);
        effects.Clear();
        enemies.Clear();
        boss = null;
        bossController = null;
        StageRoot = new GameObject("Stage " + (int)stage + " Combat").transform;
        CurrentStage = stage;
        stageCleared = false;
        health = 100;
        kills = 0;
        elapsed = spawnTime = 0;
        protectedUntil = 1.2f;
        System.Array.Clear(readyAt, 0, readyAt.Length);
        AutoFire = false;
        Aim = Vector2.right;
        var movement = GetComponent<ChefMovement>();
        movement.enabled = false;
        var body = GetComponent<Rigidbody2D>();
        body.position = new Vector2(0, -1.5f);
        // Keep weapon origins in sync immediately when teleporting between stages.
        body.transform.position = new Vector3(0, -1.5f, 0);
        body.linearVelocity = Vector2.zero;
        movement.enabled = true;
        GetComponent<ChefPepperFire>().ResetWeapon();
        if (stage == Stage.Boss) SpawnBoss();
        else
            for (int i = 0; i < 12; i++) Spawn();
    }

    private void Update()
    {
        var keyboard = Keyboard.current;
        // Stage keys work even after defeat or during the time-stop cinematic.
        if (keyboard?.f1Key.wasPressedThisFrame == true) { SelectStage(Stage.Horde); return; }
        if (keyboard?.f2Key.wasPressedThisFrame == true) { SelectStage(Stage.Boss); return; }
        if (keyboard?.rKey.wasPressedThisFrame == true) { SelectStage(CurrentStage); return; }
        if (IsTimeStopped) return;
        if (Finished)
        {
            GetComponent<ChefMovement>().enabled = false;
            return;
        }
        if (Keyboard.current?.digit4Key.wasPressedThisFrame == true && dimensionSlash.TryCast()) return;
        elapsed += Time.deltaTime;
        if (keyboard != null && (keyboard.tabKey.wasPressedThisFrame || keyboard.mKey.wasPressedThisFrame))
            AutoFire = !AutoFire;
        if (Mouse.current != null)
        {
            Vector2 target = Camera.main.ScreenToWorldPoint(Mouse.current.position.ReadValue());
            Vector2 delta = target - (Vector2)chef.position;
            if (delta.sqrMagnitude > .01f) Aim = delta.normalized;
        }
        if (keyboard != null)
        {
            if (keyboard.digit1Key.wasPressedThisFrame) Cast(0);
            if (keyboard.digit2Key.wasPressedThisFrame) Cast(1);
            if (keyboard.digit3Key.wasPressedThisFrame) Cast(2);
            if (keyboard.digit5Key.wasPressedThisFrame || keyboard.eKey.wasPressedThisFrame) shotgun.TryFire();
        }
        if (Finished) return;
        spawnTime += Time.deltaTime;
        float period = CurrentStage == Stage.Horde ? Mathf.Max(.45f, 1.2f - elapsed * .008f) : 12f;
        int limit = CurrentStage == Stage.Horde ? 90 : 13;
        if (spawnTime >= period)
        {
            spawnTime -= period;
            int batch = CurrentStage == Stage.Horde ? 4 + Mathf.Min(4, (int)(elapsed / 15)) : 4;
            for (int i = 0; i < batch && enemies.Count < limit; i++) Spawn();
        }
    }

    public void HitAllEnemies()
    {
        for (int i = enemies.Count - 1; i >= 0; i--)
            enemies[i].Hit(enemies[i].IsBoss ? 600 : enemies[i].MaxHealth);
    }

    public void RecordDamage(FoodEnemy enemy, int damage, bool killed)
    {
        // The ultimate cannot refill its own meter during the time-stop sequence.
        if (IsTimeStopped || Finished) return;
        float gain = damage * .06f;
        if (killed) gain += enemy.IsElite ? 6f : 2f;
        Energy = Mathf.Min(MaxEnergy, Energy + gain);
    }

    public bool TrySpendUltimateEnergy()
    {
        if (Finished || IsTimeStopped || Energy < MaxEnergy) return false;
        Energy = 0;
        return true;
    }

    public void HitShotgunCone(float range, float halfAngle, int damage, float knockback)
    {
        Vector2 origin = chef.position;
        float minimumDot = Mathf.Cos(halfAngle * Mathf.Deg2Rad);
        Physics2D.SyncTransforms();
        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            FoodEnemy enemy = enemies[i];
            Vector2 offset = (Vector2)enemy.transform.position - origin;
            if (offset.magnitude > range + enemy.Radius ||
                (offset.sqrMagnitude > .001f && Vector2.Dot(offset.normalized, Aim) < minimumDot)) continue;
            bool blocked = false;
            foreach (var hit in Physics2D.LinecastAll(origin, enemy.transform.position))
            {
                if (hit.collider.isTrigger || hit.collider.gameObject == chef.gameObject) continue;
                blocked = true;
                break;
            }
            if (blocked) continue;
            enemy.Hit(damage);
            enemy.KnockBack(offset.sqrMagnitude > .001f ? offset : Aim, knockback);
            WeaponVfx.Impact(StageRoot, effectMaterial, enemy.transform.position, true);
        }
    }

    public Vector2 TraceShot(Vector2 origin, Vector2 direction, float distance, bool hitEnemies)
    {
        foreach (var hit in Physics2D.RaycastAll(origin, direction, distance))
        {
            if (hit.collider.gameObject == chef.gameObject) continue;
            if (hit.collider.isTrigger && (!hitEnemies || hit.collider.GetComponent<FoodEnemy>() == null)) continue;
            return hit.point;
        }
        return origin + direction * distance;
    }

    public void HitLaser(Vector2 start, Vector2 end, float halfWidth, int damage)
    {
        Vector2 delta = end - start;
        if (delta.sqrMagnitude < .0001f) return;
        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            var enemy = enemies[i];
            Vector2 point = enemy.transform.position;
            float projection = Mathf.Clamp01(Vector2.Dot(point - start, delta) / delta.sqrMagnitude);
            Vector2 closest = start + delta * projection;
            if ((point - closest).sqrMagnitude > Mathf.Pow(halfWidth + enemy.Radius, 2)) continue;
            enemy.Hit(damage);
            WeaponVfx.Impact(StageRoot, effectMaterial, closest, true);
        }
    }

    public void HitBladeCircle(float radius)
    {
        Physics2D.SyncTransforms();
        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            var enemy = enemies[i];
            Vector2 offset = enemy.transform.position - chef.position;
            float distance = offset.magnitude;
            if (distance > radius + enemy.Radius) continue;
            Vector2 limit = TraceShot(chef.position, offset.normalized, distance, false);
            if (Vector2.Distance(chef.position, limit) < distance - .02f) continue;
            enemy.Hit(enemy.IsBoss ? 40 : 30);
            WeaponVfx.Impact(StageRoot, effectMaterial, enemy.transform.position, true);
        }
    }

    public FoodEnemy Nearest()
    {
        FoodEnemy result = null;
        float distance = float.PositiveInfinity;
        foreach (var enemy in enemies)
        {
            float d = (enemy.transform.position - chef.position).sqrMagnitude;
            if (d < distance) { result = enemy; distance = d; }
        }
        return result;
    }

    private void Spawn()
    {
        int side = Random.Range(0, 4);
        Vector2 point = side < 2 ? new Vector2(side == 0 ? -5.7f : 5.7f, Random.Range(-3.5f, 1.9f)) :
            new Vector2(Random.Range(-5.5f, 5.5f), side == 2 ? -3.6f : 1.9f);
        int kind = Random.Range(0, 3);
        spawnCount++;
        bool elite = spawnCount % 12 == 0 && enemies.FindAll(e => e.IsElite).Count < (CurrentStage == Stage.Horde ? 3 : 1);
        var enemy = new GameObject(elite ? "Elite Chili Runner" : new[] { "Pickle", "Egg", "Hotdog" }[kind]);
        enemy.transform.SetParent(StageRoot, false);
        enemy.transform.position = point;
        var visual = enemy.AddComponent<SpriteRenderer>();
        visual.sprite = foodSprite;
        visual.sortingOrder = 2;
        visual.color = new[] { new Color(.36f,.68f,.2f), new Color(1,.9f,.65f), new Color(.75f,.25f,.14f) }[kind];
        enemy.transform.localScale = kind == 1 ? new Vector3(.48f,.4f,1) : new Vector3(.32f,.58f,1);
        if (elite)
        {
            visual.color = new Color(1f, .18f, .55f);
            enemy.transform.localScale = new Vector3(.48f, .8f, 1);
        }
        enemy.AddComponent<CircleCollider2D>().isTrigger = true;
        var agent = enemy.AddComponent<FoodEnemy>();
        agent.Setup(this, chef, elite ? 90 : regularEnemyHealth,
            elite ? 1.05f : new[] {.6f,.46f,.42f}[kind], elite ? 9 : new[] {4,5,6}[kind], isElite: elite);
        enemies.Add(agent);
    }

    public void Contact(int damage)
    {
        if (IsTimeStopped || Finished || elapsed < protectedUntil || bladeOrbit.Active) return;
        health = Mathf.Max(0, health - damage);
        protectedUntil = elapsed + 1.2f;
    }

    public void Defeated(FoodEnemy enemy)
    {
        enemies.Remove(enemy);
        kills++;
        if (enemy.IsBoss || (CurrentStage == Stage.Horde && kills >= hordeKillGoal))
            stageCleared = true;
    }

    private void Cast(int skill)
    {
        if (Finished || IsTimeStopped || elapsed < readyAt[skill]) return;
        readyAt[skill] = elapsed + cooldowns[skill];
        if (skill == 1) { laser.Begin(); return; }
        if (skill == 2) { bladeOrbit.Begin(); return; }
        for (int i = enemies.Count - 1; i >= 0; i--)
        {
            Vector2 offset = enemies[i].transform.position - chef.position;
            float forward = Vector2.Dot(offset, Aim);
            bool hit = offset.magnitude <= 1.375f && forward >= offset.magnitude * .5f;
            if (hit) enemies[i].Hit(enemies[i].IsBoss ? 140 : regularEnemyHealth);
        }
        effects.RemoveAll(effect => effect == null);
        var effect = new GameObject("Skill Effect");
        effects.Add(effect);
        effect.transform.position = chef.position;
        var line = effect.AddComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.sharedMaterial = effectMaterial;
        line.startColor = line.endColor = Color.yellow;
        line.startWidth = line.endWidth = .06f;
        line.sortingOrder = 6;
        line.positionCount = 33;
        float heading = Mathf.Atan2(Aim.y, Aim.x);
        for (int i = 0; i < 33; i++)
        {
            float angle = heading - Mathf.PI / 3 + i / 32f * Mathf.PI * 2 / 3;
            line.SetPosition(i, new Vector3(Mathf.Cos(angle), Mathf.Sin(angle)) * 1.375f);
        }
        Destroy(effect, .24f);
    }

    private void SpawnBoss()
    {
        var body = new GameObject("Burger King");
        body.transform.SetParent(StageRoot, false);
        body.transform.position = new Vector3(0, 1.3f, 0);
        body.transform.localScale = new Vector3(1.8f, 1.6f, 1);
        var renderer = body.AddComponent<SpriteRenderer>();
        renderer.sprite = foodSprite;
        renderer.color = new Color(.94f, .57f, .16f);
        renderer.sortingOrder = 3;
        body.AddComponent<CircleCollider2D>().isTrigger = true;
        boss = body.AddComponent<FoodEnemy>();
        boss.Setup(this, chef, bossHealth, 0, 18, true);
        enemies.Add(boss);
        AddBurgerLayer(body.transform, "Lettuce", .02f, new Color(.32f,.65f,.18f), .95f);
        AddBurgerLayer(body.transform, "Patty", -.12f, new Color(.35f,.13f,.07f), .9f);
        bossController = body.AddComponent<BurgerBoss>();
        bossController.Initialize(this, chef, effectMaterial);
    }

    private void AddBurgerLayer(Transform parent, string label, float y, Color color, float width)
    {
        var layer = new GameObject(label);
        layer.transform.SetParent(parent, false);
        layer.transform.localPosition = new Vector3(0, y, 0);
        layer.transform.localScale = new Vector3(width, .15f, 1);
        var renderer = layer.AddComponent<SpriteRenderer>();
        renderer.sprite = foodSprite;
        renderer.color = color;
        renderer.sortingOrder = 4;
    }

    private void OnGUI()
    {
        GUI.Box(new Rect(10,10,520,85), "");
        string objective = CurrentStage == Stage.Horde ? $"STAGE 1 - Kills {kills}/{hordeKillGoal}" : "STAGE 2 - Defeat Burger King";
        GUI.Label(new Rect(20,15,500,24), $"{objective} | HP {health}/100 | {elapsed:0}s");
        GUI.Label(new Rect(20,40,500,24), $"F1 Horde | F2 Boss | R Restart | Tab / M: {(AutoFire ? "AUTO" : "MANUAL")}");
        GUI.Label(new Rect(20,65,500,24), "WASD move | Mouse aim | Left click / Space fire");
        DrawSkillBar();
        if (boss != null)
        {
            float x = Screen.width / 2f - 220;
            GUI.Box(new Rect(x,175,440,65), "");
            GUI.Label(new Rect(x+10,178,420,22), $"BURGER KING  {boss.Health}/{boss.MaxHealth}  {(bossController.Enraged ? "ENRAGED" : "")}");
            Color saved = GUI.color;
            GUI.color = new Color(.8f,.12f,.08f);
            GUI.DrawTexture(new Rect(x+10,202,420f * boss.Health / boss.MaxHealth,10), Texture2D.whiteTexture);
            GUI.color = saved;
            GUI.Label(new Rect(x+10,215,420,24), bossController.AttackLabel);
        }
        if (IsTimeStopped || !Finished) return;
        string result = health <= 0 ? "Defeated" : CurrentStage == Stage.Horde ? "Stage 1 cleared!" : "Boss defeated!";
        GUI.Box(new Rect(Screen.width/2-160,Screen.height/2-65,320,150), result);
        if (GUI.Button(new Rect(Screen.width/2-125,Screen.height/2-25,250,35), "Restart this stage (R)"))
            SelectStage(CurrentStage);
        if (GUI.Button(new Rect(Screen.width/2-125,Screen.height/2+20,250,35), CurrentStage == Stage.Horde ? "Boss stage (F2)" : "Horde stage (F1)"))
            SelectStage(CurrentStage == Stage.Horde ? Stage.Boss : Stage.Horde);
    }

    private void DrawSkillBar()
    {
        float totalWidth = Mathf.Min(620f, Screen.width - 24f);
        float slotWidth = (totalWidth - 24f) / 5f;
        float y = Screen.height - 106f;
        string[] names = { "1  Knife", "2  Laser", "3  Blades" };
        for (int i = 0; i < 3; i++)
        {
            float remaining = Mathf.Max(0, readyAt[i] - elapsed);
            float activeTime = i == 1 ? laser.Remaining : i == 2 ? bladeOrbit.Remaining : 0;
            DrawSkillSlot(new Rect(12 + i * (slotWidth + 6), y, slotWidth, 94), names[i],
                activeTime > 0 ? $"ACTIVE {activeTime:0.0}s" : remaining > 0 ? $"{remaining:0.0}s" : "READY",
                1f - remaining / cooldowns[i], new Color(.35f, .8f, .55f));
        }
        DrawSkillSlot(new Rect(12 + 3 * (slotWidth + 6), y, slotWidth, 94), "4  Dim. Slash",
            Energy >= MaxEnergy ? "READY" : $"{Energy:0} / 100",
            Energy / MaxEnergy, new Color(.3f, .7f, 1f));
        DrawSkillSlot(new Rect(12 + 4 * (slotWidth + 6), y, slotWidth, 94), "5 / E  Shotgun",
            shotgun.Ammo == ChefShotgun.Capacity ? "3 / 3" : $"{shotgun.Ammo}/3  +1 {shotgun.ReloadRemaining:0.0}s",
            shotgun.Ammo == ChefShotgun.Capacity ? 1 : 1 - shotgun.ReloadRemaining / shotgun.ReloadDuration,
            new Color(1f, .7f, .25f), shotgun.Ammo);
    }

    private void DrawSkillSlot(Rect rect, string title, string status, float fill, Color accent, int ammo = -1)
    {
        Color previous = GUI.color;
        GUI.color = new Color(.06f, .075f, .1f, .94f);
        GUI.DrawTexture(rect, Texture2D.whiteTexture);
        GUI.color = accent;
        GUI.DrawTexture(new Rect(rect.x, rect.y, rect.width, 3), Texture2D.whiteTexture);
        GUI.color = Color.white;
        GUI.Label(new Rect(rect.x + 7, rect.y + 8, rect.width - 10, 22), title);
        GUI.Label(new Rect(rect.x + 7, rect.y + 32, rect.width - 10, 22), status);
        if (ammo >= 0)
        {
            float width = (rect.width - 24) / 3;
            for (int i = 0; i < 3; i++)
            {
                GUI.color = i < ammo ? accent : new Color(.22f, .24f, .28f);
                GUI.DrawTexture(new Rect(rect.x + 7 + i * (width + 5), rect.y + 59, width, 9), Texture2D.whiteTexture);
            }
        }
        GUI.color = new Color(.22f, .24f, .28f);
        GUI.DrawTexture(new Rect(rect.x + 7, rect.yMax - 15, rect.width - 14, 6), Texture2D.whiteTexture);
        GUI.color = accent;
        GUI.DrawTexture(new Rect(rect.x + 7, rect.yMax - 15, (rect.width - 14) * Mathf.Clamp01(fill), 6), Texture2D.whiteTexture);
        GUI.color = previous;
    }

    private void OnDestroy()
    {
        if (dimensionSlash != null) dimensionSlash.ResetSkill();
        if (StageRoot != null) Destroy(StageRoot.gameObject);
        if (Instance == this) Instance = null;
        Destroy(foodSprite);
        Destroy(foodTexture);
        Destroy(effectMaterial);
    }
}
