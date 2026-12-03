using UnityEngine;

// Screen-space slash choreography advances while scaled gameplay time is frozen.
public sealed class DimensionSlash : MonoBehaviour
{
    // GenerateUltimateAudio.mjs reads these cues when rebuilding the sound sequence.
    public const float FirstSlashTime = .2f;
    public const float SlashSpacing = .16f;
    public const float BurstTime = 1f;
    public const float DamageTime = 1.15f;
    public const float SequenceDuration = 1.65f;
    public bool Playing { get; private set; }

    private FoodSurvival game;
    private ChefUltimateAnimation chefAnimation;
    private float age, previousTimeScale;
    private bool hit;
    private readonly Vector2[] starts = new Vector2[28];
    private readonly Vector2[] ends = new Vector2[28];

    public void Initialize(FoodSurvival session)
    {
        game = session;
        chefAnimation = GetComponent<ChefUltimateAnimation>();
        if (chefAnimation == null) chefAnimation = gameObject.AddComponent<ChefUltimateAnimation>();
    }

    public void ResetSkill()
    {
        if (game != null && game.Sound != null) game.Sound.StopUltimate();
        if (chefAnimation != null) chefAnimation.End();
        RestoreTime();
        age = 0;
        hit = false;
    }

    public bool TryCast()
    {
        if (Playing || game.Finished || Time.timeScale <= 0 || !game.TrySpendUltimateEnergy()) return false;
        age = 0;
        hit = false;
        previousTimeScale = Time.timeScale;
        Playing = true;
        for (int i = 0; i < starts.Length; i++)
        {
            float angle = (i * 137.5f + 25f) * Mathf.Deg2Rad;
            Vector2 direction = new Vector2(Mathf.Cos(angle), Mathf.Sin(angle)) * 1.3f;
            Vector2 center = new Vector2(Random.Range(.15f, .85f), Random.Range(.12f, .88f));
            starts[i] = center - direction;
            ends[i] = center + direction;
        }
        Time.timeScale = 0;
        chefAnimation.Begin(game.Aim.x < 0);
        game.Sound.PlayUltimate();
        return true;
    }

    private void Update()
    {
        if (!Playing) return;
        age += Time.unscaledDeltaTime;
        chefAnimation.ShowAt(age);
        if (!hit && age >= DamageTime)
        {
            hit = true;
            game.HitAllEnemies();
        }
        if (age >= SequenceDuration) RestoreTime();
    }

    private void OnGUI()
    {
        if (!Playing) return;
        Color savedColor = GUI.color;
        Matrix4x4 savedMatrix = GUI.matrix;
        int savedDepth = GUI.depth;
        GUI.depth = -100;
        float fade = Mathf.Clamp01((SequenceDuration - age) / .3f);
        GUI.color = new Color(.015f, .02f, .06f, .65f * fade);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        chefAnimation.DrawForeground(Camera.main);
        for (int i = 0; i < starts.Length; i++)
        {
            float appear = i < 5 ? FirstSlashTime + i * SlashSpacing : BurstTime;
            if (age < appear) continue;
            float progress = Mathf.Clamp01((age - appear) / .085f);
            Vector2 start = Vector2.Scale(starts[i], new Vector2(Screen.width, Screen.height));
            Vector2 end = Vector2.Scale(Vector2.Lerp(starts[i], ends[i], progress), new Vector2(Screen.width, Screen.height));
            Vector2 delta = end - start;
            GUI.matrix = savedMatrix;
            GUIUtility.RotateAroundPivot(Mathf.Atan2(delta.y, delta.x) * Mathf.Rad2Deg, start);
            GUI.color = new Color(.2f, .65f, 1f, .35f * fade);
            GUI.DrawTexture(new Rect(start.x, start.y - 5, delta.magnitude, 10), Texture2D.whiteTexture);
            GUI.color = new Color(.9f, .97f, 1f, fade);
            GUI.DrawTexture(new Rect(start.x, start.y - 1, delta.magnitude, 2), Texture2D.whiteTexture);
        }
        GUI.matrix = savedMatrix;
        float flash = Mathf.Clamp01(1f - Mathf.Abs(age - DamageTime) / .09f);
        GUI.color = new Color(.8f, .92f, 1f, flash * .65f);
        GUI.DrawTexture(new Rect(0, 0, Screen.width, Screen.height), Texture2D.whiteTexture);
        GUI.color = savedColor;
        GUI.depth = savedDepth;
    }

    private void RestoreTime()
    {
        if (!Playing) return;
        Time.timeScale = previousTimeScale;
        if (chefAnimation != null) chefAnimation.End();
        Playing = false;
    }

    private void OnDisable() => ResetSkill();
    private void OnDestroy() => ResetSkill();
}
