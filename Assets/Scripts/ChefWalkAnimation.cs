using UnityEngine;

[RequireComponent(typeof(ChefMovement), typeof(ChefPepperFire))]
public sealed class ChefWalkAnimation : MonoBehaviour
{
    [SerializeField] private SpriteRenderer visual;
    [SerializeField] private Sprite[] frames;
    [SerializeField, Min(1f)] private float framesPerSecond = 8f;
    private ChefMovement movement;
    private ChefPepperFire weapon;
    private float phase;
    private int direction;

    private void Awake()
    {
        movement = GetComponent<ChefMovement>();
        weapon = GetComponent<ChefPepperFire>();
    }

    private void LateUpdate()
    {
        var game = FoodSurvival.Instance;
        if (game != null && (game.IsTimeStopped || game.Finished)) return;
        Vector2 input = movement.MoveInput;
        bool walking = input.sqrMagnitude > .01f;
        if (!walking && weapon.IsFiring)
        {
            visual.sprite = weapon.CurrentFiringSprite;
            visual.flipX = weapon.AimDirection.x < 0;
            phase = 0;
            return;
        }
        if (walking)
        {
            // Rows are down, down-right, right, up-right, up, up-left, left, down-left.
            float angle = Mathf.Atan2(input.y, input.x) * Mathf.Rad2Deg;
            direction = (Mathf.RoundToInt((angle + 90f) / 45f) + 8) % 8;
            phase = (phase + Time.deltaTime * framesPerSecond) % 4f;
        }
        else phase = 0;
        visual.flipX = false;
        visual.sprite = frames[direction * 4 + Mathf.FloorToInt(phase)];
    }
}
