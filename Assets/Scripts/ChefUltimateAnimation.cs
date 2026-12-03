using UnityEngine;

// Driven by the ultimate's unscaled timeline, with priority over walking and gun frames.
public sealed class ChefUltimateAnimation : MonoBehaviour
{
    [SerializeField] private SpriteRenderer visual;
    [SerializeField] private Sprite[] frames;
    public bool Active { get; private set; }
    public int CurrentFrame { get; private set; }
    private Sprite savedSprite;
    private Vector3 savedPosition;
    private bool savedFlip;
    private Color savedColor;
    private MaterialPropertyBlock savedProperties;
    private MaterialPropertyBlock animationProperties;

    private void Awake()
    {
        savedProperties = new MaterialPropertyBlock();
        animationProperties = new MaterialPropertyBlock();
        if (visual == null) visual = GetComponent<ChefPepperFire>().CharacterRenderer;
        if (frames == null || frames.Length == 0)
        {
            frames = Resources.LoadAll<Sprite>("Art/ChefUltimateSlash");
            System.Array.Sort(frames, (a, b) => string.CompareOrdinal(a.name, b.name));
        }
        if (frames.Length > 0 && frames[0] != null) frames[0].texture.GetNativeTexturePtr();
    }

    public void Begin(bool faceLeft)
    {
        End();
        if (visual == null || frames.Length < 8) return;
        savedSprite = visual.sprite;
        savedPosition = visual.transform.localPosition;
        savedFlip = visual.flipX;
        savedColor = visual.color;
        visual.GetPropertyBlock(savedProperties);
        visual.GetPropertyBlock(animationProperties);
        animationProperties.SetTexture("_MainTex", frames[0].texture);
        visual.SetPropertyBlock(animationProperties);
        Active = true;
        visual.flipX = faceLeft;
        visual.color = Color.white;
        // New sprites have a common foot pivot. Keep the chef's feet on the same spot.
        float footY = savedPosition.y + savedSprite.bounds.min.y * visual.transform.localScale.y;
        visual.transform.localPosition = new Vector3(savedPosition.x, footY, savedPosition.z);
        ShowAt(0);
    }

    public void ShowAt(float age)
    {
        if (!Active) return;
        if (age >= DimensionSlash.DamageTime + .3f) CurrentFrame = 7;
        else if (age >= DimensionSlash.DamageTime + .1f) CurrentFrame = 6;
        else if (age >= DimensionSlash.BurstTime) CurrentFrame = 5;
        else if (age >= DimensionSlash.FirstSlashTime)
            CurrentFrame = 3 + Mathf.FloorToInt((age - DimensionSlash.FirstSlashTime) / DimensionSlash.SlashSpacing) % 2;
        else if (age >= DimensionSlash.FirstSlashTime * .66f) CurrentFrame = 2;
        else if (age >= DimensionSlash.FirstSlashTime * .33f) CurrentFrame = 1;
        else CurrentFrame = 0;
        visual.sprite = frames[CurrentFrame];
    }

    public void DrawForeground(Camera camera)
    {
        if (!Active || camera == null) return;
        // Keep the chef readable above the cinematic dimming layer, below the slashes.
        Bounds bounds = visual.bounds;
        Vector3 min = camera.WorldToScreenPoint(bounds.min);
        Vector3 max = camera.WorldToScreenPoint(bounds.max);
        Rect screen = new Rect(min.x, Screen.height - max.y, max.x - min.x, max.y - min.y);
        Rect texel = visual.sprite.textureRect;
        Texture2D atlas = visual.sprite.texture;
        Rect uv = new Rect(texel.x / atlas.width, texel.y / atlas.height,
            texel.width / atlas.width, texel.height / atlas.height);
        if (visual.flipX) { uv.x += uv.width; uv.width = -uv.width; }
        Color previous = GUI.color;
        GUI.color = visual.color;
        GUI.DrawTextureWithTexCoords(screen, atlas, uv, true);
        GUI.color = previous;
    }

    public void End()
    {
        if (!Active) return;
        visual.sprite = savedSprite;
        visual.transform.localPosition = savedPosition;
        visual.flipX = savedFlip;
        visual.color = savedColor;
        visual.SetPropertyBlock(savedProperties);
        Active = false;
    }

    private void OnDisable() => End();
}
