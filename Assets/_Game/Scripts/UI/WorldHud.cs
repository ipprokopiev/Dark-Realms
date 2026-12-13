using UnityEngine;
using UnityEngine.UIElements;

namespace DarkRealms
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class WorldHud : MonoBehaviour
    {
        private const float MapWidth = 144f;
        private const float MapHeight = 126f;
        [SerializeField] private WorldJourney world;
        [SerializeField] private PlayerMotor player;
        [SerializeField] private ClickNavigation navigation;
        private VisualElement map, heroDot, dialogue, journal;
        private Label place, title, objective, speaker, message, hint;
        private Button confirm, close;
        private WorldArea lastArea = (WorldArea)(-1);
        private QuestStage lastStage = (QuestStage)(-1);
        private Rect bounds;

        public void Configure(WorldJourney journey, PlayerMotor actor, ClickNavigation input)
        {
            world = journey;
            player = actor;
            navigation = input;
        }

        private void OnEnable()
        {
            var root = GetComponent<UIDocument>().rootVisualElement;
            map = root.Q("world-map");
            place = root.Q<Label>("world-place");
            title = root.Q<Label>("world-quest");
            objective = root.Q<Label>("world-objective");
            dialogue = root.Q("dialogue");
            journal = root.Q(className: "journal");
            speaker = root.Q<Label>("dialogue-speaker");
            message = root.Q<Label>("dialogue-message");
            hint = root.Q<Label>("world-hint");
            confirm = root.Q<Button>("dialogue-confirm");
            close = root.Q<Button>("dialogue-close");
            confirm.clicked += world.ConfirmDialogue;
            close.clicked += world.CloseDialogue;
            lastArea = (WorldArea)(-1);
            lastStage = (QuestStage)(-1);
        }

        private void OnDisable()
        {
            confirm.clicked -= world.ConfirmDialogue;
            close.clicked -= world.CloseDialogue;
        }

        private void Update()
        {
            if (world.Area != lastArea)
            {
                lastArea = world.Area;
                BuildMap();
                place.text = lastArea switch
                {
                    WorldArea.Camp => "RAVENWATCH CAMP",
                    WorldArea.Crypt => "WATCHSTONE CRYPT",
                    _ => "VALENOR ROAD"
                };
                journal.style.display = lastArea == WorldArea.Outskirts ? DisplayStyle.Flex : DisplayStyle.None;
            }
            if (lastStage != world.Stage)
            {
                lastStage = world.Stage;
                title.text = world.Quest.Title;
                objective.text = world.Quest.Objective(lastStage);
                speaker.text = "Kael Draven";
                message.text = lastStage switch
                {
                    QuestStage.MeetKael => world.Quest.Opening,
                    QuestStage.ReturnSeal => world.Quest.Report,
                    QuestStage.Complete => "Ravenwatch owes you a watchfire and a night's rest.",
                    _ => world.Quest.Objective(lastStage)
                };
                confirm.text = lastStage switch
                {
                    QuestStage.MeetKael => "Accept quest",
                    QuestStage.ReturnSeal => "Hand over the seal",
                    _ => "Continue"
                };
            }

            var marker = Project(player.transform.position.x, player.transform.position.z);
            heroDot.style.left = marker.x - 3.5f;
            heroDot.style.top = marker.y - 3.5f;
            dialogue.style.display = world.Talking ? DisplayStyle.Flex : DisplayStyle.None;
            string text = world.Notice ?? (navigation.HoveredSite ? $"LMB  {navigation.HoveredSite.Label}" : null);
            if (hint.text != text)
                hint.text = text;
            hint.style.display = string.IsNullOrEmpty(text) || world.Talking ? DisplayStyle.None : DisplayStyle.Flex;
        }

        private void BuildMap()
        {
            map.Clear();
            bounds = lastArea switch
            {
                WorldArea.Camp => new Rect(-95, -14, 26, 28),
                WorldArea.Crypt => new Rect(71, -6, 42, 37),
                _ => new Rect(-22, -24, 44, 48)
            };
            var stone = new Color(.27f, .34f, .35f);
            if (lastArea == WorldArea.Crypt && world.Crypt.Layout != null)
            {
                foreach (var room in world.Crypt.Layout.Rooms)
                {
                    var center = world.Crypt.At(room);
                    Rectangle(center.x, center.z, DungeonLayout.RoomSide, DungeonLayout.RoomSide, stone);
                    if (world.Crypt.Layout.Contains(room + Vector2Int.right))
                        Rectangle(center.x + 4f, center.z, 3f, 2.45f, stone);
                    if (world.Crypt.Layout.Contains(room + Vector2Int.up))
                        Rectangle(center.x, center.z + 4f, 2.45f, 3f, stone);
                }
            }
            else if (lastArea == WorldArea.Camp)
            {
                Rectangle(-82f, 0, 23f, 24f, stone);
                Rectangle(-82f, 0, 3f, 20f, new Color(.37f, .40f, .38f));
            }
            else
            {
                Rectangle(0, 0, 39f, 41f, new Color(.18f, .25f, .23f));
                Rectangle(0, 0, 7.8f, 36f, stone);
                Rectangle(0, 13f, 16f, 10f, stone);
            }
            foreach (var site in world.MapSites)
                if (site.Area == lastArea && site.gameObject.activeSelf)
                    Rectangle(site.transform.position.x, site.transform.position.z, 1.4f, 1.4f,
                        site.Action == SiteAction.Travel ? new Color(.37f, .83f, .75f) : new Color(.91f, .71f, .37f));
            heroDot = Rectangle(0, 0, 1f, 1f, new Color(.98f, .94f, .84f));
            heroDot.style.width = 7f;
            heroDot.style.height = 7f;
        }

        private VisualElement Rectangle(float x, float z, float w, float h, Color color)
        {
            var topLeft = Project(x - w * .5f, z + h * .5f);
            var part = new VisualElement { pickingMode = PickingMode.Ignore };
            part.style.position = Position.Absolute;
            part.style.left = topLeft.x;
            part.style.top = topLeft.y;
            part.style.width = MapWidth * w / bounds.width;
            part.style.height = MapHeight * h / bounds.height;
            part.style.backgroundColor = color;
            map.Add(part);
            return part;
        }

        private Vector2 Project(float x, float z) => new(
            Mathf.InverseLerp(bounds.xMin, bounds.xMax, x) * MapWidth,
            (1f - Mathf.InverseLerp(bounds.yMin, bounds.yMax, z)) * MapHeight);
    }
}
