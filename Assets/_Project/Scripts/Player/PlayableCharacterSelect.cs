using UnityEngine;
using UnityEngine.UIElements;

namespace TheHunt.Player
{
    [RequireComponent(typeof(UIDocument))]
    public sealed class PlayableCharacterSelect : MonoBehaviour
    {
        [SerializeField] private PlayableCharacterRoster roster;
        [SerializeField] private Transform spawnPoint;
        [SerializeField] private Camera gameplayCamera;
        [SerializeField] private ThirdPersonCameraFollow cameraFollow;
        [SerializeField] private bool showSelectionOnStart = true;

        private UIDocument document;
        private VisualElement root;
        private GameObject activePlayer;

        private void Awake()
        {
            document = GetComponent<UIDocument>();
            if (gameplayCamera == null) gameplayCamera = Camera.main;
            if (cameraFollow == null && gameplayCamera != null)
                cameraFollow = gameplayCamera.GetComponent<ThirdPersonCameraFollow>();
        }

        private void Start()
        {
            // Keep the pointer available while the runtime UI is asking for a character.
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            BuildInterface();
            if (!showSelectionOnStart && roster != null && roster.characters.Count > 0)
                ChooseCharacter(0);
        }

        private void BuildInterface()
        {
            root = document.rootVisualElement;
            root.Clear();
            root.pickingMode = PickingMode.Position;
            root.style.width = Length.Percent(100);
            root.style.height = Length.Percent(100);
            root.style.flexGrow = 1;
            root.style.justifyContent = Justify.Center;
            root.style.alignItems = Align.Center;
            root.style.backgroundColor = new Color(0.025f, 0.035f, 0.045f, 0.92f);
            root.RegisterCallback<GeometryChangedEvent>(_ =>
            {
                // Keep the selection panel comfortably readable across window sizes.
                panel.style.maxWidth = Mathf.Min(root.resolvedStyle.width * 0.92f, 1100f);
            });

            var panel = new VisualElement();
            panel.style.width = new Length(78, LengthUnit.Percent);
            panel.style.maxWidth = 980;
            panel.style.paddingLeft = 30;
            panel.style.paddingRight = 30;
            panel.style.paddingTop = 26;
            panel.style.paddingBottom = 28;
            panel.style.backgroundColor = new Color(0.08f, 0.09f, 0.10f, 0.98f);
            panel.style.borderTopLeftRadius = 14;
            panel.style.borderTopRightRadius = 14;
            panel.style.borderBottomLeftRadius = 14;
            panel.style.borderBottomRightRadius = 14;
            root.Add(panel);

            var eyebrow = new Label("BLACKTHORN VILLAGE  /  CHARACTER SELECT");
            eyebrow.style.color = new Color(0.78f, 0.62f, 0.38f);
            eyebrow.style.unityFontStyleAndWeight = FontStyle.Bold;
            eyebrow.style.fontSize = 12;
            panel.Add(eyebrow);

            var heading = new Label("Choose your villager");
            heading.style.color = new Color(0.95f, 0.92f, 0.84f);
            heading.style.fontSize = 34;
            heading.style.unityFontStyleAndWeight = FontStyle.Bold;
            heading.style.marginTop = 8;
            panel.Add(heading);

            var subtitle = new Label("Every character has their own look. Choose who enters the village.");
            subtitle.style.color = new Color(0.70f, 0.71f, 0.69f);
            subtitle.style.fontSize = 14;
            subtitle.style.marginBottom = 22;
            panel.Add(subtitle);

            var cards = new VisualElement();
            cards.style.flexDirection = FlexDirection.Row;
            cards.style.flexWrap = Wrap.Wrap;
            cards.style.justifyContent = Justify.SpaceBetween;
            panel.Add(cards);

            if (roster == null || roster.characters.Count == 0)
            {
                var missing = new Label("No character prefabs found. Run THE HUNT > Build Playable Villagers.");
                missing.style.color = new Color(1f, 0.65f, 0.45f);
                panel.Add(missing);
                return;
            }

            for (int i = 0; i < roster.characters.Count; i++)
            {
                int index = i;
                var entry = roster.characters[i];
                var card = new VisualElement();
                card.style.width = new Length(31, LengthUnit.Percent);
                card.style.minWidth = 190;
                card.style.paddingLeft = 16;
                card.style.paddingRight = 16;
                card.style.paddingTop = 18;
                card.style.paddingBottom = 18;
                card.style.marginBottom = 12;
                card.style.backgroundColor = new Color(0.14f, 0.15f, 0.15f);
                card.style.borderTopLeftRadius = 10;
                card.style.borderTopRightRadius = 10;
                card.style.borderBottomLeftRadius = 10;
                card.style.borderBottomRightRadius = 10;

                if (entry.portrait != null)
                {
                    var portrait = new Image { image = entry.portrait.texture };
                    portrait.scaleMode = ScaleMode.ScaleToFit;
                    portrait.style.height = 150;
                    portrait.style.alignSelf = Align.Stretch;
                    card.Add(portrait);
                }
                else
                {
                    var silhouette = new Label("✦");
                    silhouette.style.fontSize = 58;
                    silhouette.style.color = new Color(0.78f, 0.62f, 0.38f);
                    silhouette.style.unityTextAlign = TextAnchor.MiddleCenter;
                    silhouette.style.height = 150;
                    card.Add(silhouette);
                }

                var name = new Label(entry.displayName);
                name.style.color = new Color(0.96f, 0.93f, 0.85f);
                name.style.fontSize = 18;
                name.style.unityFontStyleAndWeight = FontStyle.Bold;
                name.style.marginTop = 10;
                card.Add(name);

                var description = new Label(entry.description);
                description.style.color = new Color(0.70f, 0.71f, 0.69f);
                description.style.whiteSpace = WhiteSpace.Normal;
                description.style.marginTop = 5;
                description.style.minHeight = 42;
                card.Add(description);

                var button = new Button(() => ChooseCharacter(index)) { text = "PLAY AS " + entry.displayName.ToUpperInvariant() };
                button.style.marginTop = 14;
                button.style.height = 38;
                button.style.backgroundColor = new Color(0.55f, 0.31f, 0.16f);
                button.style.color = new Color(1f, 0.96f, 0.87f);
                button.style.unityFontStyleAndWeight = FontStyle.Bold;
                card.Add(button);
                cards.Add(card);
            }
        }

        private void ChooseCharacter(int index)
        {
            if (roster == null || index < 0 || index >= roster.characters.Count) return;
            var entry = roster.characters[index];
            if (entry.prefab == null) return;

            if (activePlayer != null) Destroy(activePlayer);
            Vector3 position = spawnPoint != null ? spawnPoint.position : transform.position;
            Quaternion rotation = spawnPoint != null ? spawnPoint.rotation : transform.rotation;
            activePlayer = Instantiate(entry.prefab, position, rotation);
            if (gameplayCamera != null)
            {
                var controller = activePlayer.GetComponent<ThirdPersonPlayerController>();
                if (controller != null) controller.SetCamera(gameplayCamera.transform);
            }
            if (cameraFollow != null) cameraFollow.SetTarget(activePlayer.transform);
            root.style.display = DisplayStyle.None;
            Cursor.visible = false;
            Cursor.lockState = CursorLockMode.None;
        }

        public void ReturnToCharacterSelect()
        {
            if (activePlayer != null) Destroy(activePlayer);
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
            root.style.display = DisplayStyle.Flex;
        }
    }
}
