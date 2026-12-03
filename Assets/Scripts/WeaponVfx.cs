using UnityEngine;

// Short-lived shot effects use scaled time, so they freeze with Dimension Slash.
public sealed class WeaponVfx : MonoBehaviour
{
    private LineRenderer[] lines;
    private Color[] startColors, endColors;
    private float age, duration;

    public static LineRenderer Line(Transform parent, Material material, string label,
        float width, Color color, int order, bool worldSpace = true)
    {
        var go = new GameObject(label);
        go.transform.SetParent(parent, false);
        var line = go.AddComponent<LineRenderer>();
        line.sharedMaterial = material;
        line.useWorldSpace = worldSpace;
        line.positionCount = 2;
        line.startWidth = line.endWidth = width;
        line.startColor = line.endColor = color;
        line.numCapVertices = 3;
        line.sortingOrder = order;
        return line;
    }

    public static void Beam(Transform parent, Material material, Vector2 start, Vector2 end,
        float width, float lifetime)
    {
        var go = new GameObject("Shot Trail");
        go.transform.SetParent(parent, false);
        var border = Line(go.transform, material, "Dark Outline", width * 1.8f,
            new Color(.25f, .1f, .025f, .85f), 10);
        var core = Line(go.transform, material, "Golden Core", width, new Color(1f, .82f, .18f), 11);
        foreach (var line in new[] { border, core })
        {
            line.SetPosition(0, start);
            line.SetPosition(1, end);
        }
        go.AddComponent<WeaponVfx>().Begin(lifetime);
    }

    public static void Impact(Transform parent, Material material, Vector2 point, bool enemy)
    {
        if (material == null || parent == null) return;
        var go = new GameObject(enemy ? "Enemy Hit Spark" : "Wall Hit Spark");
        go.transform.SetParent(parent, false);
        go.transform.position = point;
        Color color = enemy ? new Color(1f, .55f, .08f) : new Color(.2f, .75f, 1f);
        for (int i = 0; i < 6; i++)
        {
            float angle = i * Mathf.PI / 3f;
            Vector3 direction = new Vector3(Mathf.Cos(angle), Mathf.Sin(angle));
            var border = Line(go.transform, material, "Spark Outline", .075f,
                new Color(.22f, .1f, .04f), 12, false);
            var core = Line(go.transform, material, "Spark", .035f, color, 13, false);
            foreach (var line in new[] { border, core })
            {
                line.SetPosition(0, direction * .04f);
                line.SetPosition(1, direction * (enemy ? .24f : .16f));
            }
        }
        go.AddComponent<WeaponVfx>().Begin(.18f);
    }

    private void Begin(float lifetime)
    {
        duration = lifetime;
        lines = GetComponentsInChildren<LineRenderer>();
        startColors = new Color[lines.Length];
        endColors = new Color[lines.Length];
        for (int i = 0; i < lines.Length; i++)
        {
            startColors[i] = lines[i].startColor;
            endColors[i] = lines[i].endColor;
        }
    }

    private void Update()
    {
        age += Time.deltaTime;
        if (age >= duration) { Destroy(gameObject); return; }
        float opacity = 1f - age / duration;
        for (int i = 0; i < lines.Length; i++)
        {
            Color start = startColors[i], end = endColors[i];
            start.a *= opacity;
            end.a *= opacity;
            lines[i].startColor = start;
            lines[i].endColor = end;
        }
    }
}
