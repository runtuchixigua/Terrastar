using System.Collections.Generic;
using System.Text;
using UnityEngine;

#if ENABLE_INPUT_SYSTEM
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Controls;
#endif

namespace Terrastar
{
    public enum ToolType
    {
        Hoe,
        WateringCan,
        Seeds,
        Axe,
        Pickaxe,
        Sword
    }

    public enum SoilState
    {
        Untilled,
        Tilled,
        Watered,
        Planted,
        Mature
    }

    public sealed class PlayerController2D : MonoBehaviour
    {
        [SerializeField] private float moveSpeed = 5f;
        [SerializeField] private float jumpForce = 8.5f;
        [SerializeField] private float groundCheckDistance = 0.72f;

        private Rigidbody2D body;
        private float horizontalInput;
        private bool jumpQueued;

        public Vector2 FacingDirection { get; private set; } = Vector2.right;

        private void Awake()
        {
            body = GetComponent<Rigidbody2D>();

            if (body == null)
            {
                body = gameObject.AddComponent<Rigidbody2D>();
            }

            body.gravityScale = 3f;
            body.freezeRotation = true;
        }

        private void Update()
        {
            horizontalInput = PrototypeInput.ReadMove().x;

            if (Mathf.Abs(horizontalInput) > 0.01f)
            {
                FacingDirection = horizontalInput > 0f ? Vector2.right : Vector2.left;
            }

            if (PrototypeInput.JumpPressed())
            {
                jumpQueued = true;
            }
        }

        private void FixedUpdate()
        {
            Vector2 velocity = body.linearVelocity;
            velocity.x = horizontalInput * moveSpeed;

            if (jumpQueued && IsGrounded())
            {
                velocity.y = jumpForce;
            }

            body.linearVelocity = velocity;
            jumpQueued = false;
        }

        private bool IsGrounded()
        {
            RaycastHit2D hit = Physics2D.Raycast(transform.position, Vector2.down, groundCheckDistance);
            return hit.collider != null && !hit.collider.isTrigger;
        }
    }

    public sealed class CameraFollow2D : MonoBehaviour
    {
        [SerializeField] private Transform target;
        [SerializeField] private float smoothing = 10f;

        public void SetTarget(Transform followTarget)
        {
            target = followTarget;
        }

        private void LateUpdate()
        {
            if (target == null)
            {
                return;
            }

            Vector3 desired = new Vector3(target.position.x, target.position.y, transform.position.z);
            transform.position = Vector3.Lerp(transform.position, desired, 1f - Mathf.Exp(-smoothing * Time.deltaTime));
        }
    }

    public sealed class Inventory : MonoBehaviour
    {
        private readonly Dictionary<string, int> items = new Dictionary<string, int>();

        public void Add(string itemId, int amount)
        {
            if (amount <= 0 || string.IsNullOrWhiteSpace(itemId))
            {
                return;
            }

            items.TryGetValue(itemId, out int current);
            items[itemId] = current + amount;
        }

        public bool Consume(string itemId, int amount)
        {
            if (amount <= 0)
            {
                return true;
            }

            int current = Count(itemId);

            if (current < amount)
            {
                return false;
            }

            int next = current - amount;

            if (next == 0)
            {
                items.Remove(itemId);
            }
            else
            {
                items[itemId] = next;
            }

            return true;
        }

        public int Count(string itemId)
        {
            return items.TryGetValue(itemId, out int amount) ? amount : 0;
        }

        public string BuildDebugText()
        {
            if (items.Count == 0)
            {
                return "空";
            }

            StringBuilder builder = new StringBuilder();

            foreach (KeyValuePair<string, int> item in items)
            {
                if (builder.Length > 0)
                {
                    builder.Append("  ");
                }

                builder.Append(item.Key);
                builder.Append(": ");
                builder.Append(item.Value);
            }

            return builder.ToString();
        }
    }

    public sealed class PlayerToolController : MonoBehaviour
    {
        [SerializeField] private float interactDistance = 1.05f;
        [SerializeField] private float interactRadius = 0.35f;

        private Inventory inventory;
        private PlayerController2D player;

        public ToolType ActiveTool { get; private set; } = ToolType.Hoe;

        private void Awake()
        {
            inventory = GetComponent<Inventory>();
            player = GetComponent<PlayerController2D>();

            if (inventory == null)
            {
                inventory = gameObject.AddComponent<Inventory>();
            }
        }

        private void Start()
        {
            inventory.Add("Seed", 12);
        }

        private void Update()
        {
            ReadToolHotkeys();

            if (PrototypeInput.PointerInteractPressed())
            {
                TryUseTool(true);
            }
            else if (PrototypeInput.InteractPressed())
            {
                TryUseTool(false);
            }

            if (PrototypeInput.NextDayPressed() && GameClock.Instance != null)
            {
                GameClock.Instance.AdvanceDay();
            }
        }

        private void ReadToolHotkeys()
        {
            if (PrototypeInput.ToolPressed(0))
            {
                ActiveTool = ToolType.Hoe;
            }
            else if (PrototypeInput.ToolPressed(1))
            {
                ActiveTool = ToolType.WateringCan;
            }
            else if (PrototypeInput.ToolPressed(2))
            {
                ActiveTool = ToolType.Seeds;
            }
            else if (PrototypeInput.ToolPressed(3))
            {
                ActiveTool = ToolType.Axe;
            }
            else if (PrototypeInput.ToolPressed(4))
            {
                ActiveTool = ToolType.Pickaxe;
            }
            else if (PrototypeInput.ToolPressed(5))
            {
                ActiveTool = ToolType.Sword;
            }
        }

        private void TryUseTool(bool usePointerTarget)
        {
            Vector2 targetPoint = GetTargetPoint(usePointerTarget);
            Collider2D[] hits = Physics2D.OverlapCircleAll(targetPoint, interactRadius);

            FarmPlot nearestPlot = null;
            ResourceNode nearestResource = null;
            float nearestPlotDistance = float.MaxValue;
            float nearestResourceDistance = float.MaxValue;

            foreach (Collider2D hit in hits)
            {
                if (hit.TryGetComponent(out FarmPlot plot))
                {
                    float distance = Vector2.Distance(targetPoint, plot.transform.position);

                    if (distance < nearestPlotDistance)
                    {
                        nearestPlot = plot;
                        nearestPlotDistance = distance;
                    }
                }

                if (hit.TryGetComponent(out ResourceNode resource))
                {
                    float distance = Vector2.Distance(targetPoint, resource.transform.position);

                    if (distance < nearestResourceDistance)
                    {
                        nearestResource = resource;
                        nearestResourceDistance = distance;
                    }
                }
            }

            if (nearestPlot != null && nearestPlot.TryInteract(ActiveTool, inventory))
            {
                return;
            }

            if (nearestResource != null)
            {
                nearestResource.TryInteract(ActiveTool, inventory);
            }
        }

        private Vector2 GetTargetPoint(bool usePointerTarget)
        {
            if (usePointerTarget && PrototypeInput.TryGetPointerWorldPosition(out Vector2 pointerWorld))
            {
                Vector2 playerPosition = transform.position;
                Vector2 offset = pointerWorld - playerPosition;

                if (offset.sqrMagnitude <= interactDistance * interactDistance)
                {
                    return pointerWorld;
                }

                return playerPosition + offset.normalized * interactDistance;
            }

            Vector2 facing = player != null ? player.FacingDirection : Vector2.right;
            return (Vector2)transform.position + facing.normalized * interactDistance;
        }
    }

    public sealed class FarmPlot : MonoBehaviour
    {
        [SerializeField] private int daysToMature = 3;

        private SpriteRenderer spriteRenderer;
        private int cropAge;
        private bool wateredToday;

        public SoilState State { get; private set; } = SoilState.Untilled;

        private void Awake()
        {
            spriteRenderer = GetComponent<SpriteRenderer>();

            if (spriteRenderer == null)
            {
                spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
            }

            EnsureCollider();
            RefreshVisual();
        }

        private void OnEnable()
        {
            GameClock.DayAdvanced += GrowOneDay;
        }

        private void OnDisable()
        {
            GameClock.DayAdvanced -= GrowOneDay;
        }

        public bool TryInteract(ToolType tool, Inventory inventory)
        {
            if (State == SoilState.Mature)
            {
                return Harvest(inventory);
            }

            switch (tool)
            {
                case ToolType.Hoe:
                    return Hoe();
                case ToolType.WateringCan:
                    return Water();
                case ToolType.Seeds:
                    return Plant(inventory);
                default:
                    return false;
            }
        }

        private bool Hoe()
        {
            if (State != SoilState.Untilled)
            {
                return false;
            }

            State = SoilState.Tilled;
            RefreshVisual();
            return true;
        }

        private bool Water()
        {
            if (State != SoilState.Tilled && State != SoilState.Planted)
            {
                return false;
            }

            wateredToday = true;
            State = State == SoilState.Planted ? SoilState.Planted : SoilState.Watered;
            RefreshVisual();
            return true;
        }

        private bool Plant(Inventory inventory)
        {
            if ((State != SoilState.Tilled && State != SoilState.Watered) || inventory == null)
            {
                return false;
            }

            if (!inventory.Consume("Seed", 1))
            {
                Debug.Log("没有种子了。");
                return false;
            }

            cropAge = 0;
            State = SoilState.Planted;
            RefreshVisual();
            return true;
        }

        private bool Harvest(Inventory inventory)
        {
            if (inventory == null)
            {
                return false;
            }

            inventory.Add("Turnip", 1);
            inventory.Add("Seed", 1);
            cropAge = 0;
            wateredToday = false;
            State = SoilState.Tilled;
            RefreshVisual();
            return true;
        }

        private void GrowOneDay(int day)
        {
            if (State == SoilState.Watered)
            {
                State = SoilState.Tilled;
                wateredToday = false;
                RefreshVisual();
                return;
            }

            if (State != SoilState.Planted)
            {
                return;
            }

            if (wateredToday)
            {
                cropAge++;
            }

            wateredToday = false;

            if (cropAge >= daysToMature)
            {
                State = SoilState.Mature;
            }

            RefreshVisual();
        }

        private void OnMouseDown()
        {
            if (State != SoilState.Mature)
            {
                return;
            }

            Inventory inventory = FindFirstObjectByType<Inventory>();

            if (inventory != null)
            {
                Harvest(inventory);
            }
        }

        private void RefreshVisual()
        {
            if (spriteRenderer == null)
            {
                return;
            }

            switch (State)
            {
                case SoilState.Untilled:
                    spriteRenderer.color = new Color(0.36f, 0.25f, 0.14f);
                    break;
                case SoilState.Tilled:
                    spriteRenderer.color = new Color(0.48f, 0.31f, 0.16f);
                    break;
                case SoilState.Watered:
                    spriteRenderer.color = new Color(0.32f, 0.27f, 0.18f);
                    break;
                case SoilState.Planted:
                    spriteRenderer.color = Color.Lerp(new Color(0.22f, 0.45f, 0.16f), Color.green, cropAge / (float)daysToMature);
                    break;
                case SoilState.Mature:
                    spriteRenderer.color = new Color(0.95f, 0.82f, 0.27f);
                    break;
            }
        }

        private void EnsureCollider()
        {
            BoxCollider2D box = GetComponent<BoxCollider2D>();

            if (box == null)
            {
                box = gameObject.AddComponent<BoxCollider2D>();
            }

            box.isTrigger = true;
            box.size = Vector2.one * 0.92f;
        }
    }

    public sealed class ResourceNode : MonoBehaviour
    {
        [SerializeField] private ToolType requiredTool = ToolType.Axe;
        [SerializeField] private string dropItem = "Wood";
        [SerializeField] private int dropAmount = 3;
        [SerializeField] private int maxHealth = 3;

        private int health;
        private SpriteRenderer spriteRenderer;

        private void Awake()
        {
            health = maxHealth;
            spriteRenderer = GetComponent<SpriteRenderer>();

            if (spriteRenderer == null)
            {
                spriteRenderer = gameObject.AddComponent<SpriteRenderer>();
            }

            BoxCollider2D box = GetComponent<BoxCollider2D>();

            if (box == null)
            {
                box = gameObject.AddComponent<BoxCollider2D>();
            }

            box.isTrigger = true;
        }

        public void Configure(ToolType tool, string itemId, int amount, int nodeHealth, Color color)
        {
            requiredTool = tool;
            dropItem = itemId;
            dropAmount = amount;
            maxHealth = nodeHealth;
            health = maxHealth;

            if (spriteRenderer == null)
            {
                spriteRenderer = GetComponent<SpriteRenderer>();
            }

            if (spriteRenderer != null)
            {
                spriteRenderer.color = color;
            }
        }

        public bool TryInteract(ToolType tool, Inventory inventory)
        {
            if (tool != requiredTool)
            {
                return false;
            }

            health--;
            transform.localScale *= 0.93f;

            if (health > 0)
            {
                return true;
            }

            if (inventory != null)
            {
                inventory.Add(dropItem, dropAmount);
            }

            Destroy(gameObject);
            return true;
        }
    }

    public sealed class GameClock : MonoBehaviour
    {
        public static GameClock Instance { get; private set; }
        public static event System.Action<int> DayAdvanced;

        public int CurrentDay { get; private set; } = 1;

        private void Awake()
        {
            if (Instance != null && Instance != this)
            {
                Destroy(gameObject);
                return;
            }

            Instance = this;
        }

        public void AdvanceDay()
        {
            CurrentDay++;
            DayAdvanced?.Invoke(CurrentDay);
        }
    }

    public sealed class GameHud : MonoBehaviour
    {
        [SerializeField] private Inventory inventory;
        [SerializeField] private PlayerToolController tools;

        public void Configure(Inventory playerInventory, PlayerToolController playerTools)
        {
            inventory = playerInventory;
            tools = playerTools;
        }

        private void OnGUI()
        {
            if (inventory == null)
            {
                inventory = FindFirstObjectByType<Inventory>();
            }

            if (tools == null)
            {
                tools = FindFirstObjectByType<PlayerToolController>();
            }

            GUI.Box(new Rect(12f, 12f, 520f, 126f), string.Empty);
            GUILayout.BeginArea(new Rect(24f, 20f, 496f, 112f));
            GUILayout.Label($"Day: {(GameClock.Instance != null ? GameClock.Instance.CurrentDay : 1)}");
            GUILayout.Label($"Tool: {(tools != null ? tools.ActiveTool.ToString() : "None")}");
            GUILayout.Label($"Inventory: {(inventory != null ? inventory.BuildDebugText() : "空")}");
            GUILayout.Label("A/D或左右键移动  空格跳跃  E/鼠标左键使用工具  1-6换工具  N进入下一天");
            GUILayout.Label("成熟作物会变成金色，鼠标点击成熟地块可收获。");
            GUILayout.EndArea();
        }
    }

    internal static class PrototypeInput
    {
        public static Vector2 ReadMove()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;

            if (keyboard != null)
            {
                Vector2 move = Vector2.zero;
                move.x += IsPressed(keyboard.dKey) || IsPressed(keyboard.rightArrowKey) ? 1f : 0f;
                move.x -= IsPressed(keyboard.aKey) || IsPressed(keyboard.leftArrowKey) ? 1f : 0f;
                move.y += IsPressed(keyboard.wKey) || IsPressed(keyboard.upArrowKey) ? 1f : 0f;
                move.y -= IsPressed(keyboard.sKey) || IsPressed(keyboard.downArrowKey) ? 1f : 0f;
                return Vector2.ClampMagnitude(move, 1f);
            }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
            return new Vector2(Input.GetAxisRaw("Horizontal"), Input.GetAxisRaw("Vertical"));
#else
            return Vector2.zero;
#endif
        }

        public static bool InteractPressed()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;

            if (keyboard != null && keyboard.eKey.wasPressedThisFrame)
            {
                return true;
            }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.E);
#else
            return false;
#endif
        }

        public static bool PointerInteractPressed()
        {
#if ENABLE_INPUT_SYSTEM
            Mouse mouse = Mouse.current;

            if (mouse != null && mouse.leftButton.wasPressedThisFrame)
            {
                return true;
            }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetMouseButtonDown(0);
#else
            return false;
#endif
        }

        public static bool TryGetPointerWorldPosition(out Vector2 worldPosition)
        {
            worldPosition = Vector2.zero;

            if (Camera.main == null)
            {
                return false;
            }

#if ENABLE_INPUT_SYSTEM
            Mouse mouse = Mouse.current;

            if (mouse != null)
            {
                worldPosition = Camera.main.ScreenToWorldPoint(mouse.position.ReadValue());
                return true;
            }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
            worldPosition = Camera.main.ScreenToWorldPoint(Input.mousePosition);
            return true;
#else
            return false;
#endif
        }

        public static bool JumpPressed()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;

            if (keyboard != null && keyboard.spaceKey.wasPressedThisFrame)
            {
                return true;
            }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.Space);
#else
            return false;
#endif
        }

        public static bool NextDayPressed()
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;

            if (keyboard != null && keyboard.nKey.wasPressedThisFrame)
            {
                return true;
            }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown(KeyCode.N);
#else
            return false;
#endif
        }

        public static bool ToolPressed(int index)
        {
#if ENABLE_INPUT_SYSTEM
            Keyboard keyboard = Keyboard.current;

            if (keyboard != null)
            {
                KeyControl[] keys =
                {
                    keyboard.digit1Key,
                    keyboard.digit2Key,
                    keyboard.digit3Key,
                    keyboard.digit4Key,
                    keyboard.digit5Key,
                    keyboard.digit6Key
                };

                return index >= 0 && index < keys.Length && keys[index].wasPressedThisFrame;
            }
#endif

#if ENABLE_LEGACY_INPUT_MANAGER
            return Input.GetKeyDown((KeyCode)((int)KeyCode.Alpha1 + index));
#else
            return false;
#endif
        }

#if ENABLE_INPUT_SYSTEM
        private static bool IsPressed(ButtonControl control)
        {
            return control != null && control.isPressed;
        }
#endif
    }
}
